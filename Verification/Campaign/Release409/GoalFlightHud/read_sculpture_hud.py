"""Re-read the level 249 sculpture HUD from archived 540 x 960 Android films."""
import argparse
import hashlib
import json
import subprocess
from pathlib import Path

import numpy as np


BOX = (330, 106, 374, 143)
TEMPLATES = {
    'L249-Gameplay.mp4': [(3.039,6), (8.307,6), (27.581,5), (29.996,5), (39.598,4), (60.172,3)],
    'L249-LastObjective.mp4': [(.392,3), (5.293,2), (5.596,1), (12.761,1), (13.394,0),
        (13.730,0), (13.894,-2), (14.194,-2), (14.410,-3), (15.477,-3)],
}


def original_pts(clip):
    raw = subprocess.check_output(['ffprobe', '-v', 'error', '-select_streams', 'v:0',
        '-show_entries', 'stream=width,height:packet=pts_time', '-of', 'json', str(clip)])
    data = json.loads(raw)
    if (data['streams'][0]['width'], data['streams'][0]['height']) != (540,960):
        raise ValueError(f'Unexpected recording size for {clip.name}.')
    return np.array(sorted(float(f['pts_time']) for f in data['packets']))


def frames(clip, pts):
    x, y, right, bottom = BOX
    width, height = right-x, bottom-y
    proc = subprocess.Popen(['ffmpeg', '-v', 'error', '-threads', '1', '-i', str(clip),
        '-vf', f'crop={width}:{height}:{x}:{y}:exact=1', '-fps_mode', 'passthrough',
        '-enc_time_base', 'demux', '-filter_threads', '1', '-pix_fmt', 'rgb24', '-f', 'rawvideo', '-'],
        stdout=subprocess.PIPE)
    with proc.stdout as pipe:
        for timestamp in pts:
            data = pipe.read(width*height*3)
            if len(data) != width*height*3:
                raise ValueError(f'Incomplete frame at {timestamp}.')
            yield np.frombuffer(data, np.uint8).reshape((height,width,3))
        if pipe.read(1):
            raise ValueError('More decoded frames than timestamps.')
    if proc.wait():
        raise ValueError('ffmpeg failed.')


def stroke(frame):
    # Read the numeral and any leading minus. The two masks identify its outline and white fill.
    rgb = frame[8:31, 1:35].astype(np.float32)
    intensity = rgb.mean(axis=2)
    return np.concatenate([(intensity<124).flatten(),
        ((intensity>215) & (rgb.max(2)-rgb.min(2)<23)).flatten()]).astype(np.float32)


def digest(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def training(directory):
    signatures, labels = [], []
    for name, examples in TEMPLATES.items():
        clip = directory/name
        pts = original_pts(clip)
        selected = {int(np.abs(pts-t).argmin()): label for t,label in examples}
        for i, frame in enumerate(frames(clip,pts)):
            if i in selected:
                signatures.append(stroke(frame))
                labels.append(selected[i])
    return np.stack(signatures), np.array(labels)


def read(clip, signatures, labels):
    pts = original_pts(clip)
    runs = []
    unknown = 0
    for timestamp, frame in zip(pts, frames(clip,pts), strict=True):
        error = np.mean(np.abs(signatures-stroke(frame)),axis=1)
        i = int(error.argmin())
        label = int(labels[i])
        margin = error[labels != label].min()-error[i]
        if error[i] >= .13 or margin <= .004:
            label = None
            unknown += 1
        if runs and runs[-1]['value'] == label:
            runs[-1]['lastPts'] = float(timestamp)
            runs[-1]['frames'] += 1
        else:
            runs.append(dict(value=label,firstPts=float(timestamp),lastPts=float(timestamp),frames=1))
    return dict(sha256=digest(clip), decodedFrames=len(pts), unknownFrames=unknown, runs=runs)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('signed_408_directory', type=Path)
    parser.add_argument('candidate_directory', type=Path)
    parser.add_argument('result', type=Path)
    args = parser.parse_args()
    receipt = json.loads((args.candidate_directory/'L249.json').read_bytes())
    if receipt['level'] != 249 or receipt['status'] != 'Won':
        raise ValueError('The signed level 249 receipt is incomplete.')
    template_audit = json.loads((Path(__file__).resolve().parents[2] /
        'Release408/Features/Chapter5/Timing/SignedGardenEvents.json').read_bytes())['levels']['249']['clips']
    if any(digest(args.signed_408_directory/name) != template_audit[name]['sha256'] for name in TEMPLATES):
        raise ValueError('The original manually read signed HUD templates changed.')
    signatures, labels = training(args.signed_408_directory)
    result = dict(level=249, versionCode=receipt['releaseCode'], apkSha256=receipt['apkSha256'],
        seed=receipt['seed'], nativeModelPlanSha256=receipt['nativeModelPlanSHA256'], sourcePixelBox=BOX,
        zero='Visible completion check', unknown='Low-confidence glyph or HUD off screen',
        clips={})
    for field in ('motion','lastObjectiveMotion'):
        filename = receipt[field]['file']
        result['clips'][filename] = read(args.candidate_directory/filename, signatures, labels)
    args.result.write_text(json.dumps(result, indent=2)+'\n', encoding='utf-8')
