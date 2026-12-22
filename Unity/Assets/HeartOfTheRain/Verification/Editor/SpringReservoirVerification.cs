#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class SpringReservoirVerification
    {
        const int TankX = 3;
        const int TankY = 3;

        public static void Run()
        {
            CheckReferenceCapsuleGravity();
            var adjacent = new BoardModel(Fixture());
            adjacent.ValidateCampaignOpening();
            var swap = adjacent.Swap(1, 4, 1, 3);
            var match = swap.steps.First(step => step.kind == "match");
            var matchHit = match.damage.Single(hit => hit.family == "springreservoir");
            Need(swap.accepted && adjacent.Moves == 29 && matchHit.beforeHP == 4 && matchHit.afterHP == 3 &&
                adjacent.Goals["riverfish"] == 4, "Adjacent match should crack the tank once.");

            var rocket = new BoardModel(Fixture(rocket: true));
            rocket.ValidateCampaignOpening();
            var input = new LiveBoardInput(rocket, rocket.At(0, TankY), null);
            var tap = rocket.Tap(0, TankY);
            var wave = tap.steps.First(step => step.kind == "power");
            var rocketHit = wave.damage.Single(hit => hit.family == "springreservoir");
            var contacts = LivePowerPlan.Contacts(wave.powerPlan, input, "fixture");
            Need(tap.accepted && rocket.Moves == 29 && rocketHit.beforeHP == 4 && rocketHit.afterHP == 3 &&
                contacts.Any(contact => contact.x == TankX && contact.y == TankY) &&
                contacts.Any(contact => contact.x == TankX + 1 && contact.y == TankY),
                "A Rocket crossing both tank cells should charge the footprint once.");

            var board = new BoardModel(Fixture(isolated: true));
            var stock = new BoosterInventory { hammer = 16 };
            int rootId = board.At(TankX, TankY).id;
            for (int hp = 3; hp > 0; hp--)
            {
                var step = Hammer(board, stock, TankX + 1, TankY + 1);
                Need(step.damage.Single().id == rootId && board.At(TankX, TankY).hp == hp &&
                    board.At(TankX + 1, TankY + 1).hp == hp, "A footprint member hit must update the entire tank.");
                Need(step.collections.Count == 0 && step.created.Count == 0, "Partial tank damage must preserve its payload.");
                board = Restore(board, 4);
            }

            var breakTank = Hammer(board, stock, TankX + 1, TankY + 1);
            Need(breakTank.removed.Single().piece.id == rootId && breakTank.created.Count == 2 &&
                breakTank.created.All(piece => piece.family == "fishcapsule" && piece.hp == 2) &&
                breakTank.emissions.Count == 2 && breakTank.emissions.All(flight => flight.payload == ChapterPayload.ReservoirCapsule) &&
                breakTank.collections.Count == 0, "The tank should release exactly two capsules.");
            var flightView = new BoardPresentation { columns=9, rows=9 };
            flightView.Add(breakTank,0);
            var firstCase = breakTank.emissions[0];
            float firstLift = firstCase.contact + .035f;
            Need(flightView.Sample(breakTank,breakTank.before,firstCase.contact+.06f,0)
                .Count(d=>d.order==49 && d.key=="fishcapsule_sealed")==2,
                "Both closed capsules should be visible in the opening spray, before their original launch markers.");
            DrawSprite FlyingCase(float progress) => flightView.Sample(breakTank,breakTank.before,
                Mathf.Lerp(firstLift, firstCase.arrival, progress),0)
                .Single(d=>d.pieceId==firstCase.targetId && d.order==49 && d.key=="fishcapsule_sealed");
            Need(FlyingCase(.38f).sx > 2.64f && FlyingCase(.98f).sx < 2.02f,
                "The opaque capsule should expand to 133% of landing size and settle back during its flight.");
            board = Restore(board, 4);

            int remaining = 4;
            for (int y = TankY; y <= TankY + 1; y++)
            {
                int capsuleId = board.At(TankX, y).id;
                var open = Hammer(board, stock, TankX + 1, y);
                Need(open.damage.Single().id == capsuleId && board.At(TankX, y).hp == 1 &&
                    board.At(TankX + 1, y).hp == 1 && (open.emissions?.Count ?? 0) == 0,
                    "Hitting the far cell should unseal its capsule without releasing the fish early.");
                board = Restore(board, remaining);

                var release = Hammer(board, stock, TankX + 1, y);
                Need(release.removed.Single().piece.id == capsuleId && release.created.Count == 2 &&
                    release.created.All(piece => piece.family == "riverfish" && piece.hp == 2 && piece.FootprintOwnerId == 0) &&
                    release.emissions.Count == 2 && release.emissions.All(flight => flight.payload == ChapterPayload.ReservoirFish &&
                        flight.launch > flight.contact && flight.arrival > flight.launch) && release.collections.Count == 0,
                    "The opened capsule should release two separately timed fish.");
                board = Restore(board, remaining);

                foreach (int id in release.created.Select(piece => piece.id))
                {
                    var target = board.Pieces.Values.Single(piece => piece.id == id);
                    var swell = Hammer(board, stock, target.x, target.y);
                    Need(swell.damage.Single().afterHP == 1 && swell.collections.Count == 0, "A fish must swell before collection.");
                    board = Restore(board, remaining);
                    target = board.Pieces.Values.Single(piece => piece.id == id);
                    var collect = Hammer(board, stock, target.x, target.y);
                    Need(collect.collections.Single().family == "riverfish" && collect.collections[0].amount == 1 &&
                        collect.collections[0].arrival > collect.removed.Single().time, "A fish must collect exactly once on its last hit.");
                    CheckFishCollection(collect);
                    board = Restore(board, --remaining);
                }
            }

            Need(board.Status == "Won" && board.Moves == 30 && board.Turn == 0 && stock.hammer == 0,
                "Sixteen valid controlled contacts should finish one reservoir while preserving moves.");
            Debug.Log("CHAPTER5_RESERVOIR_MODEL_OK adjacency, Rocket footprint, capsule side hits, 16 contacts, fish conservation and 16 checkpoint round-trips");
        }

        static BoardModel LoadedCapsules(bool horizontal, bool maskUnderRightSide=false)
        {
            var level=Fixture();
            level.chapterTwoReferenceVersion=1;
            if(maskUnderRightSide)
            {
                level.activeCells=level.activeCells.Where(c=>c.x!=TankX+1 || c.y!=TankY-1).ToArray();
                level.initialTiles=level.initialTiles.Where(c=>c.x!=TankX+1 || c.y!=TankY-1).ToArray();
            }
            var saved=new BoardModel(level).Checkpoint();
            var cells=saved.board.pieces.Where(p=>p.family=="springreservoir").ToArray();
            foreach(var p in cells)
            {
                var anchor=horizontal ? cells.Single(other=>other.x==TankX && other.y==p.y) :
                    cells.Single(other=>other.x==p.x && other.y==TankY);
                p.family="fishcapsule";
                p.ownerId=anchor.id;
                p.horizontal=horizontal;
                p.hp=(horizontal?p.y==TankY:p.x==TankX)?2:1;
            }
            return BoardModel.FromCheckpoint(level,saved);
        }

        static void CheckReferenceCapsuleGravity()
        {
            foreach(bool horizontal in new[]{true,false})
            {
                var board=LoadedCapsules(horizontal);
                var anchors=board.Pieces.Values.Where(p=>p.IsAnchor && p.family=="fishcapsule")
                    .Select(p=>p.Copy()).ToArray();
                Need(board.InjectReviewPower(0,TankY-1,4),"The supporting row must accept a horizontal Rocket.");
                var turn=board.Tap(0,TankY-1);
                var fall=turn.steps.First(s=>s.motion.Any(m=>m.id==anchors[0].id));
                foreach(var anchor in anchors)
                {
                    var lowered=fall.after.pieces.Single(p=>p.id==anchor.id);
                    var member=fall.after.pieces.Single(p=>p.ownerId==anchor.id && !p.IsAnchor);
                    Need(lowered.y==anchor.y-1 && lowered.x==anchor.x && lowered.hp==anchor.hp &&
                        member.y==lowered.y+(horizontal?0:1) && member.x==lowered.x+(horizontal?1:0) &&
                        member.hp==anchor.hp, "A sealed or open two-cell capsule must fall as a rigid unit.");
                }
                Need(turn.accepted && fall.after.goals.Single(g=>g.family=="riverfish").count==4,
                    "Moving capsules must conserve their payloads.");
                Restore(board,board.Goals["riverfish"]);
                if(horizontal)
                {
                    var contacts=new BoardStep {kind="match",before=turn.steps.First().before,after=fall.before,duration=.66f};
                    foreach(var gap in new[]{new {x=TankX,t=.09f},new {x=TankX+1,t=.58f}})
                        contacts.removed.Add(new Removed{piece=new Piece{family="gem",x=gap.x,y=TankY-1},
                            cause="match",time=gap.t});
                    var merged=BoardPlayback.Build(new[]{contacts,fall},board.Level,false,false)
                        .Single(s=>s.motion.Any(m=>m.id==anchors[0].id));
                    var lower=anchors.Single(p=>p.y==TankY);
                    Need(merged.motion.Single(m=>m.id==lower.id).delay>=.579f,
                        "A horizontal capsule must wait for the later of its two support releases.");
                }
            }
            foreach(bool masked in new[]{false,true})
            {
                var board=LoadedCapsules(true,masked);
                var anchor=board.At(TankX,TankY);
                var turn=board.UseBooster(BoosterKind.Hammer,TankX,TankY-1,new BoosterInventory{hammer=1});
                Need(turn.accepted && !turn.steps.Any(s=>s.motion.Any(m=>m.id==anchor.id)) &&
                    board.At(TankX,TankY)?.id==anchor.id, "One supported or off-mask half must hold the whole capsule.");
            }
            Debug.Log("CHAPTER5_CAPSULE_GRAVITY_OK both axes, both stages, rigid support, mask, two-lane timing and checkpoint");
        }

        static void CheckFishCollection(BoardStep step)
        {
            var view = new BoardPresentation { columns=9,rows=9 };
            view.Add(step,0);
            var receipt=step.collections.Single();
            Need(Mathf.Abs(receipt.launch-step.removed.Single().time)<.001f, "The released fish should appear on contact.");
            DrawSprite Fish(float phase) => view.Sample(step,step.before,
                Mathf.Lerp(receipt.launch,receipt.arrival,phase),0).Single(d=>d.uiOverlay && d.key=="riverfish_free");
            var start=Fish(.01f);
            var puff=Fish(.23f);
            var hold=Fish(.48f);
            var flying=Fish(.85f);
            Need(start.sx < puff.sx && puff.sx > 1.5f && Mathf.Abs(hold.sx-puff.sx)<.001f &&
                Mathf.Abs(puff.x-receipt.x)+Mathf.Abs(puff.y-receipt.y)<.001f &&
                Mathf.Abs(hold.x-receipt.x)+Mathf.Abs(hold.y-receipt.y)<.001f &&
                flying.sx < hold.sx && flying.y > receipt.y + .5f,
                "The fish must swell out of its vessel, hold at the cell and then travel toward the goal.");
            int before=step.before.goals.Single(goal=>goal.family=="riverfish").count;
            int IdleCounter(float time) => view.DisplayGoalsLive(null,step.after,0,time)
                .Single(goal=>goal.family=="riverfish").count;
            Need(IdleCounter(receipt.arrival-.01f)==before && IdleCounter(receipt.arrival+.01f)==before-1,
                "The settled board must hold the visible fish counter until its HUD flight arrives.");
        }

        static BoardStep Hammer(BoardModel board, BoosterInventory stock, int x, int y)
        {
            var turn = board.UseBooster(BoosterKind.Hammer, x, y, stock);
            Need(turn.accepted, "Expected a valid Hammer contact.");
            return turn.steps.Single(step => step.booster?.kind == BoosterKind.Hammer);
        }

        static BoardModel Restore(BoardModel board, int remaining)
        {
            Need(board.Goals["riverfish"] == remaining && board.Pieces.Values.Where(piece => piece.IsAnchor &&
                BoardModel.GoalFamily(piece) == "riverfish").Sum(BoardModel.GoalUnits) == remaining,
                "Remaining goal must equal all still-contained and released fish.");
            string original = JsonUtility.ToJson(board.Checkpoint());
            var saved = JsonUtility.FromJson<BoardCheckpoint>(original);
            Need(saved.version == 13, "Expected the Chapter 5 checkpoint version.");
            var restored = BoardModel.FromCheckpoint(board.Level, saved);
            Need(JsonUtility.ToJson(restored.Checkpoint()) == original, "The reservoir checkpoint failed its round-trip.");
            return restored;
        }

        static LevelData Fixture(bool rocket = false, bool isolated = false)
        {
            bool TankCell(int x, int y) => x >= TankX && x <= TankX + 1 && y >= TankY && y <= TankY + 1;
            var cells = (from y in Enumerable.Range(0, 9)
                         from x in Enumerable.Range(0, 9)
                         where !isolated || x < TankX || TankCell(x, y)
                         select new Cell(x, y)).ToArray();
            int[] colors = { 1, 2, 4, 5 };
            int Color(Cell cell)
            {
                if (cell.y == TankY && cell.x < 3) return cell.x == 1 ? 1 : 2;
                if (cell.x == 1 && cell.y == 4) return 2;
                return colors[(cell.x + 2 * cell.y) % colors.Length];
            }

            return new LevelData
            {
                id = "C05_L201", globalLevel = 201, chapterFiveVersion = 1, tilePaletteVersion = 1,
                columns = 9, rows = 9, movesProposal = 30, tileSeed = 557201, activeCells = cells,
                spawnPoints = Enumerable.Range(0, isolated ? TankX : 9).Select(x => new Cell(x, 8)).ToArray(), activeColors = colors,
                goals = new[] { new Goal { family = "riverfish", count = 4 } },
                obstacles = new[] { new ObstacleCell { family = "springreservoir", x = TankX, y = TankY, hp = 4 } },
                initialTiles = cells.Where(cell => !TankCell(cell.x, cell.y) && !(rocket && cell.x == 0 && cell.y == TankY))
                    .Select(cell => new GemCell { x = cell.x, y = cell.y, color = Color(cell) }).ToArray(),
                initialPowerUps = rocket ? new[] { new OpeningPowerCell { x = 0, y = TankY, kind = 4 } } : Array.Empty<OpeningPowerCell>()
            };
        }

        // Full-replay diagnostics run independently of the small isolated fixtures.
        public static void CheckCampaignRoutes()
        {
            string root=Environment.GetEnvironmentVariable("HOTR_PLAYTEST_SOURCE_ROOT") ??
                Directory.GetParent(Application.dataPath).Parent.FullName;
            int levels=0,turns=0,steps=0,tanks=0,cases=0,collected=0,horizontalFalls=0,verticalFalls=0;
            int Reserve(BoardSnapshot snapshot) => snapshot.goals.Single(g=>g.family=="riverfish").count -
                snapshot.pieces.Where(p=>p.IsAnchor && BoardModel.GoalFamily(p)=="riverfish").Sum(BoardModel.GoalUnits);
            for(int number=201;number<=250;number++)
            {
                var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(root,
                    $"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C05_L{number}.json")));
                if(!level.goals.Any(g=>g.family=="riverfish"))continue;
                var replay=CurrentCampaignReplay.Read(number,root);
                Need(replay.level==number && replay.seed==level.tileSeed && replay.budget==level.movesProposal,
                    $"L{number}: unexpected standard campaign witness.");
                var board=new BoardModel(level,(uint)replay.seed);
                var targets=new HashSet<int>();
                int initial=board.Goals["riverfish"],localFalls=0,localSteps=0;
                foreach(var command in replay.actions)
                {
                    Need(CampaignReplayRules.Apply(board,command,out var turn,out string reason),$"L{number}: {reason}");
                    foreach(var step in turn.steps)
                    {
                        if(step.before==null || step.after==null) continue;
                        string context=$"L{number} turn {board.Turn} {step.kind}";
                        int before=step.before.goals.Single(g=>g.family=="riverfish").count;
                        int after=step.after.goals.Single(g=>g.family=="riverfish").count;
                        int credited=step.collections.Where(c=>c.family=="riverfish").Sum(c=>c.amount);
                        int reserve=Reserve(step.after);
                        Need(before-after==credited && reserve>=0 && reserve<=Reserve(step.before),
                            $"{context}: fish {before}->{after}, credits {credited}, hidden {reserve}.");
                        collected+=credited;
                        if(step.emissions!=null)
                        foreach(var group in step.emissions.Where(e=>e.payload==ChapterPayload.ReservoirCapsule ||
                            e.payload==ChapterPayload.ReservoirFish).GroupBy(e=>e.sourceId))
                        {
                            var footprint=new HashSet<(int,int)>();
                            bool FreeCell(int x,int y) => footprint.Add((x,y)) && level.activeCells.Any(c=>c.x==x && c.y==y);
                            Need(group.Count()==2 && group.All(e=>targets.Add(e.targetId) && FreeCell(e.x,e.y) &&
                                (e.payload!=ChapterPayload.ReservoirCapsule ||
                                 FreeCell(e.x+(e.verticalTarget?0:1),e.y+(e.verticalTarget?1:0)))),
                                $"{context}: illegal or overlapping landing from source {group.Key}.");
                            if(group.First().payload==ChapterPayload.ReservoirCapsule)tanks++;else cases++;
                        }
                        foreach(var path in step.motion)
                        {
                            var anchor=step.before.pieces.FirstOrDefault(p=>p.id==path.id && p.family=="fishcapsule");
                            if(anchor==null)continue;
                            var landed=step.after.pieces.Single(p=>p.id==anchor.id);
                            var half=step.before.pieces.Single(p=>p.ownerId==anchor.id && p.id!=anchor.id);
                            var landedHalf=step.after.pieces.Single(p=>p.id==half.id);
                            Need(path.fromX==path.toX && path.fromY>path.toY && landed.y==path.toY &&
                                landed.hp==anchor.hp && landed.horizontal==anchor.horizontal && landedHalf.x==half.x &&
                                landedHalf.y-half.y==landed.y-anchor.y,$"{context}: malformed fall of capsule {anchor.id}.");
                            if(anchor.horizontal)horizontalFalls++;else verticalFalls++;
                            localFalls++;
                        }
                        localSteps++;
                    }
                    var restored=BoardModel.FromCheckpoint(level,board.Checkpoint());
                    Need(CampaignReplayRules.Fingerprint(board)==CampaignReplayRules.Fingerprint(restored),
                        $"L{number} turn {board.Turn}: checkpoint changed the settled board.");
                    board=restored;
                }
                Need(board.Status=="Won" && board.Goals["riverfish"]==0,$"L{number}: incomplete fish objective.");
                levels++;turns+=replay.actions.Length;steps+=localSteps;
                Debug.Log($"RESERVOIR_ROUTE_LEVEL level={number} seed={replay.seed} initialFish={initial} " +
                    $"turns={replay.actions.Length} steps={localSteps} falls={localFalls}");
            }
            Debug.Log($"RESERVOIR_ROUTE_OK levels={levels} turns={turns} steps={steps} tanksOpened={tanks} " +
                $"casesOpened={cases} fishCollected={collected} horizontalFalls={horizontalFalls} " +
                $"verticalFalls={verticalFalls} checkpoints={turns}");
        }

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
#endif
