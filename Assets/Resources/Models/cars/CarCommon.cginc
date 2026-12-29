#ifndef CAR_COMMON
#define CAR_COMMON
#include "../../Shaders/Common.cginc"
half _Dirt; float _Wb;
// position in the car, stored in uv3 when the mesh was loaded (parts have their own pivots); falls back to the mesh position
#define CarPos(v) (v.texcoord2.w>.5?v.texcoord2.xyz:v.vertex.xyz)
// hand wash (Cars/Wash.cs): r = dirt that is left, g = foam, laid over the body from five sides
sampler2D _WashTex; half _WashOn; float4 _WashA,_WashB;
half2 WashAt(float3 p,float3 n){ if(_WashOn<.5) return half2(1,0); float2 u; if(n.y>.56) u=float2(p.z+_WashA.x,_WashA.z-p.x+2*_WashA.y); else if(abs(n.z)>abs(n.x)) u=n.z>0?float2(2*_WashA.x+_WashA.z-p.x,p.y):float2(2*_WashA.x+_WashA.z+p.x,p.y+_WashA.y); else u=n.x>0?float2(p.z+_WashA.x,p.y):float2(_WashA.x-p.z,p.y+_WashA.y); return tex2Dlod(_WashTex,float4(u*_WashB.xy,0,0)).rg; }
half Suds(float3 p,half f){ if(f<=.004) return 0; half b=n31(p*27)*.55+n31(p*68)*.30+n31(p*170)*.15; return smoothstep(.60,.72,f*.52+b*.52); }
half3 SudsCol(float3 p){ half a=n31(p*46),b=n31(p*118); return (.52+.30*a+.20*b)*half3(.95,.98,1); }
// dust settles on top, mud is thrown up behind the wheels and along the sills
half DirtMask(float3 p,float3 n){
  float a=n31(p*3.1)*.55+n31(p*11)*.3+n31(p*37)*.15; float low=saturate(1.05-p.y*1.55); float dz=min(abs(p.z-_Wb),abs(p.z+_Wb)); float arch=saturate(1.15-dz*1.5)*saturate(1.35-p.y*1.5);
  float m=saturate((low*1.15+arch*.9+.18+saturate(n.y)*.28)*(.35+a*1.35)-.12); return saturate(m*_Dirt*1.55)*.93*WashAt(p,n).r; }
half3 DirtCol(float3 p){ return lerp(half3(.23,.13,.075),half3(.40,.27,.17),n31(p*5)); }
half RustMask(float3 p,float3 n,half amt){ if(amt<=.001) return 0; float a=n31(p*4.3)*.6+n31(p*17)*.3+n31(p*55)*.1; float w=saturate(1.15-p.y*1.35)*.30+saturate(.42-abs(abs(p.z)-_Wb)*.9)*.18; return smoothstep(.0,.05,a+w-(1.03-amt*.42)); }
#endif
