# 236 — Shop button redesign

## Finding

Review 235 reused large, ornate Teams button sprites (`TA_Button_Blue` is 1821×598 with 263-pixel nine-slice borders) in Shop controls as narrow as 114×44 layout units. Even with slicing, the original oval rim and highlights looked like horizontally stretched small buttons. Their bright green and saturated blue also competed with the cream cards and night-village background.

## Change

- Shop-specific preview, action, and disabled controls now use a compact generated nine-slice surface with a fixed corner radius and bevel. The center stretches; the corner and lower shadow do not. Muted teal marks Watch and Buy, deep blue marks preview/retry/back, and slate marks unavailable actions. A restrained brass edge relates to the existing village palette.
- The renderer creates the three 96×48 surfaces once and reuses the sprites. The item-detail close disc, the shared bottom navigation, existing artwork/GUIDs, prices, reward eligibility, and checkout actions are unchanged.
- The rewarded-video action remains centered and sized to its localized caption with a 46-unit touch height. Button labels keep their current wording and typography.

## Verification

- Unity 2022.3.62f3 Shop asset/layout validation logged success after compiling the new skin. The batch Editor lingered after validation, so it was closed; [log](../../Verification/Evidence/ShopButtons236/ShopValidate.log).
- Native Unity Shop and rewarded UI suites: **PASS**, including 2,281 Shop layout checks and 796 rewarded-card checks across language and screen-size cases. [Run report](../../Verification/Evidence/ShopAds85/Runs/75fc3bfdc0644f31ad328d9ca8297d30/Invocation.json); [Russian Shop coin list](../../Verification/Evidence/ShopAds85/Runs/75fc3bfdc0644f31ad328d9ca8297d30/Native/ShopRuble85/Shop_Coins_Russian_Phone.png).
- Native Unity checkout suite: **PASS**, 3,650 checks covering quoted and unavailable actions and rendered labels. [Run report](../../Verification/Evidence/Review86/NativeRuns/6d7decdd6543409c927fdbcef1a52963/Invocation.json).
- Signed direct sandbox v292: **PASS**, zero build warnings/errors, SHA-256 `5188c2dca16132c837b5f542df0b129aa1acea9046944a3066aff52b2e151021`. [Build receipt](../../Verification/Evidence/ShopButtons235/Build292/Native.json). Installed in place on the 720×1600 realme and in the dedicated LDPlayer instance; both report version code 292. Physical captures: [Shop](../../Verification/Evidence/ShopButtons236/PhoneShop292.png), [purchase detail](../../Verification/Evidence/ShopButtons236/PhoneDetail292.png). LDPlayer [Shop capture](../../Verification/Evidence/ShopButtons236/EmulatorShop292.png).

## Limit

This is a visual/button-surface change. No payment or ad was submitted. The realme locked and its USB connection became intermittent before a physical lower-coin-list capture; the lower list is covered by the Unity native render. Production has not been updated with this sandbox candidate.
