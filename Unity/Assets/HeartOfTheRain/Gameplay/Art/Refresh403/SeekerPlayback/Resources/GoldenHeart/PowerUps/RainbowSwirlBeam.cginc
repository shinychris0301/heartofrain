#ifndef GOLDEN_HEART_RAINBOW_BEAM_INCLUDED
#define GOLDEN_HEART_RAINBOW_BEAM_INCLUDED

#ifndef GOLDEN_HEART_RAINBOW_RGB
#define GOLDEN_HEART_RAINBOW_RGB(rgb) (rgb)
#endif

float4 GoldenHeartRainbowBeam(float2 uv, float4 schedule, float3 tint, float phase, float widthScale)
{
    float length = schedule.x;
    float launch = schedule.y;
    float contact = schedule.z;
    if (phase <= launch || phase >= contact + 0.12 || length <= 0.025)
        return float4(0.0, 0.0, 0.0, 0.0);

    float distance = uv.x;
    float travel = saturate((phase - launch) / (contact - launch));
    float front = length * travel * (1.34 - 0.34 * travel);
    float ahead = distance - front;
    float along = saturate(distance / length);
    // Invert the head's easing to cool the wake relative to its local passage.
    float reached = (2.0 * along) / (1.34 + sqrt(1.7956 - 1.36 * along));
    float localAge = phase - lerp(launch, contact, reached);
    float seed = schedule.w;
    float grain = 0.5 + 0.5 * sin(6.5 * distance - 71.0 * phase + seed);
    float drift = sin(5.7 * distance - 40.0 * phase + seed) * (0.016 + 0.010 * grain) *
                  sin(3.14159 * along);
    float across = uv.y / widthScale - drift * step(0.999, widthScale);
    float onset = smoothstep(launch, launch + 0.025, phase);
    float wake = onset * (1.0 - smoothstep(0.089, 0.191, localAge)) *
                 (1.0 - smoothstep(0.024, 0.12, phase - contact)) *
                 (1.0 - smoothstep(-0.006, 0.091, ahead));
    float sharpness = 1.0 - smoothstep(0.051, 0.16, localAge);
    float coreWidth = lerp(0.056, 0.107, sharpness) * (0.89 + 0.20 * grain);
    float rimWidth = lerp(0.145, 0.282, sharpness);
    float core = (1.0 - smoothstep(coreWidth * 0.29, coreWidth, abs(across))) * wake;
    float aura = (1.0 - smoothstep(rimWidth * 0.23, rimWidth, abs(across))) * wake;

    float2 headOffset = float2(ahead / 0.244, across / 0.186);
    float head = (1.0 - smoothstep(0.09, 1.0, dot(headOffset, headOffset))) * onset *
                 (1.0 - smoothstep(0.012, 0.051, phase - contact));
    float3 fringe = GOLDEN_HEART_RAINBOW_RGB(lerp(float3(1.0, 0.81, 0.48), tint, 0.70));
    float3 whiteGold = GOLDEN_HEART_RAINBOW_RGB(lerp(float3(1.0, 0.992, 0.90), tint, 0.10));
    float3 light = fringe * (0.99 * aura + 0.47 * head) + whiteGold * (1.12 * core + 0.99 * head);
    float opacity = saturate(0.61 * aura + 0.75 * core + 0.76 * head);
    float tipFade = 1.0 - smoothstep(length + 0.098, length + 0.24, distance);
    return float4(light, opacity) * tipFade;
}

#endif
