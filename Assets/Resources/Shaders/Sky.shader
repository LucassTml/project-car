Shader "BR/Sky" {
 Properties { _Top("Top",Color)=(.15,.4,.85,1) _Hor("Horizon",Color)=(.75,.85,.95,1) _Sun("Sun",Color)=(1,.95,.8,1) _SunDir("SunDir",Vector)=(0,1,0,0) _Night("Night",Range(0,1))=0 _Cloud("Cloud",Range(0,1))=.45 }
 SubShader { Tags{"Queue"="Background" "PreviewType"="Skybox"} Cull Off ZWrite Off
 Pass { CGPROGRAM
 #pragma vertex v
 #pragma fragment f
 #pragma target 3.0
 #include "UnityCG.cginc"
 half4 _Top,_Hor,_Sun; float4 _SunDir; float _Night,_Cloud;
 struct o{float4 p:SV_POSITION; float3 d:TEXCOORD0;};
 o v(appdata_base i){ o x; x.p=UnityObjectToClipPos(i.vertex); x.d=i.vertex.xyz; return x; }
 float h(float2 p){ return frac(sin(dot(p,float2(127.1,311.7)))*43758.5); }
 float n(float2 p){ float2 i=floor(p),f=frac(p); f=f*f*(3-2*f); return lerp(lerp(h(i),h(i+float2(1,0)),f.x),lerp(h(i+float2(0,1)),h(i+1),f.x),f.y); }
 float fb(float2 p){ float a=.5,s=0; for(int i=0;i<5;i++){ s+=a*n(p); p=p*2.1+3.7; a*=.5; } return s; }
 // two chains of far blue mountains on the horizon (none over the sea, which is to the south)
 float ridge(float2 a,float s){ return n(a*2.3+s)*.55+n(a*5.1+s*3)*.3+n(a*12.7+s*7)*.11+n(a*31+s)*.04; }
 half4 f(o i):SV_Target{ float3 d=normalize(i.d); float y=saturate(d.y);
  half3 c=lerp(_Hor.rgb,_Top.rgb,pow(y,.5));
  float sd=saturate(dot(d,normalize(_SunDir.xyz))); c+=_Sun.rgb*(pow(sd,900)*4+pow(sd,24)*.25)*(1-_Night);
  if(d.y>.01){ float2 u=d.xz/(d.y+.12)*1.1+_Time.y*.006; float k=smoothstep(1-_Cloud-.08,1-_Cloud+.28,fb(u*1.4)); half3 cc=lerp(half3(1,1,1),_Hor.rgb*.8,smoothstep(.2,.9,fb(u*1.4+.2)))*lerp(1,.1,_Night)*lerp(_Sun.rgb,1,.6); c=lerp(c,cc,k*saturate(d.y*5)*.85);
   float2 g=floor(d.xz/(d.y+.3)*160); float st=step(.9975,h(g)); c+=st*_Night*(1-k)*.8; }
 if(d.y<.2){ float2 a=normalize(d.xz+1e-5); float land=smoothstep(-.62,-.3,a.y); float r1=(ridge(a,2)-.24)*.215*land, r2=(ridge(a,11)-.30)*.150*land; half3 m1=lerp(_Hor.rgb,_Top.rgb*.55+_Hor.rgb*.12,.42), m2=lerp(_Hor.rgb,_Top.rgb*.40+half3(.02,.05,.03)*(1-_Night),.60); c=lerp(c,lerp(_Hor.rgb,m1,saturate(.35+d.y*7)),smoothstep(-.0012,.0012,r1-d.y)); c=lerp(c,lerp(_Hor.rgb,m2,saturate(.30+d.y*9)),smoothstep(-.0012,.0012,r2-d.y)); }
  return half4(c,1); }
 ENDCG } } }
