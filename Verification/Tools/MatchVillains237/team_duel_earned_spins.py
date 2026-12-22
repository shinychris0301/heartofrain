"""At most six reviewed Team Duel PUSH presses, using existing earned gloves.

Stops when the original PUSH/round appearances disappear, including rewards.
Does not claim, purchase, navigate, chat, or infer event scores or stock debits.
"""
from pathlib import Path
import argparse, datetime as dt, hashlib, json, os, sys
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
P = ROOT / '.verification-cache/MatchVillains237/Proposals'
sys.path[:0] = [str(P), str(Path(__file__).parent), str(P/'MaintenanceToolkit')]
from maintenance_common import WindowsBackend
from stopped_continuous_controller400 import require_stopped
from bluestacks_target import BlueStacksTarget
from play_native_moves import GuardedCLI

def pin(path):
    return dict(file=path.relative_to(ROOT).as_posix(), sha256=hashlib.sha256(path.read_bytes()).hexdigest())

def gate(picture, reference):
    values = [float(np.abs(np.asarray(picture.crop(box), dtype=float)-
                           np.asarray(reference.crop(box), dtype=float)).mean())
              for box in [(342, 1225, 561, 1276), (389, 148, 508, 171)]]
    return max(values) <= 6, values

def main():
    a = argparse.ArgumentParser(description=__doc__)
    a.add_argument('--reference', type=Path, required=True)
    a.add_argument('--reference-sha256', required=True)
    a.add_argument('--known-stock', type=int, required=True)
    a.add_argument('--max-spins', type=int, default=6)
    a.add_argument('--level', type=int, choices=[553, 557, 563], default=553)
    args = a.parse_args()
    assert 1 <= args.max_spins <= 6 and args.max_spins < args.known_stock <= 45
    source = args.reference.resolve()
    assert source.is_relative_to(ROOT/'Verification/Evidence/MatchVillains237')
    assert pin(source)['sha256'] == args.reference_sha256
    reference = Image.open(source).convert('RGB')
    assert reference.size == (900, 1600)
    state = json.loads((P/'CurrentContinuation.json').read_bytes())
    assert state['current_level'] == args.level and state['active_exec_session'] is None
    require_stopped(state)
    e = state['emulator']
    epoch = ROOT/'Verification/Evidence/MatchVillains237/ADBBlueStacks'/('Boot_'+e['boot'])
    assert source.parent == epoch/'Screens'
    out = ROOT/f'Verification/Evidence/MatchVillains237/Derived/Campaign501_600/TeamDuel{args.level}'
    out = out/dt.datetime.now(dt.timezone.utc).strftime('%Y%m%dT%H%M%S_%f')
    out.mkdir(parents=True)
    result = dict(reference=pin(source),known_stock_before_review=args.known_stock,
                  maximum_transports=args.max_spins, actions=[], qualification=__doc__)
    def save():
        (out/'Result.json').write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')
    os.environ.update(MV237_LOCAL_METADATA='1',MV237_DIRECT_NATIVE_PNG='1',MV237_NATIVE_RGBA='1')
    t = BlueStacksTarget(e['serial'],e['pid'],r'C:\Program Files\BlueStacks_polar\HD-Player.exe',
                        e['filetime'],e['boot'],ROOT/'Verification/Evidence/MatchVillains237/Setup/ADBBlueStacksPrivateAuthHold.json')
    c = GuardedCLI(t,ROOT/'.verification-cache/MatchVillains237/IsolatedADB/mv237-adb.exe',server_port=5047)
    save()
    for i in range(args.max_spins):
        current = json.loads((P/'CurrentContinuation.json').read_bytes())
        assert current == state, 'Research target/controller changed'
        c.rotate_before_action('TeamDuel_EarnedOnly')
        before = c.capture(f'TeamDuel_EarnedOnly_{i+1}_Review')
        allowed, distances = gate(Image.open(before).convert('RGB'),reference)
        if not allowed:
            result.update(stop='PUSH or round differs; no further input',last_frame=pin(before),distances=distances)
            save(); break
        row = dict(index=i+1,before=pin(before),distances=distances)
        result['actions'].append(row); save()
        transport = c.call(['swipe',450,1268,450,1268,80,'--label',f'TeamDuel_EarnedOnly_{i+1}_PUSH','--wait','3'])
        row['transport']=transport; save()
        frame=Path(transport['file'])
        allowed, distances = gate(Image.open(frame).convert('RGB'),reference)
        print(json.dumps(dict(index=i+1,file=str(frame),same_PUSH=allowed)),flush=True)
        if not allowed:
            result.update(stop='Presentation changed after input; manual review required',last_frame=pin(frame),distances=distances)
            save(); break
    else:
        result['stop']='Bounded earned-glove transport budget reached';save()
    print(json.dumps(dict(result=str(out/'Result.json'),transports=len(result['actions']))),flush=True)

if __name__ == '__main__':
    main()
