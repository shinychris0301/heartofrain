# Golden Heart gameplay art preview

This separate Android test app uses the supplied blue tray, gold rim, selection outline, and four new tile sprites. The tray follows the playable cells of each board. Tile-colored shards spread, tumble, and fall at the moment of a match or power hit. [Artwork receipt](ArtSources.json)

Horizontal and vertical Rockets use the supplied bodies and flame, the Bomb uses the braided-fuse design with an expanding impact ring, and the Rainbow Swirl sends colored beams to its existing targets. The Rain Seeker's existing body uses the warm flight trail and impact shown in the supplied preview.

Hammer and Axe use the supplied sprites. The four in-level tools use the new effect artwork, with the established Ram and Atlas icons carried into the preview. The pack's Heart Chest, Murom Key, and Festival Bell are separate item concepts awaiting gameplay decisions.

The preview source is staged in the isolated Chapter 4 QA project on E:. Its package ID is `com.heartoftherain.gameplaydesignreview`. The main project remains on its current visuals until the preview is reviewed.

Unity 2022.3.62f3 built the ARM64 test APK. The package audit verified all 31 refreshed textures and all 200 live level definitions against the isolated source. Windows verified the APK file in the realme's Downloads folder by name and size after the USB transfer. [Package audit](PackageAudit.json)

The separate QA app installed on the realme Note 60x as version `0.9.215-review` (19). Nine touchscreen cases on Level 151 passed at normal speed. The ordinary match and four power activations each used one move. Hammer, Axe, Ram, and Atlas each used one item without spending a move. The existing game's APK and both save files matched their original hashes, and the QA run reported zero fatal, Unity reference, or shader errors. [Opening on the realme](Opening.webp) · [Install receipt](Installed.json) · [Touch test results](PhoneResults.json)

A separate Level 158 run formed a Rain Seeker with a square match and activated it with a tap. Both actions used one move, and all four tool stocks stayed at three. The QA app is open on Level 158 with 23 moves left. [Rain Seeker results](Rain-Seeker-Result.json)
