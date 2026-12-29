Shader "BR/Text" {
 Properties { _MainTex("Font",2D)="white"{} _Color("Color",Color)=(1,1,1,1) }
 SubShader { Tags{"Queue"="Transparent" "RenderType"="Transparent"} ZWrite Off Blend SrcAlpha OneMinusSrcAlpha Cull Back Offset -1,-1
 Pass { CGPROGRAM
 #pragma vertex v
 #pragma fragment f
 #include "UnityCG.cginc"
 sampler2D _MainTex; fixed4 _Color; struct a{float4 p:POSITION;fixed4 c:COLOR;float2 u:TEXCOORD0;}; struct o{float4 p:SV_POSITION;fixed4 c:COLOR;float2 u:TEXCOORD0;};
 o v(a i){ o x; x.p=UnityObjectToClipPos(i.p); x.c=i.c*_Color; x.c.rgb=GammaToLinearSpace(x.c.rgb); /* TextMesh hands over screen colours: without this every dark text came out washed */ x.u=i.u; return x; }
 fixed4 f(o i):SV_Target{ fixed4 c=i.c; c.a*=tex2D(_MainTex,i.u).a; return c; }
 ENDCG } } }
