// Ground everywhere: grass that goes from lush to dry, dirt and gravel with natural edges, sand, rock on steep slopes. Projected from world space.
// Vertex: R = AO, G = sand, B = dirt. _Mask (town only, rectangle _MaskR): R = bare earth, G = gravel, B = lush.
Shader "BR/Terra" {
 Properties { _MainTex("Grass",2D)="white"{} _BumpMap("Grass normal",2D)="bump"{} _Dirt("Dirt",2D)="white"{} _DirtN("Dirt normal",2D)="bump"{} _Sparse("Sparse grass",2D)="white"{} _Mask("Mask",2D)="black"{} _MaskR("Mask rectangle x z 1/w 1/h",Vector)=(0,0,1,1) }
 SubShader { Tags{"RenderType"="Opaque"} LOD 300
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
 #pragma target 3.5
 #include "Ground.cginc"
 sampler2D _MainTex,_BumpMap,_Dirt,_DirtN,_Sparse,_Mask; float4 _MaskR; float _Wet;
 struct Input { float3 worldPos; float4 color:COLOR; float3 worldNormal; INTERNAL_DATA };
 void vert(inout appdata_full v){ v.tangent=float4(normalize(cross(float3(0,0,1),v.normal)),1); }
 half lum(half3 c){ return dot(c,half3(.3,.59,.11)); }
 void surf(Input IN, inout SurfaceOutputStandard o){
  float3 T=WorldNormalVector(IN,float3(1,0,0)),B=WorldNormalVector(IN,float3(0,1,0)),N=normalize(WorldNormalVector(IN,float3(0,0,1))); float3 p=IN.worldPos; float dist=length(_WorldSpaceCameraPos-p), far=saturate((dist-14)/60);
  float mid=n31(p*.31), fine=n31(p*2.3); float3 gv=GroundVar(p); half3 mk=0; float2 mu=(p.xz-_MaskR.xy)*_MaskR.zw; if(all(mu>0)&&all(mu<1)) mk=tex2D(_Mask,mu).rgb; gv.x=saturate(gv.x-mk.b*.7);
  // grass: the photo only gives structure, GrassTone gives the colour; two scales hide the repeat
  half3 ta=tex2D(_MainTex,p.xz/3.1).rgb, tb=tex2D(_MainTex,mul(float2x2(.8,.6,-.6,.8),p.xz)/9.7).rgb, ts=tex2D(_Sparse,p.xz/2.7).rgb; half st=lerp(lum(ta),lum(tb),.35+.3*far); half3 g=GrassTone(gv)*(.35+st*3.1); half thin=smoothstep(.45,.95,gv.x+(lum(ts)-.35)*.8); g=lerp(g,ts*half3(1.05,.98,.72)*(.8+.4*gv.y),thin*.62);
  float fl=n31(float3(p.x*.07,9,p.z*.07)); float2 fc=floor(p.xz*5.5); float fh=h31(float3(fc,3)); float2 fo=frac(p.xz*5.5)-.5-(.5-float2(h31(float3(fc,5)),h31(float3(fc,7))))*.5; half dot1=step(.965,fh)*smoothstep(.2,.08,length(fo))*smoothstep(.52,.7,fl)*(1-saturate(dist/45)); g=lerp(g,fh>.985?half3(.95,.78,.18):half3(.9,.88,.86),dot1*.85);
  half3 gn=UnpackNormal(tex2D(_BumpMap,p.xz/3.1)); gn.xy*=.8;
  half3 dt=tex2D(_Dirt,p.xz/4.2).rgb, dt2=tex2D(_Dirt,mul(float2x2(.8,-.6,.6,.8),p.xz)/13).rgb; dt=lerp(dt,dt2,.4)*half3(1.18,.98,.78)*lerp(.85,1.15,gv.y); half3 dn=UnpackNormal(tex2D(_DirtN,p.xz/4.2));
  // gravel: little stones from noise cells
  float2 gc=mul(float2x2(.86,.5,-.5,.86),p.xz)*19+float2(fine,mid)*1.7; float2 gi=floor(gc); float gh=h31(float3(gi,1)); float2 gf=frac(gc)-.5-(float2(gh,h31(float3(gi,2)))-.5)*.5; half stone=smoothstep(.42,.2,length(gf))*step(.25,gh); half3 gr=lerp(dt*.8,lerp(half3(.22,.19,.16),half3(.44,.39,.33),gh),stone*.8*(1-far*.8));
  float steep=smoothstep(.82,.62,N.y+(mid-.5)*.16); float3 w=pow(abs(N),4); w/=w.x+w.y+w.z;
  half3 rk=(tex2D(_Dirt,p.zy/5.5).rgb*w.x+tex2D(_Dirt,p.xz/5.5).rgb*w.y+tex2D(_Dirt,p.xy/5.5).rgb*w.z); half l=lum(rk); rk=lerp(l.xxx,rk,.45)*lerp(half3(1.08,.98,.86),half3(.70,.73,.76),n31(p*float3(.25,1.1,.25))); rk*=.66+.6*n31(p*float3(.9,3.4,.9)); rk=lerp(rk,GrassTone(gv)*1.5,smoothstep(.6,.85,n31(p*.45))*.55);
  half3 sd=lerp(half3(.80,.66,.45),half3(.93,.82,.62),n31(float3(p.x*.05,3,p.z*.05)))*(.9+.14*fine+.1*(mid-.5)); half gl=step(.985,h31(floor(p*float3(38,1,38)))); sd+=gl*.12*(1-far); float rip=sin(p.z*5.1+sin(p.x*1.3)*1.4+mid*5)*.5; half3 sn=half3((fine-.5)*.3,rip*.18+(n31(p*7)-.5)*.35,1);
  // natural edges: the structure of the photo decides which bit of ground is covered
  float edge=(lum(ta)-.33)*1.5+(fine-.5)*.7+(mid-.5)*.5; float ds=smoothstep(.36,.64,max(IN.color.b*1.05,mk.r)-edge*.42), gs=smoothstep(.4,.6,mk.g-edge*.35); half3 c=lerp(g,dt,ds); c=lerp(c,gr,gs); half3 n=lerp(gn,dn,max(ds,gs)); n.xy+=gf*stone*gs*(1-far)*1.3; float sa=smoothstep(.35,.65,IN.color.g+(mid-.5)*.4+(fine-.5)*.2);
  float damp=smoothstep(.15,-.75,p.y)*sa; sd*=lerp(1,.58,damp); c=lerp(c,sd,sa); n=lerp(n,sn,sa); c=lerp(c,rk,steep*(1-sa)); n=lerp(n,half3(dn.xy*1.5,dn.z),steep);
  o.Normal=normalize(half3(n.x,n.y,max(n.z,.2))); half ao=IN.color.r; o.Albedo=c*lerp(.6,1,ao)*(1-_Wet*.3*saturate(N.y)); o.Smoothness=lerp(.07+.08*(1-sa),.62,damp)+_Wet*.25*(1+max(ds,gs)); o.Metallic=0; o.Occlusion=ao*lerp(1,.7+.5*st,(1-ds)*(1-sa)*(1-far)); o.Alpha=1;
 }
 ENDCG }
 FallBack "Diffuse" }
