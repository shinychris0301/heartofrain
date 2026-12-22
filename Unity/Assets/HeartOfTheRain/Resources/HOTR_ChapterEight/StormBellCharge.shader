Shader "HeartOfTheRain/StormBellCharge"
{
    Properties
    {
        [PerRendererData] _MainTex ("Bell", 2D) = "white" {}
        [PerRendererData] _Glow ("Charge height", Range(0,1)) = 0
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment StormBellFrag
            #pragma multi_compile_instancing
            #include "UnitySprites.cginc"
            float _Glow;
            fixed4 StormBellFrag(v2f input) : SV_Target
            {
                fixed4 metal = SampleSpriteTexture(input.texcoord);
                half height = input.texcoord.y;
                half fill = 1.0 - smoothstep(_Glow - .025, _Glow + .025, height);
                half lit = dot(metal.rgb, half3(.30, .58, .12));
                half3 amber = lerp(half3(.81, .22, .025), half3(1, .88, .37), lit);
                half rim = 1.0 - smoothstep(.003, .026, abs(height - _Glow));
                metal.rgb = lerp(metal.rgb, amber, fill * .92);
                metal.rgb = lerp(metal.rgb, half3(1, .91, .55), rim * .73);
                metal *= input.color;
                metal.rgb *= metal.a;
                return metal;
            }
            ENDCG
        }
    }
}
