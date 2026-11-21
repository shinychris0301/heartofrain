Shader "Hidden/HOTR/ConnectedSoil443" {
 Properties {_SoilTex("Retained soil texture",2D)="white"{} _FaceTop("Face top",Color)=(.435,.196,.569,1) _FaceBottom("Face bottom",Color)=(.310,.114,.435,1) _Rim("Rim",Color)=(.718,.498,.820,1) _Edge("Depth",Color)=(.188,.071,.267,1) _Rows("Board rows",Float)=9}
 SubShader {Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"} Cull Off ZWrite Off Lighting Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   fixed4 _FaceTop,_FaceBottom,_Rim,_Edge;float _Rows;sampler2D _SoilTex;
   struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 edges:TEXCOORD1;float4 corners:TEXCOORD2;fixed4 color:COLOR;};
   struct v2f {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float4 edges:TEXCOORD1;float4 corners:TEXCOORD2;float2 board:TEXCOORD3;fixed glow:COLOR;};
   v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.edges=v.edges;o.corners=v.corners;o.board=v.vertex.xy;o.glow=v.color.a;return o;}
   void pick(inout float3 h,float d,float2 n){if(d<h.x)h=float3(d,n);}
   void rounded(inout float3 h,float2 q,float2 direction){if(q.x>0&&q.y>0){float d=length(q);pick(h,.06-d,q*direction/max(d,.00001));}}
   float3 contour(float2 p,float4 e,float4 c){float3 h=float3(1,0,0);
    if(e.x>.5)pick(h,1-p.y,float2(0,-1));if(e.y>.5)pick(h,1-p.x,float2(-1,0));if(e.z>.5)pick(h,p.y,float2(0,1));if(e.w>.5)pick(h,p.x,float2(1,0));
    if(e.x*e.y>.5)rounded(h,p-float2(.94,.94),float2(-1,-1));if(e.y*e.z>.5)rounded(h,float2(p.x-.94,.06-p.y),float2(-1,1));if(e.z*e.w>.5)rounded(h,float2(.06-p.x,.06-p.y),float2(1,1));if(e.w*e.x>.5)rounded(h,float2(.06-p.x,p.y-.94),float2(1,-1));
    float2 q;if(c.x>.5){q=p-float2(1,1);pick(h,length(q),q/max(length(q),.00001));}if(c.y>.5){q=p-float2(1,0);pick(h,length(q),q/max(length(q),.00001));}if(c.z>.5){q=p;pick(h,length(q),q/max(length(q),.00001));}if(c.w>.5){q=p-float2(0,1);pick(h,length(q),q/max(length(q),.00001));}return h;}
   fixed4 frag(v2f i):SV_Target {float3 h=contour(i.uv,i.edges,i.corners);float aa=max(fwidth(h.x)*.65,.001);float alpha=smoothstep(-aa,aa,h.x);clip(alpha-.001);float light=saturate(.5+dot(h.yz,float2(-.447,-.894))*.5);fixed3 rim=lerp(_Edge.rgb,_Rim.rgb,.25+.75*light);float2 sampleUV=saturate(i.board/9+float2(.5,_Rows/18));fixed3 face=tex2D(_SoilTex,sampleUV).rgb;float grey=dot(face,fixed3(.25,.65,.10));face=lerp(face,grey,.18)*fixed3(.96,1.04,1.14);fixed3 color=face*lerp(.63,1.14,light);color=lerp(color,face,smoothstep(.008,.040,h.x));return fixed4(color,alpha);}
  ENDCG}
 }
}
