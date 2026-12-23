// "Fits here": bright pulsing shape with a rim, seen through everything (dimmer where it is hidden).
Shader "BR/Ghost" {
 Properties { _Color("Color",Color)=(.35,1,.75,.55) }
 SubShader { Tags{"Queue"="Transparent+50"} ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGINCLUDE
 #include "UnityCG.cginc"
 fixed4 _Color; struct o{float4 p:SV_POSITION; float r:TEXCOORD0; float3 w:TEXCOORD1;};
 o v(appdata_base i){ o x; x.p=UnityObjectToClipPos(i.vertex); float3 V=normalize(ObjSpaceViewDir(i.vertex)); x.r=1-abs(dot(V,normalize(i.normal))); x.w=mul(unity_ObjectToWorld,i.vertex).xyz; return x; }
 fixed4 col(o i,float k){ float pulse=.72+.28*sin(_Time.y*5), band=smoothstep(.8,1,sin((i.w.y*26)-_Time.y*5)); float3 c=lerp(_Color.rgb,float3(1,1,1),saturate(i.r*i.r*.9+band*.35)); return fixed4(c,saturate(_Color.a*(.45+i.r)*pulse+band*.12)*k); }
 ENDCG
 Pass { ZTest Greater Cull Back CGPROGRAM
 #pragma vertex v
 #pragma fragment f
 fixed4 f(o i):SV_Target{ return col(i,.42); }
 ENDCG }
 Pass { ZTest LEqual Cull Back CGPROGRAM
 #pragma vertex v
 #pragma fragment f
 fixed4 f(o i):SV_Target{ return col(i,1.25); }
 ENDCG } } }
