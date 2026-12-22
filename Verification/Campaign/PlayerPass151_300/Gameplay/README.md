# Live GameplayScreen player pass

[Open the level gallery](Gallery.html) to inspect the opening, the settled board, and the result screen for each level from 151 through 300. The automated player used 3,313 moves across 150 attempts. It won 18 and exhausted its move budget on 132. Every attempt matched the final model turn by turn and at its terminal fingerprint. [Results.json](Results.json) gives each outcome, budget, remaining objectives and evidence hashes. [Attempts.zip](Attempts.zip) contains every accepted gesture and its settled goal counts. Coordinates start at the board’s lower-left cell.

The editor driver creates the production GameplayScreen using its shipped board catalog. It runs one fresh attempt per level with an attempt-ID-derived refill seed. On every settled board, the selector scores immediately legal actions from the visible tile types and positions, neighboring obstacles, floor coverage and visible lock color. An independent deterministic random generator breaks ties. The selector has no refill predictions, search, rewind, saved routes or extra moves. First-visit forced gesture guides take priority wherever the game enables them. The driver sends touch positions through the gameplay pointer gate. This exercises the same board-coordinate input and playback as a player gesture in the Unity Editor.

For every accepted move, the driver waits for playback and collection flights, validates the board, and compares the rendered move text and each displayed objective label with the model. It checks active goal images and board sprite textures/materials. Each attempt must hand off exactly one matching result and present the standalone win celebration or loss dialog. Home progression and profile persistence have their own service checks. The recorded outcomes describe this policy and these seeds. They do not estimate player win rates.

Frames come from the 720 × 1600 Game View in Unity 2022.3.62f3. The gallery keeps their native dimensions and encodes them as WebP. Every original framebuffer is scanned for a contiguous 5 × 5 block of Unity’s missing-material magenta. Each receipt records the Unity PNG hash and delivered WebP hash. Levels 151, 201 and 261 also include a first-turn frame from normal-speed playback. The other turns use accelerated presentation while retaining model resolution, playback, event, HUD and asset checks.

Two additional attempts replay traced policy gestures and check every move’s before-and-after fingerprint. One demonstrates a 25-move unboosted win on level 269. The other captures the level 282 Turtle and Orb–Rocket interaction on gesture 13 and follows the original 24-move attempt through its loss dialog. These two witnesses are identified separately in the gallery and in the result file.

## Reproduce

From the project root on Windows, run the graphics driver with the Unity project closed. The default processes every level. The runner also accepts a comma-separated `-Levels` list, a distinct `-RunName`, and an optional `-ProjectPath` for a staged Unity 2022.3.62f3 project containing the same game sources and assets.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Verification/Campaign/PlayerPass151_300/Gameplay/run.ps1 -RunName Current -TurtleWitness -WinWitness Verification/Campaign/PlayerPass151_300/Gameplay/WitnessInputs/Level269.json
powershell -NoProfile -ExecutionPolicy Bypass -File Verification/Campaign/PlayerPass151_300/Gameplay/run.ps1 -RunName ModelParity -ReplayReceipts E:/HOTR_BuildTemp/PlayerPass151_300/Current
.venv/Scripts/python Verification/Campaign/PlayerPass151_300/Gameplay/publish.py E:/HOTR_BuildTemp/PlayerPass151_300/Current
.venv/Scripts/python Verification/Campaign/PlayerPass151_300/Gameplay/publish.py --check
```

Each raw run directory contains the Unity log, source digests, original PNGs, and full JSON receipts. When several native sessions cover the range, pass each directory to the publisher and separate the same paths with semicolons in `-ReplayReceipts`. A later successful record takes precedence for repeated levels. The final model audit replays the observed gestures and verifies each move charge, goal snapshot and all 150 terminal fingerprints. To include the two extra recorded attempts, pass `-TurtleWitness` and `-WinWitness PATH_TO_LEVEL269_REPLAY` in a graphics run.
