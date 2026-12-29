// Simple moving water. Vertex: R = depth/8 m (foam and colour), G = flow (waterfall/stream) along uv.y, B = foam amount.
Shader "BR/Water" {
 Properties { _Deep("Deep",Color)=(.03,.20,.27,1) _Shallow("Shallow",Color)=(.16,.55,.52,1) _Wave("Wave",Float)=1 }
 SubShader { Tags{"Queue"="Transparent-10" "RenderType"="Transparent"} LOD 300 ZWrite On
 CGPROGRAM
 #pragma surface surf Standard alpha:fade vertex:vert
 #pragma target 3.5
 #include "Common.cginc"
 fixed4 _Deep,_Shallow; float _Wave, _SeaT; /* _SeaT: World/Agua.cs, the same clock as the boats */
 struct Input { float3 worldPos; float4 color:COLOR; float2 wuv; float3 viewDir; };
 void vert(inout appdata_full v,out Input o){ UNITY_INITIALIZE_OUTPUT(Input,o); v.tangent=float4(1,0,0,-1); float3 w=mul(unity_ObjectToWorld,v.vertex).xyz; float d=v.color.r*8; v.vertex.y+=(1-v.color.g)*_Wave*((sin(w.x*.11+_SeaT*.9)+sin(w.z*.17-w.x*.05+_SeaT*1.25))*.09+sin(w.x*.21+w.z*.27+_SeaT*1.9)*.05)*saturate(d*.6); o.wuv=v.texcoord.xy; }
 float2 dw(float2 p,float2 d,float f,float s,float a){ return d*(cos(dot(p,d)*f+_Time.y*s)*a*f); }
 void surf(Input IN, inout SurfaceOutputStandard o){
  float2 p=IN.worldPos.xz; float t=_Time.y, dist=length(_WorldSpaceCameraPos-IN.worldPos), calm=1/(1+dist*.012); float d=IN.color.r*8, flow=IN.color.g;
  float2 q=p+float2(n31(float3(p*.21,t*.15)),n31(float3(p*.21+9,t*.15)))*3; float2 g=dw(q,normalize(float2(.3,1)),.9,1.1,.05)+dw(q,normalize(float2(-.6,.8)),1.7,1.6,.022)+dw(q,normalize(float2(.9,.5)),2.9,2.2,.011)+dw(q,normalize(float2(-.2,1)),5.3,3.1,.005);
  g+=(float2(n31(float3(p*2.6,t*.9)),n31(float3(p*2.6+40,t*.9)))-.5)*.16; g*=_Wave*calm;
  float2 u=IN.wuv; float fl=0; [branch] if(flow>.001) fl=n31(float3(u.x*5,u.y*1.1-t*2.4,1))*.6+n31(float3(u.x*13,u.y*3-t*4.5,3))*.4; g=lerp(g,float2(fl-.5,0)*.5,flow);
  o.Normal=normalize(float3(-g.x,g.y,1)); float fres=pow(1-saturate(dot(normalize(IN.viewDir),float3(0,0,1))),4);
  float3 c=lerp(_Shallow.rgb,_Deep.rgb,saturate(d/4.5)); float sw=sin(t*.75+p.x*.06+n31(float3(p*.12,0))*5)*.16+.2; float line1=smoothstep(.12,0,abs(d-sw)-.03)+smoothstep(.10,0,abs(d-sw*2.6-.35)-.02)*.7; float fn=0; [branch] if(line1>.001||IN.color.b>.001) fn=n31(float3(p*2.2,t*.35))*.6+n31(float3(p*6.5,t*.6))*.4; float foam=saturate(line1*smoothstep(.3,.62,fn)*1.4*(1-flow)+IN.color.b*smoothstep(.36,.66,fl)+(1-flow)*IN.color.b*smoothstep(.45,.7,fn));
  // light nets on the shallow bottom, a turquoise band before the deep, small sparkles close by
  float sea=1-flow, net=0, sp=0; [branch] if(d<7&&dist<190){ float n1=n31(float3(q*.9,t*.45)),n2=n31(float3(q*1.7+13,t*.6)); net=pow(saturate(1-abs(n1+n2-1)*2.6),5)*exp(-d*.55)*saturate(d*3); } c=lerp(c,float3(.10,.50,.50),exp(-(d-1.9)*(d-1.9)*.7)*.45*sea*_Wave); c+=net*.30*sea; [branch] if(dist<150) sp=smoothstep(.90,.99,n31(float3(p*7.5,t*1.9)))*calm*calm*sea; c+=sp*.55;
  o.Albedo=lerp(c,float3(.93,.97,.97),foam); o.Smoothness=lerp(.93,.3,foam); o.Metallic=0; o.Alpha=saturate(lerp(.42+saturate(d*.5)*.5+fres*.4,1,foam))*lerp(saturate(d*9+.05),1,flow);
 }
 ENDCG }
 FallBack "Diffuse" }
