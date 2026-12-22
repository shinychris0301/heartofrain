// Compare presentation phase counts with GameplayScreen.StepStarted, not with raw cascade steps.
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using HeartOfTheRain.M47;
using System.Text.Json;
using System.Text.Json.Serialization;
var root=args[0];
var work=args[1];
var options=new JsonSerializerOptions{IncludeFields=true,NumberHandling=JsonNumberHandling.AllowReadingFromString};
// Compare the track clocks as well as total counts. A changed phase can have many motions.
static string Difference(List<BoardStep> normal,List<BoardStep> candidate) {
    if(normal.Count!=candidate.Count)return "phase-count";
    for(int i=0;i<normal.Count;i++) {
        var a=normal[i];var c=candidate[i];
        if(a.kind!=c.kind||a.duration!=c.duration)return "phase-clock";
        if(!a.created.Select(p=>(p.id,p.family,p.x,p.y)).SequenceEqual(c.created.Select(p=>(p.id,p.family,p.x,p.y))))return "created";
        if(!a.motion.Select(m=>(m.id,m.fromX,m.fromY,m.toX,m.toY,m.delay,m.seconds,m.landing,m.spawned))
            .SequenceEqual(c.motion.Select(m=>(m.id,m.fromX,m.fromY,m.toX,m.toY,m.delay,m.seconds,m.landing,m.spawned))))return "fall";
        if(!a.collections.Select(f=>(f.family,f.x,f.y,f.launch,f.arrival)).SequenceEqual(c.collections.Select(f=>(f.family,f.x,f.y,f.launch,f.arrival))))return "flight";
        if((a.playbackTracks==null)!=(c.playbackTracks==null)||a.playbackTracks!=null&&!a.playbackTracks.Select(t=>(t.start,t.holdAt,t.holdFor,t.leadIn,t.windup))
            .SequenceEqual(c.playbackTracks.Select(t=>(t.start,t.holdAt,t.holdFor,t.leadIn,t.windup))))return "track";
        if((a.petalChanges==null)!=(c.petalChanges==null)||a.petalChanges!=null&&!a.petalChanges.Select(t=>(t.x,t.y,t.placed,t.swept,t.time))
            .SequenceEqual(c.petalChanges.Select(t=>(t.x,t.y,t.placed,t.swept,t.time))))return "petal";
        if((a.winterChanges==null)!=(c.winterChanges==null)||a.winterChanges!=null&&!a.winterChanges.Select(t=>(t.x,t.y,t.kind,t.sheet,t.time))
            .SequenceEqual(c.winterChanges.Select(t=>(t.x,t.y,t.kind,t.sheet,t.time))))return "winter";
    }
    return "";
}
var records=new List<object>();var issues=new List<object>();
int differences=0;
for(int n=1;n<=500;n++){
    var level=JsonSerializer.Deserialize<LevelData>(File.ReadAllText(Path.Combine(root,$"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C{(n-1)/50+1:00}_L{n:000}.json")),options);
    var route=JsonSerializer.Deserialize<CampaignReplay>(File.ReadAllText(Path.Combine(work,$"Inputs500/Level{n:000}.json")),options);
    using var receipt=JsonDocument.Parse(File.ReadAllText(Path.Combine(work,$"ScreenRun/Receipts/L{n:000}.json")));
    var b=new BoardModel(level,unchecked((uint)route.seed));
    int raw=0,phases=0,worker=0,restored=0,swaps=0,changed=0,persisted=0,controlChanged=0,remaining=0;
    var handoff=PlaybackPreparationJob79.CaptureGeometry(level);
    var detached=PlaybackPreparationJob79.CaptureGeometry(handoff);
    // Control the three version fields in a detached test object only.
    LevelData Retain(LevelData source) {
        var copy=PlaybackPreparationJob79.CaptureGeometry(source);
        copy.chapterSevenVersion=source.chapterSevenVersion;
        copy.chapterEightVersion=source.chapterEightVersion;
        copy.chapterNineVersion=source.chapterNineVersion;
        return copy;
    }
    var control=Retain(Retain(level));
    var sheets=Retain(Retain(level));
    if(level.IsChapterNine)sheets.blueprints=level.blueprints?.Select(sheet=>new BlueprintDefinition{
        x=sheet.x,y=sheet.y,width=sheet.width,height=sheet.height,
        cells=sheet.cells?.Select(c=>new Cell(c.x,c.y)).ToArray()}).ToArray();
    // Preserve chapter identity on both handoffs. The worker must retain no mutable board references.
    LevelData FullControl(LevelData source) {
        var copy=Retain(source);
        copy.id=source.id;
        copy.chapterTwoReferenceVersion=source.chapterTwoReferenceVersion;
        copy.chapterThreeReferenceVersion=source.chapterThreeReferenceVersion;
        copy.chapterFourVersion=source.chapterFourVersion;
        if(source.UsesChapterNineObstacles)copy.blueprints=source.blueprints?.Select(sheet=>new BlueprintDefinition{
            x=sheet.x,y=sheet.y,width=sheet.width,height=sheet.height,
            cells=sheet.cells?.Select(c=>new Cell(c.x,c.y)).ToArray()}).ToArray();
        return copy;
    }
    var fullControl=FullControl(FullControl(level));
    foreach(var move in route.actions){
        var t=move.kind switch {
            "swap"=>b.Swap(move.ax,move.ay,move.bx,move.by),"tap"=>b.Tap(move.ax,move.ay),
            "hammer"=>b.UseFreeOpeningHammer(move.ax,move.ay),"ram"=>b.UseFreeOpeningRam(),
            "axe"=>b.UseFreeOpeningAxe(),"atlas"=>b.UseFreeOpeningAtlas(),
            _=>throw new InvalidDataException(move.kind)};
        if(!t.accepted||CampaignReplayRules.Fingerprint(b)!=move.after)throw new InvalidDataException("Input "+n);
        raw+=t.steps.Count;
        var groups=BoardPlayback.Build(t.steps,level);
        if(groups.Any(s=>!float.IsFinite(s.duration)||s.duration<0))throw new InvalidDataException("Invalid playback duration");
        phases+=groups.Count;
        if(PlaybackPreparationJob79.TryCreatePureSwapPrefix(t.steps,out _)){
            swaps++;
            var actual=BoardPlayback.BuildDetached(t.steps,detached,false);
            var proposed=BoardPlayback.BuildDetached(t.steps,control,false);
            var withSheets=level.IsChapterNine&&level.blueprints?.Length>0?BoardPlayback.BuildDetached(t.steps,sheets,false):proposed;
            worker+=actual.Count;
            restored+=proposed.Count;
            var found=Difference(groups,actual);
            var after=Difference(groups,proposed);
            var afterSheet=Difference(groups,withSheets);
            var repaired=Difference(groups,BoardPlayback.BuildDetached(t.steps,fullControl,false));
            if(repaired!="")remaining++;
            if(found!="")changed++;
            if(after!="")persisted++;
            if(afterSheet!="")controlChanged++;
            if(found!=""||after!=""||afterSheet!=""||repaired!="")issues.Add(new{level=n,turn=b.Turn,found,after,afterSheet,repaired,full=groups.Count,current=actual.Count,
                fullTime=groups.Sum(x=>x.duration),workerTime=actual.Sum(x=>x.duration)});
        }
        else {worker+=groups.Count;restored+=groups.Count;}
    }
    int observed=receipt.RootElement.GetProperty("steps").GetInt32();
    if(observed!=phases)differences++;
    records.Add(new{level=n,raw,phases,observed,worker,restored,swaps,changed,persisted,controlChanged,remaining,
        cart=level.UsesTurtleRoll,workerCart=detached.UsesTurtleRoll,controlCart=control.UsesTurtleRoll});
    if(n%50==0)Console.WriteLine($"L{n} phase count mismatches {differences}");
}
File.WriteAllText(Path.Combine(work,"Playback425/Issues.json"),JsonSerializer.Serialize(issues));
File.WriteAllText(Path.Combine(work,"Playback425/Phases.json"),JsonSerializer.Serialize(records));
