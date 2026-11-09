# RuStore promo footage — Android v173

The current gameplay-led edit is [Heart_of_the_Rain_RuStore_27s_R3.mp4](Heart_of_the_Rain_RuStore_27s_R3.mp4). It opens with a Rocket + Bomb blast, shows a player using the Ram booster, then follows Rainbow Orb, Gold Seeker, another combination, obstacle progress, celebration and the unlocked next level. See [R3_CUT_LIST.md](R3_CUT_LIST.md) for exact source attribution and rebuild instructions. The live gameplay was captured from the signed Android app on LDPlayer; the celebration insert is from an earlier physical-device capture. Sound effects and music were added from this project's own audio assets.

## Earlier draft

The original source MP4s named `Raw_*_Realme_v173.mp4` are unmodified portrait screen recordings from the connected realme Android phone. `Build-Promo.ps1` assembles the earlier silent, 28-second, 1080 × 1920 H.264 draft. The source screen is 720 × 1600, so that draft preserves its aspect ratio with dark side margins instead of cropping game controls.

| Draft time | Content | Source |
| --- | --- | --- |
| 0:00–0:03 | Home and Chapter 1 progress | `Raw_Home_Realme_v173.mp4` |
| 0:03–0:05.5 | Journey chapter cards | `Raw_Journey_Realme_v173.mp4` |
| 0:05.5–0:08 | Opening story | `Raw_Story_Realme_v173.mp4` |
| 0:08–0:09.5 | Real Rankings page | `Raw_Rankings_Realme_v173.mp4` |
| 0:09.5–0:11.5 | Level 13 booster selection | `Raw_Gameplay_Rocket_Realme_v173.mp4` |
| 0:11.5–0:15.5 | Rocket and obstacle effects | `Raw_Gameplay_Rocket_Realme_v173.mp4` |
| 0:15.5–0:18 | Ram booster | `Raw_Gameplay_Boosters_Realme_v173.mp4` |
| 0:18–0:20.5 | Atlas booster | `Raw_Gameplay_Boosters_Realme_v173.mp4` |
| 0:20.5–0:24 | Five-tile match creates Rainbow Orb | `Raw_Gameplay_OrbCreation_Realme_v173.mp4` |
| 0:24–0:28 | Rainbow Orb activation and cascade | `Raw_Gameplay_OrbActivation_Realme_v173.mp4` |

The live Rankings page had no opted-in players at recording time. Its empty state is shown truthfully; no sample names, scores, or teams were inserted. The draft has no audio because Android's screen recorder did not capture game sound. Add licensed music or voiceover in the final ad edit. The capture uses the phone's current English game preference; translate any added captions for the intended RuStore audience.

To rebuild, run `powershell -ExecutionPolicy Bypass -File .\Build-Promo.ps1` from this folder. No account credentials or payment screens are present.
