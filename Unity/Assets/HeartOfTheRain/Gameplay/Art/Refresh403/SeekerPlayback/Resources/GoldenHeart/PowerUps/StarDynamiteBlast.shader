Shader "GoldenHeart/Star Dynamite Blast"
{
    Properties
    {
        _BlastAge ("Blast progress", Range(0, 1)) = 0
        _BlastWidth ("Effect width", Float) = 5.35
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
            #include "StarDynamiteBlast.cginc"

            float _BlastAge, _BlastWidth, _Seed;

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
                return GoldenHeartDynamiteBurst(input.uv, _BlastAge, _BlastWidth, _Seed);
            }
            ENDCG
        }
    }
}
