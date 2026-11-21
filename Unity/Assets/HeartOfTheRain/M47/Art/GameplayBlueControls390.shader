Shader "HeartOfTheRain/UI/GameplayBlueControls390"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Mode ("Control Mode", Float) = 0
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
            float _Mode;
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
                float vertical=saturate(i.uv.y);
                // Keep the booster faces yellow and replace their old dark rims with the supplied blue.
                fixed3 face=lerp(fixed3(0.02,0.43,0.76),fixed3(0.27,0.76,0.96),vertical);
                fixed3 borderBlue=fixed3(0.03,0.47,0.77);
                if(_Mode<1.5)
                {
                    float relief=smoothstep(0.56,0.64,light);
                    fixed3 yellow=lerp(fixed3(0.95,0.79,0.46),fixed3(1.0,0.94,0.73),vertical);
                    fixed3 selectedYellow=lerp(fixed3(1.0,0.77,0.28),fixed3(1.0,0.92,0.56),vertical);
                    c.rgb=lerp(borderBlue,lerp(yellow,selectedYellow,saturate(_Mode)),relief);
                    c.rgb=lerp(c.rgb,fixed3(1.0,0.98,0.86),smoothstep(0.94,0.995,light)*relief*0.38);
                }
                else if(_Mode<2.5)
                {
                    c.rgb=borderBlue;
                }
                else if(_Mode<3.5)
                {
                    float body=smoothstep(0.05,0.17,light);
                    float rim=smoothstep(0.27,0.51,light);
                    c.rgb=lerp(fixed3(0.01,0.23,0.46),face,body);
                    c.rgb=lerp(c.rgb,fixed3(0.65,0.91,1.0),rim*0.9);
                }
                else
                {
                    c.rgb=borderBlue;
                }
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
