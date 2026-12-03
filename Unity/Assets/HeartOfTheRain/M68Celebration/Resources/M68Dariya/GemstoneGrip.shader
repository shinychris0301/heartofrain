Shader "HeartOfTheRain/M68GemstoneGrip"
{
    Properties
    {
        [PerRendererData] _MainTex ("Crystal Sprite", 2D) = "white" {}
        _GripCount ("Grip Vertex Count", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct VertexInput
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct FragmentInput
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            sampler2D _MainTex;
            float _GripCount;
            float4 _GripPoints[16];

            FragmentInput vert(VertexInput input)
            {
                FragmentInput result;
                result.position = UnityObjectToClipPos(input.position);
                result.uv = input.uv;
                result.color = input.color;
                return result;
            }

            float visibleCrystal(float2 positionInSprite)
            {
                int count = (int)_GripCount;
                if (count < 3) return 1;

                bool inside = false;
                float closest = 8;
                float2 previous = _GripPoints[count - 1].xy;
                [loop]
                for (int i = 0; i < count; i++)
                {
                    float2 next = _GripPoints[i].xy;
                    float2 edge = next - previous;
                    float2 offset = positionInSprite - previous;
                    float fraction = saturate(dot(offset, edge) / max(dot(edge, edge), .000001));
                    float2 delta = offset - fraction * edge;
                    closest = min(closest, dot(delta, delta));

                    if ((previous.y > positionInSprite.y) != (next.y > positionInSprite.y))
                    {
                        float intersection = previous.x + offset.y * edge.x / edge.y;
                        if (positionInSprite.x < intersection) inside = !inside;
                    }
                    previous = next;
                }

                float signedDistance = (inside ? -1 : 1) * sqrt(closest);
                return smoothstep(-.010, .010, signedDistance);
            }

            fixed4 frag(FragmentInput input) : SV_Target
            {
                fixed4 color = tex2D(_MainTex, input.uv) * input.color;
                color.a *= visibleCrystal(input.uv);
                return color;
            }
            ENDCG
        }
    }
}
