# Continue button feedback

The live Continue prefab disabled transitions on Play On. Watch Ad was created at runtime with Unity’s default 100 ms color fade, which could be missed on a quick tap. The previous Unity build reproduced the missing immediate tint on Play On. [Baseline result](Baseline.json)

`NoMovesOverlayView.cs` now applies immediate color feedback to both visible button faces. `NoMovesPage.cs` uses the same feedback in its fallback layout. The faces darken on pointer down and return to normal on release. The pointer callbacks preserve the touch bounds and use the existing interaction lock. [Rendered press states](PressStates.png)

The connected Unity review passed 54 checks with a scripted ad provider and 49 checks for coin continuations. It checked the rendered tint, release, secondary input and disabled controls, then exercised the five-move reward, repeated coin purchases and checkpoint restoration. [Rewarded review](Rewarded.json) · [Coin review](Coin.json)
