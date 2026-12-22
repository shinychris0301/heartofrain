using System;
using System.Globalization;
using System.Linq;

namespace HeartOfTheRain.App.Profile
{
    public sealed partial class ProfileService
    {
        const string ChapterRewardSource = "chapter-completion";
        static string ChapterRewardKey(int chapter) =>
            ChapterRewardSource + "/" + chapter.ToString(CultureInfo.InvariantCulture);

        public void AcknowledgeChapterOpening(int chapter)
        {
            if (chapter < 2) throw new ArgumentOutOfRangeException(nameof(chapter));
            if (Read().pendingChapterOpening != chapter) return;
            Change(p =>
            {
                if (p.pendingChapterOpening == chapter) p.pendingChapterOpening = 0;
                return true;
            });
        }

        public static int NextChapterChest(PlayerProfile player)
        {
            int finished = player.completed / CampaignProgression.LevelsPerChapter;
            for (int chapter = 1; chapter <= finished; chapter++)
            {
                var key = ChapterRewardKey(chapter);
                var receipt = player.rewards.FirstOrDefault(r => r.key == key);
                if (receipt == null || !receipt.chapterChestSeen) return chapter;
                // Older releases marked the card seen on a timer. Show the latest
                // paid chest once so the player can confirm the contents on Home.
                if (chapter == finished && !receipt.chapterChestConfirmed) return chapter;
            }
            return 0;
        }

        // Only the foreground Home flow calls this. A settled win or a migrated
        // frontier establishes eligibility even if the app closed during the story.
        public RewardGrant OpenChapterChest(int chapter)
        {
            string key = ChapterRewardKey(chapter);
            var current = Read();
            var paid = current.rewards.FirstOrDefault(r => r.key == key);
            if (paid != null) return NextChapterChest(current) == chapter ? paid.grant.Copy() : null;
            return Change(p =>
            {
                if (chapter < 1 || chapter > p.completed / CampaignProgression.LevelsPerChapter)
                    throw new InvalidOperationException("Chapter is unfinished");
                var existing = p.rewards.FirstOrDefault(r => r.key == key);
                if (existing != null) return NextChapterChest(p) == chapter ? existing.grant.Copy() : null;
                if (NextChapterChest(p) != chapter) throw new InvalidOperationException("Earlier chest is pending");
                var grant = new RewardGrant { coins = 1000, starting = new[] {3,3,3,3}, tools = new[] {3,3,3,3} };
                ApplyGrant(p, key, ChapterRewardSource, grant);
                return grant;
            });
        }

        public void AcknowledgeChapterChest(int chapter)
        {
            Change(p =>
            {
                var receipt = p.rewards.Single(r => r.key == ChapterRewardKey(chapter) && r.source == ChapterRewardSource);
                receipt.chapterChestSeen = true;
                receipt.chapterChestConfirmed = true;
                return true;
            });
        }
    }
}
