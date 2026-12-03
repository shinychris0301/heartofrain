Shader "HeartOfTheRain/UI/HomeEventBody"
{
    Properties
    {
        [PerRendererData] _MainTex ("Wheel artwork", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _SpriteUv ("Sprite texture bounds", Vector) = (0,0,1,1)
        _Rotation ("Cosine and sine", Vector) = (1,0,0,0)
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
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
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

            struct VertexInput
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Interpolators
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 canvasPoint : TEXCOORD0;
                float2 spriteUv : TEXCOORD1;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _SpriteUv, _Rotation, _ClipRect;
            static const float2 Bearing = float2(.498, .506);

            Interpolators vert(VertexInput v)
            {
                Interpolators o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                o.canvasPoint = v.vertex.xy;
                o.spriteUv = v.uv;
                return o;
            }

            fixed3 Original(float2 stageUv)
            {
                float2 uv = float2(saturate(stageUv.x), 1 - saturate(stageUv.y));
                return tex2D(_MainTex, lerp(_SpriteUv.xy, _SpriteUv.zw, uv)).rgb;
            }

            float2 Turn(float2 delta, float cosine, float sine)
            {
                return float2(cosine * delta.x + sine * delta.y, -sine * delta.x + cosine * delta.y);
            }

            float Pointer(float2 stageUv)
            {
                float halfWidth = max(.005, (.194 - stageUv.y) * .64 + .009);
                return (1 - smoothstep(halfWidth - .003, halfWidth + .005, abs(stageUv.x - .499))) *
                    (1 - smoothstep(.191, .202, stageUv.y));
            }

            fixed3 RotatingFace(float2 source)
            {
                // Where the source sample intersects the painted pointer, use
                // the neighboring blue wedge. The visible pointer stays fixed.
                float2 delta = source - Bearing;
                float cosine = .9758974, sine = .2182296;
                fixed3 left = Original(Bearing + Turn(delta, cosine, sine));
                fixed3 right = Original(Bearing + Turn(delta, cosine, -sine));
                fixed3 wedge = lerp(left, right, smoothstep(-.014, .014, delta.x));
                return lerp(Original(source), wedge, Pointer(source));
            }

            fixed4 frag(Interpolators i) : SV_Target
            {
                fixed4 color = tex2D(_MainTex, i.spriteUv);
                float2 stageUv = (i.spriteUv - _SpriteUv.xy) / (_SpriteUv.zw - _SpriteUv.xy);
                stageUv.y = 1 - stageUv.y;
                float2 delta = stageUv - Bearing;
                float radiusSquared = dot(delta, delta);
                // Spin the printed wedges within the actual wheel artwork. The
                // entire wheel can move independently of the event panel.
                half spin = smoothstep(0, .002, abs(_Rotation.y) + abs(1 - _Rotation.x));
                half coverage = spin * (1 - smoothstep(.370 * .370, .377 * .377, radiusSquared)) *
                    (1 - Pointer(stageUv));
                if (coverage > 0)
                {
                    float2 source = Bearing + Turn(delta, _Rotation.x, _Rotation.y);
                    color.rgb = lerp(color.rgb, RotatingFace(source), coverage);
                }
                color.rgb *= i.color.rgb;
                color.a *= i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(i.canvasPoint, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - .001);
                #endif
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
}
