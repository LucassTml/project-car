// Scanned ground (projected from above in world space) with a painted overlay in mesh UVs: lines, stains, cracks, puddles.
// _Over rgb = paint colour, a = how much. _Mask r = smoothness there, g = how much of it (also flattens the relief: wet or thick paint).
Shader "BR/PbrFloor" {
 Properties { _Color("Tint",Color)=(1,1,1,1) _MainTex("Albedo",2D)="white"{} _BumpMap("Normal",2D)="bump"{} _Arm("AO Rough Metal",2D)="white"{} _Over("Overlay",2D)="black"{} _Mask("Smoothness overlay",2D)="black"{} _Scale("Metres per repeat",Float)=2 _Bump("Bump",Float)=1 _Smooth("Smoothness x",Float)=1 _Sat("Texture colour amount",Range(0,1))=1 }
 SubShader { Tags{"RenderType"="Opaque"} LOD 300
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
 #pragma target 3.5
 #include "Common.cginc"
 sampler2D _MainTex,_BumpMap,_Arm,_Over,_Mask; fixed4 _Color; float _Scale,_Bump,_Smooth,_Sat;
 struct Input { float2 uv_Over; float3 worldPos; float4 color:COLOR; };
 void vert(inout appdata_full v){ v.tangent=float4(normalize(cross(float3(0,0,1),v.normal)),-1); }
 void surf(Input IN, inout SurfaceOutputStandard o){
  float2 uv=IN.worldPos.xz/_Scale; half3 c=tex2D(_MainTex,uv).rgb, r=tex2D(_Arm,uv).rgb; half3 n=UnpackNormal(tex2D(_BumpMap,uv)); half4 ov=tex2D(_Over,IN.uv_Over); half2 m=tex2D(_Mask,IN.uv_Over).rg;
  half ao=IN.color.r, l=dot(c,half3(.3,.59,.11)); c=lerp(l.xxx,c,_Sat)*_Color.rgb; float big=n31(IN.worldPos*.23)*.7+n31(IN.worldPos*1.1)*.3; c*=lerp(.84,1.1,big);
  c=lerp(c,ov.rgb*lerp(.75,1.15,saturate(l*1.6)),ov.a); n.xy*=_Bump*(1-m.g*.85);
  o.Albedo=c*lerp(.65,1,ao); o.Normal=normalize(n); o.Smoothness=lerp(saturate((1-r.g)*_Smooth),m.r,m.g); o.Metallic=0; o.Occlusion=lerp(r.r,1,m.g)*ao*RoomOcc(IN.worldPos); o.Alpha=1; }
 ENDCG }
 FallBack "Diffuse" }
