"""PRIVATE: visible brown-underlay ranking after existing native admission.

This does not classify gems, admit cells/actions, discover a mask or predict an
effect. A modal illustration may resemble floor; normal scene/HUD/source/input
guards must already accept the board. No independent authorization is supplied.
"""
from __future__ import annotations
import copy
import numpy as np

# Replaced by the offline preparation step with exact reviewed-corner medians.
POSITIVE_HSV = ((10, 170, 105), (12, 197, 97), (13, 185, 77), (14, 195, 124), (15, 203, 88), (16, 209, 90), (16, 209, 130), (16, 211, 139), (16, 211, 140), (16, 211, 144), (16, 221, 143), (16, 224, 135), (17, 199, 155), (17, 204, 136), (17, 205, 146), (17, 209, 90), (17, 210, 138), (17, 211, 140), (17, 211, 141), (17, 211, 142), (17, 211, 143), (17, 211, 147), (17, 212, 139), (17, 213, 141), (17, 214, 145), (18, 209, 90), (18, 212, 145), (18, 230, 172))
NEGATIVE_HSV = ((29, 161, 250), (164, 152, 192), (164, 153, 189), (165, 159, 169), (165, 159, 178), (168, 76, 189), (168, 89, 162), (168, 97, 145), (169, 95, 155), (169, 102, 146), (175, 72, 176), (176, 57, 213), (176, 57, 214), (176, 60, 207), (178, 173, 192), (179, 149, 206), (179, 149, 207), (180, 159, 228), (180, 163, 228), (180, 173, 207), (181, 174, 200), (222, 198, 90), (222, 199, 90), (222, 203, 93), (225, 203, 99))
PINNED_CORNER_BANK_SHA256 = 'd1a73b7569a3abc4aefe8c8d33938a88a0c065a0790687356895688b3dae4e52'
MAX_DISTANCE = .035
MIN_NEGATIVE_MARGIN = .020
_ELIGIBLE = frozenset(('B','R','G','Y','E','PH','PV','PT','PF','PL','PO'))

def corner_metrics(hsv, x, y):
    """A ranking-only3x3corner witness; returns no gem/floor-state authority."""
    patch = hsv[y-1:y+2, x-1:x+2]
    if patch.shape[:2] != (3, 3):
        return dict(accepted=False, reason='incomplete_corner')
    value = np.median(patch, axis=(0, 1)).astype(float)
    h,s,v = value
    if not (8 <= h <= 23 and 155 <= s <= 240 and 65 <= v <= 175):
        return dict(accepted=False, feature=value.tolist(), reason='outside_reviewed_brown_palette')
    scale = np.array([255., 255., 255.])
    positive = min(float(np.sqrt(np.mean(((value-np.array(p))/scale)**2))) for p in POSITIVE_HSV)
    negative = min(float(np.sqrt(np.mean(((value-np.array(p))/scale)**2))) for p in NEGATIVE_HSV)
    accepted = positive <= MAX_DISTANCE and negative-positive >= MIN_NEGATIVE_MARGIN
    return dict(accepted=bool(accepted), feature=value.tolist(), positive_distance=positive,
                negative_distance=negative, reason='reviewed_corner_distance_and_negative_margin')

def visible_soil_cells(hsv, board, geometry):
    result = set()
    offset = min(geometry['dx'], geometry['dy'])*11/30
    for r,row in enumerate(board):
        for c,symbol in enumerate(row):
            if symbol not in _ELIGIBLE:
                continue  # C/A/U/V/X/# etc never expose hidden floor through this ranker.
            x=geometry['x0']+c*geometry['dx']; y=geometry['y0']+r*geometry['dy']
            count=sum(corner_metrics(hsv,round(x+ox),round(y+oy))['accepted']
                      for ox,oy in ((-offset,-offset),(offset,-offset),(-offset,offset),(offset,offset)))
            if count >= 2:
                result.add((r,c))
    return result

def prioritize(hsv, board, geometry, moves):
    """Order the same admitted candidates by frozen visible-floor contacts."""
    soil=visible_soil_cells(hsv,board,geometry)
    if not soil:
        return moves
    active={(r,c)for r,row in enumerate(board)for c,value in enumerate(row)if value!='#'}
    rows,cols=len(board),len(board[0])
    ranked=[]
    for move in moves:
        result=copy.deepcopy(move)
        endpoints=[tuple(move['from_cell'])]+([tuple(move['to_cell'])]if'to_cell'in move else[])
        matched={tuple(x)for x in move.get('matched_cells',[])}
        area=set(matched)
        action=move.get('action','ordinary_swap')
        kinds=move.get('power_types',[])
        if action=='known_power_gem_swap' and kinds==['Orb']:
            area|={(r,c)for r,row in enumerate(board)for c,value in enumerate(row)
                   if value==move.get('from_gem_color')}
        elif action in ('known_power_tap','known_power_combo'):
            for kind,(r,c)in zip(kinds,endpoints):
                if kind=='RocketV':area|={(y,c)for y in range(rows)}
                elif kind=='RocketH':area|={(r,x)for x in range(cols)}
                elif kind=='TNT':area|={(y,x)for y in range(max(0,r-2),min(rows,r+3))
                                        for x in range(max(0,c-2),min(cols,c+3))}
                else:area.add((r,c))  # No invented remote Flyer/Lucky or Orb-combo footprint.
        contacts=area&active&soil
        direct=matched&soil
        origins=set(endpoints)&soil
        key=(len(contacts),len(direct),len(origins))
        result['native_soil_priority']=dict(
            key=list(key),visible_soil_cells=[list(x)for x in sorted(soil)],
            potential_contact_cells=[list(x)for x in sorted(contacts)],
            matched_on_visible_soil_cells=[list(x)for x in sorted(direct)],
            endpoints_on_visible_soil_cells=[list(x)for x in sorted(origins)],
            qualification='Pinned visible brown corners and frozen match/line/proximity ranking only. No hidden floor, HP, damage, clearing, cascade, combo footprint, remote flight, target, move outcome or physical durability prediction. Original candidate membership/endpoints/fields and existing admission/HUD/source/target/counter/input guards remain authoritative.')
        ranked.append(result)
    # Stable tie order is exactly the pre-existing admitted sequence.
    return sorted(ranked,key=lambda m:tuple(-x for x in m['native_soil_priority']['key']))
