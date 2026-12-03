"""Convert reviewed screenshot grids into Chapter 2 definitions.

Coordinates in reference ledgers run downwards. Runtime coordinates run upwards.
Unreviewed cells/families are rejected; event powers are never granted by a ledger.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import random
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
DRAFTS = ROOT / "Verification/Campaign/Chapter2Draft"
COLORS = {"b": 5, "r": 2, "g": 1, "y": 4}
OBSTACLES = {"c": ("crate", 1), "C": ("crate", 3), "E": ("egg", 1), "A": ("millcart", 1),
             "P": ("pumpkin", 2), "K": ("ironseal", 1), "G": ("ghostbox", 1), "F": ("violet", 1)}


def tile_colors(grid: list[str], empty: set[tuple[int, int]], seed: int) -> dict:
    """Fill obscured ordinary positions without granting entry event powers."""
    fixed = {(x, row): COLORS[s] for row, line in enumerate(grid) for x, s in enumerate(line) if s in COLORS}
    unknown = [(x, row) for row, line in enumerate(grid) for x, s in enumerate(line) if s in ".?D" and (x, row) not in empty]
    rng = random.Random(seed)
    def matches(values):
        for (x, y), color in values.items():
            if values.get((x+1, y)) == color and values.get((x+2, y)) == color:
                return True
            if values.get((x, y+1)) == color and values.get((x, y+2)) == color:
                return True
            if values.get((x+1, y)) == color and values.get((x, y+1)) == color and values.get((x+1, y+1)) == color:
                return True
        return False
    if matches(fixed):
        raise ValueError("Transcribed ordinary colors contain an existing match; review the source")
    def fill(index):
        if index == len(unknown):
            return True
        cell = unknown[index]
        choices = [1, 2, 4, 5]
        rng.shuffle(choices)
        for color in choices:
            fixed[cell] = color
            if not matches(fixed) and fill(index + 1):
                return True
        fixed.pop(cell, None)
        return False
    if not fill(0):
        raise ValueError("No ordinary-color completion preserves the reviewed colors")
    return fixed


def reviewed_color_grid(layout: dict, grid: list[str]) -> list[str]:
    """Apply pinned, source-bound recovered colors; retain historical ledgers."""
    reviews = {
        53: ("Level53Review/RecoveredOpeningColors.json", "8cc677b80070299cd52e3f81e978ddeed1292603012bd43c0dd5c7c487d351c9", 5),
        56: ("Level56Review/RecoveredOpeningColors.json", "8e44587276db8fb6cf41b4191f4fbcdff4fe7269eff520b40db9225f05c37018", 1),
    }
    if layout["level"] not in reviews:
        return grid
    relative_path, expected_sha, expected_count = reviews[layout["level"]]
    path = HERE / relative_path
    raw = path.read_bytes()
    assert hashlib.sha256(raw).hexdigest() == expected_sha
    receipt = json.loads(raw)
    assert receipt["level"] == layout["level"] and receipt["status"] == "PASS"
    for source in receipt["sources"]:
        assert hashlib.sha256((ROOT / source["path"]).read_bytes()).hexdigest() == source["sha256"], source["path"]
    expected = {(x, len(grid)-row-1) for row, line in enumerate(grid) for x, value in enumerate(line) if value == "?"}
    recovered = receipt["recoveredCells"]
    assert len(recovered) == expected_count and {(c["x"], c["y"]) for c in recovered} == expected
    cells = [list(line) for line in grid]
    for cell in recovered:
        symbol = cell["sourceSymbol"]
        assert COLORS[symbol] == cell["color"]
        cells[len(grid)-cell["y"]-1][cell["x"]] = symbol
    result = ["".join(line) for line in cells]
    assert result == receipt["cleanGridTopDown"]
    return result


def convert(layout: dict, old: dict) -> dict:
    columns, rows = layout["columns"], layout["rows"]
    grid = layout["gridTopDown"]
    assert len(grid) == rows and all(len(row) == columns for row in grid)
    for source in layout["sources"]:
        assert hashlib.sha256((ROOT / source["path"]).read_bytes()).hexdigest() == source["sha256"], source["path"]
    grid = reviewed_color_grid(layout, grid)
    empty = {(c['x'], c['row']) for c in layout.get('initiallyEmptyCellsTopDown', [])}
    empty.update((x, row) for row, line in enumerate(grid) for x, s in enumerate(line) if s == 'W')
    colors = tile_colors(grid, empty, old['tileSeed'])
    hidden_pumpkins = [{'x': x, 'y': rows-row-1} for row, line in enumerate(layout.get('hiddenOccupantsTopDown', []))
                       for x, value in enumerate(line) if value == 'P']
    power_kinds = {'rocketHorizontal': 4, 'rocketVertical': 5, 'bomb': 21}
    powers = [{'x': item['x'], 'y': rows-item['row']-1, 'kind': power_kinds[item['type']]}
              for item in layout.get('authoredPowersTopDown', [])]
    cells, tiles, obstacles = [], [], []
    owned = set()
    vault = None
    for actor in layout.get('actors', []):
        kind = actor['type'].lower()
        x, row = actor.get('anchor', [actor.get('x'), actor.get('row')])
        width, height = actor.get('footprint', [actor.get('width', 1), actor.get('height', 1)])
        if kind == 'armadillo':
            continue
        if kind in ('bulbcabinet', 'lightcabinet', 'swordrack'):
            family, hp = ('swordrack', 11) if kind == 'swordrack' else ('cabinet', 5)
            assert (width, height) == (2, 2)
        elif kind in ('crystalpillar', 'gembar'):
            family, hp = 'emerald', max(width, height)
        elif kind in ('sidedevice', 'guardianlock'):
            family, hp = 'laser', 3
            assert (width, height) == (1, 2)
        elif kind in ('camera', 'laserjar'):
            family, hp = 'camera', 4
            assert (width, height) == (2, 2)
        elif kind in ('syrupbottle', 'coveragesource'):
            family, hp = 'syrupbottle', 3
            assert sorted((width, height)) == [1, 2]
        elif kind in ('vault', 'safecoinchamber'):
            assert vault is None
            stages = actor.get('stages')
            phases = [{'color': {'blue': 5, 'green': 1, 'red': 2, 'yellow': 4}[stage['color']], 'count': stage['count']}
                      for stage in stages] if stages else [{'color': 1, 'count': 15}, {'color': 2, 'count': 12}, {'color': 4, 'count': 8}]
            payload_grid = actor.get('payloadTopDown', ['o' * width] * height)
            payload = []
            for dy, line in enumerate(payload_grid):
                assert len(line) == width
                for dx, value in enumerate(line):
                    payload_family, payload_hp = ('coin', 1) if value == 'o' else OBSTACLES[value]
                    payload.append({'x': x + dx, 'y': rows-row-dy-1, 'family': payload_family, 'hp': payload_hp})
            vault = {'x': x, 'y': rows-row-height, 'width': width, 'height': height, 'phases': phases, 'payload': payload}
            family, hp = 'referencevault', phases[0]['count']
        else:
            raise ValueError(f"L{layout['level']}: actor {actor['type']} needs implemented and verified rules")
        footprint = {(cx, cy) for cy in range(row, row + height) for cx in range(x, x + width)}
        assert not footprint & owned, (layout['level'], actor)
        assert all(0 <= cx < columns and 0 <= cy < rows and grid[cy][cx] != '#' for cx, cy in footprint), actor
        owned.update(footprint)
        obstacle = {'x': x, 'y': rows - row - height, 'family': family, 'hp': hp}
        if family == 'emerald':
            obstacle.update(horizontal=width > 1, color=actor.get('color', 1))
            if actor.get('reverse'):
                obstacle['reverse'] = True
                if width > 1:
                    obstacle['x'] = x + width - 1
                else:
                    obstacle['y'] = rows-row-1
        if family == 'syrupbottle':
            obstacle['horizontal'] = width > 1
        if family == 'referencevault':
            obstacle['color'] = vault['phases'][0]['color']
        obstacles.append(obstacle)
    for row, values in enumerate(grid):
        for x, symbol in enumerate(values):
            if symbol == "#":
                continue
            cell = {"x": x, "y": rows - row - 1}
            cells.append(cell)
            if (x, row) in owned or (x, row) in empty:
                continue
            if symbol == '!':
                assert any(power['x'] == x and power['y'] == cell['y'] for power in powers)
                continue
            if (x, row) in colors:
                tiles.append({**cell, "color": colors[x, row]})
            elif symbol in OBSTACLES:
                family, hp = OBSTACLES[symbol]
                if symbol == 'C':
                    bands = layout.get('reinforcedCrateVisualBands', 2)
                    bands = next((entry['bands'] for entry in layout.get('crateVisualBandsTopDown', [])
                                  if entry['x'] == x and entry['row'] == row), bands)
                    hp = bands + 1
                if symbol == 'F' and 'flowers' in layout['goals']:
                    hp = 2
                obstacles.append({**cell, "family": family, "hp": hp})
            else:
                raise ValueError(f"L{layout['level']} row{row} col{x}: unreviewed symbol {symbol!r}")
    goal_names = {'crates': 'crate', 'eggs': 'egg', 'armadillos': 'millcart', 'pumpkins': 'pumpkin',
                  'knights': 'ironseal', 'ghosts': 'ghost', 'flowers': 'violet', 'foliage': 'violet',
                  'swords': 'sword', 'bulbs': 'rainlight', 'lights': 'rainlight', 'crystals': 'emerald',
                  'gems': 'emerald', 'sideDevices': 'laser', 'locks': 'laser',
                  'cameras': 'camera', 'jars': 'camera', 'devices': 'camera', 'coins': 'coin',
                  'syrupBottles': 'syrupbottle', 'source': 'syrupbottle',
                  'dirt': 'floor', 'soil': 'floor', 'darkFloor': 'floor', 'purpleFloor': 'floor'}
    goals = [{'family': goal_names[key], 'count': value} for key, value in layout['goals'].items()]
    for goal in goals:
        family = goal['family']
        if family in ('floor', 'ghost'):
            continue
        roots = sum(o['family'] == ('swordrack' if family == 'sword' else 'cabinet' if family == 'rainlight' else family) for o in obstacles)
        if vault:
            roots += sum(o['family'] == family for o in vault['payload'])
        if family == 'pumpkin':
            roots += len(hidden_pumpkins)
        if family == 'egg':
            roots += layout.get('eggSupply', {}).get('additionalReserve', 0)
        assert roots * (10 if family == 'sword' else 4 if family == 'rainlight' else 1) == goal['count'], (layout['level'], family, roots, goal['count'])
    level = layout["level"]
    result = {
        "id": f"C02_L{level:03d}", "name": 'Armadillo Crossing' if level == 51 else 'Armadillo Orchard' if level == 52 else old['name'],
        "globalLevel": level, "columns": columns, "rows": rows,
        "movesProposal": layout["moves"], "difficulty": "tutorial" if level <= 52 else old["difficulty"],
        "retryOpeningStyle": "fixed", "tileSeed": old["tileSeed"],
        "retryOpeningSeeds": old["retryOpeningSeeds"], "tilePaletteVersion": 1, "activeColors": [1, 2, 4, 5],
        "chapterTwoReferenceVersion": 1, "millCartSweepVersion": 1 if any(goal['family'] == 'millcart' for goal in goals) else 0,
        "activeCells": sorted(cells, key=lambda c: (c["y"], c["x"])),
        "spawnPoints": [{"x": x, "y": max(c["y"] for c in cells if c["x"] == x)} for x in range(columns) if any(c["x"] == x for c in cells)],
        "deliveryExits": [], "initialTiles": sorted(tiles, key=lambda c: (c["y"], c["x"])), "initialPowerUps": powers,
        "anchoredCrates": True, "fallingEggs": True,
        "millCartCrateSweep": level == 51, "millCartEggSweep": level != 51 and any(goal['family'] == 'millcart' for goal in goals),
        "obstacles": sorted(obstacles, key=lambda c: (c["y"], c["x"])), "goals": goals,
    }
    if (level in (51, 52, 53, 54, 55) and old.get('turtleRollVersion') == 1
            or level >= 73 and any(goal['family'] == 'millcart' for goal in goals)):
        result['turtleRollVersion'] = 1
    if layout.get("guidedSwapTopDown"):
        if level in (51, 52):
            result["millCartOpeningSwap"] = [{"x": c["x"], "y": rows - c["row"] - 1} for c in layout["guidedSwapTopDown"]]
    if hidden_pumpkins:
        result['concealedPumpkinCells'] = hidden_pumpkins
    if vault:
        result['referenceVault'] = vault
    if layout.get('eggSupply', {}).get('additionalReserve'):
        result['referenceEggReserve'] = layout['eggSupply']['additionalReserve']
    if any(o['family'] == 'cabinet' for o in obstacles):
        result['cabinetColorVersion'] = 1
    if any(o['family'] == 'camera' for o in obstacles):
        result['cameraBindingVersion'] = 1
    if level > 73 and any(o['family'] == 'syrupbottle' for o in obstacles):
        result['timedSyrupDischarge'] = True
    if any(o['family'] == 'ghostbox' for o in obstacles):
        result['ghostReleaseLimitPerTurn'] = -1
    if any(o['family'] == 'violet' and o['hp'] > 1 for o in obstacles):
        result['flowerGrassBeds'] = True
    casing_layers = max((actor.get('casingLayers', 0) for actor in layout.get('actors', [])), default=0)
    if casing_layers:
        result['emeraldSleeveLayers'] = casing_layers
    if any(o['family'] == 'laser' for o in obstacles):
        result['laserPowerBarriers'] = True
        result['guardianSealVersion442'] = 1
        result['guardianRayDirection452'] = 1 if any(actor.get('direction') == 'right' for actor in layout.get('actors', [])) else 0
    if any(g['family'] == 'floor' for g in goals):
        floor = layout.get('floor') or {}
        soil_cells = layout.get('dirtCellsTopDown')
        soil = any(key in layout['goals'] for key in ('dirt', 'soil'))
        if soil:
            if soil_cells is None and floor.get('rows'):
                soil_cells = [{'x': x, 'row': row} for row, line in enumerate(floor['rows']) for x, value in enumerate(line) if value == '1']
            if soil_cells is None and 'Knight' in floor.get('where', ''):
                soil_cells = [{'x': x, 'row': row} for row, line in enumerate(grid) for x, value in enumerate(line) if value == 'K']
            if soil_cells is None:
                raise ValueError(f'L{level}: soil placements are unresolved')
            targets = {(c['x'], c['row']) for c in soil_cells}
            result.update(soilMode=True, soilStartsBare=True, soilClearVersion443=1)
            covered = [c for c in cells if (c['x'], rows-c['y']-1) not in targets]
        else:
            seeds = layout.get('initialClearedFloorTopDown')
            if seeds is None and floor.get('initial'):
                seeds = [{'x': x, 'row': row} for row, line in enumerate(floor['initial']) for x, value in enumerate(line) if value == '1']
            if seeds is None and any(o['family'] == 'syrupbottle' for o in obstacles) and next(g['count'] for g in goals if g['family'] == 'floor') == len(cells):
                seeds = []
            if seeds is None:
                raise ValueError(f'L{level}: initial coverage source placements are unresolved')
            covered = [{'x': c['x'], 'y': rows-c['row']-1} for c in seeds]
            result['floorTransportVersion'] = 3
        assert len(cells)-len(covered) == next(g['count'] for g in goals if g['family'] == 'floor'), level
        result['coveredFloorCells'] = covered
    return result


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("levels", nargs="+", type=int)
    parser.add_argument("--write", action="store_true")
    parser.add_argument("--continue-on-error", action="store_true")
    args = parser.parse_args()
    outcomes = []
    for level in args.levels:
        source = HERE / "Layouts" / f"Level{level:03d}.json"
        destination = DRAFTS / f"C02_L{level:03d}.json"
        old_bytes = destination.read_bytes()
        try:
            result = convert(json.loads(source.read_text(encoding="utf-8-sig")), json.loads(old_bytes))
        except (ValueError, AssertionError, KeyError) as error:
            if not args.continue_on_error:
                raise
            outcome = {"level": level, "converted": False, "error": str(error)}
            outcomes.append(outcome)
            print(json.dumps(outcome))
            continue
        if args.write:
            backup = ROOT / ".runtime/Chapter2Reference/PreviousDrafts" / destination.name
            backup.parent.mkdir(parents=True, exist_ok=True)
            if not backup.exists():
                backup.write_bytes(old_bytes)
            destination.write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        outcome = {"level": level, "converted": True, "cells": len(result["activeCells"]), "goals": result["goals"], "written": args.write}
        outcomes.append(outcome)
        print(json.dumps(outcome))
    if args.continue_on_error:
        (HERE / "ConversionStatus.json").write_text(json.dumps(outcomes, indent=2) + '\n', encoding='utf-8')


if __name__ == "__main__":
    main()
