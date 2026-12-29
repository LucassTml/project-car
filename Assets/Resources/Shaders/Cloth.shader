// Washing, flags and banners: all cloth of the map in one material, moved by the wind on the graphics card. Vertex colour = colour, alpha = how freely this point swings (0 at the line).
Shader "BR/Cloth" {
 SubShader { Tags{"RenderType"="Opaque"} Cull Off LOD 200
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
 #pragma target 3.5
 #include "Common.cginc"
 struct Input { float3 worldPos; float4 color:COLOR; float face:VFACE; };
 void vert(inout appdata_full v){ float3 w=mul(unity_ObjectToWorld,v.vertex).xyz, n=normalize(mul((float3x3)unity_ObjectToWorld,v.normal)); float a=v.color.a, gust=.55+.45*sin(_Time.y*.37+w.x*.05+w.z*.04), t=_Time.y;
  float s=sin(t*1.9+w.x*.8+w.z*.7)*.55+sin(t*4.3+w.x*2.3+w.z*2.1+w.y*1.5)*.28+.35; w+=n*s*a*gust*.24; w.y+=abs(s)*a*gust*.05; v.vertex=mul(unity_WorldToObject,float4(w,1)); }
 void surf(Input IN, inout SurfaceOutputStandard o){ o.Albedo=GammaToLinearSpace(IN.color.rgb)*(.94+.12*n31(IN.worldPos*9)); o.Normal=float3(0,0,IN.face>0?1:-1); o.Smoothness=.12; o.Occlusion=RoomOcc(IN.worldPos); o.Emission=o.Albedo*.05; o.Alpha=1; }
 ENDCG }
 FallBack "Diffuse" }
