#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class ChapterFourObstacleVerification
    {
        public static void Run()
        {
            FrostTrellisResetsAndRestores();
            GroupedFrostCracksLocally();
            BlossomReelDepositsAndClearsPetals();
            ReferenceReelSweepsItsLane();
            ReelSweepsPastCoil();
            RecordedReelLesson();
            CoveredPetalNeedsAnotherImpact();
            RunWatchLantern();
            Debug.Log("CHAPTER4_OBSTACLE_VERIFICATION_PASS");
        }

        public static void RunWatchLantern()
        {
            WatchLanternSuppressesAndDelivers();
            WatchLanternRelightsAfterOnePaidMove();
            ReferenceLanternCatchesAcrossItsRow();
            RecordedLanternLesson();
            Debug.Log("CHAPTER4_WATCH_LANTERN_VERIFIED");
        }

        static void FrostTrellisResetsAndRestores()
        {
            var board = Fixture(161, new[] { Body("frosttrellis", 1, 1, 4) },
                new[] { Target("frosttrellis", 1) }, powers: new[] {
                    new OpeningPowerCell { x = 1, y = 7, kind = 5 }, new OpeningPowerCell { x = 1, y = 6, kind = 5 }
                });
            var first = board.Tap(1,7);
            Need(first.accepted && first.steps.Count(s => s.kind == "power") >= 2 &&
                board.At(1,1).hp == 3 && first.steps.SelectMany(s => s.damage)
                .Count(d => d.family == "frosttrellis" && d.beforeHP > d.afterHP) == 1,
                "A turn removes one Trellis layer even when it hits more than once");
            board = Restore(board);
            Need(board.At(1,1).lastTrellisHit == board.Turn && board.At(1,1).hp == 3,
                "The Trellis restores its damaged phase and turn");
            int before = board.Turn;
            Need(!board.Tap(1,1).accepted && board.Turn == before && board.At(1,1).hp == 3,
                "Rejected input keeps the damaged phase");
            var miss = LaunchColumn(board, 6);
            Need(board.At(1,1).hp == 4 && miss.steps.SelectMany(s => s.damage)
                .Any(d => d.family == "frosttrellis" && d.beforeHP == 3 && d.afterHP == 4),
                "A paid turn in the other basin restores the Trellis and emits a heal event");
            var stock = new BoosterInventory { hammer = 1 };
            before = board.Turn;
            Need(board.UseBooster(BoosterKind.Hammer, 1, 1, stock).accepted && board.Turn == before &&
                board.At(1,1).hp == 3 && stock.hammer == 0, "A tool damages without advancing the paid turn clock");
            LaunchColumn(board, 6);
            Need(board.At(1,1).hp == 4, "Tool damage can heal on the next missed move");
            for (int hp = 3; hp >= 0; hp--)
            {
                var result = LaunchColumn(board, 1);
                Need(result.steps.SelectMany(s => s.damage).Any(d => d.family == "frosttrellis" && d.afterHP == hp),
                    "Each successive contact advances the Trellis by one phase");
                board = Restore(board);
            }
            Need(board.Goals["frosttrellis"] == 0 && board.Status == "Won", "The fourth successive hit clears the goal");
        }

        static void GroupedFrostCracksLocally()
        {
            var walls = new[] {
                new FrostWallDefinition { cells=new[] { new Cell(1,1), new Cell(2,1) },
                    payload=new[] { Body("crate",2,1,1) } },
                new FrostWallDefinition { cells=new[] { new Cell(3,1) } }
            };
            var board = Fixture(163, new[] { Body("frosttrellis",1,1,4), Body("frosttrellis",2,1,4),
                Body("frosttrellis",3,1,4) }, new[] { Target("frosttrellis",3), Target("crate",1) },
                powers:new[] {new OpeningPowerCell {x=1,y=7,kind=5}, new OpeningPowerCell {x=1,y=6,kind=5}},
                recorded:true,frostWalls:walls);
            var chain=board.Tap(1,7);
            var contacts=chain.steps.SelectMany(s=>s.damage).Where(d=>d.family=="frosttrellis" && d.beforeHP>d.afterHP).ToArray();
            Need(chain.accepted && contacts.Length==2 && contacts.All(d=>d.x==1 && d.y==1) &&
                contacts[0].beforeHP==4 && contacts[0].afterHP==3 && contacts[1].beforeHP==3 && contacts[1].afterHP==2,
                "Two independent Rocket activations crack one pane without damaging its neighbors");
            Need(board.At(1,1)?.hp==2 && board.At(2,1)?.hp==4 && board.At(3,1)?.hp==4 && board.Goals["frosttrellis"]==3,
                "Local damage preserves neighboring panes and keeps the full Frost goal");
            board = Restore(board);
            LaunchColumn(board,2);
            Need(board.At(1,1)?.hp==3 && board.At(2,1)?.hp==3 && board.At(3,1)?.hp==4,
                "A missed pane heals one stage while another pane of the same wall cracks");
            board = Restore(board);
            LaunchColumn(board,6);
            Need(board.At(1,1)?.hp==4 && board.At(2,1)?.hp==4 && board.At(3,1)?.hp==4,
                "Another move away restores the remaining shallow marks");
            var stock = new BoosterInventory { hammer=4 };
            for (int i=0;i<3;i++) Need(board.UseBooster(BoosterKind.Hammer,2,1,stock).accepted,"Advance the local chamber crack");
            var shatter=board.UseBooster(BoosterKind.Hammer,2,1,stock);
            Need(shatter.accepted && shatter.steps.SelectMany(s=>s.removed).Count(r=>r.piece.family=="frosttrellis")==2 &&
                board.Goals["frosttrellis"]==1 && board.At(3,1)?.hp==4 && board.At(2,1)?.family=="crate" &&
                board.Goals["crate"]==1, "The final local hit breaks its entire connected wall and exposes its protected payload");
            CheckFrostGoalCountsShatteredPanes(board.Level, shatter.steps.Single(step =>
                step.collections.Any(c => c.family == "frosttrellis")));
            Restore(board);
        }

        static void CheckFrostGoalCountsShatteredPanes(LevelData level, BoardStep shatter)
        {
            var view = new BoardPresentation { columns = level.columns, rows = level.rows };
            view.ConfigureFrostWalls(level);
            var panes = shatter.removed.Where(r => r.piece.family == "frosttrellis").OrderBy(r => r.time).ToArray();
            var collection = shatter.collections.Single(c => c.family == "frosttrellis");
            Need(panes.Length == 2 && panes[0].time < panes[1].time && panes[1].time < collection.arrival,
                "Grouped Frost fixture must have two distinct pane timings before their goal flight arrives");
            const float start = 2;
            view.Add(shatter, start);
            var next = new BoardStep { kind = "settled", before = shatter.after, after = shatter.after };
            float between = (panes[0].time + panes[1].time) * .5f;
            float after = (panes[1].time + collection.arrival) * .5f;
            int Count(BoardStep step, float age) => view.DisplayGoalsLive(step, next.before, age, start + age)
                .Single(g => g.family == "frosttrellis").count;
            Need(Count(shatter, panes[0].time - .005f) == 3 && Count(shatter, between) == 2 &&
                Count(shatter, after) == 1 && Count(shatter, collection.arrival + .01f) == 1,
                "Frost HUD must count the two pane shatters separately and never charge the flight again");
            Need(Count(next, between) == 2 && Count(next, after) == 1 && Count(null, collection.arrival + .01f) == 1,
                "A later snapshot restores only the pane still waiting to shatter");
            Debug.Log("CHAPTER4_FROST_GOAL_PANE_COUNTS 3 → 2 → 1 across active and carried playback");
        }

        static void BlossomReelDepositsAndClearsPetals()
        {
            var reel = Body("blossomreel", 1, 1, 3);
            reel.horizontal = true;
            var board = Fixture(181, new[] { reel, Body("crate", 0, 1, 1) },
                new[] { Target("blossomreel", 1), Target("petal", 3), Target("crate", 1) });
            var stock = new BoosterInventory { hammer = 12 };
            int owner = board.At(1,1).id;
            for (int extent = 2; extent > 0; extent--)
            {
                var contact = board.UseBooster(BoosterKind.Hammer, 1, 1, stock).steps.First();
                Need(contact.damage.Single(d => d.id == owner).afterHP == extent &&
                    contact.removed.Any(r => r.cause == "reel_retract" && r.piece.x == 1 + extent && r.piece.y == 1) &&
                    contact.after.pieces.Count(p => p.FootprintOwnerId == owner) == extent && board.Goals["petal"] == 3,
                    "A contact retracts one distal segment and reserves the petal quota");
                board = Restore(board);
            }
            var release = board.UseBooster(BoosterKind.Hammer, 1, 1, stock);
            var impact = release.steps.First();
            var petals = impact.petalChanges.Where(c => c.placed).OrderBy(c => c.x).ToArray();
            Need(petals.Length == 3 && petals.Select(c => c.x).SequenceEqual(new[] {1,2,3}) &&
                petals.All(c => c.sourceId == owner && c.y == 1) &&
                petals[2].time > petals[0].time && impact.after.petalCells.Length == 3 &&
                impact.damage.Any(d => d.family == "crate" && d.afterHP == 0), "Release deposits the original bed and hits a neighbor");
            foreach (var compiled in new[] { BoardPlayback.Build(release.steps, board.Level),
                BoardPlayback.BuildDetached(release.steps, board.Level, true) })
            {
                var shown = compiled.SelectMany(s => s.petalChanges ?? new List<PetalChange>()).Where(c => c.placed).ToArray();
                Need(shown.Length == 3 && shown.All(c => c.sourceId == owner) &&
                    shown.Min(c => c.time) >= compiled.First(s => s.damage.Any(d => d.id == owner)).damage.First(d => d.id == owner).time,
                    "Playback retains the petal destinations and release order");
            }
            board = Restore(board);
            foreach (int key in board.Petals.OrderBy(key => key).ToArray())
            {
                if (!board.Petals.Contains(key)) continue;
                Need(board.UseBooster(BoosterKind.Hammer, key % board.Level.columns, key / board.Level.columns, stock).accepted,
                    "A direct hit clears an exposed petal cell");
                board = Restore(board);
            }
            Need(board.Petals.Count == 0 && board.Goals["petal"] == 0 && board.Status == "Won", "The petal quota completes exactly once");
        }

        static void CoveredPetalNeedsAnotherImpact()
        {
            var board = Fixture(197, new[] { Body("crate", 2, 1, 1) },
                new[] { Target("crate", 1), Target("petal", 1) }, petals: new[] { new Cell(2,1) });
            var stock = new BoosterInventory { hammer = 2 };
            var cover = board.UseBooster(BoosterKind.Hammer, 2, 1, stock).steps.First();
            Need(cover.after.goals.Single(g => g.family == "petal").count == 1 &&
                cover.after.petalCells.Any(p => p.x == 2 && p.y == 1), "An impact removes the surface before the petal floor");
            if (board.Petals.Count > 0)
                Need(board.UseBooster(BoosterKind.Hammer, 2, 1, stock).accepted && board.Goals["petal"] == 0,
                    "The revealed petal can be cleared by a separate contact");
        }

        static void ReelSweepsPastCoil()
        {
            var reel = Body("blossomreel", 8, 4, 3);
            reel.horizontal = true;
            reel.reverse = true;
            var board = Fixture(189, new[] { reel, Body("coil", 1, 4, 3) },
                new[] { Target("petal", 0), Target("volt", 3) }, recorded: true);
            var stock = new BoosterInventory { hammer = 2 };
            Need(board.UseBooster(BoosterKind.Hammer, 8, 4, stock).accepted, "Shorten the opening reel");
            var sweep = board.UseBooster(BoosterKind.Hammer, 8, 4, stock).steps.First(s => s.petalChanges?.Count > 0);
            var ordered = sweep.petalChanges.Where(p => p.placed).OrderBy(p => p.time).Select(p => p.x).ToArray();
            Need(ordered.SequenceEqual(new[] { 8, 7, 6, 5, 4, 3, 2, 0 }) &&
                sweep.after.goals.Single(g => g.family == "petal").count == 8,
                "The Coil takes no petal and the sweep continues to the floor beyond it");
            Need(sweep.damage.Any(d => d.family == "coil" && d.x == 1 && d.y == 4 && d.afterHP < d.beforeHP),
                "The passing sweep still charges the Coil");
            Need(sweep.petalChanges.Count(p => p.swept) == 9 &&
                sweep.petalChanges.Single(p => p.x == 1).swept &&
                !sweep.petalChanges.Single(p => p.x == 1).placed,
                "The moving front crosses a contacted Coil without adding a collectible bed");
            var compiled = BoardPlayback.Build(new[]{sweep}, board.Level);
            Need(compiled.SelectMany(step=>step.petalChanges ?? new List<PetalChange>())
                .Count(p=>p.swept && !p.placed)==1,
                "Compiled motion retains the Coil pass for the renderer");
            Restore(board);
        }

        static void ReferenceReelSweepsItsLane()
        {
            // Same oriented four-cell reel as the top three at Level 182.
            // Use the full row to test a hit and new petal beds beyond the opening head.
            var reel = Body("blossomreel", 7, 4, 4);
            reel.horizontal = true;
            reel.reverse = true;
            var board = Fixture(182, new[] { reel, Body("crate", 0, 4, 2), Body("crate", 8, 4, 2) },
                new[] { Target("crate", 2), Target("petal", 0) }, recorded: true);
            var stock = new BoosterInventory { hammer = 3 };
            int owner = board.At(7,4).id;
            for (int length = 3; length >= 2; length--)
            {
                var hit = board.UseBooster(BoosterKind.Hammer, 7, 4, stock).steps.First();
                Need(hit.damage.Single(d => d.id == owner).afterHP == length &&
                    hit.removed.Single(r => r.cause == "reel_retract").piece.x == 7 - length &&
                    board.Goals["petal"] == 0 && board.Status == "Playing", "The left-facing reel retracts from its head");
                board = Restore(board);
            }
            var blast = board.UseBooster(BoosterKind.Hammer, 7, 4, stock).steps.First();
            var placed = blast.petalChanges.Where(c => c.placed).OrderBy(c => c.time).ToArray();
            Need(!BoardModel.HasBlossomReel(blast.after.pieces) &&
                placed.Select(p => p.x).SequenceEqual(Enumerable.Range(0,8).Reverse()) && placed.All(p => p.y == 4) &&
                blast.after.goals.Single(g => g.family == "petal").count == 8,
                "The head entering the base releases eight petal beds towards the left edge");
            Need(blast.damage.Single(d => d.family == "crate").x == 0 &&
                blast.after.pieces.Single(p => p.x == 0 && p.y == 4).hp == 1 &&
                blast.after.pieces.Single(p => p.x == 8 && p.y == 4).hp == 2,
                "The release deals one hit in its facing direction and leaves the crate behind the base intact");
            Restore(board);

            var vertical = Body("blossomreel", 1, 7, 8);
            vertical.reverse = true;
            board = Fixture(181, new[] { vertical }, new[] { Target("petal", 0) }, recorded: true);
            var opening = board.Checkpoint();
            Need(board.At(1,0).FootprintOwnerId == board.At(1,7).id, "Long downward reel includes the bottom cell");
            // An exhausted board with zero visible petals must still offer Continue while producers remain.
            opening.board.moves = 0;
            opening.board.status = "Out of moves";
            board = BoardModel.FromCheckpoint(board.Level, opening);
            board.ApplyContinue("reference-reel-continue", 5);
            Need(board.Moves == 5 && board.Status == "Playing", "A pending reel survives Continue at zero visible petals");
            LaunchColumn(board, 6);
            Need(board.Goals["petal"] == 0 && board.Status == "Playing", "An empty petal counter cannot prematurely win");
        }

        static void RecordedReelLesson()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C04_L182.json");
            var level = JsonUtility.FromJson<LevelData>(asset.text);
            if (level.chapterFourReferenceVersion != 1) return;
            var board = new BoardModel(level);
            var lesson = board.Swap(8,8,8,9);
            Need(lesson.accepted && board.Moves == 39 && board.Status == "Playing" &&
                board.Goals["crate"] == 24 && board.Goals["petal"] == 24 &&
                board.Pieces.Values.Count(p => p.IsAnchor && p.family == "blossomreel") == 6,
                "Level 182's first ordinary swap clears three reels and twelve crates, then leaves 24 petals at 39 moves");
            Need(board.Petals.OrderBy(key => key).SequenceEqual(Enumerable.Range(6,3)
                .SelectMany(y => Enumerable.Range(0,8).Select(x => board.Key(x,y)))),
                "The tutorial places all 24 petal beds in the three discharged rows");
            Restore(board);
        }

        static void WatchLanternRelightsAfterOnePaidMove()
        {
            var board = Fixture(185, new[] { Body("watchlantern", 2, 1, 2), Body("crate", 2, 0, 2) },
                new[] { Target("watchlantern", 1), Target("crate", 1) }, exits: new[] { new Cell(2,0) },
                powers: new[] { new OpeningPowerCell { x = 1, y = 1, kind = 4 } }, recorded: true);
            var stock = new BoosterInventory { hammer = 1 };
            var stun = board.UseBooster(BoosterKind.Hammer, 2, 1, stock);
            Need(stun.accepted && board.At(2,1).hp == 1 && board.CanActivatePower(board.At(1,1)), "Direct contact releases the Rocket");
            board = Restore(board);
            Need(!board.Tap(2,1).accepted && board.At(2,1).hp == 1, "A rejected tap does not end the stun");
            var turn = LaunchColumn(board, 6);
            Need(turn.steps.Any(s => s.kind == "lanternRelight" && s.damage.Any(d => d.beforeHP == 1 && d.afterHP == 2)) &&
                board.WatchLanternLocksPower(board.At(1,1)), "At the end of one paid move the Lantern can recapture that Rocket");
            Restore(board);
        }

        static void ReferenceLanternCatchesAcrossItsRow()
        {
            var board = Fixture(185, new[] { Body("watchlantern", 2, 2, 2), Body("crate", 2, 0, 4) },
                new[] { Target("watchlantern", 1), Target("crate", 1) }, exits: new[] { new Cell(2, 0) },
                powers: new[] {
                    new OpeningPowerCell { x = 1, y = 2, kind = 4 },
                    new OpeningPowerCell { x = 3, y = 2, kind = 5 },
                    new OpeningPowerCell { x = 2, y = 3, kind = 5 },
                    new OpeningPowerCell { x = 2, y = 1, kind = 4 },
                    new OpeningPowerCell { x = 3, y = 3, kind = 4 }
                }, recorded: true);
            Need(board.WatchLanternLocksPower(board.At(1,2)) && board.WatchLanternLocksPower(board.At(3,2)),
                "The Lantern must be able to catch a neighboring power in either direction along its row.");
            Need(board.CanActivatePower(board.At(2,3)) && board.CanActivatePower(board.At(2,1)) &&
                board.CanActivatePower(board.At(3,3)), "Powers outside that row remain available.");
            var heldIds = new[] {board.At(1,2).id, board.At(3,2).id};
            int moves = board.Moves;
            board = Restore(board);
            Need(!board.Tap(1,2).accepted && !board.Swap(3,2,3,3).accepted && board.Moves==moves,
                "Blocked tap and drag must leave the held powers and move budget intact.");
            var strike = board.Tap(2,3);
            Need(strike.accepted && board.Moves==moves-1 &&
                strike.steps.SelectMany(s=>s.damage).Any(hit=>hit.family=="watchlantern" && hit.afterHP==1),
                "A power directly above must still fire and stun the Lantern.");
            Need(heldIds.All(id=>board.Pieces.Values.Any(p=>p.id==id && board.CanActivatePower(p))),
                "A direct hit must leave both held powers available after the chain.");
            Restore(board);
        }

        static void RecordedLanternLesson()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C04_L185.json");
            var level = JsonUtility.FromJson<LevelData>(asset.text);
            if (level.chapterFourReferenceVersion != 1) return;
            var board = new BoardModel(level);
            int central = board.At(4,9).id;
            Need(board.Swap(5,7,5,8).accepted && board.Moves == 39 &&
                board.At(4,8)?.id == central && board.WatchLanternLocksPower(board.At(5,8)),
                "The first Level 185 swap creates a held Rocket alongside the lowered central Lantern");
            int held = board.At(5,8).id;
            var strike = board.Swap(2,7,2,8);
            Need(strike.accepted && board.Moves == 38 &&
                strike.steps.SelectMany(s => s.damage).Any(d => d.id == central && d.afterHP == 1) &&
                board.Pieces.Values.Any(p => p.id == held && board.CanActivatePower(p)),
                "The prescribed horizontal Rocket hits the Lantern, releases the neighboring Rocket and costs one move");
            Restore(board);
        }

        static void WatchLanternSuppressesAndDelivers()
        {
            var board = Fixture(185, new[] { Body("watchlantern", 2, 2, 2), Body("crate", 2, 0, 1) },
                new[] { Target("watchlantern", 1), Target("crate", 1) }, exits: new[] { new Cell(2,0) },
                powers: new[] { new OpeningPowerCell { x = 1, y = 2, kind = 4 }, new OpeningPowerCell { x = 0, y = 2, kind = 4 } });
            var held = board.At(1,2);
            Need(board.WatchLanternLocksPower(held) && !board.CanActivatePower(held), "The adjacent Rocket is held");
            Need(!board.Tap(1,2).accepted && !board.Swap(1,2,1,1).accepted &&
                board.Moves == board.Level.movesProposal, "Held taps and swaps spend no moves");
            var stock = new BoosterInventory { hammer = 4 };
            var stunned = board.Tap(0,2);
            Need(stunned.accepted && stunned.steps.SelectMany(s => s.damage)
                .Any(d => d.family == "watchlantern" && d.beforeHP == 2 && d.afterHP == 1) &&
                board.Goals["watchlantern"] == 1 && board.Pieces.Values.Any(p => p.id == held.id),
                "A Rocket disables the Watch Lantern without collecting it or activating a previously held Rocket");
            board = Restore(board);
            var released = board.Pieces.Values.Single(p => p.id == held.id);
            Need(board.CanActivatePower(released) && board.Tap(released.x,released.y).accepted, "The disabled state restores and the held power can fire");
            var release = new List<BoardStep>();
            for (int i = 0; i < 2 && board.Goals["watchlantern"] > 0; i++)
            {
                var hit = board.UseBooster(BoosterKind.Hammer, 2, 0, stock);
                Need(hit.accepted, "Open the exit lane");
                release.AddRange(hit.steps);
            }
            Need(board.Goals["watchlantern"] == 0 && board.Status == "Won" && release.SelectMany(step => step.removed)
                .Any(r => r.piece.family == "watchlantern" && r.cause == "delivery" && r.piece.x == 2 && r.piece.y == 0),
                "Only a Watch Lantern arriving at its bottom exit counts as delivered");
            Restore(board);
        }

        static BoardModel Fixture(int number, ObstacleCell[] obstacles, Goal[] goals, Cell[] exits = null,
            Cell[] petals = null, OpeningPowerCell[] powers = null, bool recorded = false, FrostWallDefinition[] frostWalls = null)
        {
            var cells = Enumerable.Range(0,8).SelectMany(y => Enumerable.Range(0,9)
                .Where(x => x != 4 || recorded && (number == 182 || number == 189)).Select(x => new Cell(x,y))).ToArray();
            var occupied = new HashSet<(int x, int y)>();
            foreach (var obstacle in obstacles)
            {
                int length = obstacle.family == "blossomreel" ? obstacle.hp : 1;
                for (int offset = 0; offset < length; offset++)
                {
                    int signed = obstacle.reverse ? -offset : offset;
                    occupied.Add((obstacle.x + (obstacle.horizontal ? signed : 0), obstacle.y + (obstacle.horizontal ? 0 : signed)));
                }
            }
            foreach (var power in powers ?? Array.Empty<OpeningPowerCell>()) occupied.Add((power.x,power.y));
            var palette = RegularTiles402.Allowed;
            return new BoardModel(new LevelData { id = $"C04_L{number:D3}", globalLevel = number, columns = 9, rows = 8,
                movesProposal = 16, tileSeed = 74213, chapterTwoReferenceVersion = 1, chapterFourVersion = 1, chapterFourReferenceVersion = recorded ? 1 : 0,
                tilePaletteVersion = 1, activeColors = palette, activeCells = cells, spawnPoints = cells.Where(p => p.y == 7).ToArray(),
                anchoredCrates = true, obstacles = obstacles, goals = goals, deliveryExits = exits, petalCells = petals, initialPowerUps = powers, frostWalls=frostWalls,
                initialTiles = cells.Where(p => !occupied.Contains((p.x,p.y))).Select(p => new GemCell { x = p.x, y = p.y,
                    color = palette[(p.x + 2 * p.y) % palette.Length] }).ToArray() });
        }

        static ObstacleCell Body(string family, int x, int y, int hp) => new ObstacleCell { family = family, x = x, y = y, hp = hp };
        static Goal Target(string family, int count) => new Goal { family = family, count = count };

        static TurnResult LaunchColumn(BoardModel board, int x)
        {
            var source = board.Pieces.Values.Where(p => p.family == "gem" && p.x == x).OrderByDescending(p => p.y).First();
            Need(board.InjectReviewPower(source.x, source.y, 5), "Set up a Rocket in the test lane");
            var result = board.Tap(source.x, source.y);
            Need(result.accepted && board.Status != "Resolution limit" && board.Status != "No legal moves", "Rocket fixture settles");
            return result;
        }

        static BoardModel Restore(BoardModel board)
        {
            string json = JsonUtility.ToJson(board.Checkpoint());
            var restored = BoardModel.FromCheckpoint(board.Level, JsonUtility.FromJson<BoardCheckpoint>(json));
            Need(JsonUtility.ToJson(restored.Checkpoint()) == json && CampaignReplayRules.Fingerprint(restored) == CampaignReplayRules.Fingerprint(board),
                "Serialized Chapter 4 checkpoint restores the exact state and replay fingerprint");
            return restored;
        }

        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
#endif
