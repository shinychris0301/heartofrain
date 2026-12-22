using System;

namespace GoldenHeart.Match3
{
    internal readonly struct SeekerMergeFrame
    {
        public readonly float Travel, Arc, ResidentShift, IncomingScale, ResidentScale, RainOpacity, Tilt;
        public readonly float Charge, Flash, RingProgress, RingOpacity, GoldScale, GoldOpacity;

        public SeekerMergeFrame(float travel, float arc, float shift, float incoming, float resident,
            float rainOpacity, float tilt, float charge, float flash, float ringProgress, float ringOpacity,
            float goldScale, float goldOpacity)
        {
            Travel = travel;
            Arc = arc;
            ResidentShift = shift;
            IncomingScale = incoming;
            ResidentScale = resident;
            RainOpacity = rainOpacity;
            Tilt = tilt;
            Charge = charge;
            Flash = flash;
            RingProgress = ringProgress;
            RingOpacity = ringOpacity;
            GoldScale = goldScale;
            GoldOpacity = goldOpacity;
        }
    }

    internal static class GoldenHeartSeekerMerge
    {
        public const float Duration = .48f;
        public const float Contact = .234f;

        public static SeekerMergeFrame Evaluate(float time)
        {
            float travel = Ramp(time, .024f, Contact);
            float arc = .14f * (float)Math.Sin(Math.PI * travel);
            float pull = Pulse(time, .056f, .166f, Contact) * .083f;
            float charge = Pulse(time, .009f, .113f, Contact + .009f);
            float compress = Pulse(time, .159f, Contact, .279f);
            float rain = 1f - Ramp(time, .199f, .269f);
            float tilt = 8.5f * Pulse(time, .028f, .121f, .256f);
            float flash = Pulse(time, Contact - .025f, Contact + .012f, .369f);
            float ring = Ramp(time, Contact, .446f);
            float ringOpacity = Pulse(time, Contact - .005f, .272f, .452f);
            float bloom = Pulse(time, Contact, .311f, .445f);
            float gold = Ramp(time, Contact - .012f, .312f);
            return new SeekerMergeFrame(travel, arc, pull, 1f + .062f * charge - .28f * compress,
                1f + .043f * charge - .24f * compress, rain, tilt, charge, flash, ring, ringOpacity,
                .77f + .23f * gold + .16f * bloom, gold);
        }

        private static float Pulse(float time, float start, float peak, float end) =>
            Ramp(time, start, peak) * (1f - Ramp(time, peak, end));

        private static float Ramp(float time, float start, float end)
        {
            float t = Math.Max(0f, Math.Min(1f, (time - start) / (end - start)));
            return t * t * (3f - 2f * t);
        }
    }
}
