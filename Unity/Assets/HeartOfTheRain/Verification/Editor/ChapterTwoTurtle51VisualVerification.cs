#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    // Staged outside Assets until the production Turtle API/art is frozen.
    // Independent synthetic Level51 fixtures; never loads or changes Level52.
    public static class ChapterTwoTurtle51VisualVerification
    {
        [Serializable] sealed class Frame { public string name, key; public float age,x,y,angle; public int nonBackgroundPixels; }
        [Serializable] sealed class Report
        {
            public string status="RUNNING", error="";
            public string scope="Actual native Unity GPU rendering through M46AtlasBank, BoardPlayback and BoardPresentation on isolated synthetic Level51 fixtures, including authored test Rockets. Natural unchanged-opening routes are verified separately. This is not a GameplayScreen, Android, human balance or reward test.";
            public int checks,gpuFrames;
            public List<Frame> frames=new List<Frame>();
        }
        static Report report;
        static M46AtlasBank bank;
        static GameObject scene;
        static Camera camera;
        static RenderTexture target;
        static Material material;
        static readonly List<GameObject> bodies=new List<GameObject>();
        static string Output=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/GPU"));
        static void Need(bool value,string detail){report.checks++;if(!value)throw new InvalidOperationException(detail);}
        static LevelData Fixture(bool mirror=false,int powerRow=-1,int actorX=4)
        {
            var cells=Enumerable.Range(0,81).Select(k=>new Cell(k%9,k/9)).ToArray();
            var obstacles=new List<ObstacleCell>{new ObstacleCell{family="millcart",x=actorX,y=4,hp=1}};
            if(actorX==4)obstacles.Add(new ObstacleCell{family="crate",x=6,y=4,hp=1});
            var palette=new[]{1,2,4,5};
            var level=new LevelData{
                id="C02_L051",globalLevel=51,columns=9,rows=9,tileSeed=51023,movesProposal=23,
                chapterTwoReferenceVersion=1,turtleRollVersion=1,tilePaletteVersion=1,activeColors=palette,
                anchoredCrates=true,millCartCrateSweep=true,millCartSweepVersion=1,
                activeCells=cells,spawnPoints=cells.Where(c=>c.y==8).ToArray(),deliveryExits=Array.Empty<Cell>(),
                initialTiles=cells.Where(c=>!obstacles.Any(o=>o.x==c.x&&o.y==c.y)&&!(powerRow>=0&&c.x==0&&c.y==powerRow))
                    .Select(c=>new GemCell{x=c.x,y=c.y,color=palette[(c.x+2*c.y)%4]}).ToArray(),
                initialPowerUps=powerRow<0?Array.Empty<OpeningPowerCell>():new[]{new OpeningPowerCell{x=0,y=powerRow,kind=4}},
                obstacles=obstacles.ToArray(),goals=obstacles.GroupBy(o=>o.family).Select(g=>new Goal{family=g.Key,count=g.Count()}).ToArray()
            };
            int column=actorX-1;
            void Tile(int x,int y,int color){level.initialTiles.Single(c=>c.x==x&&c.y==y).color=color;}
            if(powerRow<0){Tile(column-1,4,1);Tile(column,4,2);Tile(column,3,1);Tile(column,5,1);Tile(column-1,3,4);Tile(column-1,5,4);}
            if(mirror){foreach(var c in level.initialTiles)c.x=8-c.x;foreach(var c in level.obstacles)c.x=8-c.x;foreach(var c in level.initialPowerUps)c.x=8-c.x;}
            return level;
        }
        static BoardPresentation View()=>new BoardPresentation{columns=9,rows=9,left=-.5f,right=8.5f,bottom=-.5f,ReferenceChapterTwo=true,TurtleRoll51=true};
        static LevelData BlockedFixture(bool powerOnly)
        {
            var level=Fixture();
            level.obstacles=level.obstacles.Concat(new[]{
                new ObstacleCell{x=3,y=4,family=powerOnly?"ironseal":"crate",hp=powerOnly?1:2},
                new ObstacleCell{x=5,y=4,family=powerOnly?"ironseal":"crate",hp=powerOnly?1:2}
            }).ToArray();
            var palette=new[]{1,2,4,5};
            level.initialTiles=level.activeCells.Where(c=>!level.obstacles.Any(o=>o.x==c.x&&o.y==c.y))
                .Select(c=>new GemCell{x=c.x,y=c.y,color=palette[(c.x+2*c.y)%4]}).ToArray();
            foreach(var c in level.initialTiles){
                if(c.x==3&&c.y==5||c.x==4&&(c.y==6||c.y==7))c.color=1;
                if(c.x==4&&c.y==5)c.color=2;
                if(c.x==4&&c.y==8)c.color=4;
            }
            level.goals=level.obstacles.GroupBy(o=>o.family).Select(g=>new Goal{family=g.Key,count=g.Count()}).ToArray();
            return level;
        }
        static DrawSprite Actor(BoardPresentation view,BoardStep step,int actorId,float age)
        {
            var draws=view.Sample(step,step.before,age,0);
            var body=draws.Where(d=>d.pieceId==actorId&&d.bank=="body"&&new[]{"turtle_1","turtle_retract","turtle_shell","millcart_1","armadillo_1"}.Contains(d.key)).ToArray();
            Need(body.Length==1,"Every sampled Turtle must have exactly one owned body.");
            Need(body[0].key.StartsWith("turtle_",StringComparison.Ordinal)&&body[0].masked,"Only the new masked Turtle body keys are allowed in the scoped renderer.");
            Need(!float.IsNaN(body[0].x)&&!float.IsNaN(body[0].angle)&&body[0].sx>0&&body[0].sy>0,"Turtle pose must be finite and positively scaled.");
            return body[0];
        }
        static bool ContactTime(BoardStep step,int x,int y,out float time)
        {
            time=float.PositiveInfinity;
            foreach(var contact in step.obstacleContacts.Where(c=>c.x==x&&c.y==y&&c.activation!=null&&c.activation.StartsWith("turtle_trigger/",StringComparison.Ordinal)))time=Math.Min(time,contact.time);
            foreach(var track in step.playbackTracks??new List<PlaybackTrack>())
                if(ContactTime(track.step,x,y,out float child))time=Math.Min(time,track.start+Math.Max(0,child-track.leadIn));
            return !float.IsPositiveInfinity(time);
        }
        static void Render(BoardPresentation view,BoardStep step,int actorId,float age,string name)
        {
            foreach(var body in bodies)UnityEngine.Object.DestroyImmediate(body);bodies.Clear();
            var draw=Actor(view,step,actorId,age);
            var go=new GameObject(name);go.layer=30;go.transform.SetParent(scene.transform,false);
            var renderer=go.AddComponent<SpriteRenderer>();renderer.sprite=bank.Get(draw);renderer.sharedMaterial=material;
            renderer.color=new Color(draw.red,draw.green,draw.blue,draw.alpha);renderer.sortingOrder=draw.order;
            go.transform.position=new Vector3(draw.x,draw.y,0);go.transform.localScale=new Vector3(draw.sx,draw.sy,1);go.transform.rotation=Quaternion.Euler(0,0,draw.angle);bodies.Add(go);
            Need(renderer.sprite&&renderer.sprite.texture&&renderer.sharedMaterial.shader.isSupported,"New Turtle atlas sprite/material is missing.");
            camera.Render();var previous=RenderTexture.active;var pixels=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);
            try{
                RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();
                int count=pixels.GetPixels32().Count(p=>p.a>32);
                Need(count>120,"The actual GPU Turtle body is invisible.");
                File.WriteAllBytes(Path.Combine(Output,name+".png"),pixels.EncodeToPNG());
                report.gpuFrames++;report.frames.Add(new Frame{name=name,key=draw.key,age=age,x=draw.x,y=draw.y,angle=draw.angle,nonBackgroundPixels=count});
            }finally{RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(pixels);}
        }
        static void Roll(bool mirror)
        {
            var level=Fixture(mirror);var board=new BoardModel(level,(uint)level.tileSeed);board.ValidateCampaignOpening();
            Need(level.initialTiles.All(c=>board.At(c.x,c.y)?.color==c.color),"Isolated fixture must retain its authored colors without palette repair.");
            int actorId=board.Pieces.Values.Single(p=>p.family=="millcart").id;
            var turn=mirror?board.Swap(6,4,5,4):board.Swap(2,4,3,4);
            Need(turn.accepted,"Isolated middle-row side-adjacent match must accept.");
            var step=BoardPlayback.Build(turn.steps,level).First(s=>s.kind=="cartTravel"&&s.turtleRoll!=null);
            var activation=step.turtleRoll;var motion=step.motion.Single(m=>m.id==actorId);
            Need(activation.actorId==actorId&&activation.row==4&&activation.sourceKind=="match"&&activation.direction==(mirror?-1:1),"Roll event lost its middle row, side-contact source or direction.");
            Need(motion.fromY==4&&motion.toY==4&&motion.fromX==4&&motion.toX==(mirror?0:8),"Roll must stay on its current row and reach the clear boundary.");
            Need(activation.rollStart>0&&activation.unrollStart>activation.rollStart&&step.duration>activation.unrollStart,"Retraction, travel and unrolling need distinct intervals.");
            var view=View();view.Add(step,0);string prefix=mirror?"Left":"Right";
            var keys=new List<string>();float rotation=0,previous=0;bool first=true;
            for(int i=0;i<=120;i++){
                float age=step.duration*i/120f;var d=Actor(view,step,actorId,age);keys.Add(d.key);
                Need(Math.Abs(d.y-4)<.0001f,"Horizontal Turtle roll changed rows.");
                if(age<activation.rollStart)Need(Math.Abs(d.x-4)<.0001f,"Turtle travelled before retracting.");
                if(age>=activation.rollStart&&age<=activation.unrollStart){
                    Need(d.key=="turtle_shell","Travelling Turtle must be fully inside its shell.");
                    float u=(age-activation.rollStart)/(activation.unrollStart-activation.rollStart);
                    Need(Math.Abs(d.x-Mathf.Lerp(motion.fromX,motion.toX,u))<.015f,"Roll position diverges from linear contact timing.");
                    if(!first)rotation+=Mathf.DeltaAngle(previous,d.angle);first=false;previous=d.angle;
                }
            }
            Need(keys.First()=="turtle_1"&&keys.Last()=="turtle_1"&&keys.Contains("turtle_retract")&&keys.Contains("turtle_shell"),"Standing, retracting, closed shell and upright return must all be sampled.");
            Need(mirror?rotation>180:rotation< -180,"Shell must make a genuine directional rotation, not an upright wobble.");
            foreach(var hit in step.damage.Where(h=>h.family=="crate"))Need(Math.Abs(Actor(view,step,actorId,hit.time).x-hit.x)<.02f,"Crate impact did not coincide with Turtle arrival.");
            Render(view,step,actorId,0,prefix+"_Standing");
            float retract=Enumerable.Range(0,60).Select(i=>activation.rollStart*i/60f).First(t=>Actor(view,step,actorId,t).key=="turtle_retract");
            Render(view,step,actorId,retract,prefix+"_Retract");
            Render(view,step,actorId,Mathf.Lerp(activation.rollStart,activation.unrollStart,.37f),prefix+"_Rolling");
            Render(view,step,actorId,step.duration-.001f,prefix+"_Upright");
        }
        static void DirectAndFall()
        {
            foreach(int row in new[]{4,3}){
                var level=Fixture(powerRow:row);var board=new BoardModel(level,(uint)level.tileSeed);board.ValidateCampaignOpening();
                int id=board.Pieces.Values.Single(p=>p.family=="millcart").id;
                var turn=board.Tap(0,row);Need(turn.accepted,"The isolated ordinary Rocket contact must accept.");
                var view=View();var playback=BoardPlayback.Build(turn.steps,level);
                if(row==4){
                    var roll=playback.First(s=>s.kind=="cartTravel"&&s.turtleRoll!=null&&s.turtleRoll.sourceKind=="power");
                    Need(roll.turtleRoll.actorId==id&&roll.turtleRoll.row==4,"Direct power must activate the Turtle itself on its current row.");
                    var hit=playback.TakeWhile(s=>s!=roll).LastOrDefault(s=>ContactTime(s,4,4,out _));
                    Need(hit!=null,"Direct power contact needs a visible actor-owned hit before retraction.");
                    view.Add(hit,0);ContactTime(hit,4,4,out float at);
                    var before=Actor(view,hit,id,at-.01f);var pulse=Actor(view,hit,id,at+.04f);
                    Need(pulse.sx>before.sx+.015f&&pulse.sy<before.sy-.01f,"Actual scheduled direct-hit contact must visibly pulse the Turtle body before shell retraction.");
                    Render(view,hit,id,at+.04f,"DirectPower_BodyHit");view=View();view.Add(roll,0);
                    Render(view,roll,id,(roll.turtleRoll.rollStart+roll.turtleRoll.unrollStart)*.5f,"DirectPower_ShellRoll");
                }else{
                    var fall=playback.First(s=>(s.kind=="gravity"||s.kind=="powerFall")&&s.motion.Any(m=>m.id==id&&m.toY<m.fromY));
                    var motion=fall.motion.First(m=>m.id==id);float age=motion.delay+motion.seconds*.5f;view.Add(fall,0);
                    var d=Actor(view,fall,id,age);TileFall.Position(motion,age,out float x,out float y);
                    Need(d.key=="turtle_1"&&Math.Abs(d.x-x)<.001f&&Math.Abs(d.y-y)<.001f,"Falling Turtle must use its upright body at the exact model fall pose.");
                    Render(view,fall,id,age,"Gravity_UprightFall");
                }
            }
        }
        static void Blocked(bool powerOnly)
        {
            var level=BlockedFixture(powerOnly);var board=new BoardModel(level,(uint)level.tileSeed);board.ValidateCampaignOpening();
            int id=board.Pieces.Values.Single(p=>p.family=="millcart").id;
            Need(level.initialTiles.All(c=>board.At(c.x,c.y)?.color==c.color),"Blocked fixture must retain authored colors without palette repair.");
            var turn=board.Swap(3,5,4,5);Need(turn.accepted,"The isolated match above the blocked Turtle must accept.");
            var step=BoardPlayback.Build(turn.steps,level).First(s=>s.kind=="cartTravel"&&s.turtleRoll!=null);var roll=step.turtleRoll;
            Need(roll.actorId==id&&roll.row==4&&roll.fromX==4&&roll.toX==4&&step.motion.Any(m=>m.id==id),"Blocked activation must retain owned stationary metadata.");
            if(powerOnly)Need(step.damage.Count==0&&step.removed.Count==0&&step.after.pieces.Count(p=>p.family=="ironseal"&&p.hp==1)==2,"Power-only barriers must stop the Turtle without a strike or damage.");
            else Need(step.damage.Count==1&&step.damage[0].family=="crate"&&step.damage[0].beforeHP==2&&step.damage[0].afterHP==1&&step.removed.Count==0,"A surviving match-damageable crate takes exactly one contact and stops the Turtle.");
            var view=View();view.Add(step,0);string prefix=powerOnly?"PowerOnlyBarrier":"SurvivingCrate";
            bool tucked=false;
            for(int i=0;i<=100;i++){
                var d=Actor(view,step,id,step.duration*i/100f);tucked|=d.key=="turtle_retract"||d.key=="turtle_shell";
                Need(Math.Abs(d.y-4)<.0001f&&Math.Abs(d.x-4)<.281f,"Blocked pose escaped its finite current-cell contact cue.");
                if(powerOnly)Need(Math.Abs(d.x-4)<.0001f,"A power-only barrier must not receive a visible strike lunge.");
            }
            Need(tucked,"A blocked activation must still retract into the shell.");
            if(powerOnly)Need(Math.Abs(Actor(view,step,id,roll.rollStart+.0005f).x-4)<.0001f,"Even a sub-frame power-only stop must not invent a strike.");
            Render(view,step,id,roll.rollStart*.5f,prefix+"_Retract");
            Render(view,step,id,powerOnly?roll.rollStart:step.damage[0].time,prefix+"_Stopped");
        }
        static void SurvivingBarrierAfterTravel()
        {
            var level=Fixture(actorX:2);
            level.obstacles=level.obstacles.Append(new ObstacleCell{x=6,y=4,family="crate",hp=2}).ToArray();
            level.initialTiles=level.initialTiles.Where(c=>c.x!=6||c.y!=4).ToArray();
            level.goals=new[]{new Goal{family="millcart",count=1},new Goal{family="crate",count=1}};
            var board=new BoardModel(level,(uint)level.tileSeed);board.ValidateCampaignOpening();
            int id=board.Pieces.Values.Single(p=>p.family=="millcart").id;
            var turn=board.Swap(0,4,1,4);Need(turn.accepted,"The three-cell approach to a surviving blocker must accept.");
            var step=BoardPlayback.Build(turn.steps,level).First(s=>s.kind=="cartTravel"&&s.turtleRoll!=null);
            var roll=step.turtleRoll;var motion=step.motion.Single(m=>m.id==id);var view=View();view.Add(step,0);
            Need(roll.fromX==2&&roll.toX==5&&motion.toX-motion.fromX>=2,"The blocker fixture must include at least two traversed cells.");
            Need(step.damage.Count==1&&step.damage[0].x==6&&step.damage[0].beforeHP==2&&step.damage[0].afterHP==1,"The surviving blocker must receive exactly one hit at the route end.");
            foreach(var removed in step.removed.Where(r=>r.cause=="cart"&&r.piece.family=="gem"))
                Need(Math.Abs(Actor(view,step,id,removed.time).x-removed.piece.x)<.015f,"A traversed gem was removed before the Turtle arrived at its model contact time.");
            float arrived=motion.delay+motion.seconds;
            Need(roll.unrollStart>arrived,"A surviving blocker fixture must retain its separate post-arrival contact interval.");
            for(int i=0;i<=20;i++){
                float time=Mathf.Lerp(arrived,roll.unrollStart,i/20f);var body=Actor(view,step,id,time);
                Need(Math.Abs(body.x-roll.toX)<.001f&&Math.Abs(body.y-roll.row)<.001f&&body.key=="turtle_shell","Turtle must hold its reached endpoint through the blocker contact instead of stretching travel across the hit pause.");
            }
            Render(view,step,id,roll.rollStart+motion.seconds*.5f,"SurvivingBarrier_Approach");
            Render(view,step,id,arrived,"SurvivingBarrier_Arrival");
            Render(view,step,id,step.damage[0].time,"SurvivingBarrier_ContactHold");
        }
        public static void Run()
        {
            report=new Report();Directory.CreateDirectory(Output);
            try{
                var assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");Need(assets,"The current gameplay atlas bank is required.");
                bank=new M46AtlasBank(assets,true);bank.ConfigureChapterTwoReference(true);
                scene=new GameObject("Turtle51 isolated GPU fixture");
                var cameraObject=new GameObject("Fixture camera");cameraObject.transform.SetParent(scene.transform,false);camera=cameraObject.AddComponent<Camera>();
                camera.orthographic=true;camera.orthographicSize=4.8f;camera.transform.position=new Vector3(4,4,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.cullingMask=1<<30;
                target=new RenderTexture(900,900,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;
                material=new Material(Shader.Find("Sprites/Default"));
                Roll(false);Roll(true);Blocked(false);Blocked(true);SurvivingBarrierAfterTravel();DirectAndFall();
                report.status="PASS_LEVEL51_TURTLE_NATIVE_GPU";Debug.Log(report.status+" checks="+report.checks+" frames="+report.gpuFrames);
            }catch(Exception error){report.status="FAIL_LEVEL51_TURTLE_NATIVE_GPU";report.error=error.ToString();Debug.LogException(error);}
            finally{if(scene)UnityEngine.Object.DestroyImmediate(scene);if(material)UnityEngine.Object.DestroyImmediate(material);if(target){target.Release();UnityEngine.Object.DestroyImmediate(target);}bank?.Dispose();bodies.Clear();}
            File.WriteAllText(Path.Combine(Output,"Verification.json"),JsonUtility.ToJson(report,true)+"\n");
            if(Application.isBatchMode)EditorApplication.Exit(report.status.StartsWith("PASS_",StringComparison.Ordinal)?0:1);
        }
    }
}
#endif
