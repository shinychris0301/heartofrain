#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class ChapterNineMechanicsReview
    {
        static void Require(bool ok,string detail)
        {
            if (!ok) throw new InvalidOperationException(detail);
        }

        static LevelData Read(int level) => JsonUtility.FromJson<LevelData>(File.ReadAllText(
            Path.Combine(Application.dataPath,"HeartOfTheRain","M47","Data","Levels",$"C{(level-1)/50+1:00}_L{level}.json")));

        static BoardModel Restore(BoardModel board)
        {
            string original = JsonUtility.ToJson(board.Checkpoint());
            var state = JsonUtility.FromJson<BoardCheckpoint>(original);
            var restored = BoardModel.FromCheckpoint(board.Level,state);
            Require(state.version==17 && original==JsonUtility.ToJson(restored.Checkpoint()),
                $"L{board.Level.globalLevel} changed on restore.");
            return restored;
        }

        static void Reject(Action operation,string error)
        {
            try { operation(); }
            catch (ArgumentException) { return; }
            catch (InvalidOperationException) { return; }
            throw new InvalidOperationException(error);
        }

        static BoardStep Strike(BoardModel board,Cell target,BoosterKind tool=BoosterKind.Hammer)
        {
            var inventory = new BoosterInventory();
            int moves = board.Moves;
            var result = board.UseBooster(tool,target.x,target.y,inventory);
            Require(result.accepted && board.Moves==moves && inventory.Count(tool)==2 &&
                !result.steps.Any(s=>s.winterChanges?.Any(c=>c.kind=="grow")==true),
                $"L{board.Level.globalLevel} invalid tool receipt, move cost or growth.");
            board.Validate();
            return result.steps.First(s=>s.kind=="booster");
        }

        static int Goal(BoardSnapshot state,string family) => state.goals.Single(g=>g.family==family).count;

        // Sample the live presentation on both sides of the model transition.
        // Payloads and debris must survive the switch to a refill or idle board.
        static void CheckWinterMotion(LevelData level, BoardStep step, string kind)
        {
            var change = step.winterChanges.First(c => c.kind == kind);
            var view = new BoardPresentation { columns=level.columns, rows=level.rows };
            view.ConfigureChapterNine(level);
            view.Add(step,0);
            DrawSprite[] At(float offset, bool settled = false)
            {
                float t = change.time + offset;
                view.PruneHistory(t);
                return view.SampleLive(settled ? null : step, step.after,t,0)
                    .Where(s => s.alpha > .05f).Select(s => s.Copy()).ToArray();
            }

            var start = At(.09f);
            if (kind == "grow")
            {
                int count = step.winterChanges.Count(c => c.kind == "grow");
                int Layers(DrawSprite[] frame) => frame.Count(s => s.bank=="winterCrop" && s.key=="snow_figure");
                Require(start.Any(s => s.key=="winterPuff") && Layers(start) == count &&
                    Layers(At(.21f)) == count*2 && Layers(At(.32f)) == 0,
                    "Snowman growth must show a base, then the face, then a single settled figure.");
            }
            else if (kind == "unroll")
            {
                var opening = start.Where(s => s.key=="blueprintRoll").OrderBy(s => s.y).ToArray();
                var airborne = At(.34f).Where(s => s.key=="blueprintRoll").OrderBy(s => s.y).ToArray();
                Require(opening.Length==2 && airborne.Length==2 &&
                    opening[1].y-opening[0].y > airborne[1].y-airborne[0].y &&
                    airborne.Average(s=>s.y) > opening.Average(s=>s.y)+1 &&
                    At(.50f,true).Count(s=>s.key=="blueprintRoll" && Mathf.Abs(s.angle)>2)==2,
                    "The two rolling edges must meet, lift and leave the exposed board together.");
            }
            else if (kind == "pin")
            {
                var pin = start.Single(s=>s.key=="blueprint_pin" && !s.masked);
                var later = At(.38f,true).Single(s=>s.key=="blueprint_pin" && !s.masked);
                Require(start.Any(s=>s.key=="winterGilt") && start.Any(s=>s.key=="winterPaper") &&
                    Mathf.Abs(pin.angle-later.angle)>90 && Mathf.Abs(pin.x-later.x)+Mathf.Abs(pin.y-later.y)>.25f,
                    "A hit pin must separate from the paper and tumble with brass chips.");
            }
            else
            {
                Require(start.Any(s => s.key=="winterIce") && start.Any(s => s.key=="winterPuff") &&
                    start.Any(s => s.key=="winterHat") == (kind=="snowman"),
                    "Snow and Snowman debris must distinguish the two layers.");
                var debris = At(.38f,true).Where(s => s.bank=="winterParticles" && !s.masked).ToArray();
                Require(debris.Length >= 4 && debris.Max(s=>s.x)-debris.Min(s=>s.x)>1,
                    "Snow fragments vanished before scattering beyond the impact cell.");
            }
            Require(!At(1.05f,true).Any(s => s.bank=="winterParticles" || s.key=="blueprintRoll" ||
                s.key=="winterHat" || s.key=="blueprint_pin" && !s.masked), "Stale effects after a "+kind+" contact.");
        }

        static void Snow()
        {
            var level = Read(401);
            var board = Restore(new BoardModel(level));
            var opening = board.Snapshot();
            Require(opening.snowCells.Length==40 && opening.snowmanCells.Length==16,"L401 snow opening.");
            var raised = opening.snowmanCells.First();
            var first = Strike(board,raised);
            Require(first.winterChanges.Single().kind=="snowman" && Goal(first.after,"snow")==40 &&
                first.after.snowmanCells.Length==15 && first.collections.All(g=>g.family!="snow"),
                "Removing a Snowman prematurely collected its ground.");
            board = Restore(board);
            var clear = Strike(board,raised);
            Require(clear.winterChanges.Single().kind=="snow" && Goal(clear.after,"snow")==39 &&
                clear.collections.Count(c=>c.family=="snow")==1,"Second contact must clear Snow once.");
            CheckWinterMotion(level,first,"snowman");
            CheckWinterMotion(level,clear,"snow");
            Require(opening.snowmanCells.Length==16 && opening.snowCells.Length==40,"A prior Snow snapshot mutated.");
            Restore(board);

            board = new BoardModel(level);
            var replay = Restore(board);
            var pair = board.LegalSwaps().First();
            TurnResult Play(BoardModel b) => b.Swap(pair[0].x,pair[0].y,pair[1].x,pair[1].y);
            var move = Play(board);
            var growth = move.steps.Single(s=>s.winterChanges?.Any(c=>c.kind=="grow")==true);
            Require(Goal(growth.before,"snow")==Goal(growth.after,"snow") &&
                growth.winterChanges.All(e=>growth.created.Any(p=>p.x==e.x && p.y==e.y && p.family=="snow")),
                "Snow growth added a target or missed a body.");
            CheckWinterMotion(level,growth,"grow");
            Play(replay);
            Require(JsonUtility.ToJson(board.Checkpoint())==JsonUtility.ToJson(replay.Checkpoint()),
                "Snow growth or refill diverged after resume.");

            var malformed = Read(401);
            malformed.snowCells[1] = malformed.snowCells[0];
            Reject(()=>new BoardModel(malformed),"Duplicate Snow cells accepted.");
            var checkpoint = board.Checkpoint();
            checkpoint.board.snowmanCells = Array.Empty<Cell>();
            Reject(()=>BoardModel.FromCheckpoint(level,checkpoint),"Snowman checkpoint lost its raised cells.");
        }

        static void Pins()
        {
            var level = Read(405);
            var board = new BoardModel(level);
            var opening = board.Snapshot();
            Require(opening.blueprintPins.Length==27 && !board.SwapEndpoint(board.At(3,6)),
                "L405 a sealed Knight can be moved.");
            var target = level.blueprints[0].pins[0];
            var lane = Strike(board,target,BoosterKind.Axe);
            Require(lane.winterChanges.Count(c=>c.kind=="pin")==1 && lane.after.blueprintPins.Length==26,
                "One lane hit more than one pin on the same Blueprint.");
            for (int i=0; i<7; i++) Strike(board,target);
            board = Restore(board);
            var reveal = Strike(board,target);
            var pin = reveal.winterChanges.Single(e=>e.kind=="pin");
            var unroll = reveal.winterChanges.Single(e=>e.kind=="unroll");
            Require(unroll.sheet==0 && unroll.time>pin.time && unroll.time<reveal.duration &&
                reveal.after.blueprintPins.Length==18 && reveal.after.blueprintPins.All(p=>p.sheet!=0) &&
                Goal(reveal.after,"ironseal")==51 && reveal.damage.All(d=>d.family!="ironseal") &&
                opening.blueprintPins.Length==27,"Last pin damaged the concealed Knights or another sheet.");
            Require(board.SwapEndpoint(board.At(3,6)) && !board.SwapEndpoint(board.At(0,0)),
                "Unrolling a sheet changed the wrong swap permissions.");
            board = Restore(board);
            var hit = Strike(board,target);
            Require(Goal(hit.after,"ironseal")==50,"A released Knight is still shielded.");

            CheckWinterMotion(level,lane,"pin");
            CheckWinterMotion(level,reveal,"unroll");
            var invalid = Read(405);
            invalid.blueprints[0].pins[0] = new Cell(-1,0);
            Reject(()=>new BoardModel(invalid),"Off-board pin accepted.");
            var bad = board.Checkpoint();
            bad.board.blueprintPins[1] = bad.board.blueprintPins[0];
            Reject(()=>BoardModel.FromCheckpoint(level,bad),"Duplicate pin identity accepted.");
        }

        static void LaserBarrier(bool unroll)
        {
            var board = new BoardModel(Read(430));
            if (unroll)
                foreach (var target in board.Level.blueprints[0].pins) Strike(board,target);
            var beam = board.At(4,8);
            Require(beam.family=="laser" && beam.IsAnchor && board.Level.GuardianFacesRight(beam),"L430 ray geometry.");
            // Drop one otherwise identical Rocket across the top ray at y=8.5.
            var rocket = board.At(8,9);
            Require(rocket.family=="gem" && board.At(8,8).family=="gem","L430 Rocket test needs two free cells.");
            rocket.family="power";
            rocket.power=4;
            rocket.color=-1;
            var result = board.UseBooster(BoosterKind.Hammer,8,8,new BoosterInventory());
            var fall = result.steps.First(step=>step.motion.Any(m=>m.id==rocket.id));
            Require(fall.laserInterceptions.Any(i=>i.powerId==rocket.id && i.laserId==beam.id)==unroll &&
                fall.after.pieces.Any(p=>p.id==rocket.id && p.y==8 && p.x==8)!=unroll,
                "L430 Blueprint must suppress interception only until the laser is exposed.");
        }

        static void CoveredLayers()
        {
            var ghost = new BoardModel(Read(410));
            var box = ghost.Pieces.Values.First(p=>p.family=="ghostbox");
            var covered = Strike(ghost,box);
            Require(Goal(covered.after,"ghost")==50 && Goal(covered.after,"snow")==45 &&
                covered.after.snowmanCells.Length==32 && covered.collections.Count==0,
                "Pinned sheet paid a Ghost or Snow target.");
            var laser = new BoardModel(Read(430));
            var top = laser.Level.blueprints[0];
            Require(laser.Snapshot().pieces.Count(p=>p.family=="blueprint" && p.color>=0)==24,
                "L430 concealed tiles missing.");
            BoardStep reveal = null;
            foreach (var target in top.pins) reveal = Strike(laser,target);
            Require(reveal.after.pieces.Count(p=>p.family=="gem" && p.x<4 && p.y>=4)==24 &&
                Goal(reveal.after,"laser")==3 && Goal(reveal.after,"mummy")==27 &&
                Goal(reveal.after,"watchlantern")==9 && Goal(reveal.after,"floor")==27,
                "L430 reveal changed a protected target or lost a hidden tile.");
            Restore(laser);

            var bell = new BoardModel(Read(450));
            var cabinet = bell.Pieces.Values.First(p=>p.family=="stormbell" && p.IsAnchor);
            var sheet = Strike(bell,cabinet);
            Require(sheet.winterChanges.Single().kind=="pin" && sheet.damage.Count==0 &&
                Goal(sheet.after,"stormbell")==4 && Goal(sheet.after,"snow")==46,
                "L450 contact penetrated the sheet and hit the Bell or Snow.");
        }

        static void SnowKeyFlight()
        {
            // The right-hand sheet conceals three keys. First expose the
            // upper key's head, then remove its Snowman and the ground.
            var level = Read(450);
            var board = new BoardModel(level);
            var tail = new Cell(6,6);
            var sheet = level.blueprints.Single(s => s.pins.Any(p => p.x == tail.x && p.y == tail.y));
            foreach (var pin in sheet.pins) Strike(board,pin);
            var first = Strike(board,tail);
            Require(first.winterChanges.Single().kind=="snowman" && first.after.diamondKeyCells.Length==3 &&
                first.damage.All(hit => hit.family!="diamondkey"), "L450 key released through intact Snow.");
            var clear = Strike(Restore(board),tail);
            var snow = clear.winterChanges.Single(c => c.kind=="snow" && c.x==tail.x && c.y==tail.y);
            var key = clear.damage.Single(hit => hit.family=="diamondkey");
            var dial = clear.damage.Single(hit => hit.family=="diamondcase" && hit.id==key.id);
            var jewel = clear.collections.Single(c => c.family=="diamondcase");
            Require(snow.time>0 && key.time>=snow.time &&
                Math.Abs(dial.time-key.time-BoardModel.DiamondKeyFlightSeconds)<.0001f &&
                jewel.launch>=dial.time && clear.after.diamondKeyCells.Length==2 &&
                Goal(clear.before,"diamondcase")==Goal(clear.after,"diamondcase")+1,
                "L450 last Snow contact must precede the key flight, dial and jewel award.");

            var view = new BoardPresentation { columns=level.columns, rows=level.rows };
            view.ConfigureChapterNine(level);
            typeof(BoardPresentation).GetMethod("ConfigureRainKeys",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(view,new object[] {level});
            view.Add(clear,0);
            var covered = view.Sample(clear,clear.before,snow.time-.02f,0);
            Require(covered.Any(d=>d.key=="rainKeyBow" && d.x==7 && d.y==6) &&
                !covered.Any(d=>d.key=="rainKeyTip" && d.x==tail.x && d.y==tail.y),
                "L450 must show only the exposed key head until the ground clears.");
            var flight = view.Sample(clear,clear.before,key.time+.08f,0);
            Require(flight.Any(d=>d.key=="rainKeyBow" && d.order==44) &&
                flight.Any(d=>d.key=="rainKeyTip" && d.order==44),
                "L450 must launch the whole key after clearing the ground.");
        }

        static void LockerDelivery()
        {
            // Isolate the late L440 position on the real mask and inlets. The
            // two upper vaults and the lower coin payloads have been removed.
            var level = Read(440);
            var lanterns = new[] {
                new ObstacleCell { family="watchlantern", hp=2, x=1, y=7 },
                new ObstacleCell { family="watchlantern", hp=2, x=7, y=6 }
            };
            level.emeraldSleeveLayers = 0;
            level.referenceVault = null;
            level.additionalReferenceVaults = null;
            level.obstacles = level.obstacles.Where(p=>p.family=="locker").Concat(lanterns).ToArray();
            level.goals = new[] { new Goal { family="lockergem", count=1 }, new Goal { family="watchlantern", count=2 } };
            level.initialTiles = level.activeCells.Where(c=>!level.obstacles.Any(o=>o.x==c.x && o.y==c.y))
                .Select(c=>new GemCell { x=c.x, y=c.y, color=level.activeColors[(c.x+2*c.y)%4] }).ToArray();
            var board = Restore(new BoardModel(level));
            Strike(board,new Cell(1,1));
            Require(board.At(1,7)?.family=="watchlantern" && board.At(1,4)?.family=="gem",
                "The temporary inlet must supply the pocket while the Locker remains.");
            var last = Strike(board,new Cell(1,6));
            Require(last.after.pieces.All(p=>p.family!="locker") && Goal(last.after,"lockergem")==0,
                "The final locker contact left a blocked bank.");
            board = Restore(board);
            for (int i=0; i<5 && board.Status=="Playing"; i++)
                foreach (var target in new[]{new Cell(1,1),new Cell(7,0)})
                    if (board.At(target.x,target.y)?.family=="gem" &&
                        board.Pieces.Values.Any(p=>p.family=="watchlantern" && p.x==target.x)) Strike(board,target);
            Require(board.Goals["watchlantern"]==0 && board.Status=="Won",
                "A temporary inlet still prevented Watch Lantern delivery after the bank opened.");

            var bank = new BoardModel(Read(415));
            var pinned = Strike(bank,bank.Pieces.Values.First(p=>p.family=="locker"));
            Require(Goal(pinned.after,"lockergem")==70 && pinned.winterChanges.Single().kind=="pin",
                "L415 paid a locker goal through the pinned Blueprint.");
        }

        static void HiddenCamera()
        {
            var board = new BoardModel(Read(445));
            var pair = board.LegalSwaps().First();
            var gem = board.Pieces.Values.First(p=>p.family=="gem" && pair.All(c=>p.x!=c.x || p.y!=c.y));
            gem.family="power";
            gem.power=4;
            gem.color=-1;
            var move = board.Swap(pair[0].x,pair[0].y,pair[1].x,pair[1].y);
            Require(move.accepted && board.Snapshot().blueprintPins.Any(p=>p.sheet==0) &&
                !board.Pieces.Values.Any(p=>p.CameraTargeted || p.CameraBound),
                "A hidden Camera targeted a power-up.");
        }

        public static void Run()
        {
            Require(new BoardModel(Read(400)).Checkpoint().version==16,"Chapter 8 checkpoint version changed.");
            Snow();
            Pins();
            CoveredLayers();
            SnowKeyFlight();
            LaserBarrier(false);
            LaserBarrier(true);
            LockerDelivery();
            HiddenCamera();
            Debug.Log("CHAPTER9_MECHANICS_OK Snow layers, growth, pin identities, protection, unrolling, debris trajectories, tool receipts and checkpoint replay.");
        }
    }
}
#endif
