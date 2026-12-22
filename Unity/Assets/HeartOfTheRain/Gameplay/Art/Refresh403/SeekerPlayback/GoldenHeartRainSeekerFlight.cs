using System;

namespace GoldenHeart.Match3
{
    internal readonly struct RainSeekerPose
    {
        public readonly float X, Y, Width, Height, Bank, Opacity;

        public RainSeekerPose(float x, float y, float width, float height, float bank, float opacity)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
            Bank = bank;
            Opacity = opacity;
        }
    }

    internal readonly struct GoldenHeartRainSeekerFlight
    {
        public const float DefaultSeconds = 1.27f;
        public const float LiftPhase = .064f;
        public const float LaunchBurstPhase = .145f;
        public const float BankPhase = .36f;
        public const float DivePhase = .65f;
        public const float ImpactPhase = .807f;
        public const float ImpactRefillDelay = .115f;
        public const float WakeStartPhase = .539f;
        private const float DriftPhase = .234f;
        private const float WakeSpan = .181f;
        private const float WakeLength = 2.62f;
        private const float BankEntrySpeed = .26f;
        private const float DiveEntrySpeed = .28f;

        private readonly float targetX, targetY;
        private readonly float liftX, liftY, driftX, driftY, firstX, firstY, secondX, secondY;
        private readonly float gateX, gateY, diveX, diveY;
        private readonly float direction;

        public GoldenHeartRainSeekerFlight(float x, float y, int splitSide = 0, bool verticalSplit = false)
        {
            targetX = x;
            targetY = y;
            direction = splitSide == 0 || verticalSplit ? (x < -.05f ? -1f : 1f) : -splitSide;
            liftX = verticalSplit ? .31f * direction : splitSide == 0 ? -.22f * direction : .79f * splitSide;
            liftY = verticalSplit ? .52f + .62f * splitSide : splitSide == 0 ? .63f : .67f;

            float dx = x - liftX;
            float dy = y - liftY;
            float distance = (float)Math.Sqrt(dx * dx + dy * dy);
            float horizontal = dx / Math.Max(.001f, distance);
            float vertical = dy / Math.Max(.001f, distance);

            // Favor the dominant travel axis near contact, after the bank has covered the crosswise offset.
            float approachX = horizontal * (.22f + .78f * horizontal * horizontal);
            float approachY = vertical * (.22f + .78f * vertical * vertical);
            float approachLength = Math.Max(.001f, (float)Math.Sqrt(approachX * approachX + approachY * approachY));
            float diveLength = .46f * distance;
            diveX = diveLength * approachX / approachLength;
            diveY = diveLength * approachY / approachLength;
            gateX = x - diveX;
            gateY = y - diveY;

            float reach = Math.Min(1.18f, .29f * distance);
            float sideX = -vertical;
            float sideY = horizontal;
            if (sideY < 0f)
            {
                sideX = -sideX;
                sideY = -sideY;
            }

            float sweepX = .21f * (gateX - liftX) + sideX * reach;
            float sweepY = .21f * (gateY - liftY) + sideY * reach + Math.Min(.18f, .13f * distance);
            const float carry = 3f * BankEntrySpeed * (BankPhase - DriftPhase) / (DivePhase - BankPhase);
            driftX = sweepX * carry;
            driftY = sweepY * carry;
            firstX = liftX + driftX + sweepX;
            firstY = liftY + driftY + sweepY;

            // The last Bézier handle gives the bank the same velocity as the first instant of the dive.
            const float handle = DiveEntrySpeed * (DivePhase - BankPhase) /
                (3f * (2f - BankEntrySpeed) * (ImpactPhase - DivePhase));
            secondX = gateX - diveX * handle;
            secondY = gateY - diveY * handle;
        }

        public void PositionAt(float phase, out float x, out float y)
        {
            if (phase < BankPhase)
            {
                float rise = Smooth(phase, LiftPhase, .257f);
                float hover = Smooth(phase, .231f, .285f) * (1f - Smooth(phase, .285f, BankPhase));
                float step = Clamp((phase - DriftPhase) / (BankPhase - DriftPhase));
                float glide = step * step * (2f - step);
                x = liftX * rise - .112f * direction * (float)Math.Sin(Math.PI * rise) + driftX * glide;
                y = liftY * rise + .109f * (float)Math.Sin(Math.PI * rise) + .068f * hover + driftY * glide;
                return;
            }

            if (phase >= DivePhase)
            {
                float dive = Clamp((phase - DivePhase) / (ImpactPhase - DivePhase));
                float drive = dive * (DiveEntrySpeed + (1f - DiveEntrySpeed) * dive * (.44f + .56f * dive));
                x = targetX - diveX * (1f - drive);
                y = targetY - diveY * (1f - drive);
                return;
            }

            float age = (phase - BankPhase) / (DivePhase - BankPhase);
            float travel = age * (BankEntrySpeed + (1f - BankEntrySpeed) * age);
            float remaining = 1f - travel;
            float a = remaining * remaining * remaining;
            float b = 3f * remaining * remaining * travel;
            float c = 3f * remaining * travel * travel;
            float d = travel * travel * travel;
            x = a * (liftX + driftX) + b * firstX + c * secondX + d * gateX;
            y = a * (liftY + driftY) + b * firstY + c * secondY + d * gateY;
        }

        public void DirectionAt(float phase, out float x, out float y)
        {
            PositionAt(phase - .007f, out float x0, out float y0);
            PositionAt(phase + .007f, out float x1, out float y1);
            x = x1 - x0;
            y = y1 - y0;
            float magnitude = (float)Math.Sqrt(x * x + y * y);
            if (magnitude > .0001f)
            {
                x /= magnitude;
                y /= magnitude;
            }
            else
            {
                x = 0f;
                y = -1f;
            }
        }

        public bool TryWakeRange(float phase, out float start, out float end)
        {
            start = Math.Max(WakeStartPhase, phase - WakeSpan);
            end = Math.Min(phase, ImpactPhase);
            if (end - start < .003f || phase >= ImpactPhase + .068f)
                return false;

            float length = WakeLength * (1f - .78f * Smooth(phase, ImpactPhase, ImpactPhase + .059f));
            PositionAt(end, out float headX, out float headY);
            PositionAt(start, out float tailX, out float tailY);
            float dx = headX - tailX;
            float dy = headY - tailY;
            if (dx * dx + dy * dy <= length * length)
                return true;

            // Very long strikes keep a short exhaust plume over the board.
            float lo = start, hi = end;
            for (int i = 0; i < 9; i++)
            {
                float middle = .5f * (lo + hi);
                PositionAt(middle, out tailX, out tailY);
                dx = headX - tailX;
                dy = headY - tailY;
                if (dx * dx + dy * dy > length * length)
                    lo = middle;
                else
                    hi = middle;
            }
            start = hi;
            return true;
        }

        public RainSeekerWakeSection WakeSection(float phase, float start, float end, float along)
        {
            float sample = start + (end - start) * along;
            PositionAt(sample, out float x, out float y);
            DirectionAt(sample, out float dx, out float dy);
            float age = Clamp((phase - sample) / WakeSpan);
            float heat = Smooth(sample, WakeStartPhase, DivePhase + .06f);
            float expansion = .79f + .34f * Smooth(age, .09f, .62f);
            float taper = .42f + .58f * Smooth(along, 0f, .32f);
            float cooling = Smooth(phase, ImpactPhase, ImpactPhase + .085f) * Smooth(along, .72f, 1f);
            float width = (.18f + .46f * heat) * expansion * taper * (1f - .46f * cooling);
            float extinguish = 1f - Smooth(phase, ImpactPhase, ImpactPhase + .065f);
            return new RainSeekerWakeSection(x - dx * .09f, y - dy * .09f, -dy * width, dx * width,
                age, heat * extinguish * (1f - .67f * cooling));
        }

        public RainSeekerPose Evaluate(float phase)
        {
            PositionAt(phase, out float x, out float y);
            PositionAt(phase - .012f, out float beforeX, out float beforeY);
            PositionAt(phase + .012f, out float afterX, out float afterY);
            float prime = Smooth(phase, 0f, .052f) * (1f - Smooth(phase, .063f, .155f));
            float flight = Smooth(phase, LiftPhase, .218f) * (1f - Smooth(phase, ImpactPhase + .009f, ImpactPhase + .043f));
            float dash = Smooth(phase, DivePhase, ImpactPhase - .034f);
            float turn = (float)Math.Atan2(beforeX - afterX, Math.Max(.020f, Math.Abs(afterY - beforeY))) * 57.29578f;
            float bank = Math.Max(-36f, Math.Min(36f, turn * .77f)) * flight * (1f - .23f * dash);
            float flyScale = 1f + .20f * flight;

            float compress = Smooth(phase, ImpactPhase - .006f, ImpactPhase + .023f) *
                             (1f - Smooth(phase, ImpactPhase + .024f, ImpactPhase + .056f));
            float opacity = 1f - Smooth(phase, ImpactPhase, ImpactPhase + .039f);
            return new RainSeekerPose(x, y, flyScale * (1f + .062f * prime - .096f * dash + .21f * compress),
                flyScale * (1f - .082f * prime + .105f * dash - .32f * compress), bank, opacity);
        }

        public static RainSeekerWingStroke WingAt(float phase, float bank, int side, float fold = 0f)
        {
            float effort = Smooth(phase, .038f, .138f) * (1f - Smooth(phase, .766f, ImpactPhase));
            float roll = side * bank / 36f;
            double cycle = (phase - .039f) * (5.8f + 4.25f * phase) + side * .027f + .042f * roll;
            double angle = cycle * (2.0 * Math.PI);
            float stroke = (float)Math.Sin(angle);
            float speed = (float)Math.Cos(angle);
            float tuck = Smooth(phase, DivePhase + .055f, ImpactPhase - .006f) *
                         (1f - Smooth(phase, ImpactPhase + .008f, ImpactPhase + .047f));
            float swing = side * ((4f + 38f * stroke + 6f * roll) * effort * (1f - .73f * tuck) - 31f * tuck) *
                          ((float)Math.PI / 180f);
            float span = 1f + effort * (.18f - .57f * Math.Abs(speed) - .08f * Math.Max(0f, roll));
            float blur = effort * (.16f * Math.Abs(speed) + .38f * Math.Max(0f, -speed)) * (1f - .80f * tuck);
            swing += (side * .18f - swing) * fold;
            span *= (1f - .32f * tuck) * (1f - .38f * fold);
            return new RainSeekerWingStroke((float)Math.Cos(swing), (float)Math.Sin(swing), span, blur * (1f - fold));
        }

        private static float Clamp(float x) => Math.Max(0f, Math.Min(1f, x));

        private static float Smooth(float value, float start, float end)
        {
            float t = Clamp((value - start) / (end - start));
            return t * t * (3f - 2f * t);
        }
    }

    internal readonly struct RainSeekerWakeSection
    {
        public readonly float X, Y, EdgeX, EdgeY, Age, Heat;

        public RainSeekerWakeSection(float x, float y, float edgeX, float edgeY, float age, float heat)
        {
            X = x;
            Y = y;
            EdgeX = edgeX;
            EdgeY = edgeY;
            Age = age;
            Heat = heat;
        }
    }

    internal readonly struct RainSeekerWingStroke
    {
        public readonly float Cos, Sin, Span, Blur;

        public RainSeekerWingStroke(float cos, float sin, float span, float blur)
        {
            Cos = cos;
            Sin = sin;
            Span = span;
            Blur = blur;
        }
    }
}
