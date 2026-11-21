Shader "HeartOfTheRain/UI/BlueSwatch395"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Top ("Top Blue", Color) = (0.055,0.67,0.94,1)
        _Bottom ("Bottom Blue", Color) = (0.015,0.38,0.73,1)
        _IncludeRed ("Recolor Red Paint", Float) = 0
        _GreenFaceToRed ("Recolor Green Face to Red", Float) = 0
        _GreenFaceToBlue ("Recolor Green Face to Blue", Float) = 0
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
            struct appdata { float4 vertex:POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; float2 gradient:TEXCOORD1; };
            struct v2f { float4 vertex:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; float4 worldPosition:TEXCOORD1; float gradientY:TEXCOORD2; };
            sampler2D _MainTex;
            fixed4 _Color,_Top,_Bottom;
            float4 _ClipRect;
            float _IncludeRed,_GreenFaceToRed,_GreenFaceToBlue;
            v2f vert(appdata v)
            {
                v2f o;o.worldPosition=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;o.gradientY=v.gradient.y;o.color=v.color*_Color;return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 original=tex2D(_MainTex,i.uv);
                fixed4 c=original;
                if(_GreenFaceToRed>0.5)
                {
                    // Preserve the gold frame, blue gems and bright reflections.
                    float green=smoothstep(0.025,0.12,original.g-max(original.r,original.b));
                    fixed3 redFace=fixed3(original.g,original.r*0.65+original.g*0.07,original.b*0.6+original.g*0.06);
                    c.rgb=lerp(original.rgb,redFace,green);
                }
                else if(_GreenFaceToBlue>0.5)
                {
                    // Keep the purchase button's shading, reflections and gold frame.
                    float green=smoothstep(0.025,0.12,original.g-max(original.r,original.b));
                    c.rgb=lerp(original.rgb,_Top.rgb*original.g,green);
                }
                else
                {
                    float light=dot(original.rgb,float3(0.2126,0.7152,0.0722));
                    // Preserve warm metal trim and white glints; recolor the painted face.
                    float gold=smoothstep(0.05,0.16,original.r-original.b)*smoothstep(0.025,0.12,original.g-original.b);
                    float white=smoothstep(0.94,0.99,min(original.r,min(original.g,original.b)));
                    float pigment=smoothstep(0.0,0.08,original.b-original.r)*smoothstep(0.0,0.05,original.g-original.r);
                    float red=smoothstep(0.08,0.20,original.r-max(original.g,original.b))*_IncludeRed;
                    fixed3 blue=lerp(_Bottom.rgb,_Top.rgb,saturate(i.gradientY));
                    float relief=0.80+0.24*saturate(light*2.0);
                    c.rgb=lerp(original.rgb,saturate(blue*relief),max(pigment,red)*(1.0-gold)*(1.0-white));
                }
                c*=i.color;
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
