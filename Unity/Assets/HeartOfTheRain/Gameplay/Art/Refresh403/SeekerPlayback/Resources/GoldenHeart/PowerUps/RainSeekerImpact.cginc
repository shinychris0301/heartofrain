#ifndef GOLDEN_HEART_RAIN_SEEKER_IMPACT_INCLUDED
#define GOLDEN_HEART_RAIN_SEEKER_IMPACT_INCLUDED

#ifndef GOLDEN_HEART_IMPACT_RGB
#define GOLDEN_HEART_IMPACT_RGB(rgb) (rgb)
#endif

float4 GoldenHeartRainSeekerContact(float2 uv, float age, float3 tint, float2 arrival)
{
    float2 p = uv * 2.0 - 1.0;
    float radius = length(p);
    float compression = 1.0 - smoothstep(0.0, 0.23, age);
    float2 contact = p - arrival * (0.035 * compression);
    contact += arrival * dot(contact, arrival) * (0.30 * compression);
    float surface = length(contact);

    // The compact contact flash holds briefly so the hit reads over one tile.
    float orbSize = 0.31 + 0.16 * smoothstep(0.0, 0.24, age);
    float pressure = (0.78 + 0.22 * smoothstep(0.0, 0.16, age)) *
                     (1.0 - smoothstep(0.27, 0.59, age));
    float orb = pressure * (1.0 - smoothstep(orbSize * 0.72, orbSize + 0.065, surface));
    float corona = 0.56 * pressure * (1.0 - smoothstep(orbSize * 0.79, orbSize + 0.24, surface));
    float rim = pressure * (1.0 - smoothstep(0.009, 0.072, abs(surface - orbSize * 0.86)));
    float highlight = pressure * (1.0 - smoothstep(0.015, orbSize * 0.63,
                                  length(contact + float2(0.095, -0.11))));

    // As the center clears, the remaining light rolls outward as a broken ring and short rays.
    float bearing = atan2(p.y + 0.0001, p.x);
    float waveAge = smoothstep(0.24, 0.84, age);
    float waveRadius = 0.35 + 0.43 * waveAge + sin(bearing * 8.0 + 0.7) * (0.011 + waveAge * 0.019);
    float release = smoothstep(0.25, 0.48, age) * (1.0 - smoothstep(0.54, 1.0, age));
    float wave = release * (1.0 - smoothstep(0.017, 0.087, abs(radius - waveRadius)));
    float spokes = pow(saturate(0.5 + 0.5 * sin(bearing * 11.0 + sin(bearing * 4.0) * 1.1)), 13.0);
    spokes *= (1.0 - smoothstep(0.026, 0.126, abs(radius - waveRadius - 0.065))) * release;

    float3 gold = GOLDEN_HEART_IMPACT_RGB(float3(1.0, 0.78, 0.21));
    float3 amber = GOLDEN_HEART_IMPACT_RGB(float3(1.0, 0.54, 0.13));
    float3 whiteGold = GOLDEN_HEART_IMPACT_RGB(float3(1.0, 0.975, 0.75));
    float3 materialLight = lerp(gold, tint, 0.21);
    float alpha = saturate(0.87 * orb + 0.24 * corona + 0.55 * wave + 0.25 * spokes);
    float3 light = materialLight * (0.87 * orb + 0.42 * wave) + amber * (0.29 * corona) +
                   whiteGold * (0.63 * highlight + 0.48 * rim + 0.34 * wave + 0.64 * spokes);
    float edge = 1.0 - smoothstep(0.91, 1.0, radius);
    return float4(light, alpha) * edge;
}

#endif
