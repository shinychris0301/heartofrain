"""Transcribe the 500 opening and verify every occupied cell against the supplied mask."""
from hashlib import sha256
import json
from pathlib import Path
import sys
import uuid

HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[3]
STUDY = PROJECT / "Verification/Evidence/MatchVillains237/Derived/Campaign401_500"
TARGET = PROJECT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels/C10_L500.json"

# Rows are top down. H/V are Rockets, B is a Bomb, $ a Coin.
# The arrows are the two halves of each one-hit Guardian Seal.
ROWS = (
    "H.V...H.V",
    ".V.>$..H.",
    "V.B>$<B.H",
    ".H.>$<.V.",
    "H.B>$<B.V",
    ".B.>$<.B.",
    "V.B>$<B.H",
    ".H.>$<.V.",
    "H.B>$<B.V",
    ".V..$<.H.",
    "V.H...V.H",
)


def make():
    source = json.loads((STUDY / "Layouts/Level500.json").read_bytes())
    for item in (source["reviewed_source"],):
        assert sha256((PROJECT / item["file"]).read_bytes()).hexdigest() == item["sha256"]
    assert source["opening_moves"] == 18 and source["goals"] == {"RewardCoins": 0}
    assert source["hud_mode"] == "accumulating_reward"
    assert [[i for i, v in enumerate(row) if v != "."] for row in ROWS] == source["playable_rows"]
    assert [[r, c] for r, row in enumerate(ROWS) for c, v in enumerate(row) if v == "$"] == source["opening_coin_cells"]
    cells, seals, coins, powers, left = [], [], [], [], []
    for r, row in enumerate(ROWS):
        for x, ch in enumerate(row):
            if ch == ".":
                continue
            cell = dict(x=x, y=10-r)
            cells.append(cell)
            if ch == "$":
                coins.append(dict(cell, family="coin", hp=1, color=-1))
            elif ch in "HVB":
                powers.append(dict(cell, kind={"H": 4, "V": 5, "B": 21}[ch]))
            elif ch in "<>" and (r % 2 == 0) == (ch == ">"):
                assert ROWS[r-1][x] == ch
                seals.append(dict(cell, family="laser", hp=1, color=-1))
                if ch == "<":
                    left.append(cell)
    assert len(cells) == 59 and len(seals) == 8 and len(left) == 4 and len(coins) == 9
    assert [sum(p["kind"] == k for p in powers) for k in (4, 5, 21)] == [12, 12, 10]
    return dict(id=TARGET.stem, name="The Well of Our Promise", globalLevel=500, columns=9, rows=11,
                movesProposal=source["opening_moves"], difficulty="hard", retryOpeningStyle="fixed",
                tileSeed=520405, retryOpeningSeeds=[500109, 500173], tilePaletteVersion=1,
                activeColors=[1, 2, 4, 5], chapterTwoReferenceVersion=1, chapterTenVersion=1,
                topFedGapTransit=True, laserPowerBarriers=True, guardianSealVersion442=1,
                guardianRayDirection452=1, leftFacingGuardians=left, activeCells=cells,
                spawnPoints=[next(c for c in cells if c["x"] == x) for x in range(9)],
                deliveryExits=[], initialTiles=[], initialPowerUps=powers,
                obstacles=seals+coins, goals=[dict(family="rewardcoin", count=0)])


if __name__ == "__main__":
    data = make()
    body = (json.dumps(data, indent=2)+"\n").encode()
    meta = TARGET.with_suffix(".json.meta")
    guid = uuid.uuid5(uuid.NAMESPACE_URL, "heartoftherain/chapter10/"+TARGET.name).hex
    if "--check" in sys.argv:
        assert TARGET.read_bytes() == body and "guid: " + guid in meta.read_text("utf-8")
    else:
        TARGET.write_bytes(body)
        if not meta.exists():
            meta.write_text(f"fileFormatVersion: 2\nguid: {guid}\nTextScriptImporter:\n  externalObjects: {{}}\n"
                            "  userData:\n  assetBundleName:\n  assetBundleVariant:\n", encoding="utf-8")
    print("500 opening verified. 59 cells, 8 Seals, 9 Coins, 24 Rockets, 10 Bombs.")
