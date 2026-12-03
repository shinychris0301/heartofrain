"""File-only typed56 packet checks and deterministic case merge; no native/device claim."""
import argparse, hashlib, json
from pathlib import Path

def digest(path): return hashlib.sha256(Path(path).read_bytes()).hexdigest()
def read(path): return json.loads(Path(path).read_text(encoding="utf-8-sig"))
def require(ok, why):
    if not ok: raise ValueError(why)
def fields(row, names, context): require(all(n in row for n in names.split()), f"Missing explicit {context} fields: {set(names.split())-row.keys()}")
def validate(definition, routes_path, stage_path, case_paths, manifest_path):
    level=read(definition);sha=digest(definition);manifest_sha=digest(manifest_path)
    require(level['globalLevel']==56 and level['id']=='C02_L056', 'Only current56 definition allowed')
    require(level['columns']==9 and level['rows']==11 and len(level['activeCells'])==80, 'Authored56 geometry differs')
    require(next(t['color'] for t in level['initialTiles'] if (t['x'],t['y'])==(0,8))==2, 'Recovered Heart2 source required')
    routes=read(routes_path)['runs']; seeds={level['tileSeed'],*level['retryOpeningSeeds']}
    require(len(routes)==3 and {r['seed'] for r in routes}==seeds and all(r['level']==56 and r['expectedStatus']=='Won' and r['actions'] for r in routes), 'Three exact current56 clears required')
    cases=[]
    for path in case_paths:
        packet=read(path);require(packet.get('version')==1 and packet.get('level')==56 and packet.get('definitionSHA256')==sha and isinstance(packet.get('cases'),list), 'Case bundle epoch/type mismatch')
        for c in packet['cases']:
            fields(c,'name component seed route caseType recordVideo videoRole','case')
            require(c['route']['level']==56 and c['route']['seed']==c['seed'] and c['route']['actions'], 'Exact case route/seed required')
            require(not any(o.get('family') in ('millcart','referencevault') for o in json.loads(c['definitionJson'])['obstacles']) if c['component'] else True, '56 must not acquire Turtle/Safe fixtures')
            if c['component']:
                require(hashlib.sha256(c['definitionJson'].encode()).hexdigest()==c['definitionSHA256'], 'Component exact JSON hash differs')
                component=json.loads(c['definitionJson']);require(component['activeCells']==level['activeCells'] and component['globalLevel']==56, 'Component must retain56 mask/scope')
                if c.get('initialCheckpointJson'): require(hashlib.sha256(c['initialCheckpointJson'].encode()).hexdigest()==c['initialCheckpointSHA256'], 'Exact checkpoint hash differs')
            cases.append(c)
    require(len({c['name'] for c in cases})==len(cases), 'Duplicate case identity')
    naturals=[c for c in cases if not c['component']]
    require(len(naturals)==3 and {c['seed'] for c in naturals}==seeds and all(c['route']==next(r for r in routes if r['seed']==c['seed']) for c in naturals), 'Natural case routes must equal exact main routes')
    stage=read(stage_path)
    fields(stage,'version level definitionSHA256 sourceManifestSHA256 declaredCases sources damageFacts floorFacts','stage bundle')
    require(stage['version']==1 and stage['level']==56 and stage['definitionSHA256']==sha and stage['sourceManifestSHA256']==manifest_sha, 'Stage/source definition epoch differs')
    require(set(stage['declaredCases'])=={c['name'] for c in cases} and len(stage['declaredCases'])==len(cases), 'Every current case must be declared exactly once')
    for table in ('sources','damageFacts','floorFacts'): require(isinstance(stage[table],list), f'Explicit {table} array required')
    for s in stage['sources']:
        fields(s,'fixture seed actionIndex rawStepIndex kind sourceOriginId powerKind triggerOriginId triggerTime planSHA256 beforeSHA256 afterSHA256 eventSHA256 phaseIndex phasePrefix trackStart lead holdAt holdFor clockConvention','source')
        c=next((c for c in cases if c['name']==s['fixture']),None)
        require(c is not None and c['seed']==s['seed'] and 0<=s['actionIndex']<len(c['route']['actions']) and s['rawStepIndex']>=0, 'Source case/action identity differs')
        require(s['clockConvention']=='whole_turn' and s['phaseIndex']>=0 and s['trackStart']>=s['phasePrefix']-0.0002, 'Qualified whole-turn owner required')
        require(all(len(s[k])==64 for k in ('beforeSHA256','afterSHA256','eventSHA256')), 'Exact source signature required')
        require((s['planSHA256']=='' and s['powerKind']==-1) or (len(s['planSHA256'])==64 and s['powerKind']>=0), 'Null-plan source convention differs')
    source_keys=[(s['fixture'],s['seed'],s['actionIndex'],s['rawStepIndex']) for s in stage['sources']]
    require(len(set(source_keys))==len(source_keys), 'Duplicate raw source')
    for table,ordinal,required in (
        ('damageFacts','rawDamageIndex','sourceIndex rawStepIndex rawDamageIndex rootId x y family beforeHP afterHP beforeCoverHP afterCoverHP activation localTime contactGlobal'),
        ('floorFacts','rawFloorIndex','sourceIndex rawStepIndex rawFloorIndex x y localTime contactGlobal earliestForCell')):
        keys=[]
        for f in stage[table]:
            fields(f,required,table);require(0<=f['sourceIndex']<len(stage['sources']), 'Global source index escaped')
            s=stage['sources'][f['sourceIndex']];require(f['rawStepIndex']==s['rawStepIndex'] and f[ordinal]>=0, 'Fact raw ordinal/source mismatch')
            require(f['localTime']>=0 and f['contactGlobal']>=s['trackStart']-0.0002, 'Fact source clock precedes owning start')
            if table=='damageFacts': require(f['family'] in ('emerald','violet') and f['activation'], 'Explicit full engine damage activation required')
            keys.append((f['sourceIndex'],f[ordinal]))
        require(len(set(keys))==len(keys), 'Duplicate exact raw fact')
    return {'version':1,'level':56,'definitionSHA256':sha,'cases':cases}, {
        'status':'PASS_LEVEL56_TYPED_PACKET_SCHEMA_SOURCE_CHECK','scope':'File/JSON/source-shape validation only; not Unity native preflight, renderer, device or owner acceptance.',
        'definitionSHA256':sha,'sourceManifestSHA256':manifest_sha,'routesSHA256':digest(routes_path),'stageSHA256':digest(stage_path),
        'uniqueCases':len(cases),'naturalCases':3,'componentCases':len(cases)-3,'mainActions':sum(len(r['actions']) for r in routes),
        'componentActions':sum(len(c['route']['actions']) for c in cases if c['component']),
        'sourceFacts':len(stage['sources']),'damageFacts':len(stage['damageFacts']),'emeraldFacts':sum(f['family']=='emerald' for f in stage['damageFacts']),
        'violetFacts':sum(f['family']=='violet' for f in stage['damageFacts']),'floorFacts':len(stage['floorFacts']),
        'caseInputs':[{'path':str(p),'sha256':digest(p)} for p in case_paths]}

def validate_observers(cases,receipt,stage_path,windows_path,motion_path):
    stage=read(stage_path); identities={c['name']:c for c in cases['cases']}
    if windows_path:
        w=read(windows_path)
        fields(w,'version level definitionSHA256 sourceManifestSHA256 stageCoverageSHA256 declaredCases windows','window bundle')
        require(w['version']==1 and w['level']==56 and w['definitionSHA256']==receipt['definitionSHA256'] and w['sourceManifestSHA256']==receipt['sourceManifestSHA256'] and w['stageCoverageSHA256']==digest(stage_path), 'Window source epoch differs')
        require(set(w['declaredCases'])==identities.keys() and len(w['declaredCases'])==len(identities), 'Explicit window case declarations differ')
        damage=[];floor=[];floor_actions=[]
        for x in w['windows']:
            fields(x,'fixture seed actionIndex family rootId x y beforeHP afterHP beforeCoverHP afterCoverHP damageIndices floorIndices sourceIndices sourcePhaseIndices beforePreInputAllowed requiredBefore requiredAfter beforeObservationIdle afterObservationIdle beforeObservationPhaseIndex afterObservationPhaseIndex beforeObservationPhasePrefix beforeStart beforeEnd afterObservationPhasePrefix afterClockAnchorPrefix afterStart afterEnd queueEnd transitionDoneGlobal clockConvention','window')
            c=identities.get(x['fixture']);require(c is not None and c['seed']==x['seed'] and 0<=x['actionIndex']<len(c['route']['actions']), 'Window action/case identity differs')
            require(x['clockConvention']=='whole_turn' and x['requiredBefore'] and x['requiredAfter'] and x['beforePreInputAllowed'] and not x['beforeObservationIdle'] and x['beforeObservationPhaseIndex']==0 and x['beforeStart']==0 and x['beforeEnd']>0, 'Causal same-action before window differs')
            require(x['afterObservationIdle'] and x['afterObservationPhaseIndex']==-1 and x['afterObservationPhasePrefix']==x['queueEnd'] and x['afterStart']>=max(x['queueEnd'],x['transitionDoneGlobal']) and x['afterEnd']>x['afterStart'], 'Dated same-action idle after window differs')
            for index in x['sourceIndices']:
                require(0<=index<len(stage['sources']), 'Window source ordinal escaped')
                source=stage['sources'][index];require((source['fixture'],source['seed'],source['actionIndex'])==(x['fixture'],x['seed'],x['actionIndex']), 'Window borrows another source action')
            damage+=x['damageIndices'];floor+=x['floorIndices']
            if x['family']=='floor':
                fields(x,'beforeCoveredCells afterCoveredCells beforeCoveredCount afterCoveredCount','floor-region window')
                require(len(x['beforeCoveredCells'])==x['beforeCoveredCount'] and len(x['afterCoveredCells'])==x['afterCoveredCount'], 'Explicit complete floor-cell sets differ')
                floor_actions.append((x['fixture'],x['actionIndex']))
        require(sorted(damage)==list(range(len(stage['damageFacts']))) and sorted(floor)==list(range(len(stage['floorFacts']))), 'Every individual fact must belong to exactly one aggregate window')
        require(sorted(floor_actions)==sorted((c['name'],a) for c in cases['cases'] for a in range(len(c['route']['actions']))), 'Every actual action requires one floor-region window including unchanged coverage')
        receipt.update(windowsSHA256=digest(windows_path),aggregateRenderWindows=len(w['windows']))
    if motion_path:
        m=read(motion_path);fields(m,'version level definitionSHA256 sourceManifestSHA256 stageCoverageSHA256 currentReplaysSHA256 cases','motion bundle')
        require(m['version']==1 and m['level']==56 and m['definitionSHA256']==receipt['definitionSHA256'] and m['sourceManifestSHA256']==receipt['sourceManifestSHA256'] and m['stageCoverageSHA256']==digest(stage_path) and m['currentReplaysSHA256']==receipt['routesSHA256'], 'Motion source epoch differs')
        require(len(m['cases'])==len(identities) and {c['name'] for c in m['cases']}==identities.keys(), 'Every exact case needs explicit positive/zero selected channels')
        counts={'gems':0,'powers':0,'births':0}
        for c in m['cases']:
            fields(c,'name seed component route motionSelection motionExpectations birthExpectations','motion case');expected=identities[c['name']]
            require(c['route']==expected['route'] and c['seed']==expected['seed'] and c['component']==expected['component'] and c['motionSelection']=='bounded_native_selected' and len(c['motionExpectations'])<=2 and len(c['birthExpectations'])<=1, 'Exact bounded motion route/channel scope differs')
            for birth,table in ((False,c['motionExpectations']),(True,c['birthExpectations'])):
                for e in table:
                    fields(e,'family clockConvention actionIndex rawStepIndex id color power hpBefore hpAfter fromX fromY toX toY phaseIndex phasePrefix ownerTrackStart motionLead motionHoldAt motionHoldFor motionStart motionEnd compiledLegs spawned compiledSpawned clipSpawn actualCompiledSpawnTop','dated witness')
                    require(e['spawned']==birth and e['family'] in ('gem','power') and e['clockConvention']=='whole_turn' and e['motionEnd']>e['motionStart'] and e['compiledLegs'] and 0<=e['actionIndex']<len(c['route']['actions']), 'Selected motion raw/date/family scope differs')
                    if birth: fields(e,'highestActive upperEntryBeforeOwnerId upperEntryBeforeFamily crossesMaskGap','top birth')
                    for leg in e['compiledLegs']:
                        fields(leg,'fromX fromY toX toY start end','dated leg');require(leg['end']>leg['start'], 'Positive own-leg travel interval required')
                    counts['births' if birth else 'gems' if e['family']=='gem' else 'powers']+=1
        receipt.update(motionSHA256=digest(motion_path),selectedGemMotions=counts['gems'],selectedPowerMotions=counts['powers'],selectedTopBirths=counts['births'])


def main():
    a=argparse.ArgumentParser();a.add_argument('--definition',required=True);a.add_argument('--routes',required=True);a.add_argument('--stage',required=True);a.add_argument('--cases',nargs='+',required=True);a.add_argument('--source-manifest',required=True);a.add_argument('--merged-output',required=True);a.add_argument('--receipt',required=True);a.add_argument('--windows');a.add_argument('--motion');args=a.parse_args()
    merged,receipt=validate(args.definition,args.routes,args.stage,args.cases,args.source_manifest)
    validate_observers(merged,receipt,args.stage,args.windows,args.motion)
    for path,value in ((args.merged_output,merged),(args.receipt,receipt)):
        target=Path(path);require(target.is_absolute() and target.drive.lower()=='e:', 'Only explicit E: output');target.parent.mkdir(parents=True,exist_ok=True);target.write_text(json.dumps(value,indent=2,ensure_ascii=False)+'\n',encoding='utf-8')
    print(json.dumps(receipt,indent=2))
if __name__=='__main__': main()
