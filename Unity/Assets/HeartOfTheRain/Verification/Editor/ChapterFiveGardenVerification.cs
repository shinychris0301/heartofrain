#if UNITY_EDITOR
using System;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class ChapterFiveGardenVerification
    {
        public static void Run()
        {
            CheckBloom();
            CheckFallingAndOpeningPowers();
            CheckSpikeTrap();
            AuditChapterFiveInteractions();
            CheckLiveReservoirReplacement();
            SpringReservoirVerification.Run();
            Debug.Log("CHAPTER5_GARDEN_OK bloom capture, grouped release, retained power type, trap floor, direct hit, match immunity, checkpoint and reservoir");
        }

        public static void AuditChapterFiveInteractions()
        {
            var source = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C05_L231.json");
            var level = JsonUtility.FromJson<LevelData>(source.text);
            CheckLegacyHeldBlooms(level);
            foreach (int seed in new[] { level.tileSeed }.Concat(level.retryOpeningSeeds))
            {
                var board = new BoardModel(level, (uint)seed);
                Require(board.TryPlaceStartingPowers(new[] { 4,21,7 }, out var error), error);
                var first = board.Swap(5,6,5,5);
                var catchPhase=first.steps.Single(step=>step.kind=="bloomCapture");
                var bite=catchPhase.motion.Single();
                Require(bite.fromX==4 && bite.fromY==4 && bite.toX==5 && bite.toY==4 &&
                    catchPhase.removed.Single().piece.y==4 && board.Goals["bloom"]==29,
                    "The lower flower must catch the power after it drops into the adjacent cell.");
                CheckBitePoses(catchPhase,bite,level);
                var pacedBite=BoardPlayback.Build(first.steps,level).Single(step=>step.kind=="bloomCapture");
                var pacedMotion=pacedBite.motion.Single();
                Require(Mathf.Abs(pacedBite.duration-.36f)<.001f&&Mathf.Abs(pacedMotion.seconds-.1152f)<.001f&&
                    pacedBite.removed.Single().time==pacedMotion.seconds&&pacedBite.damage.Single().time==pacedMotion.seconds&&
                    ReferenceEquals(catchPhase.after,pacedBite.after),"The quicker visible bite must preserve the board result and retire the power at contact.");
                CheckBitePoses(pacedBite,pacedMotion,level);
                board=Restore(board);
                var second = board.Swap(7,5,7,4);
                Require(first.accepted && second.accepted, "Both recorded flower gestures must complete.");
                var delivery = second.steps.Single(step => step.kind == "startingPowers");
                var landed = delivery.created.Where(p => p.family == "power").ToArray();
                Require(landed.Length == 3, "The probe needs three delivered starting powers.");
                int beside = landed.Count(p => delivery.after.pieces.Any(other => other.family == "bloom" &&
                    other.power < 0 && Math.Abs(p.x-other.x) + Math.Abs(p.y-other.y) == 1));
                int retained = landed.Count(p => board.Pieces.Values.Any(other => other.id == p.id && other.family == "power"));
                var release=second.steps.First(step=>step.emissions?.Any(e=>e.payload==ChapterPayload.BloomPower)==true);
                var flight=release.emissions.First(e=>e.payload==ChapterPayload.BloomPower);
                var arc=new BoardPresentation {columns=level.columns,rows=level.rows};
                arc.Add(release,0);
                var apex=arc.Sample(release,release.before,Mathf.Lerp(flight.launch,flight.arrival,.45f),0)
                    .Single(d=>d.pieceId==flight.targetId && d.order==49);
                Require(apex.x>4.8f && apex.x<5f && apex.y>5.85f && apex.y<6.05f,
                    "The released power must pass almost two rows above its socket on its way right.");
                var landedPower=arc.Sample(release,release.before,flight.arrival+.012f,0)
                    .Single(d=>d.pieceId==flight.targetId && d.order==10);
                Require(landedPower.x==flight.x && landedPower.y==flight.y &&
                    landedPower.atlas==BoardPresentation.PowerAtlas(flight.socket) && landedPower.sx>=apex.sx,
                    "The freed power must stay fully formed when its flight hands off to the resting body.");
                var chestCatch=second.steps.SkipWhile(step=>step!=delivery).Skip(1).First();
                Require(flight.sourceX==4 && flight.sourceY==4 && flight.x==6 && flight.y==3 &&
                    beside==3 && retained==0 && chestCatch.kind=="bloomCapture" && chestCatch.removed.Count==3,
                    "Tutorial release and the three chest catches must reproduce the recorded landings.");
                foreach(var piece in landed)
                {
                    var lunge=chestCatch.motion.Single(m=>m.toX==piece.x && m.toY==piece.y);
                    Require(chestCatch.after.pieces.Single(p=>p.id==lunge.id).power==piece.power &&
                        chestCatch.removed.Single(r=>r.piece.id==piece.id).piece.power==piece.power,
                        "A simultaneous bite must conserve the captured power's kind.");
                }
                Restore(board);
                Debug.Log($"CHAPTER5_AUDIT_BLOOM seed={seed} delivered={landed.Length} besideOpenFlower={beside} " +
                    $"stillOnBoard={retained} flowerGoal={board.Goals["bloom"]} release={flight.sourceX},{flight.sourceY}->{flight.x},{flight.y}");
            }

            var arena = Fixture(235);
            arena.goals = new[] { new Goal { family="spiketrap", count=1 } };
            arena.spikeTrapCells = new[] { new Cell(2,2) };
            arena.initialPowerUps = new[] { new OpeningPowerCell {x=2,y=1,kind=21} };
            arena.initialTiles = Gems(arena);
            var traps = new BoardModel(arena);
            var blast = traps.Tap(2,1);
            Require(blast.accepted && traps.At(2,2)?.family == "spiketrap" && traps.Goals["spiketrap"]==1,
                "A Bomb next to the flat plate must raise it.");
            Require(traps.InjectReviewPower(2,1,21), "The second Bomb needs a regular tile next to the raised plate.");
            var nextBlast = traps.Tap(2,1);
            Require(nextBlast.accepted && traps.Goals["spiketrap"]==0 &&
                nextBlast.steps.SelectMany(step=>step.collections).Count(item=>item.family=="spiketrap")==1,
                "The second Bomb must remove the raised plate and collect it once.");
            Debug.Log("CHAPTER5_AUDIT_PLATE two direct Bomb hits, first raised the plate, second collected once");
            AuditPlatePowerContacts();
        }

        static void AuditPlatePowerContacts()
        {
            foreach (int kind in new[] { 4, 5, 7, 11, 16, 21 })
            {
                var level = Fixture(235);
                level.spikeTrapCells = new[] { new Cell(2,2), new Cell(4,4) };
                level.goals = new[] { new Goal { family="spiketrap",count=2 } };
                level.initialPowerUps = new[] { new OpeningPowerCell { x=2,y=2,kind=kind } };
                level.initialTiles = Gems(level);
                var board = new BoardModel(level);
                var turn = board.Tap(2,2);
                var hits = turn.steps.SelectMany(step=>step.damage).Where(hit=>hit.family=="spiketrap").ToArray();
                Require(turn.accepted && hits.Any(hit=>hit.x==2 && hit.y==2 && hit.afterHP==1),
                    $"A type {kind} activation above a flat plate must expose its thorns.");
                Require(hits.GroupBy(hit=>new { hit.x,hit.y,hit.activation }).All(group=>group.Count()==1),
                    $"A single type {kind} stroke damaged the same plate twice.");
                Require(2-board.Goals["spiketrap"]==hits.Count(hit=>hit.afterHP==0) &&
                    board.Goals["spiketrap"]==board.FlatTraps.Count+board.Pieces.Values.Count(p=>p.family=="spiketrap"),
                    "Plate objective and board content diverged.");
                Restore(board);
            }
            Debug.Log("CHAPTER5_PLATE_CONTACTS_OK six standalone power types raised their origin plate, conserved the objective and restored.");
        }

        [Serializable] sealed class LegacyHeldBlooms { public BoardCheckpoint[] states; }

        static void CheckLegacyHeldBlooms(LevelData level)
        {
            // Captured at move one by the frozen Android QA assembly before the landing rule changed.
            var file=UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(
                "Assets/HeartOfTheRain/Verification/Editor/LegacyHeldBlooms231.json");
            var cases=JsonUtility.FromJson<LegacyHeldBlooms>(file.text).states;
            Require(cases.Length==2,"The archive must cover the first visit and a visit with three pending starters.");
            foreach(var state in cases)
            {
                var board=BoardModel.FromGameplayCheckpoint402(level,state);
                var held=board.At(4,4);
                Require(state.version==13 && board.Turn==1 && board.Moves==22 && board.Goals["bloom"]==29 &&
                    held?.family=="bloom" && held.id==76 && held.hp==1 && held.power==11 &&
                    JsonUtility.ToJson(board.Checkpoint())==JsonUtility.ToJson(state),
                    "The stored board, flower, held power, RNG and pending grants must survive the upgrade.");
                var next=board.Swap(7,5,7,4);
                var release=next.steps.Where(step=>step.emissions!=null).SelectMany(step=>step.emissions)
                    .Single(e=>e.payload==ChapterPayload.BloomPower && e.sourceId==held.id);
                Require(next.accepted && board.Moves==21 && release.socket==11 && release.x==6 && release.y==3,
                    "An old held flower must free its original power exactly once on the next teaching swipe.");
                int expected=state.deferredStartingPowers?.Length??0;
                Require(next.steps.Where(s=>s.kind=="startingPowers").Sum(s=>s.created.Count)==expected &&
                    (board.Checkpoint().deferredStartingPowers?.Length??0)==0,
                    "Legacy pending starters must be delivered once, with no grants on an unboosted visit.");
                Restore(board);
            }
            Debug.Log("CHAPTER5_OLD_BLOOM_OK two unmodified v13 boards restored, held Seeker released once, pending grants conserved");
        }

        static void CheckBitePoses(BoardStep capture,HeartOfTheRain.M46.Motion bite,LevelData level)
        {
            var presentation=new BoardPresentation {columns=level.columns,rows=level.rows};
            presentation.Add(capture,0);
            int powerId=capture.removed.Single().piece.id;
            float scale=capture.duration/.5f;
            var approach=presentation.Sample(capture,capture.before,.09f*scale,0);
            var head=approach.Single(d=>d.pieceId==bite.id && d.key.StartsWith("bloomHead_"));
            var waiting=approach.Single(d=>d.pieceId==powerId && d.order==10);
            Require(head.x>4.4f && head.x<5 && waiting.x==5 && waiting.y==4,
                "The petal head must travel while the power waits at its landing cell.");
            var closed=presentation.Sample(capture,capture.before,.19f*scale,0);
            Require(closed.Any(d=>d.key=="bloomHead_bloom_bare_held" && d.x>4.95f) &&
                closed.Any(d=>d.key=="bloomRoot_bloom_bare_held" && d.x==4 && d.y==4) &&
                !closed.Any(d=>d.pieceId==powerId && d.order==10),
                "The split flower must bite at the landing cell with its base still in the bed.");
            var retract=presentation.Sample(capture,capture.before,.43f*scale,0);
            Require(retract.Any(d=>d.key=="bloomHead_bloom_bare_held" && d.x>4 && d.x<4.2f),
                "The closed bud must retract towards its socket.");
            typeof(BoardPresentation).GetField("ChapterFourReducedMotion",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(presentation,true);
            var reduced=presentation.Sample(capture,capture.before,.19f*scale,0);
            Require(reduced.Any(d=>d.pieceId==bite.id && d.key=="bloom_bare_held" && d.x==4 && d.y==4),
                "Reduced motion must preserve the state change in the flower's own cell.");
        }

        static void CheckFallingAndOpeningPowers()
        {
            var level=Fixture(232);
            level.goals=new[]{new Goal {family="bloom",count=1}};
            level.obstacles=new[]{new ObstacleCell {family="bloom",x=0,y=1,hp=2}};
            level.initialPowerUps=new[]{new OpeningPowerCell {x=1,y=3,kind=4}};
            level.initialTiles=Gems(level);
            var board=new BoardModel(level);
            var stock=new BoosterInventory {hammer=2};
            var firstDrop=board.UseBooster(BoosterKind.Hammer,1,0,stock);
            Require(firstDrop.accepted && board.At(1,2)?.family=="power" && board.At(0,1).power<0,
                "The existing power must stay free when it lands diagonally from a flower.");
            board=Restore(board);
            var secondDrop=board.UseBooster(BoosterKind.Hammer,1,0,stock);
            Require(secondDrop.steps.Any(s=>s.kind=="bloomCapture") && board.At(0,1).power==4,
                "Falling into an adjacent cell must trigger a catch without a match birth.");
            Restore(board);

            level.obstacles[0].x=1;
            level.obstacles[0].y=2;
            level.initialPowerUps=Array.Empty<OpeningPowerCell>();
            level.initialTiles=Gems(level);
            board=new BoardModel(level);
            Require(board.TryPlaceStartingPowers(new[]{21},out var error,out var opening),error);
            Require(opening?.steps.Any(s=>s.kind=="bloomCapture")==true && board.At(1,2).power==21 &&
                board.Turn==0 && board.Moves==30 && board.Goals["bloom"]==1,
                "A start-of-level grant must be caught before the first move and supply its animation.");
            board=Restore(board);
            Require(!board.TryPlaceStartingPowers(new[]{21},out _),"Restoring must not redeliver the starting grant.");
        }

        static void CheckLiveReservoirReplacement()
        {
            var asset=UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C05_L202.json");
            var level=JsonUtility.FromJson<LevelData>(asset.text);
            var board=new BoardModel(level,202037);
            int[,] moves={{2,4,2,5},{2,3,3,3},{2,4,3,4},{1,4,2,4}};
            for(int i=0;i<moves.GetLength(0);i++)
            {
                var turn=board.Swap(moves[i,0],moves[i,1],moves[i,2],moves[i,3]);
                Require(turn.accepted && board.Status!="Engine fault","Reservoir color-clear route failed at turn "+i);
                board=Restore(board);
            }
            Require(board.Moves==level.movesProposal-4,"The reservoir replacement regression must use four paid moves.");
        }

        static void CheckBloom()
        {
            var level = Fixture(231);
            var bed = new[] { new Cell(0,1), new Cell(0,2) };
            level.bloomBeds = new[] { new BloomBed { cells=bed } };
            level.goals = new[] { new Goal { family="bloom", count=2 } };
            level.obstacles = bed.Select(c=>new ObstacleCell { family="bloom", x=c.x,y=c.y,hp=2 }).ToArray();
            level.initialPowerUps = new[] { new OpeningPowerCell { x=4, y=0, kind=4 } };
            level.initialTiles = Gems(level);
            int[,] colors = { {2,4,1,4,0}, {0,2,2,5,5}, {0,4,2,1,1}, {5,2,5,5,2}, {4,1,4,1,2} };
            foreach (var gem in level.initialTiles) gem.color=colors[gem.y,gem.x];
            level.spawnPoints=Array.Empty<Cell>();

            var board = new BoardModel(level);
            var match = board.Swap(1,3,1,2);
            var capture = match.steps.SingleOrDefault(step=>step.kind=="bloomCapture");
            Require(capture != null,"Expected a capture after the square match. " + match.reason + " " +
                string.Join(",",match.steps.Select(step=>step.kind)));
            var held = capture.removed.Single().piece;
            var target = capture.damage.Single();
            Require(match.accepted && held.family=="power" && board.At(target.x,target.y)?.power==held.power &&
                board.Goals["bloom"]==2,"The adjacent Bloom must retain the power kind through capture.");
            board = Restore(board);
            var hammer = new BoosterInventory { hammer=2 };
            var release = board.UseBooster(BoosterKind.Hammer,target.x,target.y,hammer);
            Require(release.accepted && release.steps.Any(step=>step.created.Any(p=>p.family=="power" && p.power==held.power)) &&
                board.At(target.x,target.y)?.family=="bloomsoil" && board.Goals["bloom"]==1,
                "A cleared Bloom must release its stored item and leave its bed closed.");
            board = Restore(board);
            var last = board.Pieces.Values.Single(p=>p.family=="bloom");
            var finish = board.UseBooster(BoosterKind.Hammer,last.x,last.y,hammer);
            Require(finish.accepted && board.Status=="Won" && !board.Pieces.Values.Any(p=>p.family=="bloomsoil"),
                "Clearing the last flower must open every empty socket.");
        }

        static void CheckSpikeTrap()
        {
            var level = Fixture(235);
            level.goals = new[] { new Goal {family="spiketrap",count=2} };
            level.spikeTrapCells = new[] { new Cell(0,0), new Cell(2,0) };
            level.initialPowerUps = new[] { new OpeningPowerCell {x=0,y=0,kind=4},new OpeningPowerCell {x=1,y=4,kind=5} };
            level.initialTiles = Gems(level);
            var board = new BoardModel(level);
            Require(board.At(2,0).family=="gem" && board.FlatTraps.Count==2,"Flat traps must permit ordinary tile occupancy.");
            var raise = board.Tap(0,0);
            Require(raise.accepted && board.Goals["spiketrap"]==2 && board.FlatTraps.Count==0 &&
                board.At(0,0)?.family=="spiketrap" && board.At(2,0)?.family=="spiketrap",
                "One Rocket raises both plates, including its own cell, without collecting them.");
            board = Restore(board);
            var adjacent = Restore(board);
            // Isolate a three-tile match immediately above the raised plate.
            foreach (var piece in adjacent.Pieces.Values.Where(p=>p.family=="gem"))
                piece.color=level.activeColors[(piece.x+2*piece.y)%4];
            adjacent.At(1,1).color=2;
            adjacent.At(2,1).color=2;
            adjacent.At(3,1).color=4;
            adjacent.At(3,2).color=2;
            var touch=adjacent.Swap(3,2,3,1);
            Require(touch.accepted && touch.steps.Any(step=>step.kind=="match") &&
                adjacent.Goals["spiketrap"]==2 && adjacent.At(2,0)?.family=="spiketrap",
                "A three-tile match next to the raised plate must leave it intact.");
            var stock = new BoosterInventory { hammer=1 };
            var tool = board.UseBooster(BoosterKind.Hammer,2,0,stock);
            Require(!tool.accepted && stock.hammer==1,"An ineffective single-cell Hammer should preserve stock.");
            Require(board.InjectReviewPower(2,1,5), "Expected an ordinary tile above a raised trap.");
            var clear = board.Tap(2,1);
            Require(clear.accepted && board.Goals["spiketrap"]==1 &&
                clear.steps.SelectMany(step=>step.collections).Count(item=>item.family=="spiketrap")==1,
                "The next Rocket must collect only the intersected raised plate.");
            Restore(board);
        }

        static LevelData Fixture(int level)
        {
            var cells = (from y in Enumerable.Range(0,5) from x in Enumerable.Range(0,5) select new Cell(x,y)).ToArray();
            return new LevelData { id=$"C05_L{level}", globalLevel=level, chapterFiveVersion=1, chapterTwoReferenceVersion=1,
                columns=5,rows=5,tilePaletteVersion=1,tileSeed=57123,activeColors=new[]{1,2,4,5}, movesProposal=30,
                obstacles=Array.Empty<ObstacleCell>(), activeCells=cells,spawnPoints=Enumerable.Range(0,5).Select(x=>new Cell(x,4)).ToArray() };
        }

        static GemCell[] Gems(LevelData level) => level.activeCells
            .Where(c=>!level.obstacles.Any(o=>o.x==c.x&&o.y==c.y)&&!level.initialPowerUps.Any(p=>p.x==c.x&&p.y==c.y))
            .Select(c=>new GemCell{x=c.x,y=c.y,color=level.activeColors[(c.x+2*c.y)%4]}).ToArray();

        static BoardModel Restore(BoardModel board)
        {
            var json = JsonUtility.ToJson(board.Checkpoint());
            var restored = BoardModel.FromCheckpoint(board.Level,JsonUtility.FromJson<BoardCheckpoint>(json));
            Require(JsonUtility.ToJson(restored.Checkpoint())==json,"Chapter 5 checkpoint state must round-trip.");
            return restored;
        }

        static void Require(bool passed,string message)
        {
            if (!passed) throw new InvalidOperationException(message);
        }
    }
}
#endif
