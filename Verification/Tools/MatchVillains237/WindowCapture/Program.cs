using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

// Exact-window read-only verification companion. No desktop, input, focus, picker or fallback.
internal static class Program
{
    [DllImport("user32.dll")] static extern bool IsWindow(nint hwnd);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetWindowTextW(nint hwnd, StringBuilder text, int count);
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int Left,Top,Right,Bottom; }
    [StructLayout(LayoutKind.Sequential)] struct Point { public int X,Y; }
    [DllImport("user32.dll")] static extern bool GetClientRect(nint hwnd,out Rect rect);
    [DllImport("user32.dll")] static extern bool ClientToScreen(nint hwnd,ref Point point);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(nint hwnd,int attribute,out Rect rect,int size);
    [DllImport("combase.dll")] static extern int WindowsCreateString([MarshalAs(UnmanagedType.LPWStr)] string s, uint length, out nint hstring);
    [DllImport("combase.dll")] static extern int WindowsDeleteString(nint hstring);
    [DllImport("combase.dll")] static extern int RoGetActivationFactory(nint hstring, in Guid iid, out nint factory);
    [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(nint adapter, uint driverType, nint software, uint flags, nint levels, uint levelCount, uint sdkVersion, out nint device, out uint featureLevel, out nint context);
    [DllImport("d3d11.dll")] static extern int CreateDirect3D11DeviceFromDXGIDevice(nint dxgiDevice, out nint graphicsDevice);
    [ComImport,Guid("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IItemInterop
    {
        [PreserveSig] int CreateForWindow(nint hwnd, in Guid iid, out nint item);
        [PreserveSig] int CreateForMonitor(nint monitor, in Guid iid, out nint item);
    }
    static readonly JsonSerializerOptions Json = new() { WriteIndented=true };
    static void Check(int hr) => Marshal.ThrowExceptionForHR(hr);
    static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    static double Qpc() => Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency;
    record Crop(int X,int Y,int Width,int Height,int FrameWidth,int FrameHeight);
    static Crop Geometry(nint hwnd,int frameWidth,int frameHeight)
    {
        if(!GetClientRect(hwnd,out var client))throw new InvalidOperationException("Cannot read client bounds");
        var origin=new Point();if(!ClientToScreen(hwnd,ref origin))throw new InvalidOperationException("Cannot read client origin");
        Check(DwmGetWindowAttribute(hwnd,9,out var bounds,Marshal.SizeOf<Rect>()));
        int x=origin.X-bounds.Left,y=origin.Y-bounds.Top,w=client.Right-client.Left,h=client.Bottom-client.Top;
        if(bounds.Right-bounds.Left!=frameWidth||bounds.Bottom-bounds.Top!=frameHeight||x<0||y<0||w<1||h<1||w>8192||h>8192||x+w>frameWidth||y+h>frameHeight)
            throw new InvalidOperationException("WGC frame/DWM/client geometry mismatch; no guessed crop");
        return new Crop(x,y,w,h,frameWidth,frameHeight);
    }
    static byte[] CropPixels(byte[] raw,Crop c)
    {
        if(raw.Length!=checked(c.FrameWidth*c.FrameHeight*4))throw new InvalidOperationException("Pixel buffer size mismatch");
        var result=new byte[checked(c.Width*c.Height*4)];
        for(int y=0;y<c.Height;y++)System.Buffer.BlockCopy(raw,((y+c.Y)*c.FrameWidth+c.X)*4,result,y*c.Width*4,c.Width*4);
        var colors=new HashSet<int>();
        for(int i=0;i<result.Length;i+=Math.Max(4,result.Length/20000/4*4))colors.Add(result[i]|result[i+1]<<8|result[i+2]<<16);
        if(colors.Count<8)throw new InvalidOperationException("Blank/near-uniform exact-window frame rejected");
        return result;
    }
    static async Task<byte[]> Bytes(SoftwareBitmap bitmap)
    {
        using var converted=SoftwareBitmap.Convert(bitmap,BitmapPixelFormat.Bgra8,BitmapAlphaMode.Ignore);
        var buffer=new Windows.Storage.Streams.Buffer((uint)checked(converted.PixelWidth*converted.PixelHeight*4));
        converted.CopyToBuffer(buffer);using var reader=DataReader.FromBuffer(buffer);
        var bytes=new byte[(int)buffer.Length];reader.ReadBytes(bytes);await Task.CompletedTask;return bytes;
    }
    static async Task<byte[]> Png(byte[] raw,int width,int height)
    {
        using var writer=new DataWriter();writer.WriteBytes(raw);var buffer=writer.DetachBuffer();
        using var bitmap=SoftwareBitmap.CreateCopyFromBuffer(buffer,BitmapPixelFormat.Bgra8,width,height,BitmapAlphaMode.Ignore);
        using var stream=new InMemoryRandomAccessStream();var encoder=await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId,stream);
        encoder.SetSoftwareBitmap(bitmap);await encoder.FlushAsync();stream.Seek(0);
        using var reader=new DataReader(stream.GetInputStreamAt(0));await reader.LoadAsync((uint)stream.Size);
        var bytes=new byte[(int)stream.Size];reader.ReadBytes(bytes);return bytes;
    }
    static void Verify(nint hwnd, int pid, string title, DateTime expectedStart)
    {
        GetWindowThreadProcessId(hwnd, out uint owner);
        var text = new StringBuilder(1024); GetWindowTextW(hwnd,text,text.Capacity);
        using var proc = Process.GetProcessById(pid);
        if (!IsWindow(hwnd) || !IsWindowVisible(hwnd) || IsIconic(hwnd) || owner!=pid ||
            text.ToString()!=title || proc.ProcessName!="crosvm" || proc.StartTime.ToUniversalTime()!=expectedStart)
            throw new InvalidOperationException("Exact visible game HWND/PID/title/start-time identity failed; no fallback");
    }
    static GraphicsCaptureItem Item(nint hwnd)
    {
        string name="Windows.Graphics.Capture.GraphicsCaptureItem";
        Check(WindowsCreateString(name,(uint)name.Length,out var hs));
        nint factory=0,item=0;
        try
        {
            Check(RoGetActivationFactory(hs,new Guid("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356"),out factory));
            var interop=(IItemInterop)Marshal.GetObjectForIUnknown(factory);
            try
            {
                Check(interop.CreateForWindow(hwnd,new Guid("79C3F95B-31F7-4EC2-A464-632EF5D30760"),out item));
                return WinRT.MarshalInterface<GraphicsCaptureItem>.FromAbi(item);
            }
            finally { Marshal.ReleaseComObject(interop); }
        }
        finally { if(item!=0)Marshal.Release(item);if(factory!=0)Marshal.Release(factory);WindowsDeleteString(hs); }
    }
    static IDirect3DDevice Device()
    {
        nint native=0,context=0,dxgi=0,inspectable=0;
        try
        {
            Check(D3D11CreateDevice(0,1,0,0x20,0,0,7,out native,out _,out context));
            var iid=new Guid("54EC77FA-1377-44E6-8C32-88FD5F44C84C");
            Check(Marshal.QueryInterface(native,in iid,out dxgi));
            Check(CreateDirect3D11DeviceFromDXGIDevice(dxgi,out inspectable));
            return WinRT.MarshalInterface<IDirect3DDevice>.FromAbi(inspectable);
        }
        finally { if(inspectable!=0)Marshal.Release(inspectable);if(dxgi!=0)Marshal.Release(dxgi);if(context!=0)Marshal.Release(context);if(native!=0)Marshal.Release(native); }
    }
    static async Task Main(string[] args)
    {
        var a=new Dictionary<string,string>(StringComparer.Ordinal);
        for(int i=0;i<args.Length;i+=2) { if(i+1>=args.Length||!args[i].StartsWith("--")||!a.TryAdd(args[i],args[i+1]))throw new ArgumentException("Explicit unique --key value options required"); }
        string Need(string k)=>a.TryGetValue(k,out var value)?value:throw new ArgumentException("Missing "+k);
        var hwnd=(nint)long.Parse(Need("--hwnd")); int pid=int.Parse(Need("--pid")); string title=Need("--title");
        var expectedStart=DateTime.Parse(Need("--process-start"),null,System.Globalization.DateTimeStyles.AdjustToUniversal|System.Globalization.DateTimeStyles.AssumeUniversal);
        string output=Path.GetFullPath(Need("--output")),receipt=Path.GetFullPath(Need("--receipt"));
        bool recording=output.EndsWith(".mkv",StringComparison.OrdinalIgnoreCase);
        int fps=recording?int.Parse(Need("--fps")):0,seconds=recording?int.Parse(Need("--seconds")):15;
        if(recording&&(fps<1||fps>30||seconds<1||seconds>3600))throw new ArgumentException("Recording fps1..30 and seconds1..3600 required");
        string? stop=recording?Path.GetFullPath(Need("--stop")):null,ready=recording?Path.GetFullPath(Need("--ready")):null,timing=recording?Path.GetFullPath(Need("--timing")):null;
        var paths=new[]{output,receipt,stop,ready,timing}.Where(p=>p is not null).Cast<string>().ToArray();
        if((!recording&&!output.EndsWith(".png",StringComparison.OrdinalIgnoreCase))||paths.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=paths.Length||paths.Any(File.Exists))throw new ArgumentException("New distinct output/receipt/control/timing paths required");
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);Directory.CreateDirectory(Path.GetDirectoryName(receipt)!);
        var started=DateTimeOffset.UtcNow; double startedQpc=Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency;
        var observations=new List<object>(); string status="failed",error=""; string? sha=null; int width=0,height=0;
        Crop? crop=null;long count=0,duplicateFrames=0;int late=0;bool stopRequested=false;Process? ffmpeg=null;StreamWriter? csv=null;Task<string>? ffmpegError=null;int? ffmpegExit=null;
        DateTimeOffset? sampledStart=null;double? sampledStartQpc=null;string? csvHash=null;long? bytesWritten=null;
        try
        {
            Verify(hwnd,pid,title,expectedStart);
            if(!GraphicsCaptureSession.IsSupported())throw new InvalidOperationException("Windows Graphics Capture unsupported");
            var item=Item(hwnd); using var device=Device();
            using var pool=Direct3D11CaptureFramePool.CreateFreeThreaded(device,DirectXPixelFormat.B8G8R8A8UIntNormalized,2,item.Size);
            using var session=pool.CreateCaptureSession(item);
            session.IsCursorCaptureEnabled=false; // Standard notification border remains enabled.
            session.StartCapture();
            crop=Geometry(hwnd,item.Size.Width,item.Size.Height);width=crop.Width;height=crop.Height;
            if(recording)
            {
                foreach(var p in new[]{stop!,ready!,timing!})Directory.CreateDirectory(Path.GetDirectoryName(p)!);
                var pi=new ProcessStartInfo(Need("--ffmpeg")){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardError=true};
                foreach(var v in new[]{"-hide_banner","-loglevel","warning","-nostdin","-n","-f","rawvideo","-pixel_format","bgra","-video_size",$"{width}x{height}","-framerate",fps.ToString(),"-i","pipe:0","-an","-vf","pad=ceil(iw/2)*2:ceil(ih/2)*2","-c:v","libx264","-preset","ultrafast","-crf","18","-pix_fmt","yuv420p","-threads","2",output})pi.ArgumentList.Add(v);
                ffmpeg=Process.Start(pi)??throw new InvalidOperationException("FFmpeg did not start");ffmpegError=ffmpeg.StandardError.ReadToEndAsync();
                csv=new StreamWriter(new FileStream(timing!,FileMode.CreateNew,FileAccess.Write,FileShare.Read),new UTF8Encoding(false));
                await csv.WriteLineAsync("sample_index,capture_start_monotonic,capture_end_monotonic,capture_end_utc,capture_start_elapsed_seconds,capture_end_elapsed_seconds,pipe_written_elapsed_seconds,encoded_time_seconds,wgc_qpc_seconds,wgc_age_seconds");
                await csv.FlushAsync();
            }
            double lastQpc=-1,nextSample=0; int accepted=0;double lastFrameArrival=Qpc();
            while((DateTimeOffset.UtcNow-started).TotalSeconds<seconds)
            {
                if(recording&&File.Exists(stop)){stopRequested=true;break;}
                Verify(hwnd,pid,title,expectedStart);
                if(Geometry(hwnd,item.Size.Width,item.Size.Height)!=crop)throw new InvalidOperationException("Client geometry changed; capture stopped");
                using var frame=pool.TryGetNextFrame();
                if(frame is null){if(Qpc()-lastFrameArrival>5)throw new TimeoutException("No advancing exact-window compositor frame for five seconds");await Task.Delay(5);continue;}
                double qpc=frame.SystemRelativeTime.TotalSeconds,nowQpc=Qpc();
                double age=nowQpc-qpc;
                if(qpc==lastQpc){duplicateFrames++;if(nowQpc-lastFrameArrival>5)throw new TimeoutException("Duplicate compositor timestamps for five seconds");continue;}
                if(qpc<lastQpc||qpc<startedQpc||age<-.1||age>2)throw new InvalidOperationException(FormattableString.Invariant($"Capture frame QPC regressed, predates session or is too old: current={qpc:F9}, previous={lastQpc:F9}, start={startedQpc:F9}, age={age:F9}"));
                lastQpc=qpc;lastFrameArrival=nowQpc;
                if(frame.ContentSize.Width!=item.Size.Width||frame.ContentSize.Height!=item.Size.Height)throw new InvalidOperationException("Capture window resized; stop without cropping unknown pixels");
                if(observations.Count<10)observations.Add(new{qpc_seconds=qpc,host_utc=DateTimeOffset.UtcNow,host_qpc_seconds=nowQpc,age_seconds=age,width,height});
                if(++accepted<3)continue;
                if(recording&&nowQpc<nextSample)continue;
                double captureStart=Qpc();
                using var bitmap=await SoftwareBitmap.CreateCopyFromSurfaceAsync(frame.Surface);
                var raw=CropPixels(await Bytes(bitmap),crop);
                Verify(hwnd,pid,title,expectedStart);
                if(Geometry(hwnd,item.Size.Width,item.Size.Height)!=crop)throw new InvalidOperationException("Geometry changed during GPU readback");
                double captureEnd=Qpc();var captureUtc=DateTimeOffset.UtcNow;
                if(recording)
                {
                    if(ffmpeg!.HasExited)throw new InvalidOperationException("FFmpeg exited before source completion");
                    if(sampledStartQpc is null){sampledStartQpc=captureStart;sampledStart=captureUtc;}
                    if(nextSample>0&&nowQpc-nextSample>1d/fps)late++;
                    using(var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(3)))await ffmpeg.StandardInput.BaseStream.WriteAsync(raw,timeout.Token);
                    await csv!.WriteLineAsync(FormattableString.Invariant($"{count},{captureStart:F9},{captureEnd:F9},{captureUtc:O},{captureStart-sampledStartQpc:F9},{captureEnd-sampledStartQpc:F9},{Qpc()-sampledStartQpc:F9},{count/(double)fps:F9},{qpc:F9},{age:F9}"));
                    count++;nextSample=nowQpc+1d/fps;
                    if(count==1||count==3||count%15==0)await csv.FlushAsync();
                    if(count==3)
                    {
                        var readyReport=new{status="recording",worker_pid=Environment.ProcessId,hwnd=(long)hwnd,expected_pid=pid,expected_title=title,expected_process_start_utc=expectedStart,output,receipt,timing_sidecar=timing,stop_file=stop,client_size=new[]{width,height},sampled_frames=count,sampling_started_utc=sampledStart,capture_kind="Windows host WGC exact HWND client frames; not ADB",recording_backend="Windows Graphics Capture BGRA piped to FFmpeg rawvideo",crop,ready_utc=DateTimeOffset.UtcNow,helper_assembly_sha256=Hash(File.ReadAllBytes(typeof(Program).Assembly.Location))};
                        string temporaryReady=ready+".pending-"+Environment.ProcessId;
                        using(var f=new FileStream(temporaryReady,FileMode.CreateNew,FileAccess.Write,FileShare.Read))await JsonSerializer.SerializeAsync(f,readyReport,Json);
                        File.Move(temporaryReady,ready!); // Publish only complete JSON; never expose an empty ready file.
                    }
                }
                else
                {
                    var bytes=await Png(raw,width,height);
                    using(var file=new FileStream(output,FileMode.CreateNew,FileAccess.Write,FileShare.Read))await file.WriteAsync(bytes);
                    sha=Hash(bytes);status="captured";count=1;break;
                }
            }
            if(recording){if(count<3)throw new TimeoutException("Fewer than three sampled WGC frames");status="stopped";}
            else if(status!="captured")throw new TimeoutException("No three advancing recent exact-window WGC frames within 15 seconds");
        }
        catch(Exception e){error=e.ToString();Environment.ExitCode=1;}
        finally
        {
            if(csv is not null){await csv.FlushAsync();csv.Dispose();if(File.Exists(timing)){using var f=File.OpenRead(timing!);csvHash=Convert.ToHexStringLower(SHA256.HashData(f));}}
            if(ffmpeg is not null)
            {
                try{ffmpeg.StandardInput.Close();if(!ffmpeg.WaitForExit(30000))throw new TimeoutException("Owned FFmpeg has not finalized after binary EOF; left running, never force killed");ffmpegExit=ffmpeg.ExitCode;string stderr=await ffmpegError!;if(ffmpegExit!=0)throw new InvalidOperationException("FFmpeg exit "+ffmpegExit+": "+stderr);}
                catch(Exception e){status="failed";error+="\n"+e;Environment.ExitCode=1;}
                finally{ffmpeg.Dispose();}
            }
            if(File.Exists(output)&&(!recording||ffmpegExit.HasValue))
            {
                try{using var f=File.OpenRead(output);bytesWritten=f.Length;sha=Convert.ToHexStringLower(SHA256.HashData(f));}
                catch(Exception e){status="failed";error+="\nOutput final hash failed: "+e;Environment.ExitCode=1;}
            }
            else if(status is "captured" or "stopped"){status="failed";error+="\nFinalized output is missing or encoder still running";Environment.ExitCode=1;}
            var report=new {schema_version=1,status,error,hwnd=(long)hwnd,expected_pid=pid,expected_title=title,expected_process_start_utc=expectedStart,
                started_utc=started,ended_utc=DateTimeOffset.UtcNow,output,sha256=sha,bytes=bytesWritten,width,height,client_size=new[]{width,height},crop,frames=observations,sampled_frames=count,nominal_fps=fps,late_capture_intervals=late,duplicate_compositor_timestamps_discarded=duplicateFrames,
                helper_assembly_sha256=Hash(File.ReadAllBytes(typeof(Program).Assembly.Location)),
                capture_kind="Windows host WGC exact HWND client frames; not desktop or ADB",recording_backend=recording?"Windows Graphics Capture BGRA piped to FFmpeg rawvideo":null,cursor_capture=false,notification_border=true,
                timing_sidecar=timing,timing_sha256=csvHash,sampling_started_utc=sampledStart,sampling_started_monotonic=sampledStartQpc,stop_requested=stopRequested,stop_file=stop,ready_file=ready,ffmpeg_exit_code=ffmpegExit,
                worker_pid=Environment.ProcessId,forced_stop=false,
                sampling_uncertainty="Host compositor QPC and readback samples; nominal encoded time may drift. Not native Android presentation/effect timestamps.",
                input_focus_activation_calls=false,freshness_qualification="Advancing compositor QPC timestamps; Android presentation time and pixel-content freshness are not independently guaranteed"};
            using(var file=new FileStream(receipt,FileMode.CreateNew,FileAccess.Write,FileShare.Read))await JsonSerializer.SerializeAsync(file,report,Json);
            Console.WriteLine(JsonSerializer.Serialize(new{status,output,receipt,sha256=sha,error},Json));
        }
    }
}
