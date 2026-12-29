// Car paint: base coat with metal flake under a clear coat, second colour for two-tone bodies, dust, mud and rust.
// Vertex colour: r = shade of folded edges, g = second colour.
Shader "BR/Paint" {
 Properties { _Color("Color",Color)=(.8,.1,.1,1) _Color2("Second",Color)=(.9,.9,.85,1) _Flake("Flake",Range(0,1))=.3 _Glossiness("Smooth",Range(0,1))=.93 _Dirt("Dirt",Range(0,1))=0 _Rust("Rust",Range(0,1))=0 _Fade("Sun fade",Range(0,1))=0 _Wb("Half wheelbase",Float)=1.2
  [HideInInspector] _Wrap("Livery",2D)="black"{} [HideInInspector] _WashTex("Wash",2D)="white"{} [HideInInspector] _WashOn("Wash on",Float)=0 }
 SubShader { Tags{"RenderType"="Opaque"} LOD 200
 CGPROGRAM
 #pragma surface surf StandardSpecular fullforwardshadows addshadow vertex:vert
 #pragma target 3.5
 #include "../Models/cars/CarCommon.cginc"
 #pragma multi_compile_local _ _CUSTOM
 #ifdef _CUSTOM
 // custom paint (Cars/CustomCar.cs): zones by place and part (vertex colour b = part), finish, livery texture projected from the sides, top, front and back
 half4 _Fin,_Flip,_ZRoof,_ZHood,_ZBoot,_ZDoor,_ZMir,_ZTwo,_ZLine; float4 _TwoP,_Zn; sampler2D _Wrap; float4 _WrapA,_WrapB; half _WrapOn;
 half TwoTone(float3 p,out half edge){ int m=(int)(_TwoP.y+.5); edge=0; if(m==0) return 0; float d;
  if(m==5) d=(_TwoP.x-.55)*3-p.z; else if(m==6) d=p.z-(_TwoP.x-.55)*3; else { float h=_TwoP.x; float x=1-saturate(abs(p.x)/_Zn.y); float fr=saturate((abs(p.z)-_Zn.x+.42)*4)*step(0,p.z);
   if(m==2) h-=x*fr*.42; else if(m==3) h+=p.z*.16; else if(m==4) return saturate((h-p.y)*2.2+.5); else if(m==7) h+=sin(p.z*3.4)*.055; d=h-p.y; }
  float w=max(fwidth(d),.0008); edge=saturate((.012-abs(d))/w+.5); return saturate(d/w+.5); }
 half4 Livery(float3 p,float3 n){ float2 us=n.x>0?float2(p.z+_WrapA.x,p.y):float2(_WrapA.x-p.z,p.y+_WrapA.y), ut=float2(p.z+_WrapA.x,_WrapA.z-p.x+2*_WrapA.y), uf=n.z>0?float2(2*_WrapA.x+_WrapA.z-p.x,p.y):float2(2*_WrapA.x+_WrapA.z+p.x,p.y+_WrapA.y);
  // only outward faces: not the inner side of a door, the cabin or the load bed
  half ox=smoothstep(-.12,-.02,p.x*sign(n.x)), oz=smoothstep(-.35,-.2,p.z*sign(n.z));
  float2 k=_WrapB.xy; half4 a=tex2D(_Wrap,us*k)*smoothstep(.36,.42,abs(n.x))*ox, f=tex2D(_Wrap,uf*k)*smoothstep(.52,.58,abs(n.z))*oz, t=tex2D(_Wrap,ut*k)*smoothstep(.50,.56,n.y); half4 w=a+f*(1-a.a); return t+w*(1-t.a); }
 #endif
 fixed4 _Color,_Color2; half _Flake,_Glossiness,_Rust,_Fade;
 struct Input { float3 op; float3 on; float3 worldPos; float3 viewDir; float4 vc; };
 void vert(inout appdata_full v,out Input o){ UNITY_INITIALIZE_OUTPUT(Input,o); o.vc=v.color; o.op=CarPos(v); o.on=v.normal; }
 void surf(Input IN, inout SurfaceOutputStandardSpecular o){
  half3 c=lerp(_Color.rgb,_Color2.rgb,step(.5,IN.vc.g)); half ndv=saturate(dot(normalize(IN.viewDir),o.Normal));
  #ifdef _CUSTOM
  int part=(int)(IN.vc.b*5+.5); half eg; half tw=TwoTone(IN.op,eg); c=lerp(c,_ZTwo.rgb,tw*_ZTwo.a);
  half4 z=part==1?_ZHood:part==2?_ZBoot:part==3?_ZDoor:part==4?_ZMir:half4(0,0,0,0); c=lerp(c,z.rgb,z.a); if(part!=1&&part!=4) c=lerp(c,_ZRoof.rgb,_ZRoof.a*smoothstep(_Zn.z-.004,_Zn.z+.004,IN.op.y)); c=lerp(c,_ZLine.rgb,eg*_ZLine.a*(z.a<.5));
  c=lerp(c,_Flip.rgb,_Fin.y*(1-smoothstep(.38,.92,ndv))); c+=_Flip.rgb*_Fin.x*pow(1-ndv,1.6)*.75; half4 lv=0; if(_WrapOn>.5) lv=Livery(IN.op,normalize(IN.on)); 
  #endif
  float dist=length(_WorldSpaceCameraPos-IN.worldPos); half fl=h31(floor(IN.op*900)); half fine=saturate(1-dist/7)*_Flake;
  half3 base=c*lerp(1,.55+.45*ndv*ndv,_Flake); base+=c*fine*(fl-.5)*.55; o.Emission=0;
  half spec=.05+_Flake*.05+.12*pow(1-ndv,4); half sm=_Glossiness;
  #ifdef _CUSTOM
  spec*=_Fin.w; base=lerp(base,c*.03,_Fin.z); half3 sp3=lerp(spec.xxx,c*.92+.03,_Fin.z); base=base*(1-lv.a)+lv.rgb; sp3=lerp(sp3,.045,lv.a); sm=lerp(sm,max(sm,.80),lv.a);
  #endif
  half3 n=normalize(IN.on); half up=saturate(n.y);
  // faded roof and bonnet of cars that live in the sun
  half fd=_Fade*up*saturate(n31(IN.op*2.3)*1.3); base=lerp(base,lerp(dot(base,.333).xxx,1,.35)*.9,fd*.55); sm=lerp(sm,.45,fd);
  half r=RustMask(IN.op,n,_Rust); half rt=n31(IN.op*70); half3 rc=lerp(half3(.16,.055,.02),half3(.42,.17,.055),rt); base=lerp(base,rc,r); sm=lerp(sm,.12,r); spec=lerp(spec,.02,r);
  half d=DirtMask(IN.op,n); base=lerp(base,DirtCol(IN.op),d); sm=lerp(sm,.1,saturate(d*1.35)); spec=lerp(spec,.015,d);
  #ifdef _CUSTOM
  sp3=lerp(lerp(sp3,.02,r),.015,d);
  #else
  half3 sp3=spec;
  #endif
  half fo=Suds(IN.op,WashAt(IN.op,n).g); base=lerp(base,SudsCol(IN.op),fo); sp3=lerp(sp3,.04,fo); sm=lerp(sm,.45,fo);
  half ed=lerp(.25,1,IN.vc.r); o.Albedo=base*ed; o.Specular=sp3*ed; o.Smoothness=sm; o.Occlusion=RoomOcc(IN.worldPos)*ed; o.Alpha=1;
 }
 ENDCG }
 FallBack "Diffuse" }
