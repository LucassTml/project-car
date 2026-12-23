// Cheap mirror: shows the room's box-projected reflection probe at full strength (interiors dim normal reflections).
Shader "BR/ProbeMirror" {
 Properties { _Color("Tint",Color)=(.9,.9,.95,1) }
 SubShader { Tags{"RenderType"="Opaque" "Queue"="Geometry+10"} Pass { Tags{"LightMode"="ForwardBase"}
 CGPROGRAM
 #pragma vertex v
 #pragma fragment f
 #pragma target 3.0
 #include "UnityCG.cginc"
 #include "UnityStandardUtils.cginc"
 fixed4 _Color; struct O{ float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; };
 O v(appdata_base i){ O o; o.p=UnityObjectToClipPos(i.vertex); o.w=mul(unity_ObjectToWorld,i.vertex).xyz; o.n=UnityObjectToWorldNormal(i.normal); return o; }
 half4 f(O i):SV_Target{ float3 V=normalize(i.w-_WorldSpaceCameraPos), r=reflect(V,normalize(i.n)); r=BoxProjectedCubemapDirection(r,i.w,unity_SpecCube0_ProbePosition,unity_SpecCube0_BoxMin,unity_SpecCube0_BoxMax);
  half4 c=UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,r,0); return half4(DecodeHDR(c,unity_SpecCube0_HDR)*_Color.rgb,1); }
 ENDCG } }
 FallBack "Diffuse" }
