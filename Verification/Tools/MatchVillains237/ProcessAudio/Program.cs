using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

// Verification companion only. No microphone, endpoint, exclude-tree or desktop mode.
// API contract: Microsoft Windows-classic-samples/Samples/ApplicationLoopback.
internal static class Program
{
    [MTAThread]
    private static int Main(string[] args)
    {
        try { return Run(args); }
        catch (Exception error)
        {
            Console.WriteLine(JsonSerializer.Serialize(new { status = "error", error = error.Message }));
            return 1;
        }
    }

    private static int Run(string[] args)
    {
        if (args.Length != 10 && args.Length != 14)
            throw new ArgumentException("Required pairs: --hwnd --pid --title --seconds --output; optional paired --stop-file and --ready-file");
        var parsed = new Dictionary<string, string>();
        for (int i = 0; i < args.Length; i += 2)
            if (!parsed.TryAdd(args[i], args[i + 1])) throw new ArgumentException("Duplicate option");
        var keys = new[] { "--hwnd", "--pid", "--title", "--seconds", "--output" };
        if (parsed.Keys.Except(keys.Concat(new[] { "--stop-file", "--ready-file" })).Any() || keys.Except(parsed.Keys).Any())
            throw new ArgumentException("Invalid options");
        bool campaign = parsed.ContainsKey("--stop-file") && parsed.ContainsKey("--ready-file");
        if (parsed.ContainsKey("--stop-file") != parsed.ContainsKey("--ready-file")) throw new ArgumentException("Stop and ready paths must be paired");
        string? stopPath = campaign ? Path.GetFullPath(parsed["--stop-file"]) : null;
        string? readyPath = campaign ? Path.GetFullPath(parsed["--ready-file"]) : null;
        if (campaign && (stopPath == readyPath || File.Exists(stopPath) || File.Exists(readyPath)))
            throw new ArgumentException("Fresh, distinct stop and ready paths required");
        var hwnd = new IntPtr(long.Parse(parsed["--hwnd"]));
        int targetPid = int.Parse(parsed["--pid"]);
        int seconds = int.Parse(parsed["--seconds"]);
        if (targetPid <= 0 || hwnd == IntPtr.Zero || seconds < 1 || seconds > (campaign ? 3600 : 60))
            throw new ArgumentException("Invalid target or bounded duration (smoke1..60s; explicit stop+ready campaign1..3600s)");
        string expectedTitle = parsed["--title"];
        string output = Path.GetFullPath(parsed["--output"]);
        if (!output.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("WAV output required");
        string receipt = output + ".json";
        string timingPath = output + ".packets.csv";
        var allPaths = new[] { output, receipt, timingPath, stopPath, readyPath }.Where(path => path is not null).Cast<string>().ToArray();
        if (allPaths.Distinct(StringComparer.OrdinalIgnoreCase).Count() != allPaths.Length)
            throw new ArgumentException("Evidence and control paths must be distinct on Windows");
        if (File.Exists(output) || File.Exists(receipt) || File.Exists(timingPath)) throw new IOException("Evidence output already exists");
        DateTime processStart = Process.GetProcessById(targetPid).StartTime.ToUniversalTime();
        void Verify()
        {
            if (!Native.IsWindow(hwnd)) throw new InvalidOperationException("Expected game window closed");
            Native.GetWindowThreadProcessId(hwnd, out uint owner);
            var title = new StringBuilder(1024);
            Native.GetWindowText(hwnd, title, title.Capacity);
            using var process = Process.GetProcessById(targetPid);
            if (owner != (uint)targetPid || title.ToString() != expectedTitle ||
                process.ProcessName != "crosvm" || process.StartTime.ToUniversalTime() != processStart)
                throw new InvalidOperationException("Exact game window/process identity changed");
        }
        Verify();
        if (IntPtr.Size != 8) throw new PlatformNotSupportedException("x64 PROPVARIANT layout required");
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 20348)) throw new PlatformNotSupportedException("Windows build20348 required");
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        Native.Check(Native.CoInitializeEx(IntPtr.Zero, 0));
        IntPtr activation = IntPtr.Zero, variant = IntPtr.Zero;
        IAudioClient? client = null;
        IAudioCaptureClient? capture = null;
        bool started = false, activationCompleted = false;
        long frames = 0, silentFrames = 0, discontinuities = 0, timestampErrors = 0;
        long packets = 0, nonzeroSamples = 0;
        int peak = 0;
        double sumSquares = 0;
        string status = "error", failure = "";
        DateTime startedUtc = DateTime.UtcNow;
        var clock = Stopwatch.StartNew();
        using var file = new FileStream(output, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        using var writer = new BinaryWriter(file, Encoding.UTF8, leaveOpen: true);
        using var timings = new StreamWriter(new FileStream(timingPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read));
        timings.WriteLine("packet_index,frame_offset,frames,flags,device_position,qpc_position_100ns,host_elapsed_seconds,host_utc");
        void WriteHeader(long pcmBytes)
        {
            file.Position = 0;
            writer.Write(Encoding.ASCII.GetBytes("RIFF")); writer.Write((uint)(36 + pcmBytes));
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16);
            writer.Write((ushort)1); writer.Write((ushort)2); writer.Write(44100);
            writer.Write(176400); writer.Write((ushort)4); writer.Write((ushort)16);
            writer.Write(Encoding.ASCII.GetBytes("data")); writer.Write((uint)pcmBytes);
        }
        WriteHeader(0);
        try
        {
            activation = Marshal.AllocCoTaskMem(12);
            Marshal.WriteInt32(activation, 0, 1); // PROCESS_LOOPBACK.
            Marshal.WriteInt32(activation, 4, targetPid);
            Marshal.WriteInt32(activation, 8, 0); // INCLUDE_TARGET_PROCESS_TREE, never exclude.
            variant = Marshal.AllocCoTaskMem(24);
            for (int i = 0; i < 24; i++) Marshal.WriteByte(variant, i, 0);
            Marshal.WriteInt16(variant, 0, 65); // VT_BLOB; x64 PROPVARIANT blob layout.
            Marshal.WriteInt32(variant, 8, 12);
            Marshal.WriteIntPtr(variant, 16, activation);
            var callback = new Completion();
            Guid iid = typeof(IAudioClient).GUID;
            Native.Check(Native.ActivateAudioInterfaceAsync("VAD\\Process_Loopback", ref iid, variant, callback, out var operation));
            if (!callback.Done.Wait(TimeSpan.FromSeconds(10))) throw new TimeoutException("Process-audio activation timed out");
            activationCompleted = true;
            Native.Check(callback.Result);
            client = (IAudioClient)(callback.Client ?? throw new InvalidOperationException("Activation returned no client"));
            Verify();
            var format = new WaveFormat { Tag = 1, Channels = 2, SamplesPerSec = 44100, AvgBytesPerSec = 176400, BlockAlign = 4, BitsPerSample = 16 };
            Native.Check(client.Initialize(0, 0x80020000, 0, 0, ref format, IntPtr.Zero)); // AUTOCONVERTPCM|LOOPBACK.
            Guid captureIid = typeof(IAudioCaptureClient).GUID;
            Native.Check(client.GetService(ref captureIid, out object captureObject));
            capture = (IAudioCaptureClient)captureObject;
            startedUtc = DateTime.UtcNow;
            clock.Restart();
            Native.Check(client.Start()); started = true;
            if (readyPath is not null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(readyPath)!);
                File.WriteAllText(readyPath, JsonSerializer.Serialize(new { status = "recording", started_utc = startedUtc,
                    pid = targetPid, hwnd = hwnd.ToInt64(), title = expectedTitle, output, maximum_seconds = seconds,
                    stop_file = stopPath, scope = "Exact process tree only; separate host audio, no video mux or input" }));
            }
            while (clock.Elapsed.TotalSeconds < seconds && (stopPath is null || !File.Exists(stopPath)))
            {
                Verify();
                Native.Check(capture.GetNextPacketSize(out uint packetSize));
                while (packetSize > 0 && clock.Elapsed.TotalSeconds < seconds &&
                       (stopPath is null || !File.Exists(stopPath)))
                {
                    Verify();
                    Native.Check(capture.GetBuffer(out var data, out uint count, out uint flags, out ulong devicePosition, out ulong qpcPosition));
                    try
                    {
                        byte[] bytes = new byte[checked((int)count * 4)];
                        if ((flags & 2) == 0) Marshal.Copy(data, bytes, 0, bytes.Length);
                        else silentFrames += count;
                        if ((flags & 1) != 0) discontinuities++;
                        if ((flags & 4) != 0) timestampErrors++;
                        for (int i = 0; i < bytes.Length; i += 2)
                        {
                            int value = (short)(bytes[i] | bytes[i + 1] << 8);
                            if (value != 0) nonzeroSamples++;
                            peak = Math.Max(peak, Math.Abs(value)); sumSquares += (double)value * value;
                        }
                        timings.WriteLine(FormattableString.Invariant($"{packets},{frames},{count},{flags},{devicePosition},{qpcPosition},{clock.Elapsed.TotalSeconds:F6},{DateTime.UtcNow:O}"));
                        writer.Write(bytes); frames += count; packets++;
                    }
                    finally { Native.Check(capture.ReleaseBuffer(count)); }
                    Native.Check(capture.GetNextPacketSize(out packetSize));
                }
                Thread.Sleep(10);
            }
            Verify(); status = campaign ? "completed_capture" : "completed_smoke";
            GC.KeepAlive(operation); GC.KeepAlive(callback);
        }
        catch (Exception error) { failure = error.Message; }
        finally
        {
            if (started && client is not null)
            {
                int hr = client.Stop();
                if (hr < 0) { failure += " Stop:" + hr; status = "error"; }
            }
            WriteHeader(frames * 4); writer.Flush(); file.Flush(true); timings.Flush();
            if (capture is not null) Marshal.ReleaseComObject(capture);
            if (client is not null) Marshal.ReleaseComObject(client);
            // Activation parameters stay alive until completion/capture teardown.
            // On timeout, leave these36bytes alive until this bounded process exits.
            if (activationCompleted && variant != IntPtr.Zero) Marshal.FreeCoTaskMem(variant);
            if (activationCompleted && activation != IntPtr.Zero) Marshal.FreeCoTaskMem(activation);
            Native.CoUninitialize();
        }
        using var hashInput = new FileStream(output, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var timingHashInput = new FileStream(timingPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var result = new { status, error = failure, hwnd = hwnd.ToInt64(), pid = targetPid, title = expectedTitle,
            process_start_utc = processStart, started_utc = startedUtc, ended_utc = DateTime.UtcNow,
            host_elapsed_seconds = clock.Elapsed.TotalSeconds, requested_maximum_seconds = seconds, stop_file = stopPath,
            stop_requested = stopPath is not null && File.Exists(stopPath),
            scope = "Exact game process and descendants only; Windows host audio, not Android timestamps",
            routing_validation = "Unverified until packet/sample and audible-content review", sample_rate = 44100, channels = 2, bits_per_sample = 16,
            frames, packets, silent_frames = silentFrames, nonzero_samples = nonzeroSamples, peak_pcm16 = peak,
            rms_pcm16 = frames > 0 ? Math.Sqrt(sumSquares / (frames * 2)) : 0,
            discontinuities, timestamp_errors = timestampErrors, output, bytes = new FileInfo(output).Length,
            packet_timing_csv = timingPath, packet_timing_sha256 = Convert.ToHexString(SHA256.HashData(timingHashInput)).ToLowerInvariant(),
            sha256 = Convert.ToHexString(SHA256.HashData(hashInput)).ToLowerInvariant() };
        string json = JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(receipt, json); Console.WriteLine(json);
        return status.StartsWith("completed_") ? 0 : 1;
    }
}

[StructLayout(LayoutKind.Sequential, Pack = 2)]
public struct WaveFormat { public ushort Tag, Channels; public uint SamplesPerSec, AvgBytesPerSec; public ushort BlockAlign, BitsPerSample, ExtraSize; }
[ComVisible(true), Guid("94EA2B94-E9CC-49E0-C0FF-EE64CA8F5B90"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IAgileObject { }
[ComVisible(true), Guid("41D949AB-9862-444A-80F6-C261334DA5EB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ICompletion { [PreserveSig] int ActivateCompleted(IActivation operation); }
[ComVisible(true), ClassInterface(ClassInterfaceType.None), ComDefaultInterface(typeof(ICompletion))]
public sealed class Completion : ICompletion, IAgileObject
{
    public ManualResetEventSlim Done = new(false);
    public int Result = unchecked((int)0x8000FFFF);
    public object? Client;
    public int ActivateCompleted(IActivation operation)
    {
        try { int call = operation.GetActivateResult(out Result, out Client); if (call < 0) Result = call; }
        catch (Exception error) { Result = Marshal.GetHRForException(error); }
        finally { Done.Set(); }
        return 0;
    }
}
[ComImport, Guid("72A22D78-CDE4-431D-B8CC-843A71199B6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IActivation { [PreserveSig] int GetActivateResult(out int result, [MarshalAs(UnmanagedType.IUnknown)] out object? client); }
[ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IAudioClient
{
    [PreserveSig] int Initialize(int share, uint flags, long buffer, long period, ref WaveFormat format, IntPtr session);
    [PreserveSig] int GetBufferSize(out uint frames);
    [PreserveSig] int GetStreamLatency(out long latency);
    [PreserveSig] int GetCurrentPadding(out uint padding);
    [PreserveSig] int IsFormatSupported(int mode, IntPtr format, out IntPtr closest);
    [PreserveSig] int GetMixFormat(out IntPtr format);
    [PreserveSig] int GetDevicePeriod(out long defaultPeriod, out long minimumPeriod);
    [PreserveSig] int Start();
    [PreserveSig] int Stop();
    [PreserveSig] int Reset();
    [PreserveSig] int SetEventHandle(IntPtr handle);
    [PreserveSig] int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
}
[ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IAudioCaptureClient
{
    [PreserveSig] int GetBuffer(out IntPtr data, out uint frames, out uint flags, out ulong devicePosition, out ulong qpcPosition);
    [PreserveSig] int ReleaseBuffer(uint frames);
    [PreserveSig] int GetNextPacketSize(out uint frames);
}
internal static class Native
{
    public static void Check(int hr) { if (hr < 0) Marshal.ThrowExceptionForHR(hr); }
    [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr hwnd);
    [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern int GetWindowText(IntPtr hwnd, StringBuilder text, int count);
    [DllImport("ole32.dll")] internal static extern int CoInitializeEx(IntPtr reserved, uint mode);
    [DllImport("ole32.dll")] internal static extern void CoUninitialize();
    [DllImport("Mmdevapi.dll", CharSet = CharSet.Unicode)]
    internal static extern int ActivateAudioInterfaceAsync(string path, ref Guid iid, IntPtr activation,
        [MarshalAs(UnmanagedType.Interface)] ICompletion completion, out IActivation operation);
}
