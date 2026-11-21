Shader "Hidden/HOTR/ConnectedFloor407" {
 Properties {_FaceTop("Face top",Color)=(.1098,.5725,.9216,1) _FaceBottom("Face bottom",Color)=(.1294,.6078,.9529,1) _Rim("Rim",Color)=(.1686,.6431,.9725,1) _Edge("Depth",Color)=(.0941,.4980,.7804,1) _Rows("Board rows",Float)=9}
 SubShader {Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"} Cull Off ZWrite Off Lighting Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   fixed4 _FaceTop,_FaceBottom,_Rim,_Edge;float _Rows;
   struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 edges:TEXCOORD1;float4 corners:TEXCOORD2;fixed4 color:COLOR;};
   struct v2f {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float4 edges:TEXCOORD1;float4 corners:TEXCOORD2;float boardY:TEXCOORD3;fixed glow:COLOR;};
   v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.edges=v.edges;o.corners=v.corners;o.boardY=saturate(v.vertex.y/_Rows+.5);o.glow=v.color.a;return o;}
   void pick(inout float3 h,float d,float2 n){if(d<h.x)h=float3(d,n);}
   void rounded(inout float3 h,float2 q,float2 direction){if(q.x>0&&q.y>0){float d=length(q);pick(h,.16-d,q*direction/max(d,.00001));}}
   float3 contour(float2 p,float4 e,float4 c){float3 h=float3(1,0,0);
    if(e.x>.5)pick(h,1-p.y,float2(0,-1));if(e.y>.5)pick(h,1-p.x,float2(-1,0));if(e.z>.5)pick(h,p.y,float2(0,1));if(e.w>.5)pick(h,p.x,float2(1,0));
    if(e.x*e.y>.5)rounded(h,p-float2(.84,.84),float2(-1,-1));if(e.y*e.z>.5)rounded(h,float2(p.x-.84,.16-p.y),float2(-1,1));if(e.z*e.w>.5)rounded(h,float2(.16-p.x,.16-p.y),float2(1,1));if(e.w*e.x>.5)rounded(h,float2(.16-p.x,p.y-.84),float2(1,-1));
    float2 q;if(c.x>.5){q=p-float2(1,1);pick(h,length(q),q/max(length(q),.00001));}if(c.y>.5){q=p-float2(1,0);pick(h,length(q),q/max(length(q),.00001));}if(c.z>.5){q=p;pick(h,length(q),q/max(length(q),.00001));}if(c.w>.5){q=p-float2(0,1);pick(h,length(q),q/max(length(q),.00001));}return h;}
   fixed4 frag(v2f i):SV_Target {float3 h=contour(i.uv,i.edges,i.corners);float aa=max(fwidth(h.x)*.65,.001);float alpha=smoothstep(-aa,aa,h.x);clip(alpha-.001);float light=saturate(.5+dot(h.yz,float2(-.447,-.894))*.5);fixed3 rim=lerp(_Edge.rgb,_Rim.rgb,.25+.75*light);fixed3 face=lerp(_FaceBottom.rgb,_FaceTop.rgb,i.boardY);fixed3 color=lerp(rim,face,smoothstep(.012,.068,h.x));color=lerp(color,fixed3(1,1,1),i.glow*.10);return fixed4(color,alpha);}
  ENDCG}
 }
}
