#ifndef CAR_COMMON
#define CAR_COMMON
#include "../../Shaders/Common.cginc"
half _Dirt; float _Wb;
// position in the car, stored in uv3 when the mesh was loaded (parts have their own pivots); falls back to the mesh position
#define CarPos(v) (v.texcoord2.w>.5?v.texcoord2.xyz:v.vertex.xyz)
// dust settles on top, mud is thrown up behind the wheels and along the sills
half DirtMask(float3 p,float3 n){
  float a=n31(p*3.1)*.55+n31(p*11)*.3+n31(p*37)*.15; float low=saturate(1.05-p.y*1.55); float dz=min(abs(p.z-_Wb),abs(p.z+_Wb)); float arch=saturate(1.15-dz*1.5)*saturate(1.35-p.y*1.5);
  float m=saturate((low*1.15+arch*.9+.18+saturate(n.y)*.28)*(.35+a*1.35)-.12); return saturate(m*_Dirt*1.55)*.93; }
half3 DirtCol(float3 p){ return lerp(half3(.23,.13,.075),half3(.40,.27,.17),n31(p*5)); }
half RustMask(float3 p,float3 n,half amt){ if(amt<=.001) return 0; float a=n31(p*4.3)*.6+n31(p*17)*.3+n31(p*55)*.1; float w=saturate(1.15-p.y*1.35)*.30+saturate(.42-abs(abs(p.z)-_Wb)*.9)*.18; return smoothstep(.0,.05,a+w-(1.03-amt*.42)); }
#endif
