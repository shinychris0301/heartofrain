#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.LevelComplete;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    // Native Editor transactions against isolated E: file repositories. These
    // fixtures exercise settlement contracts, not human gameplay or Android.
    public static class ChapterTwoProgressionVerification
    {
        [Serializable] sealed class Report
        {
            public string status = "FAIL", error = "", directory, unity;
            public string scope = "Native Unity Editor file-profile upgrade, settlement, interruption, legacy-board recovery and local practice integration; no Android or hosted-backend claim.";
            public int checks, finalCompleted, finalCoins, retainedLevel, transientIoRetries;
        }
        static Report report;
        static M46Assets bank;
        static string root, reportDirectory;
        static void Need(bool value, string message)
        {
            report.checks++;
            if (!value) throw new InvalidOperationException(message);
        }
        static string Id() => Guid.NewGuid().ToString("N");
        // Rapid fixture writes can meet a transient sharing failure on Windows.
        // Retry the SAME command identity, matching the app's save-retry path.
        // Never replace the repository or bypass its atomic commit semantics.
        static T RetryIO<T>(Func<T> operation)
        {
            for (int attempt = 0; ; attempt++)
                try { return operation(); }
                catch (IOException) when (attempt < 5)
                {
                    report.transientIoRetries++;
                    System.Threading.Thread.Sleep((attempt + 1) * 20);
                }
        }
        static PlayerProfile Initial(int completed)
        {
            var p = PlayerProfile.New(new[] { 4, 3, 2, 1 });
            p.tools = new[] { 6, 5, 4, 3 }; p.coins = 7450; p.stars = 50;
            p.completed = completed; p.currentLevel = completed == 50 ? 50 : CampaignProgression.NextPlayable(completed);
            return p;
        }
        static FileProfileRepository Repository(string name, PlayerProfile initial = null) =>
            new FileProfileRepository(Path.Combine(root, name), () => initial == null ?
                throw new InvalidOperationException("Expected durable saved profile") : ProfileJson.Copy(initial));
        static ProfileService Open(string name) => new ProfileService(Repository(name), () => 2000);
        static LevelData Definition(int number, string config = null) => VersionedLevel117.Resolve(bank, number,
            config ?? ProfileJson.Hash(bank.levels[number - 1].text));
        static string Start(ProfileService service, int number, int[] selected = null, string config = null)
        {
            string id = Id();
            RetryIO<AttemptRecord>(() => service.Reserve(id, number, config ?? ProfileJson.Hash(bank.levels[number - 1].text), selected ?? new int[4], 50, 1));
            RetryIO<AttemptRecord>(() => service.CommitStart(id)); return id;
        }
        static DevelopmentContinueService Continue(ProfileService service) => new DevelopmentContinueService(service,
            new ContinueRules { enabled = true }, () => 2000, number => Definition(number), true,
            attempt => Definition(attempt.level, attempt.config));
        static BoardCheckpoint Exhausted(LevelData definition, uint seed)
        {
            var state = new BoardModel(definition, seed).Checkpoint();
            state.board.moves = 0; state.board.status = "Out of moves";
            return BoardModel.FromCheckpoint(definition, state).Checkpoint();
        }

        static void UpgradeAndProgress()
        {
            var initial = Initial(50); var repository = Repository("Upgrade", initial);
            var profile = new ProfileService(repository, () => 2000);
            var saved = profile.Read();
            Need(saved.completed == 50 && saved.currentLevel == 50 && saved.coins == 7450 && saved.stars == 50 &&
                saved.lives == 5 && saved.starting.SequenceEqual(initial.starting) && saved.tools.SequenceEqual(initial.tools),
                "Opening the old capped50 file must preserve progress, identity, wallet and inventory.");
            Need(CampaignFrontier.DisplayLevel(saved.completed, saved.currentLevel, 100) == 51 &&
                !CampaignFrontier.IsBeyondAvailable(51, 50, 100), "Shipped Chapter2 must unlock51 for the old capped save.");
            Need(CampaignFrontier.IsBeyondAvailable(51, 50, 50), "A catalog that still contains50 boards retains its frontier gate.");
            Need(CampaignProgression.HomeChapter(50) == 2 && CampaignProgression.CompletedInChapter(50) == 0 &&
                CampaignProgression.HomeChapter(99) == 2 && CampaignProgression.CompletedInChapter(99) == 49,
                "Home progress must use chapter-relative counts across51–100.");

            string attempt = Start(profile, 51, new[] { 1, 1, 0, 0 });
            var started = profile.Read(); var record = started.attempts.Single(a => a.id == attempt);
            Need(started.starting.SequenceEqual(new[] { 3, 2, 2, 1 }) && started.coins == 7450 && started.lives == 5,
                "Starting51 debits the selected separate Rocket/Bomb exactly once without a life or wallet charge.");
            profile.CommitStart(attempt);
            Need(profile.Read().starting.SequenceEqual(started.starting), "Repeated start acknowledgement cannot debit inventory twice.");
            string command = Id(); profile.SpendTool(attempt, command, 0); profile.SpendTool(attempt, command, 0);
            Need(profile.Read().tools[0] == 5, "A repeated Level51 tool command must spend one tool.");
            var definition = Definition(51, record.config);
            Need(VersionedLevel117.MatchesNumber(definition, 51) && definition.id == "C02_L051",
                "The active Chapter2 definition resolves by exact config hash and global level.");
            var exhausted = Exhausted(definition, (uint)record.seed);
            Continue(profile).Capture(attempt, exhausted);
            profile = Open("Upgrade"); profile.RecoverInterrupted();
            record = profile.Read().attempts.Single(a => a.id == attempt);
            var recovered = BoardModel.FromCheckpoint(Definition(51, record.config),
                JsonUtility.FromJson<BoardCheckpoint>(record.continuation.checkpoint));
            Need(record.state == "Started" && profile.Read().lives == 5 &&
                JsonUtility.ToJson(recovered.Checkpoint()) == JsonUtility.ToJson(exhausted),
                "Restarting a saved51 continuation must preserve the exact board/RNG without charging a life.");

            var continuation = Continue(profile); var quote = continuation.Quote(attempt);
            string operation = continuation.Prepare(attempt, quote.id); var paid = continuation.Purchase(attempt, operation);
            continuation.Acknowledge(attempt, operation);
            Need(paid.outcome == "Applied" && profile.Read().coins == 6550, "Existing900-coin continuation remains usable on51.");
            profile = Open("Upgrade"); Continue(profile).Purchase(attempt, operation);
            Need(profile.Read().coins == 6550, "Lost continuation acknowledgements cannot spend another900 coins after reopening.");
            profile.LeaveContinueCheckpoint(attempt);

            // Simulate loss of the success acknowledgement after the real atomic
            // file commit. The caller retries the same settlement after restart.
            repository = Repository("Upgrade"); bool injected = false;
            repository.Checkpoint = stage => { if (stage == "Committed" && !injected) { injected = true; throw new IOException("Lost win acknowledgement fixture"); } };
            profile = new ProfileService(repository, () => 2000);
            try { profile.Win(attempt); } catch (IOException) { }
            Need(injected, "Win interruption fixture must occur after durable commit.");
            profile = Open("Upgrade"); var win = profile.Win(attempt); saved = profile.Read();
            Need(win.firstClear && win.completedBefore == 50 && win.completedAfter == 51 && saved.completed == 51 &&
                saved.currentLevel == 52 && saved.coins == 6600 && saved.stars == 51 && saved.lives == 5,
                "Recovered51 win must award50 coins and one star exactly once and unlock52.");

            string fault = Start(profile, 52, new[] { 0, 0, 1, 1 });
            profile.SpendTool(fault, Id(), 0);
            Need(profile.ReleaseFault(fault) && !profile.ReleaseFault(fault), "A Level52 engine release must be idempotent.");
            saved = Open("Upgrade").Read();
            Need(saved.starting.SequenceEqual(new[] { 3, 2, 2, 1 }) && saved.tools[0] == 4 && saved.lives == 5 && saved.completed == 51,
                "Fault recovery refunds selected starters, keeps used tools spent and charges no life.");
            profile = Open("Upgrade"); string lost = Start(profile, 52); profile.Lose(lost); profile.Lose(lost);
            Need(Open("Upgrade").Read().lives == 4, "A Level52 loss must consume one life once.");
            string interrupted = Start(profile, 52); profile = Open("Upgrade"); profile.RecoverInterrupted(); profile.RecoverInterrupted();
            Need(profile.Read().lives == 3 && profile.Read().attempts.Single(a => a.id == interrupted).state == "Interrupted",
                "An ordinary unfinished52 start follows the existing one-life interruption policy once.");

            for (int number = 52; number <= 100; number++)
            {
                profile = Open("Upgrade"); string id = Start(profile, number);
                var receipt = RetryIO<AttemptRecord>(() => profile.Win(id));
                RetryIO<AttemptRecord>(() => profile.Win(id));
                Need(receipt.firstClear && Open("Upgrade").Read().completed == number,
                    "Durable global progression must accept Level" + number + " without duplicate rewards.");
            }
            saved = Open("Upgrade").Read(); report.finalCompleted = saved.completed; report.finalCoins = saved.coins;
            Need(saved.completed == 100 && saved.currentLevel == 100 && saved.coins == 9050 && saved.stars == 100 && saved.lives == 3 &&
                saved.starting.SequenceEqual(new[] { 3, 2, 2, 1 }) && saved.tools.SequenceEqual(new[] { 4, 5, 4, 3 }),
                "The full Chapter2 transaction sequence must conserve wallet, inventory and lives through100.");
            Need(CampaignFrontier.DisplayLevel(100, saved.currentLevel, 100) == 101 &&
                CampaignFrontier.IsBeyondAvailable(101, 100, 100), "After100, Home must show101 and open the future-version notice.");
            bool locked = false;
            try { profile.Reserve(Id(), 101, "future", new int[4], 50, 1); }
            catch (InvalidOperationException error) { locked = error.Message == ProfileService.LevelLocked; }
            Need(locked, "Unreleased101 cannot reserve a gameplay attempt.");
            int coins = saved.coins, stars = saved.stars; string replay = Start(profile, 100); var replayed = profile.Win(replay);
            Need(!replayed.firstClear && profile.Read().coins == coins && profile.Read().stars == stars &&
                profile.Read().completed == 100, "Replaying100 cannot repeat its first-clear grant or move the frontier.");
            var completion = new LevelCompleteSession(); completion.Arm(1, 100);
            var final = saved.attempts.Last(a => a.level == 100 && a.firstClear);
            Need(completion.PresentReceipt(100, final, 100) && completion.View.chapter == 2 && completion.View.chapterComplete &&
                !completion.View.hasNext && completion.View.nextLevel == 101,
                "The real receipt presentation must report Chapter2 complete and no nonexistent next board.");
            var events = ProfileEventFeed.Project(profile.Read());
            Need(events.events.Count(e => e.kind == "level_completed" && e.level >= 51) == 50 &&
                events.events.Select(e => e.id).Distinct().Count() == events.events.Count,
                "The existing audit feed must reconcile exactly50 new first clears and unique receipt identities.");
        }

        static void LegacyActiveAttempt()
        {
            var old = Resources.Load<TextAsset>("HOTR_LegacyLevels469/C01_L050") ??
                Resources.Load<TextAsset>("HOTR_LegacyLevels468/C01_L050");
            Need(old != null, "A retained Chapter1 Level50 definition must exist.");
            string hash = ProfileJson.Hash(old.text); var profile = new ProfileService(Repository("LegacyActive", Initial(50)));
            string id = Start(profile, 50, config: hash); var attempt = profile.Read().attempts.Single();
            var definition = Definition(50, hash); var checkpoint = Exhausted(definition, (uint)attempt.seed);
            Continue(profile).Capture(id, checkpoint); profile = Open("LegacyActive"); profile.RecoverInterrupted();
            attempt = profile.Read().attempts.Single(); var resolved = Definition(50, attempt.config);
            report.retainedLevel = resolved.globalLevel;
            Need(attempt.state == "Started" && attempt.config == hash && resolved.id == "C01_L050" &&
                JsonUtility.ToJson(BoardModel.FromCheckpoint(resolved, JsonUtility.FromJson<BoardCheckpoint>(attempt.continuation.checkpoint)).Checkpoint()) ==
                JsonUtility.ToJson(checkpoint), "Extending the catalog must preserve active C01 attempts, exact legacy lookup and saved board/RNG.");
            VersionedLevel117.ResolveGraphics(bank, 50, hash);
            Need(profile.Read().completed == 50 && profile.Read().coins == 7450 && profile.Read().lives == 5,
                "Legacy definition recovery must not grant progress, money or another life.");
        }

        static void LocalPractice()
        {
            long now = 2000; var rulesText = Resources.Load<TextAsset>("HOTR_RainCup/Rules");
            Need(rulesText != null, "Approved local practice rules must exist.");
            var rules = JsonUtility.FromJson<RainCupRules>(rulesText.text);
            string frozen = JsonUtility.ToJson(rules);
            var profile = new ProfileService(Repository("Cup49", Initial(49)));
            var cup = new DevelopmentRainCupService(profile, rules, () => now); string run = cup.Join(Id());
            foreach (int number in new[] { 50, 51 })
            {
                string id = Start(profile, number); profile.Win(id, now++); profile = Open("Cup49");
            }
            var held = profile.Read().rainCups.Single();
            Need(held.id == run && held.joinedCompleted == 49 && held.points == 2 && held.scoredAttempts.Count == 2 &&
                JsonUtility.ToJson(held.rules) == frozen, "An active Cup joined at49 must save scores for50 and51 without changing its frozen rivals/rewards.");
            ProfileEventFeed.Project(profile.Read());
            profile = new ProfileService(Repository("Event50", Initial(50)), () => 2000);
            var service = new CampaignEventService(profile, true);
            var definition = new CampaignEventDefinition { eventId = "chapter2-fixture", instanceId = "test", configVersion = "1",
                unlockClears = 10, startsAt = 1000, endsAt = 3000, claimGraceSeconds = 100,
                tiers = new[] { new CampaignEventTier { id = "two", wins = 2, grant = new RewardGrant { coins = 45 } } } };
            service.Join(definition, Id()); string frozenEvent = JsonUtility.ToJson(profile.Read().campaignEvents.Single().definition);
            foreach (int number in new[] { 51, 52 }) { string id = Start(profile, number); profile.Win(id); }
            profile = Open("Event50"); service = new CampaignEventService(profile, true);
            Need(profile.Read().campaignEvents.Single().contributions.Count == 2 &&
                JsonUtility.ToJson(profile.Read().campaignEvents.Single().definition) == frozenEvent,
                "Local event enrollment after50 must retain frozen rules and durable51/52 contribution receipts.");
            int before = profile.Read().coins; service.Claim(definition.eventId, definition.instanceId, "two");
            service.Claim(definition.eventId, definition.instanceId, "two");
            Need(profile.Read().coins == before + 45, "A Chapter2 local-practice tier must preserve the existing once-only grant rule.");
        }

        public static void Run()
        {
            report = new Report { unity = Application.unityVersion };
            try
            {
                reportDirectory = Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_PROGRESSION_OUTPUT") ?? Path.GetFullPath("../.verification-cache/ChapterTwoReference/Progression");
                root = Path.Combine(reportDirectory, "Run-" + Id());
                Need(Path.GetFullPath(root).StartsWith("E:\\", StringComparison.OrdinalIgnoreCase), "Isolated progression evidence must stay on E:.");
                Directory.CreateDirectory(root); report.directory = root;
                var ui = AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");
                Need(ui && ui.boards && ui.boards.levels.Length >= 50, "The approved Chapter1 catalog must exist.");
                bank = UnityEngine.Object.Instantiate(ui.boards);
                var levels = new TextAsset[100]; Array.Copy(ui.boards.levels, levels, Math.Min(ui.boards.levels.Length, 100));
                for (int number = 51; number <= 100; number++)
                    if (!levels[number - 1]) levels[number - 1] = new TextAsset(File.ReadAllText(Path.GetFullPath("../Verification/Campaign/Chapter2Draft/C02_L" + number.ToString("D3") + ".json")));
                bank.levels = levels;
                UpgradeAndProgress(); LegacyActiveAttempt(); LocalPractice();
                report.status = "PASS_CHAPTER_TWO_PROGRESSION";
            }
            catch (Exception error) { report.error = error.ToString(); Debug.LogException(error); }
            finally { if (bank) UnityEngine.Object.DestroyImmediate(bank); }
            if (!string.IsNullOrEmpty(root) && Directory.Exists(root))
                File.WriteAllText(Path.Combine(reportDirectory, "Progression.json"), JsonUtility.ToJson(report, true));
            Debug.Log(report.status + " checks=" + report.checks + " " + report.error);
            if (Application.isBatchMode) EditorApplication.Exit(report.error.Length == 0 ? 0 : 1);
        }
    }
}
#endif
