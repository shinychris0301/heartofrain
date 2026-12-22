# Restored tray spacing QA23

The board uses the painted cell face from QA20, the original refreshed tray. At shared edges, the renderer samples the original four-texel bevel over 1.2 texels per cell side. The two sides of each interior divider span 2.4 texels, down 70% from the original eight. Four subpixel samples preserve the highlight and shadow in the thinner bevel. The level grid defines the cell pitch and the active-cell mask, and the original frame defines the rim around the tray. [Native seam measurement](CellSeamNative.json) · [Changed source](ChangedInputs.json)

The separate version 0.9.219-review (23) was installed and opened on Level 151 on the realme Note 60x. The same-scale captures compare QA20 with QA23. The near-edge swipe spent one move, and a swipe from an inactive gap left the recorded board state intact. [Before and after](CellSeams.png) · [Phone results](PhoneResults.json) · [APK audit](PackageAudit.json)
