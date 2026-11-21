Shader "Hidden/HOTR/ConnectedGrass413" {
 Properties {_MainTex("Grass foliage",2D)="white"{}}
 SubShader {Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"} Cull Off ZWrite Off Lighting Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 edges:TEXCOORD1;float4 corners:TEXCOORD2;float2 textureUV:TEXCOORD3;fixed4 color:COLOR;};
   struct v2f {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float4 edges:TEXCOORD1;float4 corners:TEXCOORD2;float2 textureUV:TEXCOORD3;fixed4 color:COLOR;};
   v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.edges=v.edges;o.corners=v.corners;o.textureUV=v.textureUV;o.color=v.color;return o;}
   void pick(inout float3 h,float d,float2 n){if(d<h.x)h=float3(d,n);}
   void rounded(inout float3 h,float2 q,float2 direction){if(q.x>0&&q.y>0){float d=length(q);pick(h,.16-d,q*direction/max(d,.00001));}}
   float3 contour(float2 p,float4 e,float4 c){float3 h=float3(1,0,0);
    if(e.x>.5)pick(h,1-p.y,float2(0,-1));if(e.y>.5)pick(h,1-p.x,float2(-1,0));if(e.z>.5)pick(h,p.y,float2(0,1));if(e.w>.5)pick(h,p.x,float2(1,0));
    if(e.x*e.y>.5)rounded(h,p-float2(.84,.84),float2(-1,-1));if(e.y*e.z>.5)rounded(h,float2(p.x-.84,.16-p.y),float2(-1,1));if(e.z*e.w>.5)rounded(h,float2(.16-p.x,.16-p.y),float2(1,1));if(e.w*e.x>.5)rounded(h,float2(.16-p.x,p.y-.84),float2(1,-1));
    float2 q;if(c.x>.5){q=p-float2(1,1);pick(h,length(q),q/max(length(q),.00001));}if(c.y>.5){q=p-float2(1,0);pick(h,length(q),q/max(length(q),.00001));}if(c.z>.5){q=p;pick(h,length(q),q/max(length(q),.00001));}if(c.w>.5){q=p-float2(0,1);pick(h,length(q),q/max(length(q),.00001));}return h;}
   fixed4 frag(v2f i):SV_Target {float3 h=contour(i.uv,i.edges,i.corners);float aa=max(fwidth(h.x)*.65,.001);float alpha=smoothstep(-aa,aa,h.x)*i.color.a;clip(alpha-.001);fixed3 face=tex2D(_MainTex,i.textureUV).rgb*i.color.rgb;float light=dot(h.yz,float2(-.447,-.894));float bevel=1-smoothstep(.012,.048,h.x);fixed3 color=face*(1+bevel*(light*.20-.06));return fixed4(color,alpha);}
  ENDCG}
 }
}
