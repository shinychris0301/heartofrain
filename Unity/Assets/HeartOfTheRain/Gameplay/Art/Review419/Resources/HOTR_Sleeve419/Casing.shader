Shader "HeartOfTheRain/Sleeve419" {
 Properties { _MainTex("Casing",2D)="white"{} _Rect("Pixel crop",Vector)=(24,198,2123,329) _Density("Pixels per cell",Float)=350 _Length("Cell length",Float)=7.65 _SlateAmount("Slate color variant",Range(0,1))=0 _SpriteMode("Sprite UV mode",Float)=0 }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Cull Off Lighting Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass { CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex;float4 _MainTex_TexelSize,_Rect;float _Density,_Length,_SlateAmount,_SpriteMode;
   struct Input {float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   struct Output {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   Output vert(Input i){Output o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.color=i.color;return o;}
   fixed4 frag(Output i):SV_Target {
    // The nose/endcap and vertical bevels retain their native scale. Only
    // the smooth central casing surface extends to fit the eight-cell bank.
    const float left=300,right=80;float px=i.uv.x*_Density,total=_Length*_Density,source;
    if(px<left)source=px;else if(px>total-right)source=_Rect.z-(total-px);
    else source=left+(px-left)/(total-left-right)*(_Rect.z-left-right);
    float2 uv=float2(_Rect.x+source,_Rect.y+i.uv.y*_Rect.w)*_MainTex_TexelSize.xy;
    if(_SpriteMode>.5)uv=i.uv;
    fixed4 c=tex2D(_MainTex,uv);float edge=max(fwidth(c.a),.00392);c.a=smoothstep(.5-edge*.5,.5+edge*.5,c.a);
    float luminance=dot(c.rgb,float3(.2126,.7152,.0722));c.rgb=lerp(c.rgb,(.32+.65*luminance)*float3(.98,.99,1.08),_SlateAmount);
    return c*i.color;
   }
   ENDCG }
 }
}
