Shader "GoldenHeart/Sun Rocket Exhaust"
{
    Properties
    {
        _RocketTime ("Flight time", Float) = 0
        _Throttle ("Flare intensity", Range(0, 1)) = 1
        _Wake ("Draw wake", Float) = 0
        _TrailLength ("Lane length", Float) = 1
        _NozzleDepth ("Nozzle offset", Float) = 0.26
        _FlightTiming ("Launch, separation, acceleration, speed", Vector) = (0.108, 0.22, 0.092, 24.5)
        _Seed ("Noise seed", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #ifndef UNITY_COLORSPACE_GAMMA
            #define GOLDEN_HEART_FIRE_RGB(rgb) GammaToLinearSpace(rgb)
            #endif
            #include "SunRocketFire.cginc"

            float _RocketTime;
            float _Throttle;
            float _Wake;
            float _TrailLength;
            float _NozzleDepth;
            float4 _FlightTiming;
            float _Seed;

            struct VertexInput
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct FragmentInput
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            FragmentInput vert(VertexInput input)
            {
                FragmentInput output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                return output;
            }

            half4 frag(FragmentInput input) : SV_Target
            {
                if (_Wake > 0.5)
                    return GoldenHeartRocketWake(input.uv, _RocketTime, _TrailLength, _NozzleDepth,
                                                 _FlightTiming, _Seed);

                return GoldenHeartRocketFlare(input.uv, _RocketTime, _Throttle, _Seed);
            }
            ENDCG
        }
    }
}
