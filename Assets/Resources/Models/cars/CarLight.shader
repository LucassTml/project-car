// Lamp glass: clear cover over a mirrored bowl with a bulb (head lamps) or ribbed coloured plastic. uv = -1..1 inside the lamp, uv2 = group, kind. Colour alpha = width/height of the lens.
Shader "BR/CarLight" {
 Properties { _L0("head, right ind, left ind, tail",Vector)=(0,0,0,0) _L1("reverse, fog",Vector)=(0,0,0,0) _HeadC("Head lamp tint",Color)=(1,1,1,1) _TailC("Tail lamp tint",Color)=(1,1,1,1) _Dirt("Dirt",Range(0,1))=0 _Wb("Half wheelbase",Float)=1.2 [HideInInspector] _WashTex("Wash",2D)="white"{} [HideInInspector] _WashOn("Wash on",Float)=0 }
 SubShader { Tags{"RenderType"="Opaque"} LOD 200
 CGPROGRAM
 #pragma surface surf StandardSpecular fullforwardshadows addshadow vertex:vert exclude_path:deferred
 #pragma target 3.5
 #include "CarCommon.cginc"
 half4 _L0,_L1,_HeadC,_TailC;
 struct Input { float3 op; float3 on; float4 mt; float3 vo; float3 worldPos; float4 vc; };
 void vert(inout appdata_full v,out Input o){ UNITY_INITIALIZE_OUTPUT(Input,o); o.vc=v.color; o.op=CarPos(v); o.on=v.normal; o.mt=float4(v.texcoord.xy,v.texcoord1.xy); o.vo=ObjSpaceViewDir(v.vertex); }
 void surf(Input IN, inout SurfaceOutputStandardSpecular o){
  half3 c=pow(saturate(IN.vc.rgb),2.2); float2 uv=IN.mt.xy; float g=IN.mt.z; int kind=(int)(IN.mt.w+.5); half on=g<1.5?_L0.x:g<2.25?_L0.y:g<2.75?_L0.z:g<3.5?_L0.w:g<4.5?_L1.x:_L1.y;
  float3 v=normalize(IN.vo), n=normalize(IN.on); float3 t=normalize(cross(float3(0,1,0),n)), b=cross(n,t); float vn=max(dot(v,n),.25); float2 vt=float2(dot(v,t),dot(v,b)); float2 asp=float2(1,1/max(IN.vc.a,.2)); half3 e=0; o.Specular=.055; o.Smoothness=.96; o.Albedo=0;
  if(kind<2){
   float2 q=uv; if(t.x<0) q.x=-q.x; q-=vt/vn*.38; float fl=sin(uv.x*(kind==1?46:30))*.10*step(abs(uv.y),.86); q.x+=fl; float r=length(q*(kind==1?float2(.95,.9):1)); float3 nb=normalize(n*1.0-(t*q.x+b*q.y)*1.15); float3 rf=reflect(-v,nb); rf=mul((float3x3)unity_ObjectToWorld,rf); 
   half3 env=DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,rf,2.2),unity_SpecCube0_HDR); half bowl=saturate(1.25-r*.55); half3 chrome=(env*.85+.05)*bowl; half bulb=smoothstep(.20,.10,r); chrome=lerp(chrome,half3(.75,.74,.7)*(.4+env*.5),bulb*.8); half rim=smoothstep(.93,1.0,max(abs(uv.x),abs(uv.y))*(kind==1)+length(uv)*(kind==0)); chrome*=1-rim*.7;
   e=chrome*lerp(1,c,.6)*RoomOcc(IN.worldPos)+on*half3(1,.93,.78)*(1.2*saturate(1.2-r)+bulb*7+.35); }
  else if(kind==2){ // a real lens: prisms, a reflector behind them and, in the plain red block of the older cars, an amber and a clear field
   bool red=c.r>.25&&c.g<.12&&c.b<.12&&g>2.75&&g<3.5; float tall=1/max(IN.vc.a,.2); float2 qv=uv; float dv=1; half3 on3=on.xxx; if(red&&IN.vc.a<1.6&&IN.vc.a>.3){ if(uv.y>.40){ c=half3(.72,.20,.012); on3=IN.op.x>0?_L0.y:_L0.z; } else if(uv.y<-.52){ c=half3(.50,.49,.47); on3=_L1.x; } dv=smoothstep(.0,.05,min(abs(uv.y-.40),abs(uv.y+.52))-.012); }
   float2 pr=abs(frac(uv*float2(7*IN.vc.a+3,9*min(tall,1.6)+2))-.5)*2; half rib=.60+.40*saturate(pr.x*pr.y*2.4); float2 rq=uv-vt/vn*.22; half refl=saturate(1.05-length(rq)*.62); half spark=pow(saturate(1-length(rq*float2(1,1.1))),4)*rib; half ring=saturate(1.15-length(uv)*.35); half edge=smoothstep(1.02,.90,max(abs(uv.x),abs(uv.y)));
   o.Albedo=c*rib*(.42+.40*refl)*dv*lerp(.35,1,edge); e=c*rib*dv*(.05+spark*.30+on3*(1.1+1.6*ring)); }
  else { half s=abs(frac(uv.x*5*IN.vc.a+uv.y*0)-.5)*2; o.Albedo=c*(.55+.3*s); e=c*(.04+on*(1.6+1.2*s)); }
  if(g<1.5&&kind<2) e*=_HeadC.rgb; else if(IN.op.z<0||g>2.75) { e*=_TailC.rgb; o.Albedo*=_TailC.rgb; } half d=DirtMask(IN.op,n); o.Albedo=lerp(o.Albedo,DirtCol(IN.op),d*.8); e*=1-d*.7; o.Smoothness*=1-d*.8; half fo=Suds(IN.op,WashAt(IN.op,n).g); o.Albedo=lerp(o.Albedo,SudsCol(IN.op),fo); e*=1-fo*.8; o.Smoothness=lerp(o.Smoothness,.45,fo); o.Emission=e; o.Occlusion=RoomOcc(IN.worldPos); o.Alpha=1;
 }
 ENDCG }
 FallBack "Diffuse" }
