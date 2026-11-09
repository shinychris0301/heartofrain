# Review 153 — live rewarded-ad countdown

3 November 2026. Scope: the visible 600-second Shop cooldown in the direct-wallet Android review build. No RuStore payment was opened.

## Finding and correction

The local ad host checked the saved status every second, but notified the Shop only when eligibility, the daily count, or the fixed next-eligible timestamp changed. None changes during most of a cooldown. The Shop already has a lightweight path that updates only its status text when notified, so the clock label remained frozen until the player tapped Check or reopened the page.

`RewardedShop85.Tick` now advances that visible label once per elapsed device-clock second. It reads the saved profile when Shop opens, a reward completes, a cooldown/daily boundary is reached, or the clock moves backward; it does not parse the on-disk profile every second. Hidden Home receives only eligibility changes, not second-by-second redraws. Existing local claim limits and transaction logic are unchanged. The server-backed ad path already publishes its visible countdown from the session clock without a status HTTP request every second; its status refresh remains gated by initial read/expiry and its existing retry interval.

Public [Yandex Unity rewarded-ad guidance](https://ads.yandex.com/helpcenter/en/dev/unity/rewarded) describes load, show, reward, dismiss, and failure callbacks, and recommends avoiding constant failed load retries. It does not prescribe second-by-second status requests. [Android's countdown API](https://developer.android.com/reference/android/os/CountDownTimer) likewise illustrates updating a text label every second from a local timer. Another game's internal request frequency cannot be determined from its visible UI; our countdown therefore uses local time rendering rather than network polling.

## Verification

- Native Unity `LocalRewarded143Verification`: **20 checks, pass** on the final v165 source. Added checks cover a new visible second, no redundant update within that second, no hidden Home redraw, a changed `m:ss` label, and eligibility refresh at 600 seconds. [Report](../../Verification/Evidence/Review153/LocalAdsFinal.json).
- Signed non-development direct-sandbox Android v165: **zero errors**, three pre-existing CS0414 warnings in imported Yandex dummy clients. [Build receipt](../../Verification/Evidence/Review153/Android165.json); APK SHA-256 `75ec0f0dc21b6fbbf9c6f82c552a25ba9f32aee336e7aaecce82db865d19ef1e`. APK is outside the repository at `C:\HOTR_Direct140\DirectSandbox04\Game\Builds\Review165\HeartOfTheRain_DirectSandbox165.apk`.
- Realme phone `RMX3938` upgraded from v161 through v164 to v165 with 3,150 coins intact at both versions. Its three-reward local-day cap was already reached; opening the v165 Shop and tapping Check again left the cap and 3,150-coin wallet unchanged. The cooldown could not be activated on that profile. [Phone Home at v165](../../Verification/Evidence/Review153/Phone165Home.png), [Shop cap at v165](../../Verification/Evidence/Review153/PhoneCapAfterCheck165.png).
- LDPlayer upgraded from v163 through v164 to v165. One completed Yandex video on v164 raised the local wallet **2,850 → 3,250** and the saved receipt count **4 → 5**. With Shop left open and untouched, the label changed from **9:58** to **9:13**. [First frame](../../Verification/Evidence/Review153/EmuCooldownStart164.png), [later frame](../../Verification/Evidence/Review153/EmuCooldownAfter164.png). The final v165 upgrade retained 3,250 coins; its only additional code change handles clock rollback. The cooldown expired while the final package built.

The phone's live cooldown display and a full 600-second physical-device expiry remain unobserved because its daily cap was exhausted. The direct-wallet cap still relies on device local time and is not a fraud-resistant server authority.
