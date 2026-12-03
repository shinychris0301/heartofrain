using System;

namespace HeartOfTheRain.App.Profile
{
    public static class CampaignProgression
    {
        public const int MaxSupportedLevel = 150;
        public const int LevelsPerChapter = 50;
        public static int NextPlayable(int completed) => Math.Min(MaxSupportedLevel, completed + 1);
        public static int HomeChapter(int completed) => Math.Max(1, completed / LevelsPerChapter + 1);
        public static int CompletedInChapter(int completed) => completed % LevelsPerChapter;
    }
}
