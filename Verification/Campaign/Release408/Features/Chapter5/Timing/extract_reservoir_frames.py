"""Reproduce the audited image crops from the original signed level 201 recording."""
import argparse
import hashlib
import json
import subprocess
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont


CLIP_HASH = '74a1de161bdcdae8b44874c18527ac5ca131d913067df6022a01f303514f5f72'
STAGES = [
    ('Two reservoirs break and launch closed capsules', (65, 265, 333, 560),
     [11.965, 12.000, 12.152, 12.334, 12.833]),
    ('First capsule strike opens the lid', (88, 428, 228, 506),
     [23.730, 23.859, 23.893, 24.008, 24.192]),
    ('Second strike releases individual round fish vessels', (56, 179, 259, 626),
     [25.203, 25.417, 25.617, 25.817, 26.269]),
    ('First fish strike swells the fish inside its glass', (88, 370, 171, 451),
     [66.835, 66.966, 67.015, 67.130, 67.197]),
    ('The six lower cells refill after the blocking casing breaks', (212, 551, 328, 722),
     [0.044, 1.787, 11.259, 13.989, 18.991]),
]
FISH = [
    ('Cell (1,6) before the hit, then the free fish growing in place', (84, 357, 176, 457),
     [79.076, 79.110, 79.264, 79.406, 79.625]),
    ('The free fish leaves its cell and flies toward the fish objective', (82, 64, 294, 451),
     [79.625, 79.708, 79.854, 79.986, 80.133]),
    ('The visible objective remains 17, then changes to 16 on arrival', (232, 75, 292, 143),
     [80.133, 80.165, 80.181, 80.197, 80.216]),
]
EYE_TIMES = [79.324, 79.355, 79.370, 79.388, 79.406, 79.472, 79.491, 79.555,
             79.571, 79.625, 79.654, 79.693, 79.708, 79.770]


def original_frames(clip, sought):
    fields = 'frame=best_effort_timestamp_time:stream=width,height,duration'
    probe = subprocess.check_output(['ffprobe', '-v', 'error', '-select_streams', 'v:0',
                                     '-show_entries', fields, '-of', 'json', str(clip)])
    metadata = json.loads(probe)
    timestamps = np.array([float(x['best_effort_timestamp_time']) for x in metadata['frames']])
    assert np.all(np.diff(timestamps) > 0) and timestamps[0] == 0
    width, height = (metadata['streams'][0][k] for k in ('width', 'height'))
    assert (width, height) == (540, 960)
    indexes = {s: int(np.abs(timestamps - s).argmin()) for s in sought}
    sequence = sorted(set(indexes.values()))
    select = '+'.join(f'eq(n\\,{n})' for n in sequence)
    process = subprocess.Popen(['ffmpeg', '-v', 'error', '-threads', '1', '-i', str(clip),
                                '-vf', 'select=' + select, '-fps_mode', 'passthrough',
                                '-enc_time_base', '1:1000000', '-pix_fmt', 'rgb24',
                                '-f', 'rawvideo', '-'], stdout=subprocess.PIPE)
    frames = {}
    with process.stdout as stream:
        for n in sequence:
            data = stream.read(width * height * 3)
            if len(data) != width * height * 3:
                raise ValueError(f'Cannot decode original frame {n}')
            frames[n] = Image.frombytes('RGB', (width, height), data)
        assert stream.read(1) == b''
    if process.wait():
        raise RuntimeError('ffmpeg failed')
    return {s: (float(timestamps[n]), frames[n]) for s, n in indexes.items()}, timestamps


def sheet(rows, lookup, path, height=160):
    font = ImageFont.load_default(size=17)
    label = ImageFont.load_default(size=15)
    width = 172
    out = Image.new('RGB', (5*width+24, len(rows)*(height+62)+9), '#18222c')
    draw = ImageDraw.Draw(out)
    for row, (title, box, points) in enumerate(rows):
        y = 8 + row*(height+62)
        draw.text((10, y), title, font=font, fill='white')
        for col, requested in enumerate(points):
            pts, frame = lookup[requested]
            chip = frame.crop(box)
            factor = min((width-6)/chip.width, height/chip.height)
            chip = chip.resize((round(chip.width*factor), round(chip.height*factor)),
                               Image.Resampling.LANCZOS)
            x = 10 + col*width
            out.paste(chip, (x + (width-chip.width)//2, y + 26 + (height-chip.height)//2))
            draw.text((x+4, y+height+29), f'{pts:.3f} s', fill='#d4e5e9', font=label)
    out.save(path, format='WEBP', lossless=True, method=5)


def eye_track(lookup):
    # Position is the center of the captured pupil patch in the original 540 x 960 image.
    template = np.asarray(lookup[79.625][1].crop((103, 381, 118, 395)), dtype=float)
    template -= template.mean()
    norm = np.linalg.norm(template)
    readings = []
    for s in EYE_TIMES:
        pts, image = lookup[s]
        frame = np.asarray(image)
        best = (-1, 0, 0)
        for y in range(359, 389):
            for x in range(97, 130):
                patch = frame[y:y+14, x:x+15].astype(float)
                patch -= patch.mean()
                score = np.sum(template*patch) / max(1, norm*np.linalg.norm(patch))
                if score > best[0]:
                    best = (score, x+7, y+7)
        score, x, y = best
        readings.append({'pts': pts, 'x': x, 'y': y, 'correlation': round(float(score), 5)})
    return readings


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('capture_directory', type=Path)
    parser.add_argument('output_directory', type=Path)
    args = parser.parse_args()
    receipt = json.loads((args.capture_directory / 'L201.json').read_bytes())
    clip = args.capture_directory / receipt['motion']['file']
    with clip.open('rb') as stream:
        checksum = hashlib.file_digest(stream, 'sha256').hexdigest()
    if checksum != CLIP_HASH or receipt['seed'] != 3743634158:
        raise ValueError('These spatial annotations were reviewed on a different video or seed.')
    times = {s for _, _, group in STAGES + FISH for s in group} | set(EYE_TIMES)
    frames, all_pts = original_frames(clip, times)
    dest = args.output_directory
    dest.mkdir(exist_ok=True, parents=True)
    sheet(STAGES, frames, dest / 'SignedReservoirStages.webp')
    sheet(FISH, frames, dest / 'SignedRiverFishArrival.webp')
    samples = [{'observation': title, 'sourcePixelBox': list(box),
                'samplePts': [frames[s][0] for s in group]} for title, box, group in STAGES + FISH]
    reading = {
        'versionCode': receipt['releaseCode'], 'apkSha256': receipt['apkSha256'],
        'seed': receipt['seed'], 'planSha256': receipt['nativeModelPlanSHA256'],
        'source': clip.name, 'sourceSha256': checksum, 'size': [540, 960],
        'decodedFrameCount': len(all_pts), 'lastFramePts': float(all_pts[-1]),
        'samples': samples, 'pupilPositionInNativePixels': eye_track(frames),
        'observedTimeBracketsSeconds': {
            'glassToFreeFish': [79.076178, 79.110067],
            'stationaryToThreePixelDisplacement': [79.624800, 79.654100],
            'visibleHud17To16': [80.181478, 80.197167],
            'glassReleaseToMovement': [0.514733, 0.577922],
            'movementToHudUpdate': [0.527378, 0.572367],
            'glassReleaseToHudUpdate': [1.071411, 1.120989],
        },
        'scope': {'firstHudMoves': 30, 'lastRecordedHudMoves': 6,
                  'firstHudFish': 20, 'lastRecordedHudFish': 4,
                  'winningGestureVisible': False, 'receiptInputs': len(receipt['inputs']),
                  'winningRemainingHud': receipt['remainingHUD'], 'settlement': receipt['settlement']},
    }
    (dest / 'ReservoirFullRun.json').write_text(json.dumps(reading, indent=2)+'\n', encoding='utf-8')


if __name__ == '__main__':
    main()
