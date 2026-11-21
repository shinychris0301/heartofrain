Shader "HeartOfTheRain/Sprites/GameplayBackdropSoftBlur399"
{
    Properties
    {
        [PerRendererData] _MainTex ("Gameplay Background", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Radius ("Soft Blur Radius (source pixels)", Range(0,4)) = 2.25
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off Lighting Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
            struct v2f { float4 vertex:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            float _Radius;
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.color=v.color*_Color;
                o.uv=v.uv;
                return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                float2 d=_MainTex_TexelSize.xy*_Radius;
                // A normalized 3x3 Gaussian softens this sprite only. The
                // background is a standalone clamp-wrapped texture, not an atlas.
                fixed4 c=tex2D(_MainTex,i.uv)*0.25;
                c+=(tex2D(_MainTex,saturate(i.uv+float2(d.x,0)))
                   +tex2D(_MainTex,saturate(i.uv-float2(d.x,0)))
                   +tex2D(_MainTex,saturate(i.uv+float2(0,d.y)))
                   +tex2D(_MainTex,saturate(i.uv-float2(0,d.y))))*0.125;
                c+=(tex2D(_MainTex,saturate(i.uv+d))
                   +tex2D(_MainTex,saturate(i.uv-d))
                   +tex2D(_MainTex,saturate(i.uv+float2(d.x,-d.y)))
                   +tex2D(_MainTex,saturate(i.uv+float2(-d.x,d.y))))*0.0625;
                return c*i.color;
            }
            ENDCG
        }
    }
}
