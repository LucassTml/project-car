// Arcade monitor: glowing picture with scanlines, slot mask, a slightly bulged edge and vignette. Detail fades out with distance.
Shader "BR/PxCrt" {
 Properties { _MainTex("Tex",2D)="black"{} _Power("Power",Float)=1.25 _Lines("Lines",Vector)=(320,240,0,0) }
 SubShader { Tags{"RenderType"="Opaque" "Queue"="Geometry"} Pass { Tags{"LightMode"="ForwardBase"}
 CGPROGRAM
 #pragma vertex v
 #pragma fragment f
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _MainTex; float4 _Lines; float _Power; struct O{ float4 p:SV_POSITION; float2 u:TEXCOORD0; };
 O v(appdata_base i){ O o; o.p=UnityObjectToClipPos(i.vertex); o.u=i.texcoord.xy; return o; }
 half4 f(O i):SV_Target{ float2 c=i.u*2-1; c*=1+dot(c.yx*c.yx,float2(.018,.022)); float2 u=c*.5+.5; float2 e=max(abs(c)-1,0); float in_=saturate(1-max(e.x,e.y)*160);
  // smooth nearest sampling
  float2 q=u*_Lines.xy, w=fwidth(q); float2 k=floor(q)+saturate(frac(q)/max(w,.0001)-.5/max(w,.0001)+.5+ .0) ; k=floor(q)+.5+clamp((frac(q)-.5)/max(w,.0001),-.5,.5)*0; float2 fr=frac(q); float2 s=floor(q-.5)+.5; float2 t=saturate((q-s-.5)/max(w,.0001)+.5); float2 uv=(s+t)/_Lines.xy;
  half3 col=pow(tex2Dlod(_MainTex,float4(uv,0,0)).rgb,1); float fine=saturate(1.15-w.y*1.6); float sl=1-.26*fine*(.5-.5*cos(fr.y*6.2832)*-1*-1); sl=lerp(1,.80+.28*sin(fr.y*3.14159),fine); float m=1; float px=frac(i.p.x/3); m=lerp(1,.93+.07*step(.33,px),fine);
  float vg=1-.22*dot(c*c,c*c)*.5; return half4(col*sl*m*vg*_Power*in_+half3(.012,.012,.018),1); }
 ENDCG }
 Pass { Tags{"LightMode"="ShadowCaster"} CGPROGRAM
 #pragma vertex v
 #pragma fragment f
 #pragma multi_compile_shadowcaster
 #include "UnityCG.cginc"
 struct O{ V2F_SHADOW_CASTER; }; O v(appdata_base v){ O o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; } float4 f(O i):SV_Target{ SHADOW_CASTER_FRAGMENT(i) }
 ENDCG } } }
