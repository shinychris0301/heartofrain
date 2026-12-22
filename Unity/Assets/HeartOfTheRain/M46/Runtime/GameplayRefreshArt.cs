namespace HeartOfTheRain.M46
{
    internal static class GameplayRefreshArt
    {
        internal const string Root = "HOTR_GameplayRefresh403/";
        internal const string LightBeam = "refreshLightBeam";
        internal const string LightRing = "refreshLightRing";
        internal const string RocketFlame = "refreshRocketFlame";
        internal const string SoftLight = "refreshSoftLight";
        internal const string Spark = "refreshSpark";

        internal static string IdleBody(int atlas) => atlas switch
        {
            9 => "powerIdle4",
            10 => "powerIdle5",
            19 => "powerIdle7",
            6 => "powerIdle21",
            29 => "powerIdle11",
            40 => "powerIdle16",
            _ => null
        };
    }
}
