Shader "GoldenHeart/Rainbow Swirl Beams"
{
    Properties
    {
        _Phase ("Activation progress", Range(0, 1)) = 0
        _WidthScale ("Beam width scale", Range(0.5, 1)) = 1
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
            #define GOLDEN_HEART_RAINBOW_RGB(rgb) GammaToLinearSpace(rgb)
            #endif
            #include "RainbowSwirlBeam.cginc"

            float _Phase;
            float _WidthScale;

            struct VertexInput
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                float4 schedule : TEXCOORD1;
                float4 tint : COLOR;
            };

            struct FragmentInput
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 schedule : TEXCOORD1;
                float3 tint : TEXCOORD2;
            };

            FragmentInput vert(VertexInput input)
            {
                FragmentInput output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                output.schedule = input.schedule;
                output.tint = input.tint.rgb;
                return output;
            }

            half4 frag(FragmentInput input) : SV_Target
            {
                return GoldenHeartRainbowBeam(input.uv, input.schedule, input.tint, _Phase, _WidthScale);
            }
            ENDCG
        }
    }
}
