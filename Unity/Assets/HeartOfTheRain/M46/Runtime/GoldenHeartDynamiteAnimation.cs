using System;

namespace GoldenHeart.Match3
{
    internal readonly struct DynamiteFrame
    {
        public readonly float Charge, Fuse, Width, Height, Tilt, BlastAge, Flash;
        public DynamiteFrame(float charge, float fuse, float width, float height, float tilt, float blastAge, float flash)
        {
            Charge = charge;
            Fuse = fuse;
            Width = width;
            Height = height;
            Tilt = tilt;
            BlastAge = blastAge;
            Flash = flash;
        }

        public bool Detonated => BlastAge >= 0f;
    }

    internal readonly struct DynamiteSpark
    {
        public readonly float X, Y, Size, Opacity, Rotation, Heat;
        public readonly bool IsStar;

        public DynamiteSpark(float x, float y, float size, float opacity, float rotation, float heat, bool star)
        {
            X = x;
            Y = y;
            Size = size;
            Opacity = opacity;
            Rotation = rotation;
            Heat = heat;
            IsStar = star;
        }
    }

    internal static class GoldenHeartDynamiteAnimation
    {
        public const float ImpactPhase = .235f;
        public const float BlastWidth = 5.35f;
        public const float BlastFadeAge = .56f;
        public const float ImpactHoldPhase = ImpactPhase + (1f - ImpactPhase) * .34f;
        public const float DeliveryFuseSeconds = .035f;
        public const float DeliveryRingSeconds = .025f;
        public const float DeliveredBlastScale = 1.16f;
        public const float DoubleBlastScale = 1.46f;
        public const float DoubleRingSeconds = .050f;
        public const float DoubleImpactHoldPhase = ImpactPhase + (1f - ImpactPhase) * .48f;
        public const float DoubleRecoilStrength = 1.26f;
        public const int SparkCount = 27;
        private const float RecoilDuration = .188f;

        public static DynamiteFrame Evaluate(float phase)
        {
            float age = (phase - ImpactPhase) / (1f - ImpactPhase);
            float charge = Ramp(phase, .018f, ImpactPhase);
            float squash = Ramp(phase, 0f, .092f) * (1f - Ramp(phase, .092f, .178f));
            float swell = Ramp(phase, .097f, ImpactPhase);
            float tilt = (float)Math.Sin(phase * 91f) * 2.4f * charge;
            float flash = age >= 0f ? 1f - Ramp(age, .028f, .20f) : 0f;
            return new DynamiteFrame(charge, Ramp(phase, .039f, ImpactPhase),
                1f + .081f * squash + .19f * swell, 1f - .10f * squash + .21f * swell, tilt, age, flash);
        }

        public static bool TrySpark(float blastAge, int index, out DynamiteSpark spark)
        {
            float variation = (index * 7 % SparkCount) / (float)SparkCount;
            float born = .012f + .008f * (index % 5);
            bool star = index % 5 == 0;
            float lifetime = .26f + .21f * variation + (star ? .06f : 0f);
            float age = (blastAge - born) / lifetime;
            spark = default;
            if (age <= 0f || age >= 1f)
                return false;

            float direction = index * 2.399963f + .32f;
            float reach = age * (2f - age);
            float radius = .30f + (1.26f + .71f * variation) * reach;
            float x = (float)Math.Cos(direction) * radius;
            float y = (float)Math.Sin(direction) * radius - .76f * age * age;
            float opacity = Ramp(age, 0f, .075f) * (1f - Ramp(age, .41f, 1f));
            float size = (star ? .25f : .090f + .068f * variation) * (1f - .47f * age);
            spark = new DynamiteSpark(x, y, size, opacity * .94f,
                direction * 57.29578f + (72f + 43f * variation) * age, 1f - .79f * age, star);
            return true;
        }

        public static void EvaluateRecoil(float seconds, out float x, out float y)
        {
            x = y = 0f;
            if (seconds < 0f || seconds >= RecoilDuration)
                return;

            float remaining = 1f - seconds / RecoilDuration;
            float decay = remaining * remaining;
            x = .107f * decay * (float)Math.Cos(49f * seconds);
            y = .077f * decay * (float)Math.Sin(29f * seconds);
        }

        private static float Ramp(float value, float start, float end)
        {
            float t = Math.Max(0f, Math.Min(1f, (value - start) / (end - start)));
            return t * t * (3f - 2f * t);
        }
    }
}
