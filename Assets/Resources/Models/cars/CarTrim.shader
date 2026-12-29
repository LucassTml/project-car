// Everything on a vehicle that is not paint, in one material. Vertex colour = colour (sRGB numbers) + baked occlusion in alpha; uv = smoothness, metal; uv2 = roughcast, glow group.
Shader "BR/CarTrim" {
 Properties { _Rust("Rust",Range(0,1))=0 _Dirt("Dirt",Range(0,1))=0 _Tint("Tint of bright metal",Color)=(1,1,1,1) _Dash("Dash light",Range(0,2))=0 _Cover("Seat cover",Color)=(1,1,1,1) _CoverPat("Cover pattern (-1 none, 0 plush, 1 leopard, 2 chequered)",Float)=-1 _Wb("Half wheelbase",Float)=1.2 [HideInInspector] _WashTex("Wash",2D)="white"{} [HideInInspector] _WashOn("Wash on",Float)=0 [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull",Float)=2 }
 SubShader { Tags{"RenderType"="Opaque"} LOD 200 Cull [_Cull]
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
 #pragma target 3.5
 #include "CarCommon.cginc"
 #pragma multi_compile_local _ _CUSTOM
 #ifdef _CUSTOM
 half4 _Chr,_Int,_Bump; float4 _CabA,_CabB,_BumpZ; half _ChrS;
 #endif
 half _Rust,_Dash,_CoverPat; half4 _Cover; half4 _Tint; float _Lamp[12];
 struct Input { float3 op; float3 on; float4 mt; float3 worldPos; float4 vc; };
 void vert(inout appdata_full v,out Input o){ UNITY_INITIALIZE_OUTPUT(Input,o); o.vc=v.color; o.op=CarPos(v); o.on=v.normal; o.mt=float4(v.texcoord.xy,v.texcoord1.xy); }
 void surf(Input IN, inout SurfaceOutputStandard o){
  half3 c=pow(saturate(IN.vc.rgb),2.2); half sm=IN.mt.x, m=IN.mt.y, cast=IN.mt.z; int g=(int)(IN.mt.w+.5); bool seat=g==3; if(seat) g=0; half ao=IN.vc.a;
  c=lerp(c,c*_Tint.rgb,saturate(m*2-.8));
  if(seat&&_CoverPat>-.5){ half3 k=_Cover.rgb; if(_CoverPat<.5) k*=.72+.5*n31(IN.op*90); else if(_CoverPat<1.5){ float a=n31(IN.op*26),b=n31(IN.op*26+7.3); k=lerp(k,half3(.05,.025,.012),smoothstep(.10,.06,abs(a-.52))*step(.38,b)); k=lerp(k,k*half3(.55,.4,.3),smoothstep(.58,.62,a)); } else if(_CoverPat>5.5) k*=lerp(1,.35,step(.5,frac(IN.op.x*9)));
   else if(_CoverPat>4.5) { float2 q=IN.op.xz*7+IN.op.y*float2(0,7); float a=abs(frac(q.x+q.y)-.5),b=abs(frac(q.x-q.y)-.5); k*=lerp(.45,1.05,smoothstep(0,.09,min(.5-a,.5-b))); }
   else if(_CoverPat>3.5) { float3 q=IN.op*11; float a=step(.62,frac(q.x)),b=step(.62,frac(q.y+q.z)),l=step(.93,frac(q.x+.2))+step(.93,frac(q.y+q.z+.2)); k=lerp(k,k*.35,saturate(a*.55+b*.55)); k=lerp(k,half3(.85,.8,.6),saturate(l)*.8); } else if(_CoverPat>2.5) k*=.92; else { float3 q=floor(IN.op*13); k*=frac((q.x+q.y+q.z)*.5)>.25?1:.04; } c=k*(.55+.45*saturate(dot(c,8))); sm=_CoverPat>4.5?.42:_CoverPat>2.5&&_CoverPat<3.5?.45:.08; m=0; cast=sm>.3?.2:1; }
  #ifdef _CUSTOM
  bool inn=all(IN.op>_CabA.xyz)&&all(IN.op<_CabB.xyz); half lu=dot(c,half3(.3,.6,.1));
  if(g<3&&!seat){ if(inn){ if(m<.4) c=lerp(c,_Int.rgb*(.30+min(lu*8,1)),_Int.a); }
   else { half k=_Chr.a*step(.6,m); c=lerp(c,_Chr.rgb,k); sm=lerp(sm,_ChrS,k); if(abs(IN.op.z)>_BumpZ.x&&IN.op.y>_BumpZ.y&&IN.op.y<_BumpZ.z&&!(abs(IN.op.x)<.206&&abs(IN.op.y-(IN.op.z>0?_BumpZ.w:_CabB.w))<.068)){ c=lerp(c,_Bump.rgb,_Bump.a); m=lerp(m,0,_Bump.a); sm=lerp(sm,.86,_Bump.a); cast*=1-_Bump.a; } } }
  #endif
  float gr=n31(IN.op*260); float br=n31(IN.op*47); c*=1+cast*((gr-.5)*.5+(br-.5)*.28); sm*=1-cast*.35*gr;
  if(g<4){ half r=saturate(_Rust*1.25*(.35+.9*n31(IN.op*23))*(m>.2?1:.55)+RustMask(IN.op,IN.on,_Rust)*(m>.2?1:0)*.6); half3 rc=lerp(half3(.15,.055,.025),half3(.36,.16,.07),br); c=lerp(c,m>.2?rc:c*.6+half3(.05,.045,.04),r*.85); sm*=1-r*.75; m*=1-r*.8;
   half d=DirtMask(IN.op,normalize(IN.on)); c=lerp(c,DirtCol(IN.op),d); sm*=1-d*.85; m*=1-d; half fo=Suds(IN.op,WashAt(IN.op,normalize(IN.on)).g); c=lerp(c,SudsCol(IN.op),fo); sm=lerp(sm,.45,fo); m*=1-fo; }
  o.Albedo=c*lerp(.45,1,ao); o.Metallic=m; o.Smoothness=min(sm,m>.5?.85:.93); /* flat chrome strips threw a white beam across the screen */ o.Occlusion=ao*RoomOcc(IN.worldPos); half3 e=0;
  if(g==4) e=c*(.06+_Dash*1.1); else if(g>4) e=c*_Lamp[min(g-5,11)]*3.2;
  o.Emission=e; if(g>4) o.Albedo*=.10; o.Alpha=1;
 }
 ENDCG }
 FallBack "Diffuse" }
