// Streaks in a box that wraps around the camera, never drawn inside rooms.
Shader "BR/Rain" {
 Properties { _Color("Color",Color)=(.75,.85,1,.35) }
 SubShader { Tags{"Queue"="Transparent+20" "RenderType"="Transparent"} ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
 Pass { CGPROGRAM
 #pragma vertex v
 #pragma fragment f
 #pragma target 3.5
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 #include "Common.cginc"
 fixed4 _Color; float _Amount;
 struct a{float4 p:POSITION; float2 u:TEXCOORD0; float2 s:TEXCOORD1;}; struct o{float4 p:SV_POSITION; float2 u:TEXCOORD0; float3 w:TEXCOORD1; float k:TEXCOORD2;};
 // p = random cell position 0..1, u = corner (x -1..1, y 0..1), s = random speed, seed
 o v(a i){ o x; float3 B=float3(26,15,26); float3 c=_WorldSpaceCameraPos; float3 q=i.p.xyz*B; q.y-=_Time.y*(13+i.s.x*5); q.x+=_Time.y*1.2; float3 r=q-c+B*.5; r-=floor(r/B)*B; float3 w=c-B*.5+r; w.y+=2;
  float3 d=normalize(float3(.09,-1,0)), e=normalize(cross(d,w-c)); float len=.42+.3*i.s.x; w+=d*(i.u.y-.5)*len+e*i.u.x*.0045; x.w=w; x.u=i.u; x.p=UnityWorldToClipPos(w); x.k=step(i.s.y,_Amount)*saturate((distance(w,c)-.6)*1.2); return x; }
 bool inside(float3 p){ int n=(int)_RoomN; for(int i=0;i<n;i++) if(all(p>_RoomMin[i].xyz) && all(p<_RoomMax[i].xyz)) return true; return false; }
 fixed4 f(o i):SV_Target{ if(i.k<=0||inside(i.w)) discard; float3 l=ShadeSH9(float4(0,1,0,1))+_LightColor0.rgb*.25+.03; return fixed4(_Color.rgb*l,_Color.a*i.k*sin(i.u.y*3.1416)*(1-abs(i.u.x)*.6)); }
 ENDCG } } }
