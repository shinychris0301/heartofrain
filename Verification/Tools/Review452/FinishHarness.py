from pathlib import Path
ROOT=Path(__file__).resolve().parents[3];T=Path(__file__).parent
p=T/'FourTileDeviceReview452.cs';s=p.read_text(encoding='utf-8-sig').replace('soilVisual443','soil443').replace(r'\u0452',r'\u0447').replace('dense beds and Guardian Seals','reinforced crates and Guardian Seals')
a=s.index('   var soil=(ConnectedSoil443)',s.index('  void LateUpdate'));b=s.index('\n  }',a)
prior=(ROOT/'Verification/Tools/Review451/FourTileDeviceReview451.cs').read_text(encoding='utf-8-sig');line=next(l for l in prior.splitlines() if l.startswith('   var soil=(ConnectedSoil443)'))
s=s[:a]+line+s[b:];p.write_text(s,encoding='utf-8')
p=T/'CollectDevice.ps1';s=p.read_text(encoding='utf-8-sig').replace('authored TNT tap','first ordinary swipe').replace('startingPowers=4','startingPowers=0').replace('level40Started=$false','level41Started=$false').replace('mixed covered pillars,shared spirits,protected soil','fixed crates,rightward seals,protected soil');p.write_text(s,encoding='utf-8')
p=T/'InstallAuto.ps1';s=p.read_text(encoding='utf-8-sig').replace('pillar/spirit/soil','crate/seal/soil');p.write_text(s,encoding='utf-8')
