# Power-up visual review QA24

Rocket and Dynamite pairs use distinct charge and release poses from the supplied Golden Heart playback project. Double Rocket assembles four launch heads around a Sun crest. Rocket + Dynamite builds the heads around the Bomb. Double Dynamite shows one Bomb absorbing the second before the larger explosion.

Rainbow Swirl absorbs its partner before the conversion beams appear. Converted Rockets and Bombs form and launch at their own scheduled cells. Two Orbs spiral into one Super Orb, which sends light to the board's existing impact cells. Seeker combinations show pickups, carried Rockets or Bombs, splits, and handoffs into flight. Rain + Rain uses the live game's three release slots. The single effects use the supplied cues, including the Rocket charge, the Dynamite wick position, and Seeker idle and formation. [Changed files](ChangedInputs.json)

Unity 2022.3.62f3 sampled the live renderer and checked the existing activation plan for all 14 available combinations and six individual power-ups on Level 151. Each accepted activation consumed one move. The actual Unity GameplayScreen captured 80 frames across the opening, charge, release, and impact, using staged fixtures and the normal gameplay commands. [Native results](PowerAnimationNative.json) · [Visual contact sheet](E:/HOTR_BuildTemp/GameplayDesignQA24/NativeRender/PowerAnimations.webp)

The QA24 Android preview is version 0.9.220-review (24) for ARM64. The APK audit verified all 200 packaged level definitions. Realme verification awaits a USB connection. [APK audit](PackageAudit.json) · [QA APK](E:/HOTR_BuildTemp/GameplayDesignQA24/GoldenHeart-Gameplay-Design-QA24.apk)
