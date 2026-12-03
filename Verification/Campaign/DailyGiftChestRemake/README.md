# Daily Gift chest remake

The launch gift uses a complete blue-and-gold chest with the original's carved leaves, curved lid bands and sapphire raindrop clasp. The domed lid seats against the full rim and rotates on its rear hinge. The box and front clasp stay steady as the lit interior is revealed.

## Unity Play Mode

- [Closed chest](DailyGift_Closed.png), [opening](DailyGift_Opening.png), [revealed reward](DailyGift_Revealed.png) and [Day 7 at 360 × 800](DailyGift_Day7_Narrow.png).
- [393 × 852](Portrait393.txt) and [360 × 800](Portrait360.txt) each passed 68 checks on Unity 2022.3.62f3. The tests verify the correct sprite atlas and its closed, intermediate, open and reduced-motion poses. They also cover the tap sequence, input lock, seven-day schedule and single persisted claim.
- All 30 sprite frames match their atlas cells and clear all four borders. The RuStore staging manifest includes the atlas and its texture importer. APK and handset testing are pending.

## Artwork and implementation

The built-in image generation tool redrew the original chest's painted finish using the game's approved open chest and a closed render as references. Blender projects the carved enamel and gilded trim onto a separate box and hinged lid, then renders 30 transparent frames. Unity draws the resulting 2D atlas.

- [Painted source](../../Tools/DailyGiftChest/ChestPaint.png) and [image-generation prompt](../../Tools/DailyGiftChest/Prompt.txt).
- [Blender 4.5 source](../../Tools/DailyGiftChest/render_chest.py) and [runtime sprite atlas](../../../Unity/Assets/HeartOfTheRain/App/Profile/Resources/HOTR_DailyGift/LaunchChest.png).
- [Atlas playback](../../../Unity/Assets/HeartOfTheRain/App/DailyGiftDesign/DailyGiftChestGraphic.cs), [launch animation](../../../Unity/Assets/HeartOfTheRain/App/DailyGiftDesign/DailyGiftLaunchView.cs), [Unity tests](../../../Unity/Assets/HeartOfTheRain/Verification/Editor/DailyGiftLaunchVerification.cs), and [RuStore staging](../../../Release/RuStore/BuildCampaignUpdate.py).

To rebuild, set `HOTR_GIFT_CHEST_RENDER` to an output folder on E: and run Blender with `-b --python Verification/Tools/DailyGiftChest/render_chest.py`. Pack the resulting PNGs in order with FFmpeg using `-i <output>/%02d.png -vf format=rgba,tile=6x5 -frames:v 1 -update 1 LaunchChest.png`.
