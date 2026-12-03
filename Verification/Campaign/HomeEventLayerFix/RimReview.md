# Home event icon rim review

The approved Well Works, Rain Cup and Team Quest badges each combine an icon, a blue enamel background and a gold rim in one sprite. During animation, Home swapped to a generated background whose cleanup mask also covered parts of the visible rim. Rain Cup's moving layer also picked up gold fragments outside the trophy. The three original masks match the inputs packaged in signed build 390.

The icon masks now follow the hammer and blueprint, trophy and laurels, and crossed flags. Their cleanup masks cover the old icon footprint and preserve the exposed rim. The game still uses the approved badge artwork at rest.

The changed files are the three `HomeEventMatte_*.bytes` for Well Works, Rain Cup and Team Quest, the matte bake script and `HomeEventMotionVerification.cs`.

The new test compares 12 exposed gold-rim landmarks against the idle render throughout the animation. Before the fix, a Well Works landmark changed from gold `(252, 226, 151)` to blue `(2, 67, 136)` with the decorative lights disabled. [Before and after](RimComparison.jpg)

Unity 2022.3.62f3 passed the Home checks at both portrait sizes, including 250 rendered animation samples, the foreground cleanup, fixed panel geometry, the original resting frame, touch interruption and reduced motion. [360 × 800](Rim360.txt) · [393 × 852](Rim393.txt)

Verification ran in Unity's Home scene. Android handset confirmation is pending.
