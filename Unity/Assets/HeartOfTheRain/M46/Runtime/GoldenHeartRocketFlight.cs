using System;

namespace GoldenHeart.Match3
{
    internal readonly struct RocketFlightFrame
    {
        public readonly float Travel, BodyAlpha, LengthScale, WidthScale, JetLength, Heat;

        public RocketFlightFrame(float travel, float bodyAlpha, float lengthScale, float widthScale,
            float jetLength, float heat)
        {
            Travel = travel;
            BodyAlpha = bodyAlpha;
            LengthScale = lengthScale;
            WidthScale = widthScale;
            JetLength = jetLength;
            Heat = heat;
        }
    }

    internal enum RocketSparkShape { Dust, Glint, Star }

    internal readonly struct RocketSpark
    {
        public readonly RocketSparkShape Shape;
        public readonly float Along, Across, Size, Alpha, Angle, Warmth;

        public RocketSpark(RocketSparkShape shape, float along, float across, float size,
            float alpha, float angle, float warmth)
        {
            Shape = shape;
            Along = along;
            Across = across;
            Size = size;
            Alpha = alpha;
            Angle = angle;
            Warmth = warmth;
        }
    }

    internal static class GoldenHeartRocketFlight
    {
        public const float DefaultSeconds = .78f;
        public const float LaunchTime = .108f;
        public const float FirstSeparation = .22f;
        public const float AccelerationTime = .092f;
        public const float Speed = 24.5f;
        public const float HitLead = .20f;
        public const float WakeSeconds = .412f;
        public const float TailSeconds = .44f;
        public const float FlareWidth = .64f;
        public const float WakeWidth = .96f;
        public const int SparkCount = 17;

        public static RocketFlightFrame Evaluate(float time, float endDistance, int head)
        {
            float age = time - LaunchTime;
            float exit = TimeAtDistance(endDistance);
            float uncovered = Ramp(age, 0f, .023f);
            float headAlpha = uncovered * (1f - Ramp(time, exit, exit + .037f));
            float travel = Math.Min(TravelAt(time), endDistance + .92f);

            float boost = Ramp(age, 0f, AccelerationTime);
            float flicker = (float)Math.Sin(time * 84f + head * 2.1f);
            float jetLength = .32f + .193f * boost + .056f * flicker;
            float heat = headAlpha * (.89f + .11f * flicker);
            return new RocketFlightFrame(travel, headAlpha, .54f + .065f * boost, .72f + .04f * boost,
                jetLength, heat);
        }

        public static float TravelAt(float time)
        {
            if (time < LaunchTime)
                return 0f;

            float elapsed = time - LaunchTime;
            if (elapsed < AccelerationTime)
                return FirstSeparation + Speed * elapsed * elapsed / (2f * AccelerationTime);

            return FirstSeparation + Speed * (elapsed - .5f * AccelerationTime);
        }

        public static float TimeAtDistance(float distance)
        {
            float fromSplit = Math.Max(0f, distance - FirstSeparation);
            if (fromSplit < .5f * Speed * AccelerationTime)
                return LaunchTime + (float)Math.Sqrt(2f * fromSplit * AccelerationTime / Speed);

            return LaunchTime + fromSplit / Speed + .5f * AccelerationTime;
        }

        public static bool Reached(float time, float signedDistance, float forwardEnd, float backwardEnd)
        {
            float distance = Math.Abs(signedDistance);
            float edge = signedDistance >= 0f ? forwardEnd : backwardEnd;
            return distance > .01f && time >= LaunchTime &&
                   distance <= Math.Min(TravelAt(time) + HitLead, edge);
        }

        public static float Ignition(float time)
            => Ramp(time, .055f, LaunchTime + .011f) * (1f - Ramp(time, LaunchTime + .011f, .238f));

        public static float WakeAge(float time, float distance, float nozzleDepth)
            => time - TimeAtDistance(distance + nozzleDepth);

        public static bool TrySpark(float time, float endDistance, int head, int index, out RocketSpark spark)
        {
            const float first = LaunchTime + .014f, cadence = .025f;
            float exit = TimeAtDistance(endDistance);
            int sequence = (int)Math.Floor((Math.Min(time, exit) - first) / cadence) - index;
            spark = default;
            if (sequence < 0)
                return false;

            int seed = sequence * 97 + head * 1723;
            float variation = Noise(seed + 7);
            float side = Noise(seed + 11) < .5f ? -1f : 1f;
            float born = first + sequence * cadence + .012f * Noise(seed + 23);
            float duration = .16f + .15f * variation;
            float age = (time - born) / duration;
            if (born > exit || age <= 0f || age >= 1f)
                return false;

            RocketSparkShape shape = sequence % 4 == 0 ? RocketSparkShape.Star :
                                     sequence % 2 == 0 ? RocketSparkShape.Dust : RocketSparkShape.Glint;
            float along = Math.Max(0f, TravelAt(born) - .28f) - age * (.08f + .21f * variation);
            float across = side * (.12f + .14f * variation + age * (.14f + .12f * Noise(seed + 19)));
            float size = (shape == RocketSparkShape.Star ? .179f :
                         shape == RocketSparkShape.Glint ? .11f : .073f) * (.85f + .50f * variation);
            float glimmer = .82f + .18f * (float)Math.Sin(age * 11f + variation * 9f);
            float alpha = Ramp(age, 0f, .12f) * (1f - Ramp(age, .35f, 1f)) * glimmer * .93f;
            float angle = 60f * (Noise(seed + 41) - .5f) + side * 49f * age;
            spark = new RocketSpark(shape, along, across, size, alpha, angle, 1f - .74f * age);
            return true;
        }

        private static float Ramp(float value, float start, float end)
        {
            float t = Math.Max(0f, Math.Min(1f, (value - start) / (end - start)));
            return t * t * (3f - 2f * t);
        }

        private static float Noise(int index)
        {
            unchecked
            {
                uint hash = (uint)index * 747796405u + 2891336453u;
                hash = ((hash >> ((int)(hash >> 28) + 4)) ^ hash) * 277803737u;
                return ((hash >> 22) ^ hash) / 4294967295f;
            }
        }
    }
}
