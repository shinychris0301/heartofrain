"""Exercise language, stored player preferences, inventory and help in the installed Android app."""
import argparse
import time
import numpy as np
from PIL import Image
import play_device as game


def run(final=False,root=None,device="127.0.0.1:5563"):
    root=root or game.HERE/("Final362/Features" if final else "Features")
    root.mkdir(exist_ok=True,parents=True)
    game.IMAGES=root/"Images"
    game.ADB[2]=device
    game.identity()
    player=game.Play()
    before,_=game.profile()
    assert before["completed"]==2 and not any(a["state"] in ("Reserved","Started") for a in before["attempts"])
    record={"levelOnHome":3,"languages":{}}
    def pause_tap(x,y):game.tap(x,y);time.sleep(1.5)
    def marked(frame,x,y):
        pixels=np.asarray(frame.crop((x-17,y-16,x+17,y+16)),dtype=int)
        return int(((pixels[:,:,1]>pixels[:,:,0]*1.6)&(pixels[:,:,1]>pixels[:,:,2]*1.25)&(pixels[:,:,1]>85)).sum())
    def shot(label):return game.capture(game.screen(),3,label)
    def activity():return game.adb("shell","am","start","-n",game.PACKAGE+"/com.unity3d.player.UnityPlayerActivity")
    def home():return player.wait(3,"SettingsHome",player.v.is_home,155)
    def open_settings():
        # Cold starts can show the previous Android surface and then the launch logo.
        template=root/"Images/L001-Settings.webp"
        if not template.exists():
            template=game.HERE/"Final362/Features/Images/L001-Settings.webp"
        with Image.open(template) as source:
            panel=source.convert("RGB")
        deadline=time.monotonic()+100
        while time.monotonic()<deadline:
            frame=game.screen()
            if player.v.distance(frame,panel,[(136,858,200,946),(136,1017,200,1104),(37,290,64,1177)])<19:
                return
            if player.v.is_home(frame):
                pause_tap(815,100)
            else:
                time.sleep(.3)
        raise RuntimeError("Settings did not open from Home")
    # A cold launch returns to Home even when the last screen was a settings subpage.
    game.adb("shell","am","force-stop",game.PACKAGE);activity();home()
    open_settings();pause_tap(450,1065)
    languages=[("Russian",445),("English",586),("Spanish",727),("French",867),("German",1008)]
    for name,y in languages:
        pause_tap(450,y);im=game.screen()
        assert marked(im,750,y)>135 and all(marked(im,750,other)<80 for _,other in languages if other!=y),name
        record["languages"][name]=game.capture(im,3,"Language"+name)
    pause_tap(450,586);pause_tap(450,1410)
    on=game.screen();record["settingsOn"]=game.capture(on,3,"PreferencesOn")
    switches=(200,450,700)
    assert all(marked(on,x,442)>130 for x in switches)
    for x in switches:pause_tap(x,442)
    off=game.screen();record["settingsOff"]=game.capture(off,3,"PreferencesOff")
    assert all(marked(off,x,442)<80 for x in switches)
    game.adb("shell","am","force-stop",game.PACKAGE);activity();home();open_settings()
    persisted=game.screen();record["afterColdLaunch"]=game.capture(persisted,3,"PreferencesPersisted")
    assert all(marked(persisted,x,442)<80 for x in switches)
    assert player.v.distance(off,persisted,[(145,300,746,366),(230,645,660,727)])<10
    for x in switches:pause_tap(x,442)
    assert all(marked(game.screen(),x,442)>130 for x in switches)
    pause_tap(450,901);record["inventory"]=shot("Inventory")
    pause_tap(450,1410);pause_tap(450,1225);record["help"]=shot("Help")
    pause_tap(450,1410);pause_tap(450,1065);pause_tap(450,445)
    assert marked(game.screen(),750,445)>135
    pause_tap(450,1410);pause_tap(806,200);home()
    after,_=game.profile()
    assert game.wallet(after)==game.wallet(before) and before["attempts"]==after["attempts"]
    record["savedAcrossColdLaunch"]=["English","music off","sound off","hints off"]
    record["restored"]=["Russian","music on","sound on","hints on"]
    game.write(root/"Settings.json",record)


if __name__=="__main__":
    parser=argparse.ArgumentParser();parser.add_argument("--final",action="store_true")
    run(parser.parse_args().final)
