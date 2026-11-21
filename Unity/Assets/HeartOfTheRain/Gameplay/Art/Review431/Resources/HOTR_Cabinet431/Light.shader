Shader "HeartOfTheRain/Cabinet431Glass" {
 Properties { [PerRendererData] _MainTex("Light",2D)="white"{} }
 SubShader { Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"} Cull Off Lighting Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass { CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   struct Input {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};struct Output {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   Output vert(Input i){Output o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.color=i.color;return o;}
   fixed4 frag(Output i):SV_Target {fixed4 c=tex2D(_MainTex,i.uv);float glass=saturate((c.b-c.r)*4);float light=max(c.r,max(c.g,c.b));float white=saturate((min(c.r,min(c.g,c.b))-.5)*2);c.rgb=lerp(c.rgb,lerp(i.color.rgb*light,light.xxx,white),glass);c.a*=i.color.a;return c;}
   ENDCG }
 }
}
