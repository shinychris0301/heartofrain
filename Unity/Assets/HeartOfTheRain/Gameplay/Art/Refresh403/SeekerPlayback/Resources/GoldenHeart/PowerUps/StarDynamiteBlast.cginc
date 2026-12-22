#ifndef GOLDEN_HEART_STAR_DYNAMITE_BLAST_INCLUDED
#define GOLDEN_HEART_STAR_DYNAMITE_BLAST_INCLUDED

#include "SunRocketFire.cginc"

float4 GoldenHeartDynamiteBurst(float2 uv, float age, float size, float seed)
{
    float2 offset = (uv - 0.5) * size;
    float radius = length(offset);
    if (age < 0.0 || age >= 0.56 || radius >= size * 0.50)
        return float4(0.0, 0.0, 0.0, 0.0);

    float2 direction = offset / max(0.14, radius);
    float expansion = 1.0 - exp2(-32.0 * age);
    float billow = GoldenHeartFireNoise(direction * 3.3 + float2(seed, 12.9));
    float pockets = GoldenHeartFireNoise(direction * 7.2 + float2(2.8, seed));
    float grain = GoldenHeartFireNoise(offset * 9.2 - direction * (age * 6.0) + float2(9.3, seed));

    // The inner edge spreads as the wave travels and cooler sections open first.
    float front = 0.39 + expansion * (2.02 + 0.34 * (billow - 0.5)) +
                  0.14 * (pockets - 0.5) * expansion;
    float waveOffset = radius - front - 0.13 * (grain - 0.5) * expansion;
    float leading = 1.0 - smoothstep(0.026, 0.24, waveOffset);
    float trailing = 1.0 - smoothstep(0.08, lerp(0.24, 0.67, expansion), -waveOffset);
    float cooling = lerp(billow, pockets, 0.57);
    float waveLife = (0.63 + 0.37 * smoothstep(0.0, 0.061, age)) *
                     (1.0 - smoothstep(0.129 + 0.22 * cooling, 0.231 + 0.187 * cooling, age)) *
                     (1.0 - smoothstep(0.282, 0.351, age));
    float wave = leading * trailing * waveLife * (0.69 + 0.31 * grain);
    float crest = wave * (1.0 - smoothstep(0.04, 0.25, abs(waveOffset))) * (0.55 + 0.45 * billow);
    float fringe = waveLife * (1.0 - smoothstep(0.097, 0.36, waveOffset)) *
                   (1.0 - smoothstep(0.20, 0.69, -waveOffset));

    // Each tongue has a capped head and a tail that lifts away from the origin.
    float turn = frac(atan2(offset.y, offset.x + 0.0001) * 0.15915494 + 0.5 + seed * 0.0318);
    float lane = turn * 8.0;
    float sector = floor(lane);
    float within = frac(lane) - 0.5;
    float drift = GoldenHeartFireHash(float2(sector + 5.3, seed));
    float heat = GoldenHeartFireHash(float2(sector + 1.7, seed + 7.1));
    float born = lerp(0.002, 0.040, drift);
    float jetAge = max(0.0, age - born);
    float reach = 1.0 - exp2(-lerp(8.5, 14.8, drift) * jetAge);
    float headRadius = 0.24 + reach * lerp(1.69, 2.36, heat);
    float behind = headRadius - radius;
    float tailLength = lerp(1.06, 1.46, drift) + 0.82 * (1.0 - smoothstep(0.182, 0.39, jetAge));
    float along = saturate(behind / tailLength);
    float curve = (drift - 0.5) * (0.28 + 0.19 * along) + 0.045 * (grain - 0.5) * along;
    float cross = (within - curve) * radius * 0.78539816;
    float jetWidth = lerp(0.22, 0.374, heat) * (0.80 + 0.33 * grain);
    float2 ellipse = float2(behind / lerp(0.29, 0.49, drift), cross / jetWidth);
    float jetLife = smoothstep(0.0, 0.048, jetAge) *
                    (1.0 - smoothstep(0.308 + 0.027 * heat, 0.402 + 0.053 * drift, jetAge)) *
                    (1.0 - smoothstep(0.39, 0.5, abs(within)));
    float head = (1.0 - smoothstep(0.23, 1.11, length(ellipse))) * jetLife;
    float taper = jetWidth * lerp(0.88, 0.33, along);
    float wakeLength = smoothstep(-0.065, 0.17, behind) * (1.0 - smoothstep(0.39, 1.0, along));
    float wake = GoldenHeartFireRibbon(cross, taper, 0.089) * wakeLength * jetLife;
    float jet = max(head, wake * (0.77 + 0.23 * grain));
    float jetGlow = GoldenHeartFireRibbon(cross, taper + 0.074, 0.17) * wakeLength * jetLife;

    float flashLife = 1.0 - smoothstep(0.246, 0.428, age);
    float kernel = (1.0 - smoothstep(0.18, 0.64 + 0.20 * expansion, radius)) * flashLife;
    float lightPool = (1.0 - smoothstep(0.20, 1.16 + 0.29 * expansion, radius)) *
                      (1.0 - smoothstep(0.18, 0.50, age)) * (0.76 + 0.24 * grain);

    float3 amber = GOLDEN_HEART_FIRE_RGB(float3(1.0, 0.66, 0.29));
    float3 gold = GOLDEN_HEART_FIRE_RGB(float3(1.0, 0.87, 0.37));
    float3 whiteGold = GOLDEN_HEART_FIRE_RGB(float3(1.0, 0.994, 0.89));
    float3 light = amber * (0.27 * fringe + 0.28 * lightPool + 0.37 * jetGlow) +
                   gold * (0.84 * wave + 0.98 * jet) +
                   whiteGold * (0.50 * crest + 0.70 * head + 1.26 * kernel + 0.24 * lightPool);
    float opacity = saturate(0.70 * wave + 0.14 * fringe + 0.62 * jet + 0.22 * head +
                             0.15 * jetGlow + 0.86 * kernel + 0.26 * lightPool);
    float edge = 1.0 - smoothstep(size * 0.461, size * 0.50, radius);
    return float4(light, opacity) * edge;
}

#endif
