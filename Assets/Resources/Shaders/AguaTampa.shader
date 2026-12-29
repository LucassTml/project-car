// Invisible lid over the inside of a boat: writes depth only, right before the sea, so no water is drawn inside the hull.
Shader "BR/AguaTampa" {
 SubShader { Tags{"Queue"="Transparent-11" "RenderType"="Transparent"} ColorMask 0 ZWrite On Cull Back
 Pass { CGPROGRAM
 #pragma vertex v
 #pragma fragment f
 #include "UnityCG.cginc"
 float4 v(float4 p:POSITION):SV_POSITION{ return UnityObjectToClipPos(p); } fixed4 f():SV_Target{ return 0; }
 ENDCG } } }
