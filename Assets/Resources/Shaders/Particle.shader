Shader "BR/Particle" {
 Properties { _MainTex("Tex",2D)="white"{} _Dst("Dst",Float)=10 }
 SubShader { Tags{"Queue"="Transparent+10"} ZWrite Off Cull Off Blend SrcAlpha [_Dst]
 Pass { CGPROGRAM
 #pragma vertex v
 #pragma fragment f
 #pragma multi_compile_fog
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 sampler2D _MainTex; float _Dst; struct a{float4 p:POSITION;fixed4 c:COLOR;float2 u:TEXCOORD0;}; struct o{float4 p:SV_POSITION;fixed4 c:COLOR;float2 u:TEXCOORD0; UNITY_FOG_COORDS(1)};
 o v(a i){ o x; x.p=UnityObjectToClipPos(i.p); x.c=i.c; x.u=i.u; UNITY_TRANSFER_FOG(x,x.p); return x; }
 fixed4 f(o i):SV_Target{ fixed4 c=i.c; c.a*=tex2D(_MainTex,i.u).a; if(_Dst>5) c.rgb*=saturate(ShadeSH9(float4(0,1,0,1))+_LightColor0.rgb*.5+.05); return c; }
 ENDCG } } }
