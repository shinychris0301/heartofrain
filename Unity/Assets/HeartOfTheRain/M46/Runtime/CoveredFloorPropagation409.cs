using System;
using System.Collections.Generic;
using System.Linq;

namespace HeartOfTheRain.M46 {
    // Timed floor transport uses the same rocket paths as the live power plan.
    // Each outgoing ray picks up coverage independently; it never paints the
    // already-passed cells or the opposite ray retroactively.
    public sealed class FloorWave409 {
        struct Touch {public int key,ray;public float time;public bool pickupOnly,noPickup;}
        readonly List<Touch> touches=new List<Touch>();int rays;
        public readonly BoardStep Step;public readonly int Origin,Partner;
        public readonly bool SwappedCarrier;
        readonly Dictionary<int,FloorCover> recorded=new Dictionary<int,FloorCover>();
        public FloorWave409(BoardStep step,IEnumerable<Contact> contacts,int columns,int rows,HashSet<int> active,int origin,int partner,bool carrier,bool blastEdgePickup=false){
            Step=step;Origin=origin;Partner=partner;SwappedCarrier=carrier;
            foreach(var c in contacts)touches.Add(new Touch{key=c.y*columns+c.x,time=c.time,ray=-1});
            var plan=step.powerPlan;var contactList=contacts.ToArray();
            void Add(int x,int y,float time,int ray,bool pickupOnly=false,bool noPickup=false){int key=y*columns+x;if(x>=0&&y>=0&&x<columns&&y<rows&&active.Contains(key))touches.Add(new Touch{key=key,time=time,ray=ray,pickupOnly=pickupOnly,noPickup=noPickup});}
            foreach(var fx in step.powerPlan.effects??Array.Empty<ReviewFx>()){
                if(fx.clip!="Flight"||(fx.atlas!=9&&fx.atlas!=10)||Math.Abs(fx.vx)+Math.Abs(fx.vy)<.01f)continue;
                int x=(int)Math.Round(fx.x),y=(int)Math.Round(fx.y),dx=Math.Sign(fx.vx),dy=Math.Sign(fx.vy);float speed=Math.Abs(fx.vx)+Math.Abs(fx.vy);
                if(Math.Abs(fx.x-x)>.001f||Math.Abs(fx.y-y)>.001f||dx!=0&&dy!=0)continue;
                int ray=rays++;for(int distance=0;x>=0&&x<columns&&y>=0&&y<rows;x+=dx,y+=dy,distance++){
                    float age=distance/speed;if(age>fx.duration+.0001f)break;int key=y*columns+x;
                    if(active.Contains(key))touches.Add(new Touch{key=key,time=fx.start+age,ray=ray});
                }
            }
            // A seeker carries ground coverage picked up by its launch contact,
            // not by flying over unrelated cells between launch and landing.
            var flights=plan.flight!=null?new[]{plan.flight}:plan.flights??Array.Empty<ReviewFlight>();
            for(int i=0;i<flights.Length;i++){
                var f=flights[i];int x=plan.originX,y=plan.originY;
                var launch=(plan.seekerLaunches??Array.Empty<ReviewSeekerLaunch>()).FirstOrDefault(s=>s.flightIndex==i);
                if(launch!=null){x=launch.x;y=launch.y;}
                else if(plan.kind==20&&plan.goldenGroups!=null&&plan.goldenGroups.Length>0){var g=plan.goldenGroups.OrderBy(g=>Math.Abs(g.departure-f.start)*4+Math.Abs(g.x-f.x)+Math.Abs(g.y+.49f-f.y)).First();x=g.x;y=g.y;}
                int ray=rays++;Add(x,y,f.start,ray,true);
                foreach(var c in contactList)if(c.activation!=null&&c.activation.IndexOf("/launch",StringComparison.Ordinal)>=0&&Math.Abs(c.x-x)+Math.Abs(c.y-y)<=1&&c.time<=f.start+.00001f&&c.time>=f.start-.65f)Add(c.x,c.y,c.time,ray,true);
                Add(f.targetX,f.targetY,f.start+f.travel,ray);
            }
            // Each converted/delivered bomb has its own ground origin. A floor
            // arriving there before detonation seeds that payload independently. Version 2
            // also picks up at an outward blast ring, never repainting the earlier center.
            foreach(var blast in plan.blasts??Array.Empty<ReviewBlast>())if(blast.affectsCells){
                int ray=rays++;Add(blast.x,blast.y,blast.start,ray);
                for(int y=blast.y-blast.radius;y<=blast.y+blast.radius;y++)for(int x=blast.x-blast.radius;x<=blast.x+blast.radius;x++)if(x!=blast.x||y!=blast.y)Add(x,y,blast.start+Math.Max(Math.Abs(x-blast.x),Math.Abs(y-blast.y))/40f,ray,false,!blastEdgePickup);
            }
            // Orb beams seed their converted payload at the conversion contact.
            // They do not paint the cells underneath an airborne beam.
            foreach(var beam in plan.beams??Array.Empty<ReviewBeam>()){
                var tile=(plan.tiles??Array.Empty<ReviewTile>()).FirstOrDefault(t=>t.x==beam.targetX&&t.y==beam.targetY);
                float hit=tile!=null&&tile.convertedAt>=0?tile.convertedAt:tile!=null&&tile.hit>=0?tile.hit:beam.start+beam.travel;
                int ray=rays++;Add(plan.originX,plan.originY,beam.start,ray,true);Add(beam.targetX,beam.targetY,hit,ray);
            }
            touches.Sort((a,b)=>{int c=a.time.CompareTo(b.time);return c!=0?c:a.ray.CompareTo(b.ray);});
        }
        public Dictionary<int,float> Evaluate(Func<int,float> coveredAt){
            float start=Step.triggerTime;bool source=SwappedCarrier||coveredAt(Origin)<=start+.00001f||Partner>=0&&coveredAt(Partner)<=start+.00001f;
            var carried=new bool[rays];if(source)for(int i=0;i<rays;i++)carried[i]=true;
            var added=new Dictionary<int,float>();
            float Known(int key){float t;return added.TryGetValue(key,out t)?Math.Min(t,coveredAt(key)):coveredAt(key);}
            for(int first=0;first<touches.Count;){int last=first+1;while(last<touches.Count&&Math.Abs(touches[last].time-touches[first].time)<.00001f)last++;
                bool changed;do{changed=false;for(int i=first;i<last;i++){var t=touches[i];float absolute=start+t.time;
                    if(t.ray>=0&&!t.noPickup&&!carried[t.ray]&&Known(t.key)<=absolute+.00001f){carried[t.ray]=true;changed=true;}
                    if(!t.pickupOnly&&(source||t.ray>=0&&carried[t.ray])&&Known(t.key)>absolute+.00001f){added[t.key]=absolute;changed=true;}
                }}while(changed);first=last;
            }
            return added;
        }
        public void Record(int key,int columns,float absolute){
            float local=Math.Max(0,absolute-Step.triggerTime);FloorCover item;
            if(recorded.TryGetValue(key,out item)){item.time=Math.Min(item.time,local);return;}
            item=new FloorCover{x=key%columns,y=key/columns,time=local};recorded.Add(key,item);Step.floorChanges.Add(item);
        }
    }
    public sealed partial class BoardModel {
        readonly List<FloorWave409> floorWaves409=new List<FloorWave409>();
        readonly Dictionary<int,float> floorTimes409=new Dictionary<int,float>();
        void ResetFloorWaves409(){floorWaves409.Clear();floorTimes409.Clear();}
        float FloorTime409(int key){float time;return !CoveredFloor.Contains(key)?float.PositiveInfinity:floorTimes409.TryGetValue(key,out time)?time:float.NegativeInfinity;}
        void RegisterFloorWave409(BoardStep step,List<Contact> contacts,Piece origin,Piece partner){
            floorWaves409.Add(new FloorWave409(step,contacts,Level.columns,Level.rows,Active,Key(origin.x,origin.y),partner==null?-1:Key(partner.x,partner.y),floorCarriers.Contains(origin.id)||partner!=null&&floorCarriers.Contains(partner.id),Level.floorTransportVersion>=2));
            EvaluateFloorWaves409();
        }
        void SeedBottleFloor409(IEnumerable<int> footprint,BoardStep step,float time){
            float at=step.triggerTime+time;
            foreach(int key in footprint){
                if(FloorTime409(key)<=at+.00001f)continue;
                if(CoveredFloor.Add(key))GoalDelta("floor",-1);
                floorTimes409[key]=at;
                step.floorChanges.Add(new FloorCover{x=key%Level.columns,y=key/Level.columns,time=time});
            }
        }
        void EvaluateFloorWaves409(){
            // A chained activation may lay coverage before an earlier-planned
            // projectile reaches that point. Revisit plans until their earliest
            // coverage times stabilize; future paint cannot seed an earlier hit.
            bool changed;int passes=0;do{changed=false;foreach(var wave in floorWaves409)foreach(var pair in wave.Evaluate(FloorTime409)){
                if(FloorTime409(pair.Key)<=pair.Value+.00001f)continue;
                if(CoveredFloor.Add(pair.Key))GoalDelta("floor",-1);floorTimes409[pair.Key]=pair.Value;wave.Record(pair.Key,Level.columns,pair.Value);changed=true;
            }if(++passes>Active.Count*floorWaves409.Count+1)throw new InvalidOperationException("Floor transport did not converge");}while(changed);
        }
        void FinishFloorWaves409(TurnResult turn){
            if(floorWaves409.Count==0)return;
            // A final bottle can seed the last planned power in a chain.
            if(TimedSyrupFloor)EvaluateFloorWaves409();
            var cells=new HashSet<int>((floorWaves409[0].Step.before.coveredFloorCells??Array.Empty<Cell>()).Select(c=>Key(c.x,c.y)));
            // Version3 keeps only the earliest visible event for a cell when a
            // later-planned chain retimes coverage from an earlier wave. Model
            // coverage and GoalDelta were already idempotent; presentation was not.
            if(Level.floorTransportVersion>=3){
                var best=new Dictionary<int,FloorCover>();var bestTime=new Dictionary<int,float>();
                foreach(var wave in floorWaves409)foreach(var c in wave.Step.floorChanges){int key=Key(c.x,c.y);float at=wave.Step.triggerTime+c.time,prior;if(cells.Contains(key))continue;if(!bestTime.TryGetValue(key,out prior)||at<prior){bestTime[key]=at;best[key]=c;}}
                foreach(var wave in floorWaves409)wave.Step.floorChanges.RemoveAll(c=>cells.Contains(Key(c.x,c.y))||!best.ContainsKey(Key(c.x,c.y))||!object.ReferenceEquals(best[Key(c.x,c.y)],c));
            }
            void SetSnapshot(BoardSnapshot snapshot){snapshot.coveredFloorCells=cells.OrderBy(k=>k).Select(k=>new Cell(k%Level.columns,k/Level.columns)).ToArray();foreach(var g in snapshot.goals)if(g.family=="floor")g.count=Active.Count-cells.Count;}
            // A Mill Cart can break a Syrup Jar while a power chain resolves.
            // Its spill belongs to the cart animation and is visible to later steps.
            int first=turn.steps.IndexOf(floorWaves409[0].Step);
            for(int i=first;i<turn.steps.Count;i++){
                var step=turn.steps[i];
                SetSnapshot(step.before);
                foreach(var c in step.floorChanges)cells.Add(Key(c.x,c.y));
                SetSnapshot(step.after);
            }
            if(!cells.SetEquals(CoveredFloor))throw new InvalidOperationException("Floor snapshots lost a transported cell");ResetFloorWaves409();
        }
    }
}
