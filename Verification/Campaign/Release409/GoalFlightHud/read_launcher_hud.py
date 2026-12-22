"""Classify every archived Android frame's level 250 Launcher goal using verified build 408 examples."""
import argparse
import hashlib
import json
import subprocess
from pathlib import Path
import numpy as np

BOX=(199,110,226,131)
TEMPLATES={
    'L250-Gameplay.mp4':{
        '1':[0,5.75,11.450600,16.769,17.42,18.369800],
        'check':[18.486589,18.572256,22.102622,24.253644,33.2],
        '-1':[19.543533,20.272,20.75,21.5,21.835500,22.067567]},
    'L250-LastObjective.mp4':{'check':[0,1.391611,4.244056,5.394767,7.194344]},
}
REFERENCE_HASH={'L250-Gameplay.mp4':'4af4b22c86f489b05c958379d553d08bc9a33d6ad3e35736e8f3e8551022d2c3',
                'L250-LastObjective.mp4':'f6a5eea5c4a06478d3160267baed5c304b6be6056f8c250b070f4d72d29d1487'}
def digest(file):
    with file.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def decode(file):
    metadata=json.loads(subprocess.check_output(['ffprobe','-v','error','-select_streams','v:0','-show_entries','stream=width,height:packet=pts_time','-of','json',str(file)]))
    assert (metadata['streams'][0]['width'],metadata['streams'][0]['height'])==(540,960)
    pts=np.array(sorted(float(r['pts_time']) for r in metadata['packets']))
    x,y,X,Y=BOX;w,h=X-x,Y-y
    cmd=['ffmpeg','-hide_banner','-loglevel','error','-threads','1','-i',str(file),'-map','0:v:0','-an','-sn','-filter_threads','1','-vf',f'crop={w}:{h}:{x}:{y}:exact=1','-fps_mode','passthrough','-enc_time_base','demux','-pix_fmt','rgb24','-f','rawvideo','-']
    raw=subprocess.check_output(cmd)
    if len(raw)!=len(pts)*w*h*3:raise ValueError('Decoded frame count differs from PTS count.')
    return pts,np.frombuffer(raw,np.uint8).reshape((len(pts),h,w,3))
def glyph(frame):
    rgb=frame.astype(np.int16);intensity=rgb.mean(axis=2)
    return np.concatenate([(intensity<124).ravel(),((intensity>215)&(rgb.max(2)-rgb.min(2)<30)).ravel()])
def training(directory):
    keys=[];examples=[]
    for name,value in TEMPLATES.items():
        source=directory/name
        if digest(source)!=REFERENCE_HASH[name]:raise ValueError('Golden Heart 408 control film changed.')
        pts,frames=decode(source)
        for label,times in value.items():
            for t in times:
                keys.append(label);examples.append(glyph(frames[np.abs(pts-t).argmin()]))
    return np.array(keys),np.stack(examples)
def analyze(file,keys,examples):
    pts,frames=decode(file);runs=[]
    for t,frame in zip(pts,frames,strict=True):
        scores=np.mean(examples!=glyph(frame),axis=1);i=scores.argmin();label=keys[i]
        if scores[i]>=.12 or min(scores[keys!=label])-scores[i]<.009:label='unclassified'
        if runs and runs[-1]['value']==label:runs[-1].update(lastPts=round(float(t),6),frames=runs[-1]['frames']+1)
        else:runs.append({'value':label,'firstPts':round(float(t),6),'lastPts':round(float(t),6),'frames':1})
    return {'sha256':digest(file),'firstPts':float(pts[0]),'lastPts':float(pts[-1]),'totalFrames':len(pts),'runs':runs}
if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('signed_408_directory',type=Path);parser.add_argument('candidate_directory',type=Path);parser.add_argument('result',type=Path);args=parser.parse_args()
    receipt=json.loads((args.candidate_directory/'L250.json').read_bytes())
    if receipt['level']!=250 or receipt['status']!='Won':raise ValueError('Expected saved signed level 250 clear.')
    keys,examples=training(args.signed_408_directory)
    result={'level':250,'releaseCode':receipt['releaseCode'],'apkSha256':receipt['apkSha256'],'seed':receipt['seed'],'nativeModelPlanSHA256':receipt['nativeModelPlanSHA256'],'sourcePixelBox':BOX,'method':'Per-frame outlined numeral and check stroke comparison against verified 408 frames. Unclassified covers flying sprites, transition frames and absent HUD.','clips':{}}
    for key in ('motion','lastObjectiveMotion'):
        name=receipt[key]['file'];result['clips'][name]=analyze(args.candidate_directory/name,keys,examples)
    args.result.write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')