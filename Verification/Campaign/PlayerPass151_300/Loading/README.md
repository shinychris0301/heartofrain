# Winter festival launch artwork

The launch page uses the last of the supplied Lunar New Year illustrations, `03_FestivalWardrobe_ModernSpruce.png`. Daria holds her map beside the snowy well, Peter wears his festival cloak, and Fevronia holds her lantern beside the decorated spruce. The supplied 941 ? 1672 image is byte-identical to the live texture bound by `Launch.unity`. Its existing Unity GUID and import settings are preserved. [Live artwork](../../../../Unity/Assets/HeartOfTheRain/App/Launch/Art/GoldenHeart_Loading.png) ? [Capture and source hashes](Verification.json)

| Phone, English loading status | Phone, Russian loading status | Tablet |
| --- | --- | --- |
| [![Phone in English](Launch_en_393x852.webp)](Launch_en_393x852.webp) | [![Phone in Russian](Launch_ru_393x852.webp)](Launch_ru_393x852.webp) | [![Tablet](Launch_en_768x1024.webp)](Launch_en_768x1024.webp) |

Unity 2022.3.62f3 passed 4,537 native Editor Play Mode checks. It captured ten loading frames at five portrait sizes and exercised four startup routes covering the prologue, a resumed Rocket tutorial, a returning player and a completed tutorial. All four released the artwork and left the saved wallet and settings intact. The status text follows the selected language. Both phone captures show the existing Russian title wordmark. [Native results and all frame hashes](Verification.json)

To repeat the check, set `HOTR_LAUNCH80_OUTPUT` to an E: evidence directory and run the pinned Unity Editor against the production project with graphics enabled and `-executeMethod HeartOfTheRain.Verification.LaunchReview.Run`. [Launch verifier](../../../../Unity/Assets/HeartOfTheRain/Verification/Editor/LaunchReview.cs)
