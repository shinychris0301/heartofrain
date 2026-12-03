#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Profile;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class PrizeWheelVerification
    {
        const long MidnightUtc = 20500L * 86400;

        [Serializable]
        sealed class Report
        {
            public string status;
            public string utc;
            public string scope = "Unity Editor execution against the production local wallet service and file repository.";
            public int checks;
            public List<string> cases = new List<string>();
            public List<string> failures = new List<string>();
        }

        [Serializable]
        sealed class ProfileEnvelope
        {
            public int format = 1;
            public string payload;
            public string sha256;
        }

        sealed class ConcurrentCommitRepository : IProfileRepository
        {
            readonly IProfileRepository storage;
            bool injected;

            public ConcurrentCommitRepository(IProfileRepository storage) => this.storage = storage;
            public PlayerProfile Read() => storage.Read();

            public PlayerProfile Commit(long revision, PlayerProfile next)
            {
                if (injected) return storage.Commit(revision, next);
                injected = true;
                var concurrent = storage.Read();
                concurrent.stars++;
                storage.Commit(concurrent.revision, concurrent);
                return storage.Commit(revision, next);
            }
        }

        sealed class Fixture
        {
            readonly string directory;
            readonly PlayerProfile initial;
            int selectedSlot;
            public long Now = MidnightUtc;
            public int Selections { get; private set; }
            public FileProfileRepository Repository { get; private set; }
            public ProfileService Profile { get; private set; }
            public PrizeWheelService Wheel { get; private set; }

            public Fixture(string name, int selectedSlot, int coins = 1000, int lives = 3)
            {
                directory = Path.Combine(saveRoot, name);
                this.selectedSlot = selectedSlot;
                initial = PlayerProfile.New(new[] { 5, 5, 3, 2 });
                initial.coins = coins;
                initial.lives = lives;
                initial.livesRefillDueUnix = lives < initial.maxLives ? Now + LifeRules.RegenerationSeconds : 0;
                Reopen();
            }

            public void Reopen()
            {
                Repository = new FileProfileRepository(directory, () => initial);
                Profile = new ProfileService(Repository);
                Wheel = new PrizeWheelService(Profile, () => Now, count =>
                {
                    Check(count == 8, "All eight items are eligible for selection.");
                    Selections++;
                    return selectedSlot;
                });
            }

            public void Select(int index) => selectedSlot = index;
        }

        static Report report;
        static string saveRoot;

        public static void Run()
        {
            report = new Report { utc = DateTime.UtcNow.ToString("o") };
            string output = Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_PRIZE_WHEEL_VERIFY_OUT")
                ?? "../.runtime/PrizeWheelReview");
            saveRoot = Path.Combine(output, "WheelProfiles-" + NewCommand());
            Directory.CreateDirectory(saveRoot);
            Case("Legacy profile loads without a wheel journal", LegacyProfile);
            Case("Versions 1 and 2 keep their original prices and rewards alongside the current catalog", MixedCatalogHistory);
            Case("One free UTC spin, paid spins thereafter, durable retry and next-day availability", DailyAndPaid);
            Case("Stale free offers and insufficient funds make no changes", StaleAndInsufficient);
            Case("The eight slots grant only the depicted reward", EachReward);
            Case("Full lives substitutes the depicted coin reward and stale life offers are rejected", FullLives);
            Case("Prize stock overflow rolls back the paid spin", InventoryOverflow);
            Case("A concurrent profile write preserves the selected prize across the retry", ConcurrentCommit);
            Case("Failures before and after a save do not split the debit and credit", SaveFaults);

            report.status = report.failures.Count == 0 ? "PASS_NATIVE_PRIZE_WHEEL" : "FAIL_NATIVE_PRIZE_WHEEL";
            File.WriteAllText(Path.Combine(output, "Native_Wheel_Checks.json"), JsonUtility.ToJson(report, true));
            if (report.failures.Count != 0)
                Debug.LogError(string.Join("\n", report.failures));
            else
                Debug.Log($"Prize Wheel verification passed {report.checks} checks in {report.cases.Count} cases.");
            EditorApplication.Exit(report.failures.Count == 0 ? 0 : 1);
        }

        static void LegacyProfile()
        {
            var original = PlayerProfile.New(new[] { 5, 5, 3, 2 });
            string serialized = JsonUtility.ToJson(original)
                .Replace("\"prizeWheelSpins\":[],", "").Replace(",\"prizeWheelSpins\":[]", "");
            Check(!serialized.Contains("\"prizeWheelSpins\""), "Fixture has the pre-feature structure.");
            string directory = Path.Combine(saveRoot, "legacy");
            Directory.CreateDirectory(directory);
            var envelope = new ProfileEnvelope { payload = serialized, sha256 = ProfileJson.Hash(serialized) };
            File.WriteAllText(Path.Combine(directory, "profile.json"), JsonUtility.ToJson(envelope));
            var profile = new ProfileService(new FileProfileRepository(directory,
                () => throw new InvalidOperationException("Legacy profile must reopen from disk.")));
            var wheel = new PrizeWheelService(profile, () => MidnightUtc, _ => 1);
            Check(wheel.View().IsFree, "An existing player starts with a free spin available.");
            Check(profile.Read().playerId == original.playerId && profile.Read().coins == original.coins,
                "Migration preserves the existing wallet and player identity.");
        }

        static void MixedCatalogHistory()
        {
            long day = MidnightUtc / 86400;
            long now = MidnightUtc + 86400;
            var legacy = PlayerProfile.New(new[] { 5, 5, 3, 2 });
            legacy.coins = 775;
            legacy.tools[0]++;
            var legacyFree = new PrizeWheelReceipt {
                CommandId = NewCommand(), Day = day, Cost = 0, PrizeIndex = 0, Amount = 25,
                CatalogVersion = 1, Kind = PrizeWheelKind.Coins
            };
            var legacyPaid = new PrizeWheelReceipt {
                CommandId = NewCommand(), Day = day, Cost = 200, PrizeIndex = 1, Amount = 1,
                CatalogVersion = 1, Kind = PrizeWheelKind.Hammer
            };
            var previousFree = new PrizeWheelReceipt {
                CommandId = NewCommand(), Day = day + 1, Cost = 0, PrizeIndex = 0, Amount = 100,
                CatalogVersion = 2, Kind = PrizeWheelKind.Coins
            };
            var previousPaid = new PrizeWheelReceipt {
                CommandId = NewCommand(), Day = day + 1, Cost = 300, PrizeIndex = 3, Amount = 150,
                CatalogVersion = 2, Kind = PrizeWheelKind.Coins
            };
            legacy.prizeWheelSpins.Add(legacyFree);
            legacy.prizeWheelSpins.Add(legacyPaid);
            legacy.prizeWheelSpins.Add(previousFree);
            legacy.prizeWheelSpins.Add(previousPaid);

            string directory = Path.Combine(saveRoot, "catalog-upgrade");
            Directory.CreateDirectory(directory);
            string payload = JsonUtility.ToJson(legacy);
            var envelope = new ProfileEnvelope { payload = payload, sha256 = ProfileJson.Hash(payload) };
            File.WriteAllText(Path.Combine(directory, "profile.json"), JsonUtility.ToJson(envelope));
            var profile = new ProfileService(new FileProfileRepository(directory,
                () => throw new InvalidOperationException("The historical wallet must reopen from disk.")));
            int draws = 0;
            var wheel = new PrizeWheelService(profile, () => now, _ => { draws++; return 5; });

            var afterUpgrade = wheel.View();
            Check(!afterUpgrade.IsFree && afterUpgrade.Cost == 100 && afterUpgrade.Coins == 775,
                "The version 2 free spin still counts today while the current paid offer uses 100 coins.");
            var historicalOffer = OldCatalogOffer(profile.Read(), day, 200, afterUpgrade.Prizes, 1);
            var prior = wheel.Spin(legacyPaid.CommandId, historicalOffer);
            Check(prior.CatalogVersion == 1 && prior.Cost == 200 && prior.Kind == PrizeWheelKind.Hammer &&
                prior.Amount == 1 && draws == 0 && profile.Read().coins == 775,
                "Retrying a saved version 1 spin returns the original receipt without a draw or charge.");
            var previousOffer = OldCatalogOffer(profile.Read(), day + 1, 300, afterUpgrade.Prizes, 2);
            var previous = wheel.Spin(previousPaid.CommandId, previousOffer);
            Check(previous.CatalogVersion == 2 && previous.Cost == 300 && previous.Kind == PrizeWheelKind.Coins &&
                previous.Amount == 150 && draws == 0 && profile.Read().coins == 775,
                "Retrying a saved version 2 spin returns the original 300-coin charge and prize.");
            var previousFreeOffer = OldCatalogOffer(profile.Read(), day + 1, 0, afterUpgrade.Prizes, 2);
            Check(wheel.Spin(previousFree.CommandId, previousFreeOffer).Amount == 100 && draws == 0 &&
                profile.Read().coins == 775, "The historical 100-coin prize keeps its original value.");

            var active = wheel.Spin(NewCommand(), afterUpgrade);
            Check(active.CatalogVersion == 3 && active.Cost == 100 && active.Amount == 2,
                "A new paid spin uses the replacement catalog.");
            now += 86400;
            var next = wheel.View();
            Check(next.IsFree, "The next UTC day still opens a free spin with a mixed-version journal.");
            string beforeStale = JsonUtility.ToJson(profile.Read());
            var staleFree = OldCatalogOffer(profile.Read(), day + 2, 0, next.Prizes, 2);
            Throws<PrizeWheelOfferChangedException>(() => wheel.Spin(NewCommand(), staleFree));
            Check(beforeStale == JsonUtility.ToJson(profile.Read()) && draws == 1,
                "A stale free offer from the old catalog is rejected before selection or any save.");
            Check(wheel.Spin(NewCommand(), next).CatalogVersion == 3, "The current free offer still settles.");
            now -= 86400;
            Check(!wheel.View().IsFree, "Rolling the clock back to the saved version 2 day opens no extra free spin.");

            var reopened = new FileProfileRepository(directory,
                () => throw new InvalidOperationException("The mixed wallet must reopen from disk.")).Read();
            Check(reopened.prizeWheelSpins.Count == 6 && reopened.coins == 675 &&
                reopened.tools[0] == 4 && reopened.tools[2] == 7 &&
                reopened.prizeWheelSpins.Take(4).Select(receipt => JsonUtility.ToJson(receipt))
                    .SequenceEqual(legacy.prizeWheelSpins.Select(receipt => JsonUtility.ToJson(receipt))),
                "The mixed save retains the exact historical receipts and the latest paid and free grants.");
            var audit = ProfileEventFeed.Project(reopened);
            Check(audit.opening[0] == 1000 && audit.opening[8] == 3 && audit.opening[10] == 3 &&
                audit.events.Where(e => e.kind == "prize_wheel_spun").Select(e => e.delta[0])
                    .SequenceEqual(new long[] { 25, -200, 100, -150, -100, 0 }),
                "Projected events reconcile charges and credits from all three catalog versions.");
        }

        static PrizeWheelOffer OldCatalogOffer(PlayerProfile player, long day, int cost, IReadOnlyList<PrizeWheelPrize> slots, int version)
        {
            // The service exposes current offers only. Recreate the expired request to exercise its compatibility gate.
            var constructor = typeof(PrizeWheelOffer).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null,
                new[] { typeof(PlayerProfile), typeof(long), typeof(int), typeof(IReadOnlyList<PrizeWheelPrize>), typeof(int) }, null);
            Check(constructor != null, "The offer constructor accepts the historical catalog version.");
            return (PrizeWheelOffer)constructor.Invoke(new object[] { player, day, cost, slots, version });
        }

        static void DailyAndPaid()
        {
            var fixture = new Fixture("daily", 0);
            fixture.Now += 86399;
            var free = fixture.Wheel.View();
            Check(free.IsFree && free.Cost == 0 && free.CanSpin && free.Coins == 1000,
                "A new day starts with one free spin and the real wallet balance.");
            string freeCommand = NewCommand();
            var receipt = fixture.Wheel.Spin(freeCommand, free);
            Check(receipt.CommandId == freeCommand && receipt.PrizeIndex == 0 &&
                receipt.Kind == PrizeWheelKind.Coins && receipt.Amount == 200 && receipt.Cost == 0 && receipt.CatalogVersion == 3,
                "The free spin returns the exact paid-out slot.");

            fixture.Reopen();
            Check(!fixture.Wheel.View().IsFree && fixture.Profile.Read().coins == 1200,
                "Restart preserves both the claimed day and the reward.");
            Check(fixture.Wheel.Spin(freeCommand, free).PrizeIndex == receipt.PrizeIndex &&
                fixture.Profile.Read().prizeWheelSpins.Count == 1 && fixture.Selections == 1,
                "A recovered request returns its receipt without drawing or granting again.");

            fixture.Select(4);
            var paid = fixture.Wheel.View();
            int price = PrizeWheelService.PaidSpinCoins;
            Check(price == 100 && !paid.IsFree && paid.Cost == price && paid.CanSpin, "The same UTC day has a 100-coin offer.");
            string paidCommand = NewCommand();
            var paidReceipt = fixture.Wheel.Spin(paidCommand, paid);
            Check(paidReceipt.Cost == price && paidReceipt.Kind == PrizeWheelKind.Coins &&
                paidReceipt.Amount == 500 && fixture.Profile.Read().coins == 1700 - price,
                "A paid spin deducts the advertised cost and credits the selected prize.");
            var audit = new ProfileEventFeed(fixture.Profile).Capture();
            Check(audit.opening[0] == 1000 && audit.current[0] == 1700 - price &&
                audit.events.Count(e => e.kind == "prize_wheel_spun") == 2,
                "The audit feed reconciles both spins against the original coin balance.");
            string afterPaid = JsonUtility.ToJson(fixture.Profile.Read());
            fixture.Wheel.Spin(paidCommand, paid);
            Check(afterPaid == JsonUtility.ToJson(fixture.Profile.Read()),
                "A duplicate paid command leaves the entire saved profile unchanged.");

            fixture.Now++;
            Check(fixture.Wheel.View().IsFree && fixture.Wheel.View().Cost == 0, "UTC midnight opens a new free spin.");
            var next = fixture.Wheel.View();
            fixture.Wheel.Spin(NewCommand(), next);
            fixture.Now -= 86400;
            Check(!fixture.Wheel.View().IsFree, "Rolling the clock backward never unlocks an older free spin.");
        }

        static void StaleAndInsufficient()
        {
            var fixture = new Fixture("insufficient", 1, PrizeWheelService.PaidSpinCoins - 1);
            var first = fixture.Wheel.View();
            fixture.Wheel.Spin(NewCommand(), first);
            string afterFree = JsonUtility.ToJson(fixture.Profile.Read());
            Throws<PrizeWheelOfferChangedException>(() => fixture.Wheel.Spin(NewCommand(), first));
            var paid = fixture.Wheel.View();
            Check(!paid.CanSpin && !paid.IsFree && paid.Cost == PrizeWheelService.PaidSpinCoins,
                "The wallet reports one coin short.");
            Throws<PrizeWheelInsufficientCoinsException>(() => fixture.Wheel.Spin(NewCommand(), paid));
            Check(afterFree == JsonUtility.ToJson(fixture.Profile.Read()) && fixture.Selections == 1,
                "Neither rejection draws a prize or changes the profile.");

            fixture.Profile.Change(p => { p.coins = PrizeWheelService.PaidSpinCoins; return true; });
            var fundedOffer = fixture.Wheel.View();
            fixture.Profile.Change(p => { p.coins--; return true; });
            string afterDrop = JsonUtility.ToJson(fixture.Profile.Read());
            Throws<PrizeWheelInsufficientCoinsException>(() => fixture.Wheel.Spin(NewCommand(), fundedOffer));
            Check(afterDrop == JsonUtility.ToJson(fixture.Profile.Read()) && fixture.Selections == 1,
                "If the wallet changes after the offer, the same rejection prevents both the charge and the draw.");

            fixture.Profile.Change(p => { p.coins = PrizeWheelService.PaidSpinCoins; return true; });
            fixture.Wheel.Spin(NewCommand(), fixture.Wheel.View());
            Check(fixture.Profile.Read().coins == 0, "A player can spend the exact cost.");

            fixture.Profile.Change(p => { p.coins = 100; return true; });
            fixture.Select(0);
            var receipt = fixture.Wheel.Spin(NewCommand(), fixture.Wheel.View());
            fixture.Reopen();
            Check(receipt.Cost == 100 && receipt.Amount == 200 && fixture.Profile.Read().coins == 200 &&
                fixture.Wheel.View().CanSpin, "The 200-coin prize covers the 100-coin fee and leaves the player ready to spin again.");
        }

        static void EachReward()
        {
            var expectedPrizes = new (PrizeWheelKind Kind, int Amount)[] {
                (PrizeWheelKind.Coins, 200), (PrizeWheelKind.Hammer, 2), (PrizeWheelKind.Rocket, 3),
                (PrizeWheelKind.Life, 1), (PrizeWheelKind.Coins, 500), (PrizeWheelKind.Ram, 2),
                (PrizeWheelKind.Bomb, 2), (PrizeWheelKind.RainbowOrb, 1)
            };
            for (int index = 0; index < 8; index++)
            {
                var fixture = new Fixture("slot-" + index, index);
                var before = fixture.Profile.Read();
                var offer = fixture.Wheel.View();
                var prize = offer.Prizes[index];
                Check(prize.Kind == expectedPrizes[index].Kind && prize.Amount == expectedPrizes[index].Amount,
                    $"Slot {index} presents the exact refreshed prize.");
                var receipt = fixture.Wheel.Spin(NewCommand(), offer);
                fixture.Reopen();
                var after = fixture.Profile.Read();
                Check(receipt.PrizeIndex == index && receipt.Kind == prize.Kind && receipt.Amount == prize.Amount,
                    $"Reported prize matches slot {index}.");
                int expectedCoins = before.coins + (index == 0 ? 200 : index == 4 ? 500 : 0);
                int expectedLives = before.lives + (index == 3 ? 1 : 0);
                int[] expectedStarting = (int[])before.starting.Clone();
                int[] expectedTools = (int[])before.tools.Clone();
                if (index == 1) expectedTools[0] += 2;
                if (index == 2) expectedStarting[0] += 3;
                if (index == 5) expectedTools[2] += 2;
                if (index == 6) expectedStarting[1] += 2;
                if (index == 7) expectedStarting[2]++;
                Check(after.coins == expectedCoins && after.lives == expectedLives &&
                    after.starting.SequenceEqual(expectedStarting) && after.tools.SequenceEqual(expectedTools) &&
                    after.stars == before.stars && after.completed == before.completed &&
                    after.prizeWheelSpins.Count == 1, $"Slot {index} mutates only its prize balance.");
                var audit = new ProfileEventFeed(fixture.Profile).Capture();
                Check(audit.opening[0] == before.coins && audit.opening[2] == before.lives &&
                    audit.opening.Skip(4).Take(4).SequenceEqual(before.starting.Select(value => (long)value)) &&
                    audit.opening.Skip(8).Take(4).SequenceEqual(before.tools.Select(value => (long)value)),
                    $"Slot {index} is reconciled in the audit feed.");
            }
        }

        static void FullLives()
        {
            var full = new Fixture("full-lives", 3, lives: 5);
            var offer = full.Wheel.View();
            Check(offer.Prizes[3].Kind == PrizeWheelKind.Coins && offer.Prizes[3].Amount == 150,
                "Full lives shows a coin prize instead of an uncollectable life.");
            var won = full.Wheel.Spin(NewCommand(), offer);
            Check(won.Kind == PrizeWheelKind.Coins && won.Amount == 150 &&
                full.Profile.Read().coins == 1150 && full.Profile.Read().lives == 5,
                "Full lives awards the displayed substitute.");

            var nearFull = new Fixture("near-full", 3, lives: 4);
            var old = nearFull.Wheel.View();
            nearFull.Profile.Change(p => { p.lives = p.maxLives; p.livesRefillDueUnix = 0; return true; });
            Throws<PrizeWheelOfferChangedException>(() => nearFull.Wheel.Spin(NewCommand(), old));
            Check(nearFull.Wheel.View().IsFree && nearFull.Profile.Read().prizeWheelSpins.Count == 0,
                "A changed life prize leaves the spin available after the offer refresh.");
        }

        static void SaveFaults()
        {
            foreach (string phase in new[] { "TempFlushed", "Committed" })
            {
                var fixture = new Fixture("fault-" + phase, 5);
                fixture.Wheel.Spin(NewCommand(), fixture.Wheel.View());
                var offer = fixture.Wheel.View();
                var before = fixture.Profile.Read();
                string command = NewCommand();
                fixture.Repository.Checkpoint = point =>
                {
                    if (point == phase) throw new IOException("Injected save interruption.");
                };
                try { fixture.Wheel.Spin(command, offer); }
                catch (IOException) { }
                fixture.Reopen();
                var observed = fixture.Profile.Read();
                bool committed = phase == "Committed";
                Check(observed.coins == before.coins - (committed ? offer.Cost : 0) &&
                    observed.tools[2] == before.tools[2] + (committed ? 2 : 0) &&
                    observed.prizeWheelSpins.Count == before.prizeWheelSpins.Count + (committed ? 1 : 0),
                    $"A save interrupted at {phase} contains both changes or neither.");
                fixture.Wheel.Spin(command, offer);
                fixture.Reopen();
                var recovered = fixture.Profile.Read();
                Check(recovered.coins == before.coins - offer.Cost && recovered.tools[2] == before.tools[2] + 2 &&
                    recovered.prizeWheelSpins.Count == before.prizeWheelSpins.Count + 1,
                    $"A retry after {phase} applies the debit and grant exactly once.");
            }
        }

        static void InventoryOverflow()
        {
            var fixture = new Fixture("inventory-overflow", 0);
            fixture.Wheel.Spin(NewCommand(), fixture.Wheel.View());
            fixture.Select(1);
            fixture.Profile.Change(p => { p.tools[0] = int.MaxValue - 1; return true; });
            string before = JsonUtility.ToJson(fixture.Profile.Read());
            Throws<OverflowException>(() => fixture.Wheel.Spin(NewCommand(), fixture.Wheel.View()));
            Check(before == JsonUtility.ToJson(fixture.Profile.Read()), "Overflow changes neither funds nor the journal.");
        }

        static void ConcurrentCommit()
        {
            var initial = PlayerProfile.New(new[] { 5, 5, 3, 2 });
            var storage = new FileProfileRepository(Path.Combine(saveRoot, "concurrent"), () => initial);
            var profile = new ProfileService(new ConcurrentCommitRepository(storage));
            int draws = 0;
            var wheel = new PrizeWheelService(profile, () => MidnightUtc, _ => ++draws == 1 ? 0 : 4);
            var result = wheel.Spin(NewCommand(), wheel.View());
            var saved = storage.Read();
            Check(draws == 1 && result.PrizeIndex == 0, "An optimistic retry retains its first selected slot.");
            Check(saved.stars == initial.stars + 1 && saved.coins == initial.coins + 200 &&
                saved.prizeWheelSpins.Count == 1, "The wheel settles once without overwriting a concurrent edit.");
        }

        static string NewCommand() => Guid.NewGuid().ToString("N");

        static void Case(string name, Action check)
        {
            try { check(); report.cases.Add(name); }
            catch (Exception error) { report.failures.Add(name + ": " + error); }
        }

        static void Check(bool condition, string detail)
        {
            report.checks++;
            if (!condition) throw new InvalidOperationException(detail);
        }

        static void Throws<T>(Action action) where T : Exception
        {
            try { action(); }
            catch (T) { report.checks++; return; }
            throw new InvalidOperationException("Expected " + typeof(T).Name);
        }
    }
}
#endif
