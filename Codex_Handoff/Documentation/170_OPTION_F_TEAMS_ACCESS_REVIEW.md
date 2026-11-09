# Option F font rollout — connected Teams access

4 November 2026. This stage applies the approved font roles to the connected Teams directory, Create and Detail pages. It preserves the R4 artwork, sprite bindings, page geometry, service adapter and existing team actions. Chat message bodies and sender names retain their previous renderer and font metrics; incoming team text remains plain text with rich text disabled.

## Changes

- The Teams page title uses the Rubik 800 TextMeshPro asset with bounded auto sizing. Access buttons use Rubik 700, supporting labels use Onest 700, and paragraphs plus non-chat input text use Onest 500 through the existing UGUI renderer.
- The compact pending-command recovery captions have two extra units of text width. This contains Rubik's one-pixel glyph overhang at 360×800 without reducing the 48-unit button hit targets or changing the accessible labels.
- The isolated Unity 6 font preparation now syncs the Teams renderer and access layout alongside its font assets. The Unity 2022 source project remains on its existing engine version.
- The Teams access Editor capture setup now refills the backdrop after resizing its synthetic world-space canvas. The production backdrop code is unchanged.

## Verification

- Unity 2022 Option F role, atlas and Cyrillic/Latin glyph verification passed (`OPTION_F_FONT_VERIFICATION_PASS`). The full Teams access suite passed 23,421 checks, 135/135 layouts over five locales and phone/tablet sizes, 37 cases and 51 in-memory scripted exchanges. It made zero HTTP requests. Its visual snapshots are Editor fixtures, not device evidence.
- The isolated Unity 6 signed sandbox APK v191 built with zero errors and three pre-existing Yandex dummy-ad warnings. APK SHA-256: `c4d58381f2470127d522056887dd42cf89a678b150e38431f167e2172b5b580c`. Package `com.heartoftherain.game`, version code 191, and signing certificate SHA-256 `7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d` were verified before installing over v190.
- The connected realme at 720×1600 showed the live Teams directory, Create and Detail pages in English and Russian with contained titles, controls and text. The live staging team card remained available. No team was created or joined. No AndroidRuntime or Unity exception was found in the checked log output. The player still had Level 15, a displayed 250.9K coins and 5/5 lives after the upgrade. Native captures are in `Verification/Evidence/FontOptionF/Comparison.html`.

## Remaining acceptance

This stage did not test paid purchases or chat behavior on the device. Other dialogs and pages still need their own staged font review. Independent small-phone and tablet device captures remain open; the Editor size matrix does not replace those checks. This APK is a signed sandbox test build, not an approval to publish.
