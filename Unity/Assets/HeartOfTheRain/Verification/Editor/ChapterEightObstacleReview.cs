#if UNITY_EDITOR
using System;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class ChapterEightObstacleReview
    {
        internal static LevelData StormBellFixture() => Fixture(
            new ObstacleCell { family="stormbell",hp=5,x=3,y=0 },
            new ObstacleCell { family="stormbell",hp=5,x=6,y=3 });

        internal static LevelData Fixture(params ObstacleCell[] obstacles)
        {
            int[] colors = { 1, 2, 4, 5 };
            var cells = (from y in Enumerable.Range(0,6) from x in Enumerable.Range(0,8) select new Cell(x,y)).ToArray();
            return new LevelData { id="C08_L351", globalLevel=351, chapterEightVersion=1, chapterTwoReferenceVersion=1,
                columns=8, rows=6, movesProposal=35, tilePaletteVersion=1, tileSeed=57491, activeColors=colors,
                activeCells=cells, spawnPoints=cells.Where(c=>c.y==5).ToArray(), obstacles=obstacles,
                goals=new[] { new Goal { family="stormbell", count=obstacles.Length } },
                initialPowerUps=new[] {new OpeningPowerCell { x=0, y=0, kind=4 }},
                initialTiles=cells.Where(c => !(c.x==0 && c.y==0) && !obstacles.Any(o => Contains(o,c)))
                    .Select(c=>new GemCell { x=c.x,y=c.y,color=colors[(c.x+2*c.y)%4] }).ToArray() };
        }

        static bool Contains(ObstacleCell root, Cell cell)
        {
            return cell.x >= root.x && cell.x < root.x+2 && cell.y >= root.y && cell.y < root.y+2;
        }

        static void Require(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException(detail);
        }

        static BoardModel Restore(BoardModel board)
        {
            var original = board.Checkpoint();
            var copy = JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(original));
            var restored = BoardModel.FromCheckpoint(board.Level,copy);
            Require(copy.version==16 && JsonUtility.ToJson(original)==JsonUtility.ToJson(restored.Checkpoint()),
                "The settled Chapter 8 charge, ownership, goals or RNG changed on restore.");
            return restored;
        }

        public static void Run()
        {
            var level = StormBellFixture();
            var first = level.obstacles[0];
            var board = new BoardModel(level);
            board.At(2,2).color=1;
            board.At(3,2).color=1;
            board.At(4,2).color=2;
            board.At(4,3).color=1;
            var match = board.Swap(4,3,4,2).steps.First(s=>s.kind=="match");
            Require(match.after.pieces.Where(p=>p.family=="stormbell").All(p=>p.hp==5),"Ordinary match charged a Storm Bell.");

            board = Restore(new BoardModel(level));
            int firstId=board.At(3,0).id, secondId=board.At(6,3).id;
            var rocket = board.Tap(0,0).steps.First(s=>s.kind=="power");
            Require(rocket.damage.Count(d=>d.id==firstId && d.beforeHP==5 && d.afterHP==4)==1 &&
                board.Goals["stormbell"]==2,"A Rocket crossing two cabinet cells must open one shutter.");
            var stock = new BoosterInventory { hammer=16 };
            foreach (var corner in new[] {new Cell(3,0), new Cell(4,1), new Cell(4,0)})
            {
                int before=board.At(3,0).hp;
                var hit=board.UseBooster(BoosterKind.Hammer,corner.x,corner.y,stock).steps.First();
                Require(hit.after.pieces.Count(p=>p.ownerId==firstId && p.hp==before-1)==4 &&
                    hit.collections.All(c=>c.family!="stormbell"),"The cabinet members lost their common charge.");
                board=Restore(board);
            }
            Require(board.At(3,0).hp==1 && board.Moves==34 && board.At(6,3).hp==5,"Wrong charge or tool move cost.");
            var invalid=board.Checkpoint();
            invalid.board.pieces.Single(p=>p.x==4 && p.y==1).ownerId=0;
            bool rejected=false;
            try { BoardModel.FromCheckpoint(level,invalid); } catch (InvalidOperationException) { rejected=true; }
            Require(rejected,"A detached cabinet member survived checkpoint validation.");
            var replay=Restore(board);
            var strike=board.UseBooster(BoosterKind.Hammer,3,1,stock).steps.First();
            var flight=strike.emissions.Single(e=>e.payload==ChapterPayload.StormBellStrike);
            Require(flight.sourceId==firstId && (flight.x==6 || flight.x==7) && (flight.y==3 || flight.y==4) &&
                strike.after.pieces.All(p=>p.ownerId!=firstId) && strike.damage.Count(d=>d.id==secondId)==1 &&
                strike.after.pieces.Count(p=>p.ownerId==secondId && p.hp==4)==4,"The remote cross must hit a second cabinet once.");
            var cross=strike.obstacleContacts.Where(c=>c.activation.StartsWith("stormbell_strike/")).ToArray();
            Require(cross.Length==level.columns+level.rows-1 &&
                cross.Select(c=>board.Key(c.x,c.y)).Distinct().Count()==cross.Length &&
                cross.All(c=>(c.x==flight.x || c.y==flight.y) && c.time>=flight.arrival) &&
                cross.Zip(cross.Skip(1),(firstContact,nextContact)=>firstContact.time<=nextContact.time).All(inOrder=>inOrder),
                "The discharge missed or double-hit the crossing of its remote row and column.");
            var collection=strike.collections.Single(c=>c.family=="stormbell");
            Require(collection.amount==1 && collection.x==flight.x && collection.y==flight.y &&
                collection.launch>=flight.arrival && board.Goals["stormbell"]==1,"Incorrect Storm Bell HUD collection.");
            replay.UseBooster(BoosterKind.Hammer,3,1,stock);
            Require(JsonUtility.ToJson(board.Checkpoint())==JsonUtility.ToJson(replay.Checkpoint()),
                "The replay chose a different discharge target or refill.");

            // Both charges can complete within one tool action. Every release
            // must produce its own collection, including the final goal.
            board=new BoardModel(level);
            for (int i=0; i<4; i++)
                foreach (var root in level.obstacles) board.UseBooster(BoosterKind.Hammer,root.x,root.y,stock);
            var chain=board.UseBooster(BoosterKind.Hammer,first.x,first.y,stock).steps.First();
            Require(chain.emissions.Count(e=>e.payload==ChapterPayload.StormBellStrike)==2 &&
                chain.collections.Count(c=>c.family=="stormbell")==2 && board.Goals["stormbell"]==0 &&
                board.Status=="Won" && board.Moves==level.movesProposal,"The chained cabinet did not settle exactly once.");
            Restore(board);
            VerifyRocketChain();
            VerifyProtectedSwapBirth();
            VerifyNoTarget();
            VerifyVaultBell();
            Debug.Log("CHAPTER8_OBSTACLES_OK five-stage charge, match immunity, shared footprint, timed remote cross, chained bells and Rockets, protected swap births, target fallback, HUD and checkpoint restore on the independent fixture.");
        }

        static void VerifyVaultBell()
        {
            var vault = new ObstacleCell { x=5, y=0, family="referencevault", hp=1, color=1 };
            var level = Fixture(vault);
            level.referenceVault = new ReferenceVaultDefinition {
                x=5, y=0, width=3, height=2, phases=new[] { new ReferenceVaultPhase { color=1, count=1 } },
                payload=new[] {
                    new ObstacleCell { x=5, y=0, family="stormbell", hp=5 },
                    new ObstacleCell { x=7, y=0, family="coin", hp=1 },
                    new ObstacleCell { x=7, y=1, family="coin", hp=1 } }
            };
            level.initialTiles = level.initialTiles.Where(c => c.x != 7 || c.y > 1).ToArray();
            level.goals = new[] { new Goal { family="stormbell", count=1 }, new Goal { family="coin", count=2 } };
            var board = Restore(new BoardModel(level));
            board.At(2,2).color=1;
            board.At(3,2).color=1;
            board.At(4,2).color=2;
            board.At(4,3).color=1;
            var turn = board.Swap(4,3,4,2);
            var created = turn.steps.SelectMany(s=>s.created).Where(p=>p.family=="stormbell").ToArray();
            Require(created.Length==4 && created.All(p=>p.hp==5 && p.ownerId==created[0].ownerId) &&
                board.Goals["stormbell"]==1, "The Color Vault must release one intact four-cell Storm Bell.");
            Restore(board);
            // A concealed cabinet cannot extend beyond the vault or cover one of its coins.
            level.referenceVault.payload[0].x++;
            try { new BoardModel(level); } catch (ArgumentException) { return; }
            throw new InvalidOperationException("The Color Vault accepted overlapping payload cells.");
        }

        internal static void VerifyProductionVaults(TextAsset[] catalog)
        {
            var pair = JsonUtility.FromJson<LevelData>(catalog[359].text);
            CheckVaultPayments(pair, 0, 4, 5, (2,8), (5,12));
            CheckVaultPayments(pair, 5, 4, 5, (4,12), (1,18));
            var chamber = JsonUtility.FromJson<LevelData>(catalog[369].text);
            CheckVaultPayments(chamber, 0, 9, 4, (2,11), (4,11), (1,11), (5,10));
            Debug.Log("CHAPTER8_PRODUCTION_VAULTS_OK 8 phase boundaries, two independent doors and four Storm Bells on 360, 18 Knights, 17 Coins and one Coil on 370.");
        }

        internal static void VerifyProductionCartSpill(LevelData level)
        {
            CheckCartSpill(level, 2155293627U,
                (5,5,5,6), (6,3,6,4), (5,2,5,3), (5,1,5,0), (5,5,5,4), (5,2,5,3), (3,3,3,4), (3,6,3,5),
                (5,0,5,1), (3,6,2,6), (4,6,4,5), (5,5,5,6), (5,7,4,7), (4,5,4,4), (4,1,5,1));
            CheckCartSpill(level, 911103304U,
                (5,6,5,5), (5,7,5,6), (7,6,7,5), (6,4,6,3), (5,8,5,9), (5,7,4,7), (6,6,5,6), (5,2,5,1),
                (5,1,5,2), (5,0,5,1), (6,4,5,4), (4,7,4,8), (4,7,4,6), (4,7,4,6), (4,6,3,6), (4,5,4,6),
                (4,5,4,6), (5,7,5,6), (4,6,3,6), (3,5,3,6), (3,3,3,2), (4,8,4,7), (5,5,4,5));
            Debug.Log("CHAPTER8_L363_CART_SYRUP_OK moves 15 and 23 each preserve the cart-owned two-cell spill, floor snapshots, goal credit and checkpoint replay.");
        }

        static void CheckCartSpill(LevelData level, uint seed, params (int x,int y,int destX,int destY)[] moves)
        {
            var board = new BoardModel(level,seed);
            foreach (var move in moves.Take(moves.Length-1))
                Require(board.Swap(move.x,move.y,move.destX,move.destY).accepted, $"L363 rejected a prefix move on seed {seed}.");
            var replay = Restore(board);
            int goalBefore = board.Goals["floor"];
            var last = moves.Last();
            var result = board.Swap(last.x,last.y,last.destX,last.destY);
            Require(result.accepted && replay.Swap(last.x,last.y,last.destX,last.destY).accepted &&
                JsonUtility.ToJson(board.Checkpoint())==JsonUtility.ToJson(replay.Checkpoint()), $"L363 diverged on resume, seed {seed}.");

            var cart = result.steps.Single(s=>s.turtleRoll!=null && s.removed.Any(r=>r.piece.family=="syrupbottle"));
            int[] spill = {board.Key(0,4),board.Key(0,5)};
            Require(cart.floorChanges.Select(c=>board.Key(c.x,c.y)).OrderBy(k=>k).SequenceEqual(spill) &&
                result.steps.Sum(s=>s.floorChanges.Count)==2 && board.Goals["floor"]==goalBefore-2,
                $"L363 lost or duplicated the Syrup Jar spill on seed {seed}.");
            var visible = new System.Collections.Generic.HashSet<int>();
            foreach (var step in result.steps)
            {
                bool Matches(BoardSnapshot snapshot) =>
                    visible.SetEquals((snapshot.coveredFloorCells??Array.Empty<Cell>()).Select(c=>board.Key(c.x,c.y))) &&
                    snapshot.goals.Single(g=>g.family=="floor").count==goalBefore-visible.Count;
                Require(Matches(step.before), $"L363 {step.kind} displayed the wrong starting floor on seed {seed}.");
                foreach (var cell in step.floorChanges) visible.Add(board.Key(cell.x,cell.y));
                Require(Matches(step.after), $"L363 {step.kind} displayed the wrong ending floor on seed {seed}.");
            }
        }

        static void CheckVaultPayments(LevelData level, int x, int width, int height, params (int color,int count)[] phases)
        {
            var board = new BoardModel(level);
            var root = board.At(x,0);
            var definition = level.VaultAt(x,0);
            string label = $"{level.id} vault at ({x},0)";
            Require(root.family=="referencevault" && root.IsAnchor && root.color==phases[0].color &&
                root.hp==phases[0].count && definition.width==width && definition.height==height &&
                definition.phases.Select(p=>(p.color,p.count)).SequenceEqual(phases), label+" opening quotas or footprint.");

            for (int i=0; i<phases.Length; i++)
            {
                // Put the production door one payment from each boundary. The last
                // payment comes from collecting a real tile through the Hammer.
                var checkpoint = board.Checkpoint();
                foreach (var member in checkpoint.board.pieces.Where(p=>p.ownerId==root.id))
                {
                    member.color = phases[i].color;
                    member.hp = 1;
                }
                var playing = BoardModel.FromCheckpoint(level,checkpoint);
                var resumed = Restore(playing);
                var gem = playing.Pieces.Values.Where(p=>p.family=="gem" && p.color==phases[i].color)
                    .OrderBy(p=>p.id).First();
                var turn = playing.UseBooster(BoosterKind.Hammer,gem.x,gem.y,new BoosterInventory { hammer=1 });
                var replay = resumed.UseBooster(BoosterKind.Hammer,gem.x,gem.y,new BoosterInventory { hammer=1 });
                Require(turn.accepted && replay.accepted && JsonUtility.ToJson(playing.Checkpoint())==
                    JsonUtility.ToJson(resumed.Checkpoint()), label+" final payment diverged after Continue.");
                var payment = turn.steps.First();
                var damage = payment.damage.Single(d=>d.family=="referencevault");
                Require(damage.id==root.id && damage.beforeHP==1 && damage.beforeColor==phases[i].color &&
                    payment.removed.Any(r=>r.piece.id==gem.id), label+" credited the wrong door or tile.");
                foreach (var other in payment.before.pieces.Where(p=>p.family=="referencevault" && p.ownerId!=root.id))
                    Require(payment.after.pieces.Any(p=>p.id==other.id && p.hp==other.hp && p.color==other.color),
                        label+" changed the neighboring door.");

                if (i+1<phases.Length)
                {
                    var next = phases[i+1];
                    Require(damage.afterHP==next.count && damage.afterColor==next.color &&
                        payment.after.pieces.Count(p=>p.ownerId==root.id && p.hp==next.count && p.color==next.color)==width*height &&
                        payment.removed.All(r=>r.cause!="safe_open") && payment.created.Count==0,
                        label+" revealed early or failed to advance its entire footprint.");
                }
                else
                {
                    Require(damage.afterHP==0 && payment.removed.Count(r=>r.piece.id==root.id && r.cause=="safe_open")==1 &&
                        payment.after.pieces.All(p=>p.ownerId!=root.id), label+" left all or part of the spent door on the board.");
                    CheckRevealedCells(level.globalLevel, payment, x, width, height);
                }
                Restore(playing);
            }
        }

        static void CheckRevealedCells(int number, BoardStep payment, int left, int width, int height)
        {
            Require(payment.created.Count==width*height, $"L{number} vault must populate its entire chamber.");
            for (int y=0; y<height; y++)
            for (int x=left; x<left+width; x++)
            {
                var piece = payment.created.Single(p=>p.x==x && p.y==y);
                string family = "coin";
                int hp = 1;
                if (number==370)
                {
                    if (y>=2) family="ironseal";
                    else if (x==4 && y==0) { family="coil"; hp=3; }
                }
                else
                {
                    int bottom = left==0 ? 0 : 1;
                    if ((x==left+1 || x==left+2) && y>=bottom && y<bottom+4)
                    {
                        family="stormbell"; hp=5;
                        int anchorY=bottom+(y-bottom)/2*2;
                        var anchor=payment.created.Single(p=>p.x==left+1 && p.y==anchorY);
                        Require(anchor.IsAnchor && piece.ownerId==anchor.id, $"L360 detached Bell cell at ({x},{y}).");
                    }
                }
                Require(piece.family==family && piece.hp==hp && payment.after.pieces.Any(p=>p.id==piece.id),
                    $"L{number} expected {family} with {hp} HP at ({x},{y}) after release.");
            }
        }

        static void VerifyRocketChain()
        {
            var board = new BoardModel(StormBellFixture());
            var stock = new BoosterInventory { hammer=4 };
            for (int i=0; i<4; i++) board.UseBooster(BoosterKind.Hammer,3,0,stock);
            var probe = Restore(board);
            var target = probe.Tap(0,0).steps.First().emissions.Single(e=>e.payload==ChapterPayload.StormBellStrike);
            int nearY = target.y==3 ? 2 : 5;
            Require(board.InjectReviewPower(target.x,nearY,5) && board.InjectReviewPower(0,target.y,4),
                "The Rocket chain fixture requires an eligible tile in each ray.");
            int source = board.At(0,0).id;
            var turn = board.Tap(0,0);
            var powers = turn.steps.Where(step=>step.kind=="power").Take(3).ToArray();
            Require(powers.Length==3 && powers[1].powerPlan.originX==target.x && powers[1].powerPlan.originY==nearY &&
                powers[2].powerPlan.originX==0 && powers[2].powerPlan.originY==target.y,
                "The remote strike did not fire the nearer Rocket first.");
            var cross = powers[0].obstacleContacts.Where(c=>c.activation.StartsWith("stormbell_strike/")).ToArray();
            Require(powers[1].triggerOriginId==source && powers[2].triggerOriginId==source &&
                powers[1].triggerTime==cross.Single(c=>c.x==target.x && c.y==nearY).time &&
                powers[2].triggerTime==cross.Single(c=>c.x==0 && c.y==target.y).time,
                "The chained Rockets lost the original power clock or their strike arrival times.");
            var phase = BoardPlayback.Build(turn.steps,board.Level,false,false)
                .Single(step=>step.playbackTracks?.Any(track=>ReferenceEquals(track.step,powers[0]))==true);
            var parent = phase.playbackTracks.Single(track=>ReferenceEquals(track.step,powers[0]));
            foreach (var child in powers.Skip(1))
            {
                var track = phase.playbackTracks.Single(candidate=>ReferenceEquals(candidate.step,child));
                Require(Math.Abs(track.start-BoardPlayback.TrackTime(parent,child.triggerTime))<.0001f,
                    "The visible Rocket started on a different clock from the strike contact.");
            }
        }

        static void VerifyProtectedSwapBirth()
        {
            var cabinet = new ObstacleCell { family="stormbell",hp=5,x=3,y=0 };
            var board = new BoardModel(Fixture(cabinet));
            var stock = new BoosterInventory { hammer=4 };
            for (int i=0; i<4; i++) board.UseBooster(BoosterKind.Hammer,cabinet.x,cabinet.y,stock);

            // Move the existing Rocket one cell along its firing lane. The gem
            // that trades places completes a four-tile match in the old column.
            const int heart = 2;
            board.At(1,0).color=heart;
            for (int y=1; y<=3; y++) board.At(0,y).color=heart;
            int earnedRocketId = board.At(1,0).id;
            var turn = board.Swap(0,0,1,0);
            var earnedRocket = turn.steps.First(s=>s.kind=="match").created.Single();
            Require(earnedRocket.id==earnedRocketId && earnedRocket.family=="power" && earnedRocket.power==4,
                "The Storm Bell swap fixture must earn a protected Rocket.");
            var wave = turn.steps.First(s=>s.kind=="power");
            var flight = wave.emissions.Single(e=>e.payload==ChapterPayload.StormBellStrike);
            Require(wave.before.pieces.Count(p=>p.family=="power")==2 &&
                flight.targetId!=earnedRocketId && wave.before.pieces.Any(p=>p.id==flight.targetId && p.family=="gem") &&
                wave.after.pieces.Any(p=>p.id==earnedRocketId),
                "The Storm Bell aimed at a protected swap reward instead of an eligible tile.");
        }

        static void VerifyNoTarget()
        {
            var board = new BoardModel(Fixture(new ObstacleCell { family="stormbell",hp=5,x=3,y=0 }));
            var stock = new BoosterInventory { hammer=5 };
            for (int i=0; i<4; i++) board.UseBooster(BoosterKind.Hammer,3,0,stock);
            var checkpoint = board.Checkpoint();
            var pail = checkpoint.board.pieces.Single(p=>p.x==6 && p.y==3);
            pail.family = "pail";
            pail.color = -1;
            checkpoint.board.pieces = checkpoint.board.pieces.Where(p=>p.family=="stormbell" || p.id==pail.id).ToArray();
            board = BoardModel.FromCheckpoint(board.Level,checkpoint);
            var strike = board.UseBooster(BoosterKind.Hammer,3,0,stock).steps.First();
            var flight = strike.emissions.Single(e=>e.payload==ChapterPayload.StormBellStrike);
            Require(flight.targetId==flight.sourceId && flight.x==3 && flight.y==0 &&
                strike.after.pieces.Any(p=>p.id==pail.id) && board.Goals["stormbell"]==0,
                "A target-ineligible delivery piece displaced the fallback strike.");
        }
    }
}
#endif
