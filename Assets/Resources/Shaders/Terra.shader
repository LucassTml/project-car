// Ground of the new regions: grass, sand (vertex G), dirt (vertex B), rock on steep slopes. Projected from world space.
Shader "BR/Terra" {
 Properties { _MainTex("Grass",2D)="white"{} _BumpMap("Grass normal",2D)="bump"{} _Dirt("Dirt",2D)="white"{} _DirtN("Dirt normal",2D)="bump"{} }
 SubShader { Tags{"RenderType"="Opaque"} LOD 300
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
 #pragma target 3.5
 #include "Common.cginc"
 sampler2D _MainTex,_BumpMap,_Dirt,_DirtN; float _Wet;
 struct Input { float3 worldPos; float4 color:COLOR; float3 worldNormal; INTERNAL_DATA };
 void vert(inout appdata_full v){ v.tangent=float4(normalize(cross(float3(0,0,1),v.normal)),1); }
 void surf(Input IN, inout SurfaceOutputStandard o){
  float3 T=WorldNormalVector(IN,float3(1,0,0)),B=WorldNormalVector(IN,float3(0,1,0)),N=normalize(WorldNormalVector(IN,float3(0,0,1))); float3 p=IN.worldPos;
  float big=n31(p*.045), mid=n31(p*.31), fine=n31(p*2.3);
  half3 g=tex2D(_MainTex,p.xz/3.4).rgb*half3(.52,.88,.26); g=lerp(g,tex2D(_MainTex,p.xz/11.3+.37).rgb*half3(.52,.88,.26),.4);
  half3 dry=half3(.50,.46,.17)*(.45+1.1*tex2D(_MainTex,p.xz/2.6).g); g=lerp(g,dry,saturate((big-.6)*2.4+(mid-.5)*.8)*.42); g*=lerp(.82,1.12,mid);
  half3 gn=UnpackNormal(tex2D(_BumpMap,p.xz/3.4)); gn.xy*=.6;
  half3 dt=tex2D(_Dirt,p.xz/4.2).rgb*half3(1.16,1.0,.82); half3 dn=UnpackNormal(tex2D(_DirtN,p.xz/4.2));
  float steep=smoothstep(.80,.60,N.y+(mid-.5)*.12); float3 w=pow(abs(N),4); w/=w.x+w.y+w.z;
  half3 rk=(tex2D(_Dirt,p.zy/5.5).rgb*w.x+tex2D(_Dirt,p.xz/5.5).rgb*w.y+tex2D(_Dirt,p.xy/5.5).rgb*w.z); half l=dot(rk,half3(.3,.59,.11)); rk=lerp(l.xxx,rk,.45)*lerp(half3(1.05,.98,.9),half3(.72,.74,.74),n31(p*float3(.25,1.1,.25))); rk*=.72+.5*n31(p*float3(.9,3.2,.9));
  half3 sd=half3(.86,.74,.54)*(.9+.12*fine+.1*(mid-.5)); float rip=sin(p.z*5.1+sin(p.x*1.3)*1.4+mid*5)*.5; half3 sn=half3((fine-.5)*.25,rip*.16+(n31(p*7)-.5)*.3,1);
  float ds=saturate(IN.color.b*1.5-(1-fine)*.35); half3 c=lerp(g,dt,ds); half3 n=lerp(gn,dn,ds); float sa=smoothstep(.35,.65,IN.color.g+(mid-.5)*.35); 
  float damp=smoothstep(.15,-.75,p.y)*sa; sd*=lerp(1,.62,damp); c=lerp(c,sd,sa); n=lerp(n,sn,sa); c=lerp(c,rk,steep*(1-sa)); n=lerp(n,half3(dn.xy*1.4,dn.z),steep);
  o.Normal=normalize(half3(n.x,n.y,max(n.z,.2))); half ao=IN.color.r; o.Albedo=c*lerp(.6,1,ao)*(1-_Wet*.3*saturate(N.y)); o.Smoothness=lerp(.08+.1*(1-sa),.55,damp)+_Wet*.25; o.Metallic=0; o.Occlusion=ao; o.Alpha=1;
 }
 ENDCG }
 FallBack "Diffuse" }
