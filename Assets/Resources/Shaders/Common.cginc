#ifndef BR_COMMON
#define BR_COMMON
// Interior volumes set by Gfx.AddRoom: ambient light and sky reflections are dimmed inside them.
float4 _RoomMin[12], _RoomMax[12], _RoomFade[12]; float _RoomN;
float RoomOcc(float3 p){
  float o=1; int n=(int)_RoomN;
  [loop] for(int i=0;i<n;i++){
    float3 a=(p-_RoomMin[i].xyz)/max(_RoomFade[i].xyz,.01), b=(_RoomMax[i].xyz-p)/max(float3(_RoomFade[i].x,.12,_RoomFade[i].w),.01);
    float k=saturate(min(min(min(a.x,a.y),a.z),min(min(b.x,b.y),b.z)));
    o=min(o,lerp(1,_RoomMin[i].w,k*k*(3-2*k)));
  } return o; }
float h31(float3 p){ return frac(sin(dot(p,float3(12.98,78.23,37.71)))*43758.5); }
float n31(float3 p){ float3 i=floor(p),f=frac(p); f=f*f*(3-2*f);
  return lerp(lerp(lerp(h31(i),h31(i+float3(1,0,0)),f.x),lerp(h31(i+float3(0,1,0)),h31(i+float3(1,1,0)),f.x),f.y),
              lerp(lerp(h31(i+float3(0,0,1)),h31(i+float3(1,0,1)),f.x),lerp(h31(i+float3(0,1,1)),h31(i+float3(1,1,1)),f.x),f.y),f.z); }
#endif
