Shader "GoldenHeart/Rain Seeker Rig"
{
    Properties
    {
        _MainTex ("Sprite", 2D) = "white" {}
        _AlphaTex ("Alpha", 2D) = "white" {}
        _SplitAlpha ("Use separate alpha", Float) = 0
        _Tint ("Sprite tint", Color) = (1,1,1,1)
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
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _AlphaTex;
            float _SplitAlpha;
            fixed4 _Tint;

            struct VertexInput
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct FragmentInput
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed2 echo : TEXCOORD1;
            };

            FragmentInput vert(VertexInput input)
            {
                FragmentInput output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                output.echo = input.color.ra;
                return output;
            }

            fixed4 frag(FragmentInput input) : SV_Target
            {
                fixed4 texel = tex2D(_MainTex, input.uv);
                if (_SplitAlpha > .5)
                    texel.a = tex2D(_AlphaTex, input.uv).r;

                fixed3 gold = fixed3(1.0, .76, .32);
                #ifndef UNITY_COLORSPACE_GAMMA
                gold = GammaToLinearSpace(gold);
                #endif
                fixed alpha = texel.a * input.echo.y * _Tint.a;
                fixed3 color = lerp(texel.rgb, gold, input.echo.x * .84) * _Tint.rgb;
                return fixed4(color * alpha, alpha);
            }
            ENDCG
        }
    }
}
