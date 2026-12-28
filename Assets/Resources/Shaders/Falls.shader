// The waterfall and its pool in one draw call. Vertex colour R = kind: 0 back sheet, .25 front veil, .5 thin side threads, .75 pool, 1 rainbow.
// Falling water: G = 1 in the middle .. 0 at the edge, B = how far down (0..1), uv = metres across, fall time. Pool: G = depth (1.2 m = 1), uv = metres from the place where the water lands.
Shader "BR/Falls" {
 SubShader { Tags{"Queue"="Transparent-5" "RenderType"="Transparent"} Pass { Tags{"LightMode"="ForwardBase"} Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 CGPROGRAM
 #pragma vertex v
 #pragma fragment f
 #pragma target 3.5
 #pragma multi_compile_fog
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 #include "Common.cginc"
 struct a{ float4 p:POSITION; fixed4 c:COLOR; float2 u:TEXCOORD0; };
 struct o{ float4 p:SV_POSITION; fixed4 c:COLOR; float2 u:TEXCOORD0; float3 w:TEXCOORD1; UNITY_FOG_COORDS(2) };
 o v(a i){ o x; x.w=mul(unity_ObjectToWorld,i.p).xyz; if(i.c.r<.6) x.w.x+=sin(x.w.z*2.3+_Time.y*2.1-i.u.y*3)*.10*i.c.b; x.p=UnityWorldToClipPos(x.w); x.c=i.c; x.u=i.u; UNITY_TRANSFER_FOG(x,x.p); return x; }
 // two octaves of flat noise, cheaper than the 3D one
 float h2(float2 p){ return frac(sin(dot(p,float2(12.98,78.23)))*43758.5); }
 float n2(float2 p){ float2 i=floor(p),q=frac(p); q=q*q*(3-2*q); return lerp(lerp(h2(i),h2(i+float2(1,0)),q.x),lerp(h2(i+float2(0,1)),h2(i+float2(1,1)),q.x),q.y); }
 fixed4 f(o i):SV_Target{
  float t=_Time.y; float3 amb=max(0,ShadeSH9(float4(0,1,0,1))), sun=_LightColor0.rgb; float3 V=normalize(_WorldSpaceCameraPos-i.w); float4 c; float k=i.c.r;
  if(k<.6){
   float2 u=i.u; float s1=n2(float2(u.x*3.1+k*40,u.y*.85-t*1.7)), s2=n2(float2(u.x*9.5,u.y*1.7-t*3.0+k*9)), s3=n2(float2(u.x*.9+7,u.y*.55-t*1.15)); float s=s1*.45+s2*.30+s3*.40;
   float down=i.c.b, foam=smoothstep(.44,.88,s+down*.14); float3 col=lerp(float3(.27,.45,.47),float3(.88,.95,.99),foam); float back=pow(saturate(dot(-V,_WorldSpaceLightPos0.xyz)),4); col*=amb*.85+sun*(.42+.35*back);
   float edge=smoothstep(.02,.45,i.c.g+(s2-.5)*.55+(s3-.5)*.35); float al=k<.1?edge*lerp(.62,.96,foam):k<.4?edge*smoothstep(.56,.92,s+down*.08)*.8:edge*lerp(.35,.8,foam);
   c=float4(col,al*lerp(1,.75,smoothstep(.93,1,down)));
  } else if(k<.9){
   float2 q=i.u; float r=length(q), d=i.c.g*1.2; float2 dir=q/max(r,.2); float near=exp(-r*.32);
   float wave=cos(r*4.6-t*4.2+n2(q*.9)*3)*near*.16; float2 g=dir*wave+(float2(n2(q*2.1+float2(t*.5,0)),n2(q*2.1+float2(40,t*.6)))-.5)*(.10+.25*near); float3 N=normalize(float3(-g.x,1,-g.y));
   float fr=.04+.96*pow(1-saturate(dot(N,V)),5); float3 R=reflect(-V,N); R.y=abs(R.y); float3 sky=DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,R,2),unity_SpecCube0_HDR);
   float net=pow(saturate(1-abs(n2(q*1.6+t*.3)+n2(q*2.7-t*.4)-1)*2.4),4)*exp(-d*1.8); float3 base=lerp(float3(.34,.42,.30),float3(.03,.16,.16),saturate(d*1.15))+net*.22; float3 col=lerp(base*(amb*.8+sun*.5),sky,fr)+sun*pow(saturate(dot(R,_WorldSpaceLightPos0.xyz)),260)*1.5;
   // foam: boiling where the water lands, flecks that drift away, a thin wet line at the bank
   float b1=n2(q*1.7-dir*t*.9), b2=n2(q*4.6-dir*t*1.5+9); float foam=smoothstep(.62,.95,exp(-r*r*.055)*1.15+(b1*.6+b2*.4-.5)*.9)+smoothstep(.66,.80,b1*.55+b2*.45)*.55*saturate(1.2-r*.1)+smoothstep(.10,.03,abs(d-.07-.03*sin(t*.8+r)))*smoothstep(.35,.7,b2)*.5;
   foam=saturate(foam); col=lerp(col,float3(.93,.97,1)*(amb*.85+sun*.5),foam); c=float4(col,saturate(d*7)*max(lerp(.50,.93,saturate(d*1.3)),max(foam*.95,fr)));
  } else {
   float r=length(i.u); float h=(r-.80)/.16; float3 rb=saturate(1.4-abs(h*float3(1,1,1)*3-float3(2.6,1.5,.4))*1.25); float al=smoothstep(0,.25,h)*smoothstep(1,.75,h)*smoothstep(.0,.35,i.u.y)*saturate(sun.g*.9); c=float4(rb*(sun*.7+amb*.4),al*.055);
  }
  UNITY_APPLY_FOG(i.fogCoord,c); return c; }
 ENDCG } } }
