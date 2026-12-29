// Slanted shafts of light under water: a few crossed cards that follow the camera, additive, no texture.
Shader "BR/AguaRaio" {
 Properties { _Color("Color",Color)=(.5,.9,1,1) }
 SubShader { Tags{"Queue"="Transparent+5"} Cull Off ZWrite Off Blend One One
 Pass { CGPROGRAM
 #pragma vertex v
 #pragma fragment f
 #include "UnityCG.cginc"
 fixed4 _Color; struct a{float4 p:POSITION;float2 u:TEXCOORD0;fixed4 c:COLOR;}; struct o{float4 p:SV_POSITION;float2 u:TEXCOORD0;float k:TEXCOORD1;};
 o v(a i){ o x; x.p=UnityObjectToClipPos(i.p); x.u=i.u; x.k=.5+.5*sin(_Time.y*(.35+i.c.r*.5)+i.c.r*40); return x; }
 fixed4 f(o i):SV_Target{ float e=sin(i.u.x*3.14159); return _Color*(e*e*i.u.y*i.u.y*i.k*.16); }
 ENDCG } } }
