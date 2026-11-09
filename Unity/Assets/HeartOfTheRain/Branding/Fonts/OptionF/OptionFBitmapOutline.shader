Shader "TextMeshPro/HOTR Bitmap Outline" {
Properties {
    _MainTex ("Font Atlas", 2D) = "white" {}
    _FaceColor ("Face", Color) = (1,1,1,1)
    _OutlineColor ("Outline", Color) = (0,0.15,0.16,1)
    _OutlinePixels ("Outline Atlas Pixels", Range(0,8)) = 3
    _ShadowColor ("Shadow", Color) = (0,0.09,0.14,0.6)
    _ShadowX ("Shadow X Atlas Pixels", Range(-8,8)) = 0
    _ShadowY ("Shadow Y Atlas Pixels", Range(-8,8)) = 4
    _Padding ("TMP Glyph Padding", Float) = 0
    _ClipRect ("Clip Rect", Vector) = (-32767,-32767,32767,32767)
    _MaskSoftnessX ("Mask Softness X", Float) = 0
    _MaskSoftnessY ("Mask Softness Y", Float) = 0
    _StencilComp ("Stencil Comparison", Float) = 8
    _Stencil ("Stencil ID", Float) = 0
    _StencilOp ("Stencil Operation", Float) = 0
    _StencilWriteMask ("Stencil Write Mask", Float) = 255
    _StencilReadMask ("Stencil Read Mask", Float) = 255
    _ColorMask ("Color Mask", Float) = 15
}
SubShader {
    Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
    Stencil {
        Ref [_Stencil]
        Comp [_StencilComp]
        Pass [_StencilOp]
        ReadMask [_StencilReadMask]
        WriteMask [_StencilWriteMask]
    }
    Lighting Off Cull Off ZTest [unity_GUIZTestMode] ZWrite Off
    Blend SrcAlpha OneMinusSrcAlpha
    ColorMask [_ColorMask]
    Pass {
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile __ UNITY_UI_CLIP_RECT
        #pragma multi_compile __ UNITY_UI_ALPHACLIP
        #include "UnityCG.cginc"
        struct appdata_t {
            float4 vertex : POSITION;
            fixed4 color : COLOR;
            float2 texcoord0 : TEXCOORD0;
        };
        struct v2f {
            float4 vertex : SV_POSITION;
            fixed4 color : COLOR;
            float2 uv : TEXCOORD0;
            float4 mask : TEXCOORD1;
        };
        sampler2D _MainTex;
        float4 _MainTex_TexelSize;
        fixed4 _FaceColor;
        fixed4 _OutlineColor;
        fixed4 _ShadowColor;
        float _OutlinePixels;
        float _ShadowX;
        float _ShadowY;
        float4 _ClipRect;
        float _MaskSoftnessX;
        float _MaskSoftnessY;
        v2f vert(appdata_t input) {
            v2f output;
            float4 pos=input.vertex;
            pos.xy += (pos.w*0.5)/_ScreenParams.xy;
            output.vertex=UnityPixelSnap(UnityObjectToClipPos(pos));
            output.color=input.color;
            output.uv=input.texcoord0;
            float2 pixelSize=output.vertex.w;
            float4 rect=clamp(_ClipRect,-2e10,2e10);
            output.mask=float4(pos.xy*2-rect.xy-rect.zw,
                0.25/(0.25*half2(_MaskSoftnessX,_MaskSoftnessY)+pixelSize.xy));
            return output;
        }
        fixed4 frag(v2f input) : SV_Target {
            float2 stepUV=_MainTex_TexelSize.xy*_OutlinePixels;
            float a=tex2D(_MainTex,input.uv).a;
            float edge=a;
            edge=max(edge,tex2D(_MainTex,input.uv+float2(stepUV.x,0)).a);
            edge=max(edge,tex2D(_MainTex,input.uv-float2(stepUV.x,0)).a);
            edge=max(edge,tex2D(_MainTex,input.uv+float2(0,stepUV.y)).a);
            edge=max(edge,tex2D(_MainTex,input.uv-float2(0,stepUV.y)).a);
            float2 diagonal=stepUV*0.707107;
            edge=max(edge,tex2D(_MainTex,input.uv+diagonal).a);
            edge=max(edge,tex2D(_MainTex,input.uv-diagonal).a);
            edge=max(edge,tex2D(_MainTex,input.uv+float2(diagonal.x,-diagonal.y)).a);
            edge=max(edge,tex2D(_MainTex,input.uv+float2(-diagonal.x,diagonal.y)).a);
            float shadow=tex2D(_MainTex,input.uv+
                _MainTex_TexelSize.xy*float2(_ShadowX,_ShadowY)).a;
            float faceAlpha=a*_FaceColor.a*input.color.a;
            float outlineAlpha=max(0,edge-a)*_OutlineColor.a*input.color.a;
            float shadowAlpha=shadow*_ShadowColor.a*input.color.a;
            float o=outlineAlpha*(1-faceAlpha);
            float s=shadowAlpha*(1-max(faceAlpha,outlineAlpha));
            float alpha=saturate(faceAlpha+o+s);
            float3 rgb=(input.color.rgb*_FaceColor.rgb*faceAlpha+
                _OutlineColor.rgb*o+_ShadowColor.rgb*s)/max(alpha,0.0001);
            fixed4 color=fixed4(rgb,alpha);
            #if UNITY_UI_CLIP_RECT
                half2 mask=saturate((_ClipRect.zw-_ClipRect.xy-abs(input.mask.xy))*input.mask.zw);
                color*=mask.x*mask.y;
            #endif
            #if UNITY_UI_ALPHACLIP
                clip(color.a-0.001);
            #endif
            return color;
        }
        ENDCG
    }
}
}
