Shader "HeartOfTheRain/UI/EnamelControl"
{
    Properties
    {
        [PerRendererData] _MainTex ("Button Face", 2D) = "white" {}
        [NoScaleOffset] _FaceTex ("Enamel Without Emblem", 2D) = "black" {}
        _UseGearFrame ("Use Settings Gear Frame", Float) = 0
        _Shade ("Enamel Shadow", Color) = (.05,.26,.21,1)
        _Face ("Enamel Midtone", Color) = (.09,.39,.29,1)
        _Highlight ("Enamel Highlight", Color) = (.27,.60,.48,1)
        _CloseMark ("Draw Close Mark", Float) = 0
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
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct Vertex { float4 position:POSITION; fixed4 tint:COLOR; float2 uv:TEXCOORD0; };
            struct Fragment { float4 position:SV_POSITION; fixed4 tint:COLOR; float2 uv:TEXCOORD0; float2 local:TEXCOORD1; };
            sampler2D _MainTex;
            sampler2D _FaceTex;
            fixed4 _Shade, _Face, _Highlight;
            float4 _ClipRect;
            float _CloseMark, _UseGearFrame;

            Fragment vert(Vertex input)
            {
                Fragment output;
                output.position = UnityObjectToClipPos(input.position);
                output.tint = input.tint;
                output.uv = input.uv;
                output.local = input.position.xy;
                return output;
            }

            // Fold both strokes onto a single 45-degree segment with rounded caps.
            float CloseDistance(float2 offset)
            {
                float2 folded = abs(offset);
                float along = min(dot(folded, float2(.707107, .707107)), .215);
                return length(folded - along * .707107);
            }

            void DrawCloseRim(inout fixed4 paint, float2 uv)
            {
                const float outer = .475;
                const float inner = .384;
                float2 offset = uv - .5;
                float radius = length(offset);
                // Smooth both edges over one screen pixel as the modal scales.
                float feather = max(.0001, .5 * fwidth(radius));
                float rim = smoothstep(inner - feather, inner + feather, radius);
                float facingLight = saturate(.5 + .5 * dot(offset, float2(-.7071, .7071)) / outer);
                fixed3 brass = lerp(fixed3(.67, .42, .13), fixed3(.90, .64, .25), facingLight);
                float across = saturate((outer - radius) / (outer - inner));
                float bevel = smoothstep(.05, .40, across) * (1 - smoothstep(.55, 1, across));
                fixed3 gold = lerp(brass, fixed3(1, .84, .48), bevel * (.60 + .35 * facingLight));
                paint.rgb = lerp(paint.rgb, gold, rim);
                paint.a = 1 - smoothstep(outer - feather, outer + feather, radius);
            }

            fixed3 Pigment(fixed3 sampleColor)
            {
                #ifndef UNITY_COLORSPACE_GAMMA
                return LinearToGammaSpace(sampleColor);
                #else
                return sampleColor;
                #endif
            }

            fixed4 frag(Fragment input) : SV_Target
            {
                fixed4 paint = tex2D(_MainTex, input.uv);
                fixed3 pigment = Pigment(paint.rgb);
                float enamel = smoothstep(.08, .27, pigment.b - pigment.r);
                if (_UseGearFrame > .5)
                {
                    // Cover the cog inside the frame and retain the original outer bevel and silhouette.
                    float radius = length(input.uv - .5);
                    float emblem = 1 - smoothstep(.325, .365, radius);
                    pigment = lerp(pigment, Pigment(tex2D(_FaceTex, input.uv).rgb), emblem);
                    enamel = max(enamel, 1 - smoothstep(.365, .385, radius));
                }
                float light = dot(pigment, float3(.2126, .7152, .0722));
                fixed3 face = lerp(_Shade.rgb, _Face.rgb, saturate((light - .12) / .18));
                face = lerp(face, _Highlight.rgb, saturate((light - .30) / .33));
                face = lerp(face, 1, .30 * smoothstep(.62, .90, light));
                paint.rgb = lerp(paint.rgb, face, enamel);

                if (_CloseMark > .5)
                {
                    DrawCloseRim(paint, input.uv);
                    float distance = CloseDistance(input.uv - float2(.5, .487));
                    float feather = max(.001, .5 * fwidth(distance));
                    float edge = 1 - smoothstep(.080 - feather, .080 + feather, distance);
                    float inset = 1 - smoothstep(.064 - feather, .064 + feather, distance);
                    paint.rgb = lerp(paint.rgb, fixed3(.20, .31, .19), edge);
                    paint.rgb = lerp(paint.rgb, fixed3(1, .97, .87), inset);
                }

                paint *= input.tint;
                #ifdef UNITY_UI_CLIP_RECT
                paint.a *= UnityGet2DClipping(input.local, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(paint.a - .001);
                #endif
                return paint;
            }
            ENDCG
        }
    }
}
