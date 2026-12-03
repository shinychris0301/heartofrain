"""Measure the installed QA player's process health without writing player or SDK logs to the project."""
import argparse
import json

import play_release as release
import device_health

game=release.game
models={"emulator-5582":b"CampaignRelease371","emulator-5584":b"ReleaseFeatures371","emulator-5586":b"ReleaseTools371"}


if __name__=="__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("device",choices=models)
    parser.add_argument("--final",action="store_true")
    args=parser.parse_args()
    game.HERE=release.HERE
    game.IDENTITIES.update(models)
    result=device_health.check(args.device,after_play=args.final)
    print(json.dumps({k:result[k] for k in ("model","mainProcessRetainedExitReasons","currentProcessRetainedErrorTags","activeAppAudio")}))
