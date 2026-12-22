"""Read signed Golden Heart Android clips offline at their original presentation timestamps."""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess

import numpy as np
from PIL import Image

SIZE = (450, 800)
HUD = (29, 75, 95, 109)


def digest(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def crop(array, box):
    left, top, right, bottom = box
    return array[top:bottom, left:right]


def digital_mask(frame):
    sample = crop(frame, HUD).astype(np.int16)
    level = min(1.0, np.percentile(sample[:, :, 0], 70) / 225)
    red, green, blue = sample.transpose((2, 0, 1))
    return (red < 108 * level) & (green < 110 * level) & (blue < 130 * level) & (blue > red - 9)


def overlap(mask, target):
    return float((mask & target).sum() / max(1, (mask | target).sum()))


def correlation(frame, target, box):
    lhs = crop(frame, box).astype(float).flatten()
    rhs = crop(target, box).astype(float).flatten()
    lhs -= lhs.mean()
    rhs -= rhs.mean()
    return float(np.dot(lhs, rhs) / max(1, np.linalg.norm(lhs) * np.linalg.norm(rhs)))


def stable(seconds, values, sought, hold=0.075):
    """Time of first matching frame once subsequent frames confirm the same observation."""
    since = None
    for ts, value in zip(seconds, values, strict=True):
        if value != sought:
            since = None
        elif since is None:
            since = ts
        elif ts - since >= hold:
            return round(since, 4)
    return None


def analyze(directory, level):
    prefix = f'L{level}'
    receipt_path = directory / (prefix + '.json')
    receipt = json.loads(receipt_path.read_bytes())
    assert receipt['level'] == level and receipt['firstTouch']['movesAfter'] == receipt['firstTouch']['movesBefore'] - 1
    clip = directory / receipt['motion']
    def image(field):
        return np.asarray(Image.open(directory / receipt[field]).convert('RGB').resize(SIZE, Image.Resampling.BOX))
    opening, middle, settled = image('opening'), image('afterFirst'), image('settled')
    templates = [digital_mask(frame) for frame in (opening, middle, settled)]
    meta = subprocess.check_output(['ffprobe','-v','error','-select_streams','v:0','-show_entries','frame=best_effort_timestamp_time','-of','json',str(clip)])
    raw_times = [float(f['best_effort_timestamp_time']) for f in json.loads(meta)['frames']]
    times = [ts-raw_times[0] for ts in raw_times]
    assert all(t1 < t2 for t1,t2 in zip(times,times[1:]))
    decoder = subprocess.Popen(['ffmpeg','-hide_banner','-loglevel','error','-threads','1','-i',str(clip),'-map','0:v:0','-fps_mode','passthrough','-enc_time_base','1:1000000','-vf','scale=450:800','-pix_fmt','rgb24','-f','rawvideo','-'], stdout=subprocess.PIPE)
    hud, plates, flowers, power = [], [], [], []
    try:
        peak = int(np.prod(SIZE))*3
        for _ in times:
            data = decoder.stdout.read(peak)
            if len(data) != peak:
                raise ValueError(f'Incomplete decoded frame in {clip.name}')
            frame = np.frombuffer(data, np.uint8).reshape((SIZE[1], SIZE[0],3))
            mask = digital_mask(frame)
            source = overlap(mask, templates[0])
            after = max(overlap(mask, target) for target in templates[1:])
            hud.append(('opening' if source > after else 'after') if max(source,after) > .52 and abs(source-after) > .045 else 'uncertain')
            if level == 235:
                row_matches = []
                for y in range(2, 11):
                    ypos = round((825 - (y-5)*93.18)/2)
                    box = (68,ypos-17,102,ypos+17)
                    delta = np.abs(crop(frame,box).astype(np.int16) - crop(settled,box)).mean()
                    row_matches.append(bool(delta < 23))
                plates.append(row_matches)
            if level == 231:
                box = (207,418,243,454)
                new = correlation(frame, settled, box)
                old = correlation(frame, opening, box)
                flowers.append('closed' if new > .8 and new-old > .12 else 'other')
                neighbor = (254,417,291,454)
                power_score = correlation(frame, middle, neighbor)
                different = max(correlation(frame, r, neighbor) for r in (opening, settled))
                power.append('generated' if power_score > .65 and power_score-different > .08 else 'other')
        assert decoder.stdout.read(1)==b''
    finally:
        decoder.stdout.close()
        code = decoder.wait()
        if code:
            raise RuntimeError(f'ffmpeg exited {code} for {clip.name}')
    assert times and stable(times, hud, 'opening') is not None
    changed = stable(times, hud, 'after')
    assert changed is not None, f'No confirmed move counter transition in {clip.name}'
    result = {'source':clip.name,'sourceSha256':digest(clip),'receipt':receipt_path.name,'apkSha256':receipt['apkSha256'],'versionCode':receipt['versionCode'],'decodedFrames':len(times),'clipPtsSpanSeconds':round(times[-1],4),'medianEncodedFrameGapSeconds':round(float(np.median(np.diff(times))),4),'longestEncodedFrameGapSeconds':round(float(max(np.diff(times))),4),'movesBefore':receipt['firstTouch']['movesBefore'],'movesAfter':receipt['firstTouch']['movesAfter'],'firstStableAfterHudPts':changed,'uncertainHudFrames':hud.count('uncertain'),'goal':receipt['configuredGoals']}
    if plates:
        origins = {str(y):stable(times, [sample[y-2] for sample in plates], True) for y in range(2,11)}
        all_visible = stable(times, [all(sample) for sample in plates], True)
        result['briarPlate']={'column':1,'firstStableMatchToSettledThornsByRow':origins,'allNineSettledAppearancesVisiblePts':all_visible,'comparison':'Each result is the first 75 ms run matching the fully raised signed tile. The first rising thorn can appear earlier.'}
    if flowers:
        result['snapBloom']={'neighborPowerAppearancePts':stable(times,power,'generated'),'flowerClosedAppearancePts':stable(times,flowers,'closed'),'heldFlowerCell':[4,4],'neighborPowerCell':[5,4],'comparison':'A normalized RGB correlation compares the same cell in the signed open, newly formed power and closed-flower screenshots. These are first stable screen appearances.'}
    return result


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('directory',type=Path,help='Directory holding original MP4, opening, after-first, settled and signed touch receipts')
    parser.add_argument('output',type=Path)
    parser.add_argument('levels',type=int,nargs='+')
    args=parser.parse_args()
    result={'analysis':'Original Android screen recording PTS in seconds from the first encoded frame. Times include the interval before the touch. Decoder timestamps do not measure display refresh rate or Unity step time.','levels':{str(n):analyze(args.directory,n) for n in args.levels}}
    args.output.write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')

if __name__=='__main__':
    main()
