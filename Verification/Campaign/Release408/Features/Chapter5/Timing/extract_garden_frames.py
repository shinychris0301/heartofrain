"""Verify approved 408 event annotations and extract their five original Android frames."""
import argparse
import hashlib
import json
from pathlib import Path

from extract_reservoir_frames import original_frames, sheet


def extract(review_path, capture_dir, levels):
    review = json.loads(review_path.read_bytes())
    for level in levels:
        note = review['levels'][str(level)]
        receipt = json.loads((capture_dir / f'L{level}.json').read_bytes())
        assert receipt['seed'] == note['seed'] and receipt['apkSha256'] == note['apkSha256']
        assert receipt['nativeModelPlanSHA256'] == note['nativeModelPlanSha256']
        for clip_name, clip_note in note['clips'].items():
            path = capture_dir / clip_name
            with path.open('rb') as stream:
                digest = hashlib.file_digest(stream, 'sha256').hexdigest()
            if digest != clip_note['sha256']:
                raise ValueError(f'The original {clip_name} checksum changed.')
            records = [rec for rec in note['observations'] if rec['clip'] == clip_name]
            rows = [(rec['caption'], tuple(rec['sourcePixelBox']), rec['samplePts']) for rec in records]
            if any(len(group) != 5 for _, _, group in rows):
                raise ValueError('Each image strip uses five original timestamps.')
            sought = {s for _, _, group in rows for s in group}
            actual, timestamps = original_frames(path, sought)
            for expected, (observed, _) in actual.items():
                if abs(expected-observed) > .000001:
                    raise ValueError(f'{clip_name} has no original frame at {expected}.')
            assert len(timestamps) == clip_note['frameCount'] and timestamps[-1] == clip_note['lastPts']
            tall = any((box[3]-box[1]) > 2.3*(box[2]-box[0]) for _, box, _ in rows)
            sheet(rows, actual, review_path.parent / clip_note['sheet'], height=300 if tall else 160)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('capture_directory', type=Path)
    parser.add_argument('levels', type=int, nargs='*')
    args = parser.parse_args()
    path = Path(__file__).with_name('SignedGardenEvents.json')
    wanted = args.levels or [int(n) for n in json.loads(path.read_bytes())['levels']]
    extract(path, args.capture_directory, wanted)
