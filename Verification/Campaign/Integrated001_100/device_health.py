"""Record package identity, current player errors and Android's retained process-exit history."""
import argparse
from collections import Counter
from datetime import datetime,timezone
import json
import re

import play_device as game


def check(device,after_play=False):
    game.ADB[2]=device;game.identity()
    build=json.loads((game.HERE/"Build.json").read_bytes())
    info=game.adb("shell","dumpsys","package",game.PACKAGE).decode(errors="replace")
    assert f"versionCode={build['versionCode']} " in info
    remote=game.adb("shell","pm","path",game.PACKAGE).decode().strip().removeprefix("package:")
    digest=game.adb("shell","sha256sum",remote).decode().split()[0]
    assert digest==build["sha256"]
    exits=game.adb("shell","dumpsys","activity","exit-info",game.PACKAGE).decode(errors="replace")
    reasons=Counter(re.findall(r"process="+re.escape(game.PACKAGE)+r" reason=\d+ \(([^)]+)\)",exits))
    pid=game.adb("shell","pidof",game.PACKAGE).decode().strip().split()[0]
    log=game.adb("logcat","-d","--pid",pid,"-s","Unity:E","AndroidRuntime:E","libc:F").decode(errors="replace")
    entries=Counter(re.findall(r"\s[EF]\s+(Unity|AndroidRuntime|libc)\s*:",log))
    playback=game.adb("shell","dumpsys","audio").decode(errors="replace")
    streams=[]
    for line in playback.splitlines():
        if "AudioPlaybackConfiguration" not in line or f"/{pid} state:started" not in line:continue
        fmt=re.search(r"type:(\w+).*?mutedState:(\w+).*?channelMask=(0x[0-9a-fA-F]+), sampleRate=(\d+)",line)
        if fmt:
            value=dict(api=fmt[1],mute=fmt[2],channelMask=fmt[3],sampleRate=int(fmt[4]))
            if value not in streams:streams.append(value)
    model=game.IDENTITIES[device].decode()
    result={"checkedUTC":datetime.now(timezone.utc).isoformat(),"model":model,"android":game.adb("shell","getprop","ro.build.version.release").decode().strip(),
            "apkSHA256":digest,"mainProcessRetainedExitReasons":dict(reasons),"currentProcessRetainedErrorTags":dict(entries),"activeAppAudio":streams}
    folder=game.HERE/"Final362" if build["versionCode"]==362 else game.HERE
    if after_play:folder=folder/"AfterPlay"
    game.write(folder/f"Health-{model}.json",result)
    assert not any(reasons[why] for why in ("CRASH","CRASH NATIVE","CRASH_NATIVE","ANR")),result
    return result


if __name__=="__main__":
    parser=argparse.ArgumentParser();parser.add_argument("device",choices=list(game.IDENTITIES))
    parser.add_argument("--after-play",action="store_true");args=parser.parse_args()
    print(check(args.device,args.after_play))
