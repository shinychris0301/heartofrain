Shader "HeartOfTheRain/UI/GameplayBlueChrome389"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _FooterMode ("Footer Mode", Float) = 0
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata { float4 vertex:POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; };
            struct v2f { float4 vertex:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; float4 worldPosition:TEXCOORD1; };
            sampler2D _MainTex;
            fixed4 _Color;
            float4 _ClipRect;
            float _FooterMode;
            v2f vert(appdata v)
            {
                v2f o;
                o.worldPosition=v.vertex;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                o.color=v.color*_Color;
                return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 c=tex2D(_MainTex,i.uv)*i.color;
                float light=dot(c.rgb,float3(0.2126,0.7152,0.0722));
                // The supplied swatch runs from clear sky blue to deeper blue.
                fixed3 blue=lerp(fixed3(0.015,0.38,0.73),fixed3(0.055,0.67,0.94),saturate(i.uv.y));
                float headerShade=0.88+0.18*saturate(light*2.0);
                float footerShade=lerp(0.56,1.08,saturate((light-0.10)*1.25));
                float shade=lerp(headerShade,footerShade,saturate(_FooterMode));
                float navy=saturate((c.b-c.r-0.015)*12)*saturate((c.g-c.r-0.005)*15);
                // Header keeps its warm border; footer recolors its cream tray
                // while retaining the original raised edge and shadow values.
                float mask=lerp(navy*0.98,1.0,saturate(_FooterMode));
                c.rgb=lerp(c.rgb,saturate(blue*shade),mask);
                #ifdef UNITY_UI_CLIP_RECT
                c.a*=UnityGet2DClipping(i.worldPosition.xy,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a-0.001);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
