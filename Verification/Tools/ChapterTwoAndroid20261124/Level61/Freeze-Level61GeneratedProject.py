"""Freeze/check exact exported Level 61 Gradle inputs; exclude regenerable build/cache outputs."""
import hashlib,json,os,re,sys
from pathlib import Path
operation,raw_project,raw_output=sys.argv[1:]
project=Path(raw_project).resolve();output=Path(raw_output).resolve()
assert re.fullmatch(r'E:\\HOTR_BuildTemp\\ChapterTwo20261123\\Build061[A-Za-z0-9]+\\GeneratedGradle',str(project),re.I), 'Unexpected Level 61 generated project'
assert project.is_dir() and not project.is_junction() and not project.is_symlink()
assert output.drive.lower()=='e:'
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
if operation=='capture':
 assert not output.exists(), 'Never overwrite a frozen input epoch'
 rows=[]
 for folder,dirs,files in os.walk(project,followlinks=False):
  dirs[:]=[n for n in dirs if n not in ('build','.gradle','.cxx')]
  assert not any(Path(folder,n).is_symlink() or Path(folder,n).is_junction() for n in dirs)
  for name in files:
   p=Path(folder,name);assert not p.is_symlink();rows.append({'path':p.relative_to(project).as_posix(),'bytes':p.stat().st_size,'sha256':sha(p)})
 output.write_text(json.dumps({'status':'FROZEN_LEVEL61_EXPORTED_GRADLE_INPUTS','scope':'Generated inputs only; no APK/device claim. build/.gradle/.cxx outputs excluded.','project':str(project),'files':rows},indent=2)+'\n',encoding='utf-8')
else:
 assert operation=='verify';frozen=json.loads(output.read_text());assert frozen['project']==str(project);rows=frozen['files'];assert all(sha(project/r['path'])==r['sha256'] for r in rows)
print(json.dumps({'status':'PASS_LEVEL61_GENERATED_INPUT_HASHES','operation':operation,'files':len(rows),'bytes':sum(r['bytes'] for r in rows)}))
