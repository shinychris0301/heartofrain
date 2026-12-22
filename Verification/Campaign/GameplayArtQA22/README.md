# Cell spacing QA22

The shared divider is 5% wider than in QA21. The tray renderer uses 2.10 texels of coverage per interior seam, up from 2.00. Fractional coverage keeps the adjustment small. The level grid still determines cell centers and touch targets. Unity measured the coverage and verified both edge directions and the exposed-edge case. [Native seam measurement](CellSeamNative.json) · [Changed source](ChangedInputs.json)

The separate version 0.9.218-review (22) was installed and opened on Level 151 on the realme Note 60x. The same-scale captures compare the two QA versions on that phone. A near-edge swipe spent one move, and a swipe originating in an inactive gap left the recorded board state intact. [Before and after](CellSeams.png) · [Phone results](PhoneResults.json) · [APK audit](PackageAudit.json)
