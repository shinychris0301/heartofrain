# 235 — Shop button style and video action sizing

The reused button artwork in this review was replaced by the purpose-sized Shop skin in [review 236](236_SHOP_BUTTON_REDESIGN_REVIEW.md) after physical inspection showed a stretched appearance.

## Finding

The live Shop mixed the older `TM_Green`, `LB2_ButtonNeutral`, and `LB2_TabActive` button images. The video reward action used a fixed 244-unit width for a much shorter “Смотреть видео” label. These produced inconsistent treatments among offer previews, the payment detail, and the advertising consent dialog.

## Change

- Shop-specific actions now share the existing blue/gold preview, green/gold primary, and gray disabled artwork from the approved Teams asset bank. The item-detail close button uses that bank's round red close disc and white X. No sprite GUID or shared bottom navigation art changed.
- Coin, Special, and Mega cards use blue/gold buttons for opening details, including when the product has no live quote. This matches their actual navigation behavior. The payment detail uses green/gold only for a quoted `checkout:buy` action, blue/gold for retry/defer, and gray for a disabled action. The action logic and price source are unchanged.
- The Shop video button now sizes from its localized caption, centered within the card, with a minimum 136-unit width and a 46-unit touch height. Longer unavailable messages retain enough room. Advertising consent uses the same primary/secondary art.

## Verification

- Unity 2022.3.62f3 Shop asset/layout validation: **PASS**. Blue, green, disabled and round-close sprites resolve through `ShopAssets`, and every offer preview uses the blue/gold sliced image. [Final log](../../Verification/Evidence/ShopButtons235/ShopValidateClose.log).
- Native Unity UGUI rewarded-card test: **PASS, 796 checks in 15 locale/size cases**. The Russian watch label fits the compact button at 320×480, 393×852 and 768×1024; unavailable and consent states were also rendered. [Report](../../Verification/Evidence/ShopButtons235/AdsUi2/Native/RewardedAdsUi85.json).
- Native Unity Shop preview test: **PASS, 2,281 checks**, 15 locale/size cases and 180 offer detail views. Two outdated fixture expectations were updated to match the existing all-product catalog and carousel selection guard; production purchase behavior was not changed. [Report](../../Verification/Evidence/ShopButtons235/ShopUi4/Native/ShopRuble85.json).
- Native Unity checkout/UI test: **PASS, 3,650 checks**; quoted purchase and unavailable states use the correct artwork and labels without changing their typed actions. [Report](../../Verification/Evidence/ShopButtons235/Checkout/Native/ShopCheckout86.json).
- Signed Unity 6 direct sandbox v291: **PASS, zero errors and warnings**. [Build receipt](../../Verification/Evidence/ShopButtons235/Build291/Native.json). Installed in the isolated LDPlayer instance; its app registry reports version code 291. Live Android captures show the [compact video button and offer preview](../../Verification/Evidence/ShopButtons235/EmulatorShop291.png) and the [round detail close button](../../Verification/Evidence/ShopButtons235/EmulatorShopDetail291.png). The coin list was also inspected on v290 before the close-only v291 change: [capture](../../Verification/Evidence/ShopButtons235/EmulatorShopCoinsBottom290.png). No payment was submitted.

## Limit

The connected realme was not detected during this change, so the updated button treatment has not yet been inspected on the physical phone. The LDPlayer sandbox does not have a signed-in RuStore account; its detail modal displays Retry rather than a purchasable provider quote. The quoted green purchase state was checked in the native Unity UGUI fixture, not through a live provider checkout.
