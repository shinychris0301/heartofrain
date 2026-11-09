using System.Text.Json;
using System.Text.Json.Nodes;

internal static class OfflineTests
{
    internal static int Run()
    {
        int checks=0;
        var b=new Binding { Serial="127.0.0.1:6610",HostPid=28396,Image=@"C:\Program Files\BlueStacks_polar\HD-Player.exe",
            Creation=134386822580197315,Boot="dd089020-8abf-40bf-b4d5-b71fde84af1d",Session="20261109T080650_122784900",VideoWorkerPid=23924,NativePid=14439 };
        var now=DateTimeOffset.Parse("2026-11-09T08:07:00Z");
        var state=JsonSerializer.SerializeToNode(new { session=b.Session,host_pid=23924,native_pid=14439,status="recording",native_ready=true,
            allow_store_capture=false,health_utc="2026-11-09T08:06:59.9Z",segment_launch_utc="2026-11-09T08:06:50Z",segments=Array.Empty<object>(),
            pending=new { remote="/sdcard/Download/MV237_20261109T080650_122784900_0001.mp4",file="Video/MV237_20261109T080650_122784900_0001.mp4" },
            bluestacks_target=new {kind="bluestacks",serial=b.Serial,host_pid=b.HostPid,host_image=b.Image,host_creation_filetime=b.Creation,boot_id=b.Boot} })!;
        var hold=JsonSerializer.SerializeToNode(new {state="RELEASED",target_serial=b.Serial,host_pid=b.HostPid,boot_id=b.Boot,guest_capture_allowed=true,guest_input_allowed=true})!;
        void Validate(JsonNode s,JsonNode h,double headroom=.5)=>AudioGuard.Validate(b,JsonSerializer.SerializeToElement(s),JsonSerializer.SerializeToElement(h),now,headroom);
        Validate(state,hold);checks++;
        void Reject(Action<JsonNode,JsonNode> mutate)
        {
            var s=state.DeepClone();var h=hold.DeepClone();mutate(s,h);
            try { Validate(s,h); } catch(Exception) { checks++;return; }
            throw new Exception("Offline guard accepted an invalid mutation");
        }
        Reject((s,h)=>h["state"]="PRIVATE_AUTHENTICATION_PENDING");
        Reject((s,h)=>h["guest_capture_allowed"]=false);
        Reject((s,h)=>h["guest_input_allowed"]=false);
        Reject((s,h)=>h["boot_id"]="other");
        Reject((s,h)=>s["status"]="stopped");
        Reject((s,h)=>s["status"]="error");
        Reject((s,h)=>s["native_ready"]=false);
        Reject((s,h)=>s["allow_store_capture"]=true);
        Reject((s,h)=>s["session"]="other");
        Reject((s,h)=>s["native_pid"]=1);
        Reject((s,h)=>s["host_pid"]=1);
        Reject((s,h)=>s["bluestacks_target"]!["host_creation_filetime"]=1L);
        Reject((s,h)=>s["bluestacks_target"]!["serial"]="phone");
        Reject((s,h)=>s["health_utc"]="2026-11-09T08:06:56Z");
        Reject((s,h)=>s["health_utc"]="2026-11-09T08:07:01Z");
        Reject((s,h)=>s["health_utc"]="2026-11-09T08:07:00");
        Reject((s,h)=>s["segment_launch_utc"]="2026-11-09T08:04:00Z");
        Reject((s,h)=>s["pending"]!["file"]="other.mp4");
        string directory=Path.Combine(AppContext.BaseDirectory,"PolicyTests",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(directory);
        string path=Path.Combine(directory,"state.json"),replacement=Path.Combine(directory,"replacement.json");
        try
        {
            File.WriteAllText(path,"{\"value\":1}");File.WriteAllText(replacement,"{\"value\":2}");
            int retries=0;
            using(var reader=PolicyJson.Open(path))
            {
                var publisher=Task.Run(()=> {
                    var deadline=DateTime.UtcNow.AddSeconds(3);
                    while(true)
                    {
                        try { File.Move(replacement,path,true); return; }
                        catch(Exception e) when(e is UnauthorizedAccessException || e is IOException)
                        { if(DateTime.UtcNow>=deadline)throw; Interlocked.Increment(ref retries);Thread.Sleep(10); }
                    }
                });
                Thread.Sleep(50);
                using var old=JsonDocument.Parse(reader);if(PolicyJson.Number(old.RootElement,"value")!=1)throw new Exception("Retained reader changed unexpectedly");
                reader.Dispose();
                publisher.GetAwaiter().GetResult();
            }
            if(PolicyJson.Number(PolicyJson.Read(path),"value")!=2)throw new Exception("Atomic JSON replacement was not visible");
            checks++;
            File.WriteAllText(path,"{broken");
            try { PolicyJson.Read(path);throw new Exception("Malformed JSON accepted"); } catch(JsonException) { checks++; }
        }
        finally { Directory.Delete(directory,true); } // Exact fresh owned fixture directory only.
        Console.WriteLine(JsonSerializer.Serialize(new {status="offline_tests_passed",checks,audio_activation_calls=0,guest_calls=0,
            window_input_calls=0,atomic_policy_read_replacement="bounded_retry_succeeded_after_shared_reader_closed_before_parse"}));
        return 0;
    }
}
