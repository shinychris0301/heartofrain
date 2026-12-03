"""Resolve one exact BlueStacks Type-B device from native capability metadata."""
import re

def resolve_virtual_touch_device(listing):
    matches=[]
    for block in re.split(r'(?m)^add device \d+: ',listing)[1:]:
        path=block.splitlines()[0].strip()
        if not re.search(r'^\s*name:\s*"BlueStacks Virtual Touch"\s*$',block,re.M):continue
        if not re.fullmatch(r'/dev/input/event\d+',path):raise RuntimeError('Invalid exact virtual touch path')
        if not all(token in block for token in ('BTN_TOUCH','ABS_MT_SLOT','ABS_MT_TRACKING_ID')):
            raise RuntimeError('Exact virtual touch capabilities changed')
        for axis in ('X','Y'):
            if not re.search(r'ABS_MT_POSITION_'+axis+r'\s*:.*\bmin 0, max 32767,',block):
                raise RuntimeError('Exact virtual touch coordinate range changed')
        matches.append(path)
    if len(matches)!=1:raise RuntimeError('Unique exact BlueStacks virtual touch device unavailable')
    return matches[0]
