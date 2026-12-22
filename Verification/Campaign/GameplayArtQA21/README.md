# Gameplay artwork QA21

The QA tray now samples the flat part of the painted cell face along shared edges. A faint divider remains between playable neighbors. At a cutout or around the playable outline, the original outer bevel and gold rim still define the tray. Cell centers, pitch, and mask geometry come from the same campaign layout. [Realme opening comparison](CellSeams.png)

Tile fragments use the same four tile colors. Larger pieces stay visible through the fall, with a quick outward scatter at the break, a more pronounced downward arc, and a later fade. Large clears use the existing lower particle count. [Frame-by-frame comparison](TileFragments.png)

On Level 151, a swipe from an inactive gap left the recorded turn, moves, inventory, and board fingerprint intact. A legal swipe close to both cell edges spent one move and settled normally. QA21 installed on the realme Note 60x as the separate review app. The phone hashes verified the installed package and the existing app and save records. [Phone results](PhoneResults.json) · [Playable opening](Opening.webp) · [Settled board](Ready.webp)

Unity 2022.3.62f3 built 0.9.217-review (21) as ARM64 IL2CPP. The package check verified the 200 level definitions and 36 refreshed textures. The build retains the Watch Lantern render bindings from the separate Lantern QA pass, together with the previously verified QA20 gameplay-art rendering hooks. The two requested visuals are implemented in `ActiveBoardVisual281.cs` and `GameplayRefreshEffects403.cs` in the isolated QA project. [APK audit](PackageAudit.json) · [Requested changes](ChangedInputs.json) · [Existing Lantern dependencies](CompatibilityInputs.json)
