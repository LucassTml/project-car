// Draws stickers, stripes and letters into the livery texture of a car (Cars/CustomWrap.cs). Vertex colour = sRGB numbers; output is premultiplied.
Shader "BR/Stamp" {
 Properties { _MainTex("Tex",2D)="white"{} _Mode("0 picture, 1 letters, 2 flames",Float)=0 _Clip("Clip",Vector)=(-99,-99,99,99) _C2("Second",Color)=(1,1,1,1) }
 SubShader { Cull Off ZWrite Off ZTest Always Blend One OneMinusSrcAlpha
 Pass { CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex; float4 _Clip; float _Mode; float4 _C2;
 struct A { float4 v:POSITION; float2 uv:TEXCOORD0; float4 c:COLOR; }; struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0; float4 c:COLOR; float2 m:TEXCOORD1; };
 V vert(A i){ V o; o.p=UnityObjectToClipPos(i.v); o.uv=i.uv; o.c=i.c; o.m=i.v.xy; return o; }
 float4 frag(V i):SV_Target {
  clip(float4(i.m-_Clip.xy,_Clip.zw-i.m)); float3 col=pow(max(i.c.rgb,0),2.2); float4 tx=tex2D(_MainTex,i.uv); float al=tx.a*i.c.a;
  if(_Mode<.5) col=col*tx.rgb; else if(_Mode>1.5) { col=lerp(col,_C2.rgb,tx.r); col=lerp(col,float3(.02,.01,.01),tx.g); }
  return float4(col*al,al); }
 ENDCG } } }
