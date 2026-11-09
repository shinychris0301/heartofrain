"""Read-only screenshot heuristics for ordinary Match Villains gem swaps.

Only reads the supplied image. No game files, device/window APIs or inputs.
Coordinates are image pixels; rows/columns are zero-based from the top left.
Shape labels describe visible arrangements, not verified power-up recipes.
"""
from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path

import numpy as np
from PIL import Image


GEMS = frozenset("BRGY")
CRATE_APPEARANCES = frozenset(("C","A"))
HUES = {"B": (197, 239), "R": (347, 15), "G": (98, 139),
        "Y": (38, 57), "C": (16, 35)}
MIN_AREA = {"B": .58, "R": .45, "G": .52, "Y": .42, "C": .82}
EXPECTED_AREA = {"B": .88, "R": .69, "G": .76, "Y": .67, "C": .98}


def planning_avoidance(cell_values, rectangle_values, reference, geometry, image_size):
    """Explicit reviewed planning blockers, not board-mask or obstacle rules."""
    if not cell_values and not rectangle_values:
        if reference:
            raise ValueError("--avoid-reference requires --avoid-cell or --avoid-rect")
        return set(), None
    if reference is None or not reference.is_file():
        raise ValueError("Planning avoidance requires an existing --avoid-reference PNG")
    avoided,rectangles=set(),[]
    try:
        for value in cell_values:
            r,c=map(int,value.split(","))
            if not (0<=r<geometry["rows"] and 0<=c<geometry["cols"]):
                raise ValueError()
            avoided.add((r,c))
        for value in rectangle_values:
            r0,c0,r1,c1=map(int,value.split(","))
            if not (0<=r0<=r1<geometry["rows"] and 0<=c0<=c1<geometry["cols"]):
                raise ValueError()
            rectangles.append([r0,c0,r1,c1])
            avoided.update((r,c) for r in range(r0,r1+1) for c in range(c0,c1+1))
    except ValueError:
        raise ValueError("Avoidance requires in-range zero-based ROW,COL or inclusive R0,C0,R1,C1") from None
    if len(avoided)>=geometry["rows"]*geometry["cols"]:
        raise ValueError("Planning avoidance must retain cells for guidance")
    try:
        with Image.open(reference) as image:
            if image.format!="PNG" or image.size!=tuple(image_size):
                raise ValueError("Avoidance reference must be a PNG matching expected image dimensions")
    except OSError:
        raise ValueError("Avoidance reference is not a readable PNG") from None
    evidence=dict(path=str(reference.resolve()),sha256=hashlib.sha256(reference.read_bytes()).hexdigest(),
                  image_size=list(image_size),avoided_cells=[list(cell) for cell in sorted(avoided)],
                  inclusive_rectangles=rectangles,
                  qualification="Explicit temporary planning avoidance X; not outside-board mask, obstacle identity, health or removal prediction")
    return avoided,evidence


def classify(image: np.ndarray, x: float, y: float, radius: int) -> dict:
    cx, cy = round(x), round(y)
    if cx-radius < 0 or cy-radius < 0 or cx+radius >= image.shape[1] or cy+radius >= image.shape[0]:
        return dict(symbol="?", confidence=0.0, reason="patch_outside_image")
    patch = image[cy-radius:cy+radius+1, cx-radius:cx+radius+1]
    hue, sat, value = patch[..., 0] * (360.0 / 255), patch[..., 1] / 255.0, patch[..., 2] / 255.0
    chromatic = (sat >= .43) & (value >= .055)
    yy, xx = np.ogrid[-radius:radius+1, -radius:radius+1]
    core = (abs(xx) <= max(4, round(radius*.55))) & (abs(yy) <= max(4, round(radius*.55)))
    masks = {}
    for symbol, (lo, hi) in HUES.items():
        hmask = ((hue >= lo) & (hue <= hi)) if lo < hi else ((hue >= lo) | (hue <= hi))
        masks[symbol] = chromatic & hmask
    areas = {k: float(v.mean()) for k, v in masks.items()}
    # Level 3 retained screenshot: an orange wooden body with a pale upper
    # strap and two desaturated rivets. This labels appearance only; durability
    # and damage/removal transitions have not been established by this feature.
    silver=(sat < .35) & (value > .35)
    top_end=max(1,round((2*radius+1)*.40))
    left=silver[:top_end,:max(1,round((2*radius+1)*.34))]
    right=silver[:top_end,round((2*radius+1)*.66):]
    bottom_orange=float(masks["C"][radius:].mean())
    top_silver=float(silver[:top_end].mean())
    brightness=float(np.median(value[core]))
    if (.72 <= areas["C"] <= .86 and bottom_orange >= .88 and
            .055 <= top_silver <= .15 and float(left.mean()) >= .065 and float(right.mean()) >= .065):
        return dict(symbol="A",confidence=.94 if brightness >= .24 else .76,
                    reason="visually_strapped_crate_candidate",durability="unknown",dim=brightness < .24,
                    color_area=round(areas["C"],3),brightness=round(brightness,3),
                    appearance_features=dict(bottom_orange=round(bottom_orange,3),
                                             top_silver=round(top_silver,3),
                                             left_rivet=round(float(left.mean()),3),
                                             right_rivet=round(float(right.mean()),3)))
    symbol = max(areas, key=areas.get)
    area = areas[symbol]
    core_fraction = float(masks[symbol][core].mean())
    brightness = float(np.median(value[core]))
    others = max(v for k, v in areas.items() if k != symbol)
    # Ordinary yellow crown shading includes orange; other strong competing
    # hues usually indicate an overlay, power, unusual obstacle or transition.
    other_limit = .26 if symbol == "Y" else .18
    if area < MIN_AREA[symbol] or core_fraction < .62 or others > other_limit:
        return dict(symbol="?", confidence=0.0, reason="unrecognized_or_occluded",
                    strongest_color=symbol, color_area=round(area, 3),
                    competing_area=round(others, 3), brightness=round(brightness, 3))
    coords = np.argwhere(masks[symbol])
    centroid = np.abs(coords.mean(axis=0) - radius).max() / radius
    if centroid > .24:
        return dict(symbol="?", confidence=0.0, reason="off_center_color_or_occlusion")
    quality = min(1.0, area / EXPECTED_AREA[symbol])
    confidence = .45 + .32*quality + .20*core_fraction - .12*centroid
    dim = brightness < .24
    if dim:
        confidence -= .16
    if area < EXPECTED_AREA[symbol]*.85:
        confidence -= .10
    return dict(symbol=symbol, confidence=round(max(0, min(.98, confidence)), 3),
                reason="orange_crate_candidate" if symbol == "C" else "ordinary_color_shape_candidate",
                dim=dim, color_area=round(area, 3), brightness=round(brightness, 3))


def arrangements(board: list[list[str]]) -> list[dict]:
    rows, cols = len(board), len(board[0])
    patterns = []
    for r in range(rows):
        c = 0
        while c < cols:
            end = c+1
            while end < cols and board[r][end] == board[r][c]:
                end += 1
            if board[r][c] in GEMS and end-c >= 3:
                patterns.append(dict(color=board[r][c], axis="H", cells={(r,k) for k in range(c,end)}))
            c = end
    for c in range(cols):
        r = 0
        while r < rows:
            end = r+1
            while end < rows and board[end][c] == board[r][c]:
                end += 1
            if board[r][c] in GEMS and end-r >= 3:
                patterns.append(dict(color=board[r][c], axis="V", cells={(k,c) for k in range(r,end)}))
            r = end
    for r in range(rows-1):
        for c in range(cols-1):
            cells = {(r,c),(r+1,c),(r,c+1),(r+1,c+1)}
            if board[r][c] in GEMS and all(board[y][x] == board[r][c] for y,x in cells):
                patterns.append(dict(color=board[r][c], axis="S", cells=cells))
    return patterns


def match_groups(patterns: list[dict]) -> list[dict]:
    groups = []
    for pattern in patterns:
        connected = [g for g in groups if g["color"] == pattern["color"] and g["cells"] & pattern["cells"]]
        group = dict(color=pattern["color"], cells=set(pattern["cells"]), patterns=[pattern])
        for old in connected:
            group["cells"] |= old["cells"]
            group["patterns"] += old["patterns"]
            groups.remove(old)
        groups.append(group)
    for group in groups:
        shapes = set()
        for p in group["patterns"]:
            if p["axis"] == "S":
                shapes.add("square")
            else:
                shapes.add(f"{p['axis']}{len(p['cells'])}")
        for a in group["patterns"]:
            for b in group["patterns"]:
                if a["axis"] != "H" or b["axis"] != "V" or not a["cells"] & b["cells"]:
                    continue
                shared = next(iter(a["cells"] & b["cells"]))
                a_end = shared in (min(a["cells"]), max(a["cells"]))
                b_end = shared in (min(b["cells"]), max(b["cells"]))
                shapes.add("L" if a_end and b_end else "T" if a_end or b_end else "cross")
        group["shapes"] = sorted(shapes)
    return groups


def candidates(board: list[list[str]], confidence: list[list[float]], geometry: dict) -> list[dict]:
    rows, cols = len(board), len(board[0])
    avoided={tuple(cell) for cell in geometry.get("avoided_cells",[])}
    if avoided:
        board=[["X" if (r,c) in avoided else value for c,value in enumerate(row)]
               for r,row in enumerate(board)]
    result = []
    for r in range(rows):
        for c in range(cols):
            if board[r][c] not in GEMS:
                continue
            for nr,nc in ((r,c+1),(r+1,c)):
                if nr >= rows or nc >= cols or board[nr][nc] not in GEMS or board[nr][nc] == board[r][c]:
                    continue
                swapped = [row[:] for row in board]
                swapped[r][c],swapped[nr][nc] = swapped[nr][nc],swapped[r][c]
                groups = [g for g in match_groups(arrangements(swapped)) if {(r,c),(nr,nc)} & g["cells"]]
                if not groups:
                    continue
                cells = set().union(*(g["cells"] for g in groups))
                nearby_crates = {(y+dy,x+dx) for y,x in cells for dy,dx in ((-1,0),(1,0),(0,-1),(0,1))
                                 if 0 <= y+dy < rows and 0 <= x+dx < cols and board[y+dy][x+dx] in CRATE_APPEARANCES}
                shapes = set().union(*(set(g["shapes"]) for g in groups))
                # Ranking is a transparent planning heuristic, not a claim about
                # the app's actual damage, score, recipe priority or future RNG.
                bonus = max([0] + [20 if s.startswith(("H5","V5","H6","V6","H7","V7","H8","V8","H9","V9"))
                                    else 12 if s in ("T","L","cross") else 8 if s == "square"
                                    else 6 if s in ("H4","V4") else 0 for s in shapes])
                relevant = cells | {(r,c),(nr,nc)} | nearby_crates
                conf = min(confidence[y][x] for y,x in relevant)
                def pixel(y,x):
                    return [round(geometry["x0"]+x*geometry["dx"]), round(geometry["y0"]+y*geometry["dy"])]
                result.append(dict(from_cell=[r,c], to_cell=[nr,nc], from_pixel=pixel(r,c), to_pixel=pixel(nr,nc),
                                   swap_colors=[board[r][c],board[nr][nc]], shapes=sorted(shapes),
                                   matched_cells=[list(p) for p in sorted(cells)],
                                   adjacent_crate_cells=[list(p) for p in sorted(nearby_crates)],
                                   adjacent_crate_appearances=[dict(cell=[y,x],appearance=board[y][x]) for y,x in sorted(nearby_crates)],
                                   contact_qualification="Adjacent C/A cells are potential damage contacts; removal/durability not predicted",
                                   heuristic_score=8*len(nearby_crates)+len(cells)+bonus,
                                   confidence=round(conf,3), confidence_label="high" if conf>=.85 else "medium" if conf>=.65 else "low"))
    return sorted(result, key=lambda p:(-p["heuristic_score"],-p["confidence"],p["from_cell"],p["to_cell"]))


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("image", type=Path)
    parser.add_argument("--cols",type=int,default=9)
    parser.add_argument("--rows",type=int,default=9)
    for name,default in (("x0",106),("y0",303),("dx",52.5),("dy",52.1)):
        parser.add_argument("--"+name,type=float,default=default)
    parser.add_argument("--radius",type=int,default=21)
    parser.add_argument("--unknown",action="append",default=[],metavar="ROW,COL",help="Exclude a visually identified power/obstacle/occlusion")
    parser.add_argument("--avoid-cell",action="append",default=[],metavar="ROW,COL")
    parser.add_argument("--avoid-rect",action="append",default=[],metavar="R0,C0,R1,C1",
                        help="Inclusive reviewed temporary planning rectangle; not outside-board mask")
    parser.add_argument("--avoid-reference",type=Path,help="Required reviewed PNG for planning avoidance")
    parser.add_argument("--limit",type=int,default=12)
    parser.add_argument("--format",choices=("json","text"),default="json")
    parser.add_argument("--details",action="store_true",help="Include per-cell pixel evidence")
    parser.add_argument("--output",type=Path)
    args = parser.parse_args()
    if not 1 <= args.rows <= 30 or not 1 <= args.cols <= 30 or args.radius < 4 or args.dx <= 0 or args.dy <= 0:
        parser.error("Invalid grid geometry")
    excluded = set()
    for value in args.unknown:
        try:
            r,c = map(int,value.split(","))
            if not (0 <= r < args.rows and 0 <= c < args.cols):
                raise ValueError()
            excluded.add((r,c))
        except ValueError:
            parser.error("--unknown requires an in-range zero-based ROW,COL")
    picture = Image.open(args.image).convert("RGB")
    hsv = np.asarray(picture.convert("HSV"),dtype=np.float32)
    geometry = {k:getattr(args,k) for k in ("x0","y0","dx","dy","cols","rows","radius")}
    try:
        avoided,avoidance_reference=planning_avoidance(args.avoid_cell,args.avoid_rect,args.avoid_reference,geometry,picture.size)
    except ValueError as error:
        parser.error(str(error))
    geometry["avoided_cells"]=[list(cell) for cell in sorted(avoided)]
    geometry["avoidance_reference"]=avoidance_reference
    cells,board,confidence = [],[],[]
    for r in range(args.rows):
        row,conf = [],[]
        for c in range(args.cols):
            x,y = args.x0+c*args.dx,args.y0+r*args.dy
            cell=(dict(symbol="X",confidence=1.0,reason="reviewed_temporary_planning_avoidance") if (r,c) in avoided
                  else classify(hsv,x,y,args.radius) if (r,c) not in excluded
                  else dict(symbol="?",confidence=0.0,reason="manual_unknown_exclusion"))
            row.append(cell["symbol"]); conf.append(cell["confidence"])
            cells.append(dict(row=r,col=c,center=[round(x),round(y)],**cell))
        board.append(row);confidence.append(conf)
    moves = candidates(board,confidence,geometry)
    data = dict(image=str(args.image.resolve()),sha256=hashlib.sha256(args.image.read_bytes()).hexdigest(),
                image_size=list(picture.size),geometry=geometry,coordinate_origin="image_top_left; cells=[row,col], zero_based",
                legend={"B":"blue ordinary candidate","R":"red ordinary candidate","G":"green ordinary candidate","Y":"yellow ordinary candidate","C":"plain orange crate candidate","A":"visually strapped crate; durability unknown","?":"unknown/excluded","X":"reviewed temporary planning avoidance; not outside-board mask"},
                matrix=[" ".join(row) for row in board],confidence_matrix=confidence,
                planning_avoidance=avoidance_reference,
                unknown_cells=[[cell["row"],cell["col"]] for cell in cells if cell["symbol"]=="?"],
                candidate_count=len(moves),candidates=moves[:max(0,args.limit)],
                qualifications=["Screenshot-only heuristic; visually confirm candidates before input.",
                                "Unknown powers/obstacles/overlays are excluded; use --unknown for any visually identified object that shares an ordinary hue.",
                                "X cells are explicit reviewed planning avoidance, never a board mask or inferred obstacle health.",
                                "Shape labels are geometric; power-up recipes, cascades, RNG and actual crate damage are not predicted.",
                                "Confidence is a heuristic quality label, not a calibrated probability; tutorial dimming reduces it.",
                                "Move guidance is assisted play and is not a human difficulty sample."])
    if args.details:
        data["cells"] = cells
    if args.format == "json":
        output = json.dumps(data,indent=2)
    else:
        output = "\n".join(data["matrix"])+"\n\n"
        output += "\n".join(f"{m['from_cell']} -> {m['to_cell']} pixels {m['from_pixel']} -> {m['to_pixel']} {','.join(m['shapes'])}; crates={len(m['adjacent_crate_cells'])}; heuristic={m['heuristic_score']}; confidence={m['confidence']} ({m['confidence_label']})" for m in data["candidates"])
        output += f"\nunknown={data['unknown_cells']}; candidates={len(moves)}\nScreenshot-only suggestions; visually confirm. Assisted play, not a human difficulty sample."
        if avoidance_reference:
            output += "\nplanning_avoidance="+json.dumps(avoidance_reference)
    if args.output:
        args.output.write_text(output+"\n",encoding="utf-8")
    print(output)


if __name__ == "__main__":
    main()
