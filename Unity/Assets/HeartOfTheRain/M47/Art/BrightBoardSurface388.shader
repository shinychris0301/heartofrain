Shader "HeartOfTheRain/Sprites/BrightBoardSurface388"
{
    Properties
    {
        [PerRendererData] _MainTex ("Board Surface", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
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
            fixed4 _Color;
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
                fixed4 c=tex2D(_MainTex,i.uv)*i.color;
                // All authored board surfaces share blue checker and frame
                // tones. Warm metal, soil and transparent cutouts keep theirs.
                float navy=saturate((c.b-c.r-0.025)*10)*saturate((c.g-c.r-0.010)*12);
                float light=dot(c.rgb,float3(0.2126,0.7152,0.0722));
                float shade=saturate((light-0.14)*3.5);
                fixed3 enamel=lerp(fixed3(0.45,0.63,0.68),fixed3(0.83,0.91,0.92),shade);
                c.rgb=lerp(c.rgb,enamel,navy*0.88);
                return c;
            }
            ENDCG
        }
    }
}
