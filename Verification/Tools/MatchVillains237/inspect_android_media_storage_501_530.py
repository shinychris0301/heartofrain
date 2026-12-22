"""Read public media inventory from an explicitly bound BlueStacks guest; no input or deletion."""
from pathlib import Path
import argparse
import datetime as dt
import hashlib
import json
import os
import re
import subprocess
import sys

ROOT=Path(__file__).resolve().parents[3]
P=ROOT/'.verification-cache/MatchVillains237/Proposals'
BASE=ROOT/'Verification/Evidence/MatchVillains237'
OUT=BASE/'Derived/Campaign501_600/StorageTrace20261213'
OUT.mkdir(exist_ok=True)
sys.path[:0]=[str(P/'MaintenanceToolkit'),str(Path(__file__).parent)]
from bluestacks_target import process_identity,listener_owners

parser=argparse.ArgumentParser()
parser.add_argument('--guest',required=True)
parser.add_argument('--pid',type=int,required=True)
parser.add_argument('--filetime',type=int,required=True)
parser.add_argument('--serial',required=True)
parser.add_argument('--boot',required=True)
a=parser.parse_args()
assert a.guest in ('Baklava64_u1','Baklava64')
assert re.fullmatch(r'127\.0\.0\.1:\d+',a.serial)
assert re.fullmatch(r'[0-9a-f-]{36}',a.boot)
adb=ROOT/'.verification-cache/MatchVillains237/IsolatedADB/mv237-adb.exe'
env=dict(os.environ,TMP=str(ROOT/'.verification-cache/MatchVillains237/IsolatedADB/Temp'),TEMP=str(ROOT/'.verification-cache/MatchVillains237/IsolatedADB/Temp'))

def native(*args,timeout=60):
    q=subprocess.run([str(adb),'-P','5047','-s',a.serial,*args],capture_output=True,timeout=timeout,env=env,creationflags=subprocess.CREATE_NO_WINDOW)
    assert q.returncode==0,q.stderr.decode(errors='replace')[-1000:]
    return q.stdout.decode('utf-8',errors='replace')

def ready():
    ident=process_identity(a.pid)
    assert ident['creation_filetime']==a.filetime
    assert Path(ident['image'])==Path(r'C:\Program Files\BlueStacks_polar\HD-Player.exe')
    assert listener_owners(int(a.serial.rsplit(':',1)[1]))==[a.pid]
    assert native('shell','cat','/proc/sys/kernel/random/boot_id',timeout=5).strip()==a.boot

ready()
paths=native('shell','find /sdcard/ -type f 2>/dev/null').splitlines()
temp=native('shell','find /data/local/tmp -type f 2>/dev/null').splitlines()
roots={r:native('shell',f'ls -ld {r} 2>&1 || true').strip() for r in
       ('/sdcard','/storage/emulated/0','/sdcard/windows','/sdcard/Pictures','/sdcard/Movies','/sdcard/DCIM','/sdcard/Download','/sdcard/Android/media')}
media=[p for p in paths+temp if Path(p).suffix.lower() in ('.png','.jpg','.jpeg','.webp','.mp4','.mkv','.webm','.mov','.zip','.7z')]
hashes=[]
# Only public research media; app icons, authentication data and profiles are not read.
research=[p for p in media if p.startswith('/sdcard/Download/') or '/com.goodjobgames.matchvillains/' in p
          or any(s in p.lower() for s in ('/screenshots/','/bluestacks/','/movies/','/dcim/'))]
for path in research:
    ready()
    quoted="'"+path.replace("'","'\"'\"'")+"'"
    result=native('shell',f'stat -c "%s %Y" {quoted}; sha256sum {quoted}',timeout=60).strip().splitlines()
    if len(result)<2 or not re.match(r'^\d+ \d+$',result[0]):
        hashes.append(dict(remote=path,error='Public file changed or unavailable',raw=result));continue
    size,mtime=map(int,result[0].split())
    digest=result[1].split()[0]
    assert re.fullmatch(r'[0-9a-f]{64}',digest)
    hashes.append(dict(remote=path,bytes=size,modified_unix=mtime,sha256=digest))
    if len(hashes)%25==0:print(json.dumps(dict(phase='public_media_hashed',guest=a.guest,count=len(hashes))),flush=True)
ready()
result=dict(checked_utc=dt.datetime.now(dt.timezone.utc).isoformat(),guest=a.guest,
    target=dict(pid=a.pid,filetime=a.filetime,serial=a.serial,boot=a.boot),roots=roots,
    public_file_paths=paths,temporary_file_paths=temp,media_paths=media,research_media=hashes,
    qualification='Read-only public media listing and stat/SHA256. No taps, swipes, app launch, file deletion, rooting, private profile database or payment/authentication data access. Current recording segments may change while being written; they are not historical reference proofs.')
dest=OUT/f'AndroidInventory_{a.guest}_{a.boot}.json'
dest.write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')
print(json.dumps(dict(report=dest.relative_to(ROOT).as_posix(),public_files=len(paths),temp_files=len(temp),media=len(media),research_media=len(hashes),dec11_12=[p for p in media if '20261211' in p or '20261212' in p])),flush=True)
