// UV-mapped scanned props (albedo, normal, AO/rough/metal). _Cutoff > 0 for leaves.
// Wind: grows with the height above the foot of the plant, the foot itself never moves. Merged plants carry that height in the vertex alpha (Town.MergeSteps, 0..12.05 m), others have alpha 1 and use their own y.
Shader "BR/Prop" {
 Properties { _Color("Tint",Color)=(1,1,1,1) _MainTex("Albedo",2D)="white"{} _BumpMap("Normal",2D)="bump"{} _Arm("AO Rough Metal",2D)="white"{} _Smooth("Smoothness x",Float)=1 _Cutoff("Cutoff",Range(0,1))=0 _Wind("Wind",Float)=0 _Emission("Emission",Color)=(0,0,0,0) _Cull("Cull",Float)=2 }
 SubShader { Tags{"RenderType"="Opaque"} LOD 300 Cull [_Cull]
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
 #pragma target 3.5
 #pragma multi_compile_instancing
 #include "Common.cginc"
 sampler2D _MainTex,_BumpMap,_Arm; fixed4 _Color; float _Smooth,_Cutoff,_Wind; half4 _Emission;
 struct Input { float2 uv_MainTex; float3 worldPos; float4 color:COLOR; };
 void vert(inout appdata_full v){ if(_Wind>0){ float3 w=mul(unity_ObjectToWorld,v.vertex).xyz; float h=v.color.a<.998?v.color.a*12.05:max(0,v.vertex.y); float3 d=float3(sin(_Time.y*1.3+w.x*.4+w.z*.3),0,cos(_Time.y*1.1+w.z*.5))*h*.012*_Wind+sin(_Time.y*5+w.x*3+w.y*2)*.006*_Wind*saturate(h*3); v.vertex.xyz+=mul((float3x3)unity_WorldToObject,d); } }
 void surf(Input IN, inout SurfaceOutputStandard o){ fixed4 c=tex2D(_MainTex,IN.uv_MainTex); if(_Cutoff>0) clip(c.a-_Cutoff); half3 r=tex2D(_Arm,IN.uv_MainTex).rgb; half ao=IN.color.r;
  o.Albedo=c.rgb*_Color.rgb*lerp(.75,1,ao); o.Normal=UnpackNormal(tex2D(_BumpMap,IN.uv_MainTex)); o.Smoothness=saturate((1-r.g)*_Smooth); o.Metallic=r.b; o.Occlusion=r.r*ao*RoomOcc(IN.worldPos); o.Emission=_Emission.rgb*c.rgb; o.Alpha=1; }
 ENDCG }
 FallBack "Diffuse" }
