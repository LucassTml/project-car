Shader "Hidden/BR/Post" {
 Properties { _MainTex("",2D)="white"{} }
 CGINCLUDE
 #include "UnityCG.cginc"
 sampler2D _MainTex,_Bloom; float4 _MainTex_TexelSize; float _Fade;
 half4 bright(v2f_img i):SV_Target{ half3 c=tex2D(_MainTex,i.uv).rgb; float l=max(c.r,max(c.g,c.b)); return half4(c*saturate((l-.95)/max(l,1e-3)),1); }
 half4 box(v2f_img i):SV_Target{ float4 o=_MainTex_TexelSize.xyxy*float4(-1,-1,1,1); return (tex2D(_MainTex,i.uv+o.xy)+tex2D(_MainTex,i.uv+o.zy)+tex2D(_MainTex,i.uv+o.xw)+tex2D(_MainTex,i.uv+o.zw))*.25; }
 half3 aces(half3 x){ return saturate((x*(2.51*x+.03))/(x*(2.43*x+.59)+.14)); }
 half4 fin(v2f_img i):SV_Target{ half3 c=tex2D(_MainTex,i.uv).rgb+tex2D(_Bloom,i.uv).rgb*.55; c=lerp(c,aces(c*.92),.65);
  float l=dot(c,half3(.3,.59,.11)); c=lerp(l.xxx,c,1.14); c*=half3(1.02,1,.97); float2 q=i.uv-.5; c*=1-dot(q,q)*.45; return half4(c*(1-_Fade),1); }
 ENDCG
 SubShader { Cull Off ZWrite Off ZTest Always
 Pass{CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment bright
 ENDCG}
 Pass{CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment box
 ENDCG}
 Pass{CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment fin
 ENDCG} } }
