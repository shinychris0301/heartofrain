Shader "GoldenHeart/Rain Seeker Wake"
{
    Properties
    {
        _Phase ("Flight phase", Range(0, 1)) = 0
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
            #define GOLDEN_HEART_SEEKER_RGB(rgb) GammaToLinearSpace(rgb)
            #endif
            #include "RainSeekerWake.cginc"

            float _Phase;

            struct VertexInput
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                float2 flow : TEXCOORD1;
            };

            struct FragmentInput
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 flow : TEXCOORD1;
            };

            FragmentInput vert(VertexInput input)
            {
                FragmentInput output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                output.flow = input.flow;
                return output;
            }

            half4 frag(FragmentInput input) : SV_Target
            {
                return GoldenHeartRainSeekerWake(input.uv, input.flow, _Phase);
            }
            ENDCG
        }
    }
}
