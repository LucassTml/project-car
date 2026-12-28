// The tall one in the forest: a cloth that swallows light, with edges that turn to smoke. _Fade 0 = gone, 1 = there.
Shader "BR/Vulto" {
 Properties { _Fade("Fade",Range(0,1))=1 _Rim("Rim",Color)=(.10,.12,.15,1) _Foot("Foot",Float)=0 }
 SubShader { Tags{"Queue"="Transparent-20"}
 CGINCLUDE
 #include "UnityCG.cginc"
 float _Fade,_Foot; fixed4 _Rim; struct o{float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; UNITY_FOG_COORDS(2)};
 float h3(float3 p){ return frac(sin(dot(p,float3(12.99,78.23,37.72)))*43758.55); }
 float ns(float3 p){ float3 i=floor(p),f=frac(p); f=f*f*(3-2*f); return lerp(lerp(lerp(h3(i),h3(i+float3(1,0,0)),f.x),lerp(h3(i+float3(0,1,0)),h3(i+float3(1,1,0)),f.x),f.y),lerp(lerp(h3(i+float3(0,0,1)),h3(i+float3(1,0,1)),f.x),lerp(h3(i+float3(0,1,1)),h3(i+1),f.x),f.y),f.z); }
 o v(appdata_base i){ o x; float3 w=mul(unity_ObjectToWorld,i.vertex).xyz, n=UnityObjectToWorldNormal(i.normal); float up=w.y-_Foot, s=ns(w*2.3+float3(0,-_Time.y*.55,_Time.y*.2))-.5; w+=n*s*.05*saturate(1.6-up*.45); w.x+=sin(_Time.y*.6+up*1.1)*.012*up; w+=n*(1-_Fade)*.10*s*4; x.w=w; x.n=n; x.p=mul(UNITY_MATRIX_VP,float4(w,1)); UNITY_TRANSFER_FOG(x,x.p); return x; }
 float body(o i){ float up=i.w.y-_Foot, a=ns(i.w*float3(7,3.2,7)+float3(0,-_Time.y*.9,0)); return saturate((up*2.1+a*1.1-.55)*2.2)*saturate((_Fade*1.55-a)*3); }
 ENDCG
 Pass { ColorMask 0 ZWrite On CGPROGRAM
 #pragma vertex v
 #pragma fragment f
 #pragma multi_compile_fog
 fixed4 f(o i):SV_Target{ clip(body(i)-.6); return 0; }
 ENDCG }
 Pass { ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha CGPROGRAM
 #pragma vertex v
 #pragma fragment f
 #pragma multi_compile_fog
 fixed4 f(o i):SV_Target{ float3 V=normalize(_WorldSpaceCameraPos-i.w); float r=1-saturate(dot(V,normalize(i.n))); fixed4 c=fixed4(float3(.004,.004,.006)+_Rim.rgb*r*r*r*.5,body(i)*(1-r*r*.35)); UNITY_APPLY_FOG(i.fogCoord,c); return c; }
 ENDCG } } }
