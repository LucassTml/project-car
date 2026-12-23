#ifndef BR_GROUND
#define BR_GROUND
#include "Common.cginc"
// Shared by the ground and the grass blades, so that both always have the same colour.
// x: 0 lush .. 1 dry, y: brightness wave, z: fine noise
float3 GroundVar(float3 p){ float big=n31(float3(p.x*.021,.5,p.z*.021)), mid=n31(float3(p.x*.13+7,1.5,p.z*.13)), fine=n31(float3(p.x*.9,2.5,p.z*.9)); float dry=saturate((big*.62+mid*.38-.42)*2.3); return float3(dry,mid*.6+fine*.4,fine); }
half3 GrassTone(float3 v){ half3 lush=half3(.078,.165,.040), mid=half3(.150,.225,.060), dry=half3(.315,.275,.112); half3 c=v.x<.5?lerp(lush,mid,v.x*2):lerp(mid,dry,v.x*2-1); return c*lerp(.78,1.22,v.y); }
#endif
