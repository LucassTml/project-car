// The sea seen from below: a bright moving window straight above, dark mirror towards the edges. Only drawn while the camera is under water.
Shader "BR/AguaBaixo" {
 Properties { _Sky("Sky",Color)=(.75,.95,1,1) _Deep("Deep",Color)=(.03,.24,.32,1) _Wave("Wave",Float)=1 }
 SubShader { Tags{"Queue"="Transparent-9" "RenderType"="Transparent"} Cull Front ZWrite Off
 Pass { CGPROGRAM
 #pragma vertex v
 #pragma fragment f
 #pragma target 3.5
 #pragma multi_compile_fog
 #include "UnityCG.cginc"
 #include "Common.cginc"
 fixed4 _Sky,_Deep; float _Wave, _SeaT; struct a{float4 p:POSITION;fixed4 c:COLOR;}; struct o{float4 p:SV_POSITION;float3 w:TEXCOORD0; UNITY_FOG_COORDS(1)};
 o v(a i){ o x; float3 w=mul(unity_ObjectToWorld,i.p).xyz; float d=i.c.r*8; i.p.y+=((sin(w.x*.11+_SeaT*.9)+sin(w.z*.17-w.x*.05+_SeaT*1.25))*.09+sin(w.x*.21+w.z*.27+_SeaT*1.9)*.05)*saturate(d*.6)*_Wave; x.w=mul(unity_ObjectToWorld,i.p).xyz; x.p=UnityObjectToClipPos(i.p); UNITY_TRANSFER_FOG(x,x.p); return x; }
 fixed4 f(o i):SV_Target{ float t=_Time.y; float2 p=i.w.xz; float a=n31(float3(p*1.7,t*.8)), b=n31(float3(p*3.6+7,t*1.2)); float3 r=normalize(i.w-_WorldSpaceCameraPos); r.xz+=(float2(a,b)-.5)*.42; r=normalize(r);
  float win=smoothstep(.50,.80,r.y), net=pow(saturate(1-abs(a+b-1)*2.4),4); fixed4 c=lerp(_Deep*1.25,_Sky,win); c.rgb+=net*(.10+.5*win)*_Sky.rgb; c.a=1; UNITY_APPLY_FOG(i.fogCoord,c); return c; }
 ENDCG } } }
