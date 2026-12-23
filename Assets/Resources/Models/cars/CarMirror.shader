// Mirror glass: camera picture while it is rendered, otherwise the reflection probe.
Shader "BR/CarMirror" {
 Properties { _MainTex("Picture",2D)="black"{} _On("Picture on",Range(0,1))=0 }
 SubShader { Tags{"RenderType"="Opaque" "Queue"="Geometry+10"}
 Pass { Tags{"LightMode"="ForwardBase"} CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex; half _On; struct v2f{ float4 p:SV_POSITION; float2 uv:TEXCOORD0; float3 r:TEXCOORD1; };
 v2f vert(appdata_base v){ v2f o; o.p=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord; float3 w=mul(unity_ObjectToWorld,v.vertex).xyz; o.r=reflect(w-_WorldSpaceCameraPos,UnityObjectToWorldNormal(v.normal)); return o; }
 half4 frag(v2f i):SV_Target{ half3 e=DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,i.r,1),unity_SpecCube0_HDR); half3 t=tex2D(_MainTex,i.uv).rgb; half2 q=abs(i.uv-.5)*2; half v=1-.25*pow(max(q.x,q.y),6); return half4(lerp(e*.8,t*1.12,_On)*v,1); }
 ENDCG }
 }
 FallBack "Diffuse" }
