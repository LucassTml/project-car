// Flat-colour workhorse. Vertex colour = baked ambient occlusion (white when the mesh has none).
Shader "BR/Lit" {
 Properties { _Color("Color",Color)=(1,1,1,1) _MainTex("Tex",2D)="white"{} _Metallic("Metal",Range(0,1))=0 _Glossiness("Smooth",Range(0,1))=.2 _Emission("Emission",Color)=(0,0,0,0) _Grime("Grime",Range(0,1))=.12 [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull",Float)=2 }
 SubShader { Tags{"RenderType"="Opaque"} Cull [_Cull] LOD 200
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow
 #pragma target 3.5
 #include "Common.cginc"
 sampler2D _MainTex; fixed4 _Color; half _Metallic,_Glossiness,_Grime; half4 _Emission;
 struct Input { float2 uv_MainTex; float3 worldPos; float4 color:COLOR; };
 void surf(Input IN, inout SurfaceOutputStandard o){
  fixed4 t=tex2D(_MainTex,IN.uv_MainTex), c=t*_Color; half ao=IN.color.r;
  float g=_Grime>0 ? (n31(IN.worldPos*1.3)*.6+n31(IN.worldPos*6)*.4) : .5;
  o.Albedo=c.rgb*(1-_Grime+_Grime*2*g*.9)*lerp(.72,1,ao); o.Metallic=_Metallic; o.Smoothness=_Glossiness*(1-_Grime*g);
  o.Emission=_Emission.rgb*t.rgb; o.Occlusion=ao*RoomOcc(IN.worldPos); o.Alpha=1;
 }
 ENDCG }
 FallBack "Diffuse" }
