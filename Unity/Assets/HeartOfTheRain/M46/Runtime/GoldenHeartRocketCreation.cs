using System;

namespace GoldenHeart.Match3
{
    internal readonly struct RocketCreationTile
    {
        public readonly float Travel, AlongScale, AcrossScale, Opacity;

        public RocketCreationTile(float travel, float alongScale, float acrossScale, float opacity)
        {
            Travel = travel;
            AlongScale = alongScale;
            AcrossScale = acrossScale;
            Opacity = opacity;
        }
    }

    internal readonly struct RocketCreationFrame
    {
        public readonly float LineCollapse, Charge, Flash, Ring, RingOpacity;
        public readonly float AlongScale, AcrossScale, Opacity, Tilt;

        public RocketCreationFrame(float lineCollapse, float charge, float flash, float ring, float ringOpacity,
            float alongScale, float acrossScale, float opacity, float tilt)
        {
            LineCollapse = lineCollapse;
            Charge = charge;
            Flash = flash;
            Ring = ring;
            RingOpacity = ringOpacity;
            AlongScale = alongScale;
            AcrossScale = acrossScale;
            Opacity = opacity;
            Tilt = tilt;
        }
    }

    internal static class GoldenHeartRocketCreation
    {
        public const float RevealTime = .20f;
        public const float Duration = .42f;
        public const int SparkCount = 14;

        public static RocketCreationTile EvaluateTile(float time, float distance)
        {
            float pull = Section(time, .033f + .009f * Math.Min(3f, distance), RevealTime - .006f);
            float charge = Pulse(time, 0f, .041f, .113f);
            float collapse = Ramp(time, .073f, RevealTime);
            float travel = pull * pull * (1.62f - .62f * pull) - .044f * charge / Math.Max(1f, distance);
            float size = 1f + .082f * charge - .73f * collapse;
            float stretch = Math.Min(1f, distance) * .16f * Pulse(time, .055f, .115f, .178f);
            float opacity = 1f - Ramp(time, .156f, RevealTime);
            return new RocketCreationTile(travel, size + stretch, size - stretch * .52f, opacity);
        }

        public static RocketCreationFrame Evaluate(float time)
        {
            float age = time - RevealTime;
            float open = Ramp(age, 0f, .069f);
            float settle = Ramp(age, .069f, .143f);
            float recover = Ramp(time, RevealTime + .143f, Duration);
            float size = .43f + .76f * open - .225f * settle + .035f * recover;
            float stretch = .13f * Pulse(age, .004f, .047f, .108f);
            float tilt = -5.7f * Pulse(age, .005f, .055f, .114f) +
                         2.3f * Pulse(age, .113f, .156f, .207f);
            float charge = Pulse(time, .005f, .074f, .193f);
            float flash = Pulse(time, .162f, RevealTime + .016f, .323f);
            float ring = Ramp(time, RevealTime - .013f, .364f);
            float ringOpacity = Pulse(time, RevealTime - .012f, RevealTime + .025f, .378f);
            return new RocketCreationFrame(Ramp(time, .036f, RevealTime), charge, flash, ring, ringOpacity,
                size * (1f + stretch), size * (1f - .62f * stretch), Ramp(age, 0f, .049f), tilt);
        }

        public static bool TrySpark(float time, int index, out RocketSpark spark)
        {
            float variation = (index * 5 % SparkCount) / (float)SparkCount;
            float born = RevealTime - .007f + .008f * (index % 4);
            float life = .141f + .054f * variation;
            float age = (time - born) / life;
            spark = default;
            if (age <= 0f || age >= 1f)
                return false;

            bool star = index % 3 == 0;
            float direction = index * 2.399963f + .17f;
            float remaining = 1f - age;
            float radius = .10f + (.56f + .33f * variation) * (1f - remaining * remaining * remaining);
            float along = (float)Math.Cos(direction) * radius * 1.19f;
            float across = (float)Math.Sin(direction) * radius * .78f;
            float size = (star ? .29f : .127f) * (1f - .42f * age);
            float alpha = Ramp(age, 0f, .144f) * (1f - Ramp(age, .40f, 1f));
            float angle = 27f * index + 54f * age;
            spark = new RocketSpark(star ? RocketSparkShape.Star : RocketSparkShape.Glint,
                along, across, size, alpha * .91f, angle, 1f - .69f * age);
            return true;
        }

        private static float Pulse(float time, float start, float peak, float end)
            => Ramp(time, start, peak) * (1f - Ramp(time, peak, end));

        private static float Ramp(float time, float start, float end)
        {
            float t = Section(time, start, end);
            return t * t * (3f - 2f * t);
        }

        private static float Section(float time, float start, float end)
            => Math.Max(0f, Math.Min(1f, (time - start) / (end - start)));
    }
}
