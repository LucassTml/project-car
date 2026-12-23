Shader "BR/Glass" {
 Properties { _Color("Color",Color)=(.6,.75,.8,.3) _MainTex("Tex",2D)="white"{} _Metallic("Metal",Range(0,1))=0 _Glossiness("Smooth",Range(0,1))=.95 _Emission("Emission",Color)=(0,0,0,0) }
 SubShader { Tags{"Queue"="Transparent" "RenderType"="Transparent"} ZWrite Off Cull Off
 CGPROGRAM
 #pragma surface surf Standard alpha:premul
 #pragma target 3.5
 #include "Common.cginc"
 sampler2D _MainTex; fixed4 _Color; half _Metallic,_Glossiness; half4 _Emission;
 struct Input { float2 uv_MainTex; float3 worldPos; };
 void surf(Input IN, inout SurfaceOutputStandard o){ fixed4 c=tex2D(_MainTex,IN.uv_MainTex)*_Color; o.Albedo=c.rgb; o.Metallic=_Metallic; o.Smoothness=_Glossiness; o.Emission=_Emission.rgb*c.rgb; o.Alpha=c.a; o.Occlusion=RoomOcc(IN.worldPos); }
 ENDCG } }
