#ifndef GOLDEN_HEART_RAIN_SEEKER_WAKE_INCLUDED
#define GOLDEN_HEART_RAIN_SEEKER_WAKE_INCLUDED

#ifndef GOLDEN_HEART_SEEKER_RGB
#define GOLDEN_HEART_SEEKER_RGB(rgb) (rgb)
#endif

float4 GoldenHeartRainSeekerWake(float2 uv, float2 flow, float phase)
{
    float age = saturate(uv.x);
    float heat = saturate(flow.x);
    float cool = smoothstep(0.06, 0.79, age);
    float fade = (1.0 - smoothstep(0.21, 1.0, age)) * smoothstep(0.0, 0.28, flow.y);
    float energy = fade * smoothstep(0.03, 0.87, heat);

    // The amber pockets broaden and drift as they cool behind the seeker.
    float eddy = sin(age * 26.0 - phase * 19.0);
    float roll = 0.64 * eddy + 0.36 * sin(age * 54.0 - phase * 27.0 + uv.y * 3.0);
    float width = 0.81 + cool * (0.10 * roll + 0.05 * sin(phase * 54.0 + age * 35.0));
    float offset = cool * (0.14 * eddy + 0.05 * roll);
    float across = abs(uv.y - offset) / width;
    float flame = 1.0 - smoothstep(0.28, 1.0, across);
    float corona = 1.0 - smoothstep(0.47, 1.12, across);
    float hot = (1.0 - smoothstep(0.05, 0.67, across)) * (1.0 - smoothstep(0.04, 0.57, age));

    float3 orange = GOLDEN_HEART_SEEKER_RGB(float3(0.99, 0.47, 0.09));
    float3 honey = GOLDEN_HEART_SEEKER_RGB(float3(1.0, 0.72, 0.20));
    float3 whiteGold = GOLDEN_HEART_SEEKER_RGB(float3(1.0, 0.93, 0.62));
    float alpha = saturate(energy * (flame * (0.74 + 0.10 * roll) + 0.19 * corona + 0.18 * hot));
    float3 color = lerp(orange, honey, (1.0 - cool) * (0.80 + 0.20 * roll));
    float3 light = color * alpha + whiteGold * energy * hot * (0.21 + 0.07 * roll);
    float edge = 1.0 - smoothstep(0.84, 1.0, abs(uv.y));
    return float4(light, alpha) * edge;
}

#endif
