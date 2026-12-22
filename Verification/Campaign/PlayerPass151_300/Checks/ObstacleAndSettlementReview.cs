#if UNITY_EDITOR
namespace HeartOfTheRain.Verification
{
    public static class ObstacleAndSettlementReview
    {
        public static void Run()
        {
            ChapterFourObstacleVerification.Run();
            ChapterFiveGardenVerification.Run();
            SpringReservoirVerification.CheckCampaignRoutes();
            ChapterFiveGoalFlightVerification.Run();
            ChapterSixObstacleVerification.Run();
            AttemptSettlement.RunThroughLevel300();
        }
    }
}
#endif
