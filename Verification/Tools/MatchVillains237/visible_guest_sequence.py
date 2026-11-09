"""Bounded guest-only visible-screen sequence; no input, focus, placement or full-monitor buffer."""
import argparse,csv,hashlib,importlib.util,json,os,time
from pathlib import Path
spec=importlib.util.spec_from_file_location("guest_rect_sequence_source",Path(__file__).with_name("visible_guest_capture.py"))
mod=importlib.util.module_from_spec(spec);spec.loader.exec_module(mod)
obs=mod.obs
p=argparse.ArgumentParser(description=__doc__)
p.add_argument("--directory",type=Path,required=True);p.add_argument("--seconds",type=int,default=30);p.add_argument("--fps",type=int,default=5)
a=p.parse_args()
if not 1<=a.seconds<=60 or not 1<=a.fps<=5:p.error("Bounded1..60seconds/1..5fps only")
out=a.directory.resolve();out.mkdir(parents=True,exist_ok=False)
target=mod.GuestRect(71796,10536,"Match Villains - SloppyMartyr160","2026-11-08T14:38:22.1918593Z",(3840,0))
start=time.perf_counter();next_frame=start;count=0;error="";late=0
receipt=dict(schema_version=1,status="starting",backend=mod.BACKEND,worker_pid=os.getpid(),started_utc=obs.utc(),nominal_fps=a.fps,
             maximum_seconds=a.seconds,target=dict(hwnd=71796,pid=10536,title=target.title,process_start_utc=target.start),
             client_origin=[3840,0],client_size=[567,934],guest_client_rect=[64,36,567,934],guest_screen_rect=[3904,36,4407,934],
             frame_size=[503,898],no_full_monitor_buffer=True,no_input_focus_or_window_changes=True,
             sampling_uncertainty="Host visible-screen rectangle copy intervals; not native Android presentation/effect timestamps. Guard snapshots are not an atomic compositor transaction.")
def sha(path):
 with path.open("rb") as f:return hashlib.file_digest(f,"sha256").hexdigest()
try:
 with (out/"Frames.csv").open("x",encoding="utf-8",newline="") as timing,(out/"Frames.jsonl").open("x",encoding="utf-8") as journal:
  writer=csv.writer(timing);writer.writerow(["sample_index","capture_start_monotonic","capture_end_monotonic","capture_end_utc","capture_start_elapsed_seconds","capture_end_elapsed_seconds","png_file","png_sha256"]);timing.flush()
  while time.perf_counter()-start<a.seconds and not (out/"Stop.flag").exists():
   now=time.perf_counter()
   if now<next_frame:time.sleep(min(.03,next_frame-now));continue
   if target.d.DwmFlush()<0:raise RuntimeError("DWM synchronization failed")
   before=target.guard();capture_start=time.perf_counter()
   raw=target.pixels(before["guest_screen_rect"]);capture_end=time.perf_counter();end_utc=obs.utc()
   after=target.guard()
   if before["higher_visible_geometry"]!=after["higher_visible_geometry"] or before["guest_screen_rect"]!=after["guest_screen_rect"]:
    raise RuntimeError("Higher-Z geometry/order changed during capture; frame discarded")
   for guard in (before,after):
    guard["higher_visible_geometry_sha256"]=hashlib.sha256(json.dumps(guard.pop("higher_visible_geometry")).encode()).hexdigest()
   png=obs.png_bgra(503,898,raw);filename=f"Frame_{count:04d}.png";image=out/filename
   with image.open("xb") as f:f.write(png)
   digest=hashlib.sha256(png).hexdigest()
   writer.writerow([count,f"{capture_start:.9f}",f"{capture_end:.9f}",end_utc,f"{capture_start-start:.9f}",f"{capture_end-start:.9f}",filename,digest]);timing.flush()
   journal.write(json.dumps(dict(sample_index=count,utc=end_utc,file=filename,sha256=digest,before=before,after=after))+"\n");journal.flush()
   count+=1
   if count==1:
    receipt.update(status="recording",ready_utc=obs.utc(),sampled_frames=1)
    with (out/"Ready.json").open("x",encoding="utf-8") as f:json.dump(receipt,f,indent=2)
   next_frame+=1/a.fps
   if time.perf_counter()-next_frame>1/a.fps:late+=1;next_frame=time.perf_counter()
 receipt["status"]="completed_bounded_capture"
except Exception as e:
 error=str(e);receipt["status"]="rejected_or_interrupted"
 if hasattr(target,"blocker"):receipt["occlusion_blocker_metadata"]=target.blocker
finally:
 receipt.update(ended_utc=obs.utc(),error=error,sampled_frames=count,late_intervals=late,elapsed_seconds=time.perf_counter()-start)
 for name in ("Frames.csv","Frames.jsonl"):
  if (out/name).exists():receipt[name+"_sha256"]=sha(out/name)
 with (out/"Receipt.json").open("x",encoding="utf-8") as f:json.dump(receipt,f,indent=2)
 print(json.dumps(receipt))

