#ifndef GOLDEN_HEART_SUN_ROCKET_FIRE_INCLUDED
#define GOLDEN_HEART_SUN_ROCKET_FIRE_INCLUDED

#ifndef GOLDEN_HEART_FIRE_RGB
#define GOLDEN_HEART_FIRE_RGB(rgb) (rgb)
#endif

float GoldenHeartFireHash(float2 coordinates)
{
    float3 value = frac(float3(coordinates.x, coordinates.y, coordinates.x) * 0.1031);
    value += dot(value, value.yzx + 33.33);
    return frac((value.x + value.y) * value.z);
}

float GoldenHeartFireNoise(float2 coordinates)
{
    float2 cell = floor(coordinates);
    float2 offset = frac(coordinates);
    float2 weight = offset * offset * (3.0 - 2.0 * offset);
    float lower = lerp(GoldenHeartFireHash(cell),
                       GoldenHeartFireHash(cell + float2(1.0, 0.0)), weight.x);
    float upper = lerp(GoldenHeartFireHash(cell + float2(0.0, 1.0)),
                       GoldenHeartFireHash(cell + float2(1.0, 1.0)), weight.x);
    return lerp(lower, upper, weight.y);
}

float GoldenHeartFireRibbon(float offset, float radius, float feather)
{
    return 1.0 - smoothstep(max(0.0, radius - feather), radius + feather, abs(offset));
}

float4 GoldenHeartRocketFlare(float2 uv, float time, float heat, float seed)
{
    float edge = GoldenHeartFireNoise(float2(uv.x * 4.3 - time * 26.0, seed + uv.y * 3.5));
    float expansion = smoothstep(0.02, 0.32, uv.x);
    float taper = 1.0 - smoothstep(0.29, 0.98, uv.x);
    float tail = (1.0 - smoothstep(0.68, 0.96, uv.x + 0.10 * (edge - 0.5))) *
                 (1.0 - smoothstep(0.91, 1.0, uv.x));
    float offset = uv.y * 2.0 - 1.0 - expansion * (0.14 * (edge - 0.5));
    float radius = lerp(0.38, 0.61, expansion) * (0.32 + 0.68 * taper) * (0.88 + 0.22 * edge);
    float gold = GoldenHeartFireRibbon(offset, radius, 0.16) * tail;
    float core = GoldenHeartFireRibbon(offset, radius * 0.49, 0.12) * taper;
    float glow = GoldenHeartFireRibbon(offset, radius + 0.20, 0.25) * tail;
    float opacity = saturate(0.71 * gold + 0.31 * core + 0.10 * glow);
    float3 light = GOLDEN_HEART_FIRE_RGB(float3(1.0, 0.74, 0.23)) * (0.84 * gold + 0.24 * glow) +
                   GOLDEN_HEART_FIRE_RGB(float3(1.0, 0.995, 0.84)) * (0.66 * core);
    return float4(light, opacity) * heat * (1.0 - smoothstep(0.82, 1.0, abs(2.0 * uv.y - 1.0)));
}

// Each sample measures its age from the instant the nozzle passed this point on the lane.
float GoldenHeartRocketArrival(float distance, float4 flight)
{
    float fromSplit = max(0.0, distance - flight.y);
    float accelerationDistance = 0.5 * flight.w * flight.z;
    return flight.x + (fromSplit < accelerationDistance
        ? sqrt(2.0 * fromSplit * flight.z / flight.w)
        : fromSplit / flight.w + 0.5 * flight.z);
}

float4 GoldenHeartRocketWake(float2 uv, float time, float length, float nozzleDepth,
                            float4 flight, float seed)
{
    float distance = uv.x * length;
    float age = time - GoldenHeartRocketArrival(distance + nozzleDepth, flight);
    if (age <= 0.0 || age >= 0.412)
        return float4(0.0, 0.0, 0.0, 0.0);

    float largePockets = GoldenHeartFireNoise(float2(distance * 2.75, seed + 7.8));
    float ripples = GoldenHeartFireNoise(float2(distance * 7.25 - age * 14.0, uv.y * 6.2 + seed));
    float across = uv.y * 2.0 - 1.0;
    float offset = across - 0.29 * (largePockets - 0.5) - 0.20 * (ripples - 0.5);
    float freshness = 1.0 - smoothstep(0.069, 0.235, age);
    float fade = smoothstep(0.0, 0.014, age) *
                 (1.0 - smoothstep(0.15, lerp(0.31, 0.409, largePockets), age));
    float radius = lerp(0.23, 0.44, largePockets) + 0.086 * (1.0 - freshness);
    float cloud = GoldenHeartFireRibbon(offset, radius, 0.228);
    float haze = GoldenHeartFireRibbon(offset, radius + 0.22, 0.29);
    float pin = GoldenHeartFireRibbon(offset, radius * 0.53, 0.16);
    float patches = smoothstep(0.12, 0.86, 0.60 * largePockets + 0.40 * ripples);

    float gold = cloud * fade * (0.44 + 0.49 * freshness) *
                 lerp(0.44 + 0.56 * patches, 0.83 + 0.17 * patches, freshness);
    float core = pin * fade * freshness * (0.31 + 0.42 * patches);
    float glow = haze * fade * (0.086 + 0.18 * patches);
    float3 cooling = lerp(float3(1.0, 0.59, 0.24), float3(1.0, 0.87, 0.44), freshness);
    float3 light = GOLDEN_HEART_FIRE_RGB(cooling) * (gold + glow) +
                   GOLDEN_HEART_FIRE_RGB(float3(1.0, 0.995, 0.83)) * core;
    float opacity = saturate(gold + core * 0.80 + glow * 0.39);
    float edge = (1.0 - smoothstep(0.84, 1.0, abs(across))) * (1.0 - smoothstep(0.94, 1.0, uv.x));
    return float4(light, opacity) * edge;
}
#endif
