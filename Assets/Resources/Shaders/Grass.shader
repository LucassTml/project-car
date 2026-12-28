// Instanced blades of grass and small flowers. They grow out of the ground colour (Ground.cginc), sway in the wind and shrink into the ground with distance (_Fade: from, to).
// Vertex colour: R = height 0..1, G = petal, B = random per blade.
Shader "BR/Grass" {
 Properties { _Fade("Fade",Vector)=(30,44,0,0) _Cull("Cull",Float)=0 }
 SubShader { Tags{"RenderType"="Opaque"} LOD 200 Cull Off
 CGPROGRAM
 #pragma surface surf Standard vertex:vert noforwardadd nolightmap nometa noshadow
 #pragma target 3.5
 #pragma multi_compile_instancing
 #include "Ground.cginc"
 float4 _Fade; float3 _Push;
 struct Input { float4 tint; float4 color:COLOR; };
 half3 petal(float r){ return r<.3?half3(.92,.90,.86):r<.55?half3(.95,.74,.10):r<.78?half3(.88,.32,.55):half3(.50,.34,.85); }
 void vert(inout appdata_full v, out Input o){ UNITY_INITIALIZE_OUTPUT(Input,o); UNITY_SETUP_INSTANCE_ID(v);
  float3 root=float3(unity_ObjectToWorld._m03,unity_ObjectToWorld._m13,unity_ObjectToWorld._m23); float d=length(root-_WorldSpaceCameraPos), keep=saturate((_Fade.y-d*(1+.16*(h31(root)-.5)))/(_Fade.y-_Fade.x));
  v.vertex.y*=keep; /* only the height: narrowing the tuft made the blades slide over the ground as you came closer */ float3 w=mul(unity_ObjectToWorld,v.vertex).xyz; float h=v.color.r*v.color.r;
  float gust=n31(float3(w.x*.09-_Time.y*.55,4,w.z*.09-_Time.y*.3)); float2 sway=float2(.7,.45)*(gust-.35)*.12+float2(sin(_Time.y*3.1+w.x*2.3+v.color.b*6),cos(_Time.y*2.7+w.z*2.1+v.color.b*5))*.014; float2 away=w.xz-_Push.xz; float pd=length(away); sway+=away/max(pd,.05)*saturate(1-pd/.75)*.16;
  w.xz+=sway*h; w.y-=dot(sway,sway)*h*.7; v.vertex.xyz=mul(unity_WorldToObject,float4(w,1)).xyz; v.normal=normalize(mul((float3x3)unity_WorldToObject,float3(sway.x*.6,1,sway.y*.6))+v.normal*.25);
  float3 gv=GroundVar(root); half3 c=GrassTone(gv); c=lerp(c*1.05,c*lerp(half3(1.9,1.75,1.5),half3(1.5,1.45,1.3),gv.x)*lerp(.82,1.18,v.color.b),v.color.r); o.tint=float4(lerp(c,petal(h31(root+3)),v.color.g),1); }
 void surf(Input IN, inout SurfaceOutputStandard o){ o.Albedo=IN.tint.rgb; o.Smoothness=.06; o.Occlusion=lerp(.45,1,saturate(IN.color.r*1.6)); o.Alpha=1; }
 ENDCG } }
