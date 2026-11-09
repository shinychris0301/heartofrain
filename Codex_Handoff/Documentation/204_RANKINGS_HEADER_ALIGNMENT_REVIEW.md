# Rankings header alignment (review 204)

## Cause and correction

The live Rankings page was built by `LeaderboardR3Layout118`, while the Teams access page uses `TeamsAccessLayout109`. Teams placed its title at y=22, height 43 and font size 29 inside a root already constrained to the Android safe area. Rankings used y=18, height 45 and font size 25, then subtracted up to another 18 logical pixels from the title and up to 28 from the adjacent header controls when a top inset was present. That made Rankings visibly higher, especially on cutout devices.

Rankings now uses the Teams title bounds and size: y=22, height 43, font size 29, centered within the same content width. It no longer subtracts the top inset a second time. The tabs, scope selector, viewport and secondary header controls remain below the title with their spacing intact. Ranking data, page actions, sprites and asset GUIDs are unchanged.

## Verification

- Unity 2022.3.62f3 Editor `LeaderboardParity118Verification.Run`: **PASS**, 1,019 checks, including title bounds against the actual Teams layout at a simulated 28-pixel top inset and no header-control overlap. Report: `Verification/Evidence/PageHeader204/Editor/Native/LeaderboardParity118/LeaderboardParity118.json`.
- Unity 6 isolated, signed direct-sandbox Android v241: **PASS**, zero build errors, zero player warnings and zero Editor C# warnings. APK: `Unity/Builds/FontOptionF/HeartOfTheRain_DirectSandbox241.apk`; SHA-256 `87b10d9c49230d0173ca2b403d650d46cc030dd16f2d407f4a5eb8870d73062a`.
- LDPlayer v241 upgrade: Rankings and Teams were opened from the real navigation dock at 900×1600 and 360×640. Their title lines match visually, and Rankings tabs do not overlap the title. Captures: `Verification/Evidence/PageHeader204/Comparison.html`. Focused AndroidRuntime/Unity exception scan was empty.

LDPlayer letterboxed the app after a 390×844 display override, so those diagnostic captures are excluded from visual acceptance. Automatic approval review blocked deleting four temporary diagnostic screenshots; they remain in the evidence folder and are not linked by the comparison page. The display override was reset. A physical-phone capture was not made for this change. VK provider sign-in remains a separate open issue.
