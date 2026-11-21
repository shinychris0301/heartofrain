Shader "HeartOfTheRain/UI/GameplayRaisedControls393"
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
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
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
            float roundedBox(float2 p,float2 centre,float2 halfSize,float radius)
            {
                float2 q=abs(p-centre)-halfSize+radius;
                return length(max(q,0.0))+min(max(q.x,q.y),0.0)-radius;
            }
            float coverage(float d)
            {
                float edge=max(fwidth(d)*0.75,0.0005);
                return 1.0-smoothstep(-edge,edge,d);
            }
            void layer(inout float4 result,float3 rgb,float alpha)
            {
                float a=alpha+result.a*(1.0-alpha);
                result.rgb=(rgb*alpha+result.rgb*result.a*(1.0-alpha))/max(a,0.00001);
                result.a=a;
            }
            fixed4 frag(v2f i):SV_Target
            {
                float2 p=i.uv;
                float4 c=0;
                // The rim and count badge share one approved blue; relief belongs to the yellow face.
                float3 blue=float3(0.03,0.47,0.77);
                if(_Mode<1.5)
                {
                    float shadow=roundedBox(p,float2(0.5,0.477),float2(0.474,0.445),0.16);
                    layer(c,float3(0.035,0.17,0.26),(1.0-smoothstep(-0.006,0.017,shadow))*0.22);
                    layer(c,blue,coverage(roundedBox(p,float2(0.5,0.494),float2(0.465,0.442),0.16)));
                    layer(c,blue,coverage(roundedBox(p,float2(0.5,0.529),float2(0.465,0.442),0.16)));
                    float bevel=coverage(roundedBox(p,float2(0.5,0.543),float2(0.431,0.402),0.132));
                    float3 bevelColor=lerp(float3(0.76,0.47,0.11),float3(1.0,0.97,0.68),saturate((p.y-0.14)/0.79));
                    layer(c,bevelColor,bevel);
                    float inset=roundedBox(p,float2(0.5,0.545),float2(0.405,0.374),0.112);
                    float3 yellow=lerp(float3(1.0,0.76,0.27),float3(1.0,0.94,0.58),saturate((p.y-0.17)/0.75));
                    yellow=lerp(yellow,float3(1.0,0.85,0.22),saturate(_Mode)*0.38);
                    layer(c,yellow,coverage(inset));
                    // A short, soft upper reflection makes the face read as a raised game button.
                    float reflection=(1.0-smoothstep(0.0,0.015,abs(inset+0.014)))*smoothstep(0.69,0.88,p.y);
                    reflection*=1.0-smoothstep(0.48,0.83,p.x);
                    layer(c,float3(1.0,0.995,0.84),reflection*0.65);
                }
                else if(_Mode>4.5)
                {
                    // Selected jade enamel catches more light while preserving the painted silhouette.
                    c=tex2D(_MainTex,p);
                    if(_Mode>5.5)
                    {
                        float light=dot(c.rgb,float3(0.2126,0.7152,0.0722));
                        c.rgb=saturate((light+(c.rgb-light)*1.11)*1.17);
                    }
                }
                else if(_Mode>3.5)
                {
                    float radius=length(p-float2(0.5,0.5));
                    layer(c,float3(0.95,0.67,0.50),coverage(radius-0.485));
                    float light=smoothstep(0.20,0.93,p.y);
                    float3 face=lerp(float3(0.525,0.114,0.18),float3(0.71,0.217,0.285),light);
                    layer(c,face,coverage(radius-0.451));
                }
                else
                {
                    // Settings keeps the existing circular artwork and blue finish.
                    c=tex2D(_MainTex,p);
                    float light=dot(c.rgb,float3(0.2126,0.7152,0.0722));
                    float3 face=lerp(float3(0.02,0.43,0.76),float3(0.27,0.76,0.96),p.y);
                    c.rgb=lerp(float3(0.01,0.23,0.46),face,smoothstep(0.05,0.17,light));
                    c.rgb=lerp(c.rgb,float3(0.65,0.91,1.0),smoothstep(0.27,0.51,light)*0.9);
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
