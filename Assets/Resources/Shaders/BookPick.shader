Shader "BR/BookPick" {
 // Manual pictures: 0 = piece number, 1 = piece number seen through everything, 2 = glow of the piece under the mouse
 SubShader { Tags{"Queue"="Transparent+20"}
 CGINCLUDE
 #include "UnityCG.cginc"
 float4 _BookId; struct o{float4 p:SV_POSITION;float3 n:TEXCOORD0;float3 v:TEXCOORD1;};
 o v(appdata_base i){ o x; x.p=UnityObjectToClipPos(i.vertex); x.n=UnityObjectToWorldNormal(i.normal); x.v=WorldSpaceViewDir(i.vertex); return x; }
 float4 id(o i):SV_Target{ return _BookId; }
 float4 glow(o i):SV_Target{ float r=1-saturate(abs(dot(normalize(i.n),normalize(i.v)))); return float4(lerp(float3(1,.35,.62),float3(1,.93,.75),r),.34+.6*r*r); }
 ENDCG
 Pass { Cull Off ZWrite On ZTest LEqual CGPROGRAM
 #pragma vertex v
 #pragma fragment id
 ENDCG }
 Pass { Cull Off ZWrite Off ZTest Always CGPROGRAM
 #pragma vertex v
 #pragma fragment id
 ENDCG }
 Pass { Cull Back ZWrite Off ZTest LEqual Offset -1,-1 Blend SrcAlpha OneMinusSrcAlpha CGPROGRAM
 #pragma vertex v
 #pragma fragment glow
 ENDCG }
 } }
