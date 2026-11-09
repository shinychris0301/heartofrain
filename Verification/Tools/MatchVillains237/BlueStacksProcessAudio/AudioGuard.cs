using System.Diagnostics;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

internal static class PolicyJson
{
    // Delete sharing is essential: recorder JSON is published with atomic replacement.
    internal static FileStream Open(string path) => new(path, FileMode.Open, FileAccess.Read,
        FileShare.ReadWrite | FileShare.Delete);
    internal static JsonElement Read(string path)
    {
        // Close the shared handle before parsing; Windows may still deny replace-existing
        // while a target read handle is open. Recorder publication retains bounded retries.
        byte[] bytes;
        using (var file = Open(path))
        { using var memory = new MemoryStream(); file.CopyTo(memory); bytes = memory.ToArray(); }
        using var document = JsonDocument.Parse(bytes);
        return document.RootElement.Clone();
    }
    internal static string Text(JsonElement row, string key) => row.GetProperty(key).GetString()
        ?? throw new InvalidDataException("Null policy string: " + key);
    internal static long Number(JsonElement row, string key) => row.GetProperty(key).GetInt64();
    internal static bool Flag(JsonElement row, string key) => row.GetProperty(key).GetBoolean();
}

internal sealed class Binding
{
    internal string File = "", Sha256 = "", AudioRoot = "", Image = "", Serial = "", Boot = "", Session = "", VideoState = "", AuthHold = "";
    internal int HostPid, VideoWorkerPid, NativePid;
    internal long Creation;
    internal JsonElement Document;
    internal static Binding Load(string path, string expected)
    {
        string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../.."));
        string evidence = Path.Combine(root, "Verification/Evidence/MatchVillains237");
        string audio = Path.GetFullPath(Path.Combine(evidence, "ADBBlueStacks/Audio"));
        path = Path.GetFullPath(path);
        if (!Under(path, audio) || !Regex.IsMatch(expected, "^[a-f0-9]{64}$")) throw new ArgumentException("Explicit BS audio binding path/hash required");
        byte[] bytes;
        using (var stream = PolicyJson.Open(path)) { using var memory = new MemoryStream(); stream.CopyTo(memory); bytes = memory.ToArray(); }
        if (Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant() != expected) throw new InvalidDataException("Binding hash differs");
        using var json = JsonDocument.Parse(bytes); var d = json.RootElement;
        if(!Path.IsPathFullyQualified(PolicyJson.Text(d,"host_image"))) throw new ArgumentException("Absolute explicit HD-Player image required");
        var b = new Binding { File = path, Sha256 = expected, AudioRoot = audio, Document = d.Clone(),
            Serial = PolicyJson.Text(d,"serial"), Image = Path.GetFullPath(PolicyJson.Text(d,"host_image")),
            Boot = PolicyJson.Text(d,"boot_id"), Session = PolicyJson.Text(d,"video_session"),
            HostPid = checked((int)PolicyJson.Number(d,"host_pid")), Creation = PolicyJson.Number(d,"host_creation_filetime"),
            VideoWorkerPid = checked((int)PolicyJson.Number(d,"video_worker_pid")), NativePid = checked((int)PolicyJson.Number(d,"native_recording_pid")),
            VideoState = Path.GetFullPath(PolicyJson.Text(d,"video_state_file")), AuthHold = Path.GetFullPath(PolicyJson.Text(d,"auth_hold_file")) };
        if (PolicyJson.Number(d,"schema_version") != 1 || !Regex.IsMatch(b.Serial,@"^127\.0\.0\.1:([1-9][0-9]{0,4})$") || b.Port > 65535
            || b.HostPid <= 0 || b.VideoWorkerPid <= 0 || b.NativePid <= 0 || b.Creation <= 0
            || !Path.GetFileName(b.Image).Equals("HD-Player.exe",StringComparison.OrdinalIgnoreCase)
            || !Regex.IsMatch(b.Boot,"^[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}$")
            || !Regex.IsMatch(b.Session,@"^\d{8}T\d{6}_\d{9}$")) throw new ArgumentException("Invalid explicit BlueStacks binding");
        string expectedState = Path.Combine(evidence,"ADBBlueStacks","Boot_"+b.Boot,"VideoState_bluestacks_"+b.Boot+".json");
        string expectedHold = Path.Combine(evidence,"Setup/ADBBlueStacksPrivateAuthHold.json");
        if (!Same(b.VideoState,expectedState) || !Same(b.AuthHold,expectedHold)) throw new ArgumentException("Policy paths must be the canonical BS epoch state/auth hold");
        return b;
    }
    internal int Port => int.Parse(Serial.Split(':')[1]);
    internal string AudioPath(string value)
    {
        string path = Path.GetFullPath(value);
        if (!Under(path,Path.Combine(AudioRoot,"Boot_"+Boot))) throw new ArgumentException("Output/control path leaves the separate BS audio epoch");
        return path;
    }
    internal static bool Same(string a,string b) => Path.GetFullPath(a).Equals(Path.GetFullPath(b),StringComparison.OrdinalIgnoreCase);
    internal static bool Under(string path,string directory) => Path.GetFullPath(path).StartsWith(Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);
}

internal static class AudioGuard
{
    internal static void Verify(Binding b, double headroom=.5)
    {
        Host.Verify(b);
        Validate(b,PolicyJson.Read(b.VideoState),PolicyJson.Read(b.AuthHold),DateTimeOffset.UtcNow,headroom);
    }
    internal static void Validate(Binding b,JsonElement s,JsonElement hold,DateTimeOffset now,double headroom=.5)
    {
        if (headroom < .5 || headroom > 170 || !double.IsFinite(headroom)) throw new InvalidDataException("Invalid audio headroom");
        if (PolicyJson.Text(hold,"state") != "RELEASED" || PolicyJson.Text(hold,"target_serial") != b.Serial
            || PolicyJson.Text(hold,"boot_id") != b.Boot || PolicyJson.Number(hold,"host_pid") != b.HostPid
            || !PolicyJson.Flag(hold,"guest_capture_allowed") || !PolicyJson.Flag(hold,"guest_input_allowed")) throw new InvalidDataException("Private authentication/access hold blocks audio");
        var t = s.GetProperty("bluestacks_target");
        if (PolicyJson.Text(t,"kind") != "bluestacks" || PolicyJson.Text(t,"serial") != b.Serial
            || PolicyJson.Text(t,"boot_id") != b.Boot || PolicyJson.Number(t,"host_pid") != b.HostPid
            || PolicyJson.Number(t,"host_creation_filetime") != b.Creation || !Binding.Same(PolicyJson.Text(t,"host_image"),b.Image)) throw new InvalidDataException("Native video target epoch changed");
        if (PolicyJson.Text(s,"session") != b.Session || PolicyJson.Number(s,"host_pid") != b.VideoWorkerPid
            || PolicyJson.Number(s,"native_pid") != b.NativePid || PolicyJson.Text(s,"status") != "recording"
            || !PolicyJson.Flag(s,"native_ready") || PolicyJson.Flag(s,"allow_store_capture")) throw new InvalidDataException("Exact native game recording is not live");
        var pending=s.GetProperty("pending"); string name="MV237_"+b.Session+"_"+(s.GetProperty("segments").GetArrayLength()+1).ToString("D4")+".mp4";
        if(PolicyJson.Text(pending,"remote")!="/sdcard/Download/"+name || PolicyJson.Text(pending,"file")!="Video/"+name) throw new InvalidDataException("Native pending segment changed");
        static DateTimeOffset Time(string value)
        {
            if(!Regex.IsMatch(value,@"(?:Z|[+-]\d\d:\d\d)$")) throw new InvalidDataException("Timezone-aware recorder health required");
            return DateTimeOffset.Parse(value,System.Globalization.CultureInfo.InvariantCulture);
        }
        double age=(now-Time(PolicyJson.Text(s,"health_utc"))).TotalSeconds;
        double elapsed=(now-Time(PolicyJson.Text(s,"segment_launch_utc"))).TotalSeconds;
        if(age < -.1 || age > 3) throw new InvalidDataException("Native game/focus health lease expired");
        if(elapsed < 0 || elapsed > 170-headroom) throw new InvalidDataException("Native video lacks audio headroom");
    }
}

internal static class Host
{
    [StructLayout(LayoutKind.Sequential)] private struct TcpRow { internal uint State,LocalAddress,LocalPort,RemoteAddress,RemotePort,Pid; }
    [DllImport("kernel32.dll",SetLastError=true)] private static extern IntPtr OpenProcess(uint rights,bool inherit,int pid);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] private static extern bool QueryFullProcessImageName(IntPtr process,uint flags,StringBuilder value,ref int size);
    [DllImport("kernel32.dll")] private static extern bool GetProcessTimes(IntPtr process,out long creation,out long exit,out long kernel,out long user);
    [DllImport("kernel32.dll")] private static extern bool GetExitCodeProcess(IntPtr process,out uint code);
    [DllImport("iphlpapi.dll")] private static extern uint GetExtendedTcpTable(IntPtr table,ref uint size,bool order,uint family,uint tableClass,uint reserved);
    internal static void Verify(Binding b)
    {
        IntPtr p=OpenProcess(0x1000,false,b.HostPid);
        if(p==IntPtr.Zero) throw new InvalidOperationException("Bound HD-Player process unavailable");
        try
        {
            var image=new StringBuilder(32768);int length=image.Capacity;
            if(!QueryFullProcessImageName(p,0,image,ref length) || !GetProcessTimes(p,out long created,out _,out _,out _)
                || !GetExitCodeProcess(p,out uint exit) || exit!=259 || created!=b.Creation || !Binding.Same(image.ToString(),b.Image)) throw new InvalidOperationException("Bound HD-Player image/lifetime changed");
        }
        finally { CloseHandle(p); }
        uint size=0;uint first=GetExtendedTcpTable(IntPtr.Zero,ref size,false,2,5,0);
        if(first!=0 && first!=122) throw new InvalidOperationException("Cannot inspect loopback listener");
        for(int attempt=0;attempt<4;attempt++)
        {
            IntPtr table=Marshal.AllocHGlobal(checked((int)size));
            try
            {
                uint result=GetExtendedTcpTable(table,ref size,false,2,5,0);if(result==122)continue;
                if(result!=0)throw new InvalidOperationException("Cannot inspect loopback listener");
                int count=Marshal.ReadInt32(table),rowSize=Marshal.SizeOf<TcpRow>();
                if(count<0 || 4L+count*(long)rowSize>size)throw new InvalidDataException("Invalid TCP table");
                var owners=new List<uint>();
                for(int i=0;i<count;i++)
                {
                    var row=Marshal.PtrToStructure<TcpRow>(table+4+i*rowSize);
                    int port=(ushort)IPAddress.NetworkToHostOrder((short)(row.LocalPort&0xffff));
                    if(row.State==2 && row.LocalAddress==0x0100007f && port==b.Port)owners.Add(row.Pid);
                }
                if(owners.Count!=1 || owners[0]!=(uint)b.HostPid)throw new InvalidOperationException("Loopback listener not uniquely owned by bound HD-Player");
                return;
            }
            finally { Marshal.FreeHGlobal(table); }
        }
        throw new InvalidOperationException("Loopback table changed repeatedly");
    }
}
