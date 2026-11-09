"""Plot recorded opening budgets; no game/window/device APIs or inputs."""
from __future__ import annotations

import csv
import datetime
import hashlib
import io
import json
from pathlib import Path

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt
from PIL import Image


ROOT = Path(__file__).resolve().parents[3]
BASE = ROOT / "Verification/Evidence/MatchVillains237"


def sha(data):
    return hashlib.sha256(data).hexdigest()


def main():
    csv_bytes = (BASE / "Levels.csv").read_bytes()
    json_bytes = (BASE / "ObservedLevels.json").read_bytes()
    records = list(csv.DictReader(io.StringIO(csv_bytes.decode("utf-8-sig"))))
    completed = [r for r in records if r["status"] == "completed"]
    levels = [int(r["level"]) for r in completed]
    assert levels and levels == list(range(1, len(levels) + 1))
    assert levels[-1] <= 100
    budgets = [int(r["moves_initial"]) for r in completed]
    assert all(n > 0 for n in budgets)
    observed = {
        int(r["level"]): r
        for r in json.loads(json_bytes)["levels"]
        if r["status"] == "completed"
    }
    assert set(observed) == set(levels), "Source completion snapshots disagree"
    for level, moves in zip(levels, budgets):
        assert observed[level]["opening"]["moves"] == moves

    plt.rcParams.update({"font.family": "DejaVu Sans", "font.size": 10})
    fig, ax = plt.subplots(figsize=(14, 5.2), dpi=120)
    fig.patch.set_facecolor("#f5f6f8")
    ax.set_facecolor("#f5f6f8")
    bars = ax.bar(levels, budgets, width=.72, color="#284e72", zorder=3)
    for bar, value in zip(bars, budgets):
        ax.text(bar.get_x() + bar.get_width() / 2, value + .55,
                str(value), ha="center", va="bottom", fontsize=9)
    ax.set_xlim(.25, levels[-1] + .75)
    ax.set_ylim(0, max(budgets) + 7)
    tick_step = 1 if len(levels) <= 40 else 5
    ax.set_xticks(levels[::tick_step])
    ax.set_xlabel("Campaign level")
    ax.set_ylabel("Opening move limit")
    ax.set_yticks(range(0, max(budgets) + 6, 5))
    ax.grid(axis="y", color="#dce1e6", linewidth=.8, zorder=0)
    ax.spines[["top", "right"]].set_visible(False)
    ax.spines[["bottom", "left"]].set_color("#b8c2cc")
    fig.suptitle("Recorded opening move limits", x=.065, y=.965,
                 ha="left", fontsize=19, fontweight="bold", color="#203344")
    fig.text(.065, .895,
             f"Completed levels 1 through {levels[-1]}; additional Continue moves excluded",
             ha="left", color="#536372")
    fig.text(.065, .025,
             "AI-assisted recorded study. Move limits alone do not measure human difficulty or reveal an adaptive formula.",
             ha="left", fontsize=9, color="#536372")
    fig.subplots_adjust(left=.065, right=.985, bottom=.15, top=.84)

    folder = BASE / "Derived/Progression"
    folder.mkdir(exist_ok=True)
    files = []
    for extension in ("png", "svg"):
        path = folder / ("OpeningMoveLimits." + extension)
        fig.savefig(path, facecolor=fig.get_facecolor())
        files.append(dict(file=path.relative_to(BASE).as_posix(),
                          sha256=sha(path.read_bytes())))
    plt.close(fig)
    with Image.open(BASE / files[0]["file"]) as image:
        assert image.size == (1680, 624)

    receipt = dict(
        schema_version=1,
        created_utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),
        scope="Completed campaign opening budgets only; not difficulty estimates or a completion audit",
        sources=[dict(file="Levels.csv", sha256=sha(csv_bytes)),
                 dict(file="ObservedLevels.json", sha256=sha(json_bytes))],
        samples=[dict(level=n, opening_moves=m) for n, m in zip(levels, budgets)],
        output=files,
        plotting_library=dict(name="matplotlib", version=matplotlib.__version__, backend="Agg"),
        validation=dict(contiguous_completed_levels=True,
                        opening_budgets_match_both_sources=True,
                        sample_count=len(levels), png_size=[1680, 624],
                        runtime_or_device_test=False),
    )
    path = folder / "OpeningMoveLimits.json"
    path.write_text(json.dumps(receipt, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(dict(file=str(path), sha256=sha(path.read_bytes()),
                          samples=len(levels), output=files)))


if __name__ == "__main__":
    main()
