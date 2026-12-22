Shader "GoldenHeart/Rain Seeker Impact"
{
    Properties
    {
        _Age ("Impact age", Range(0, 1)) = 0
        _HitTint ("Target tint", Color) = (1, .78, .24, 1)
        _Arrival ("Incoming direction", Vector) = (0, -1, 0, 0)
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
            #define GOLDEN_HEART_IMPACT_RGB(rgb) GammaToLinearSpace(rgb)
            #endif
            #include "RainSeekerImpact.cginc"

            float _Age;
            float4 _HitTint;
            float4 _Arrival;

            struct VertexInput
            {
                float4 vertex : POSITION;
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
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                return output;
            }

            half4 frag(FragmentInput input) : SV_Target
            {
                return GoldenHeartRainSeekerContact(input.uv, _Age, _HitTint.rgb, _Arrival.xy);
            }
            ENDCG
        }
    }
}
