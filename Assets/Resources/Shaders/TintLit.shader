// All plain-colour static things in one draw call: vertex colour = paint, alpha = baked shade, uv = smoothness and metal. Made by Town.Merge from BR/Lit materials.
Shader "BR/TintLit" {
 SubShader { Tags{"RenderType"="Opaque"} LOD 200
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
 #pragma target 3.5
 #include "Common.cginc"
 float _Wet;
 struct Input { float2 sm; float3 worldPos; float3 worldNormal; float4 color:COLOR; };
 void vert(inout appdata_full v,out Input o){ UNITY_INITIALIZE_OUTPUT(Input,o); o.sm=v.texcoord.xy; }
 void surf(Input IN, inout SurfaceOutputStandard o){
  half3 c=GammaToLinearSpace(IN.color.rgb); half ao=IN.color.a; float g=n31(IN.worldPos*1.3)*.6+n31(IN.worldPos*6)*.4; float oc=RoomOcc(IN.worldPos), wet=_Wet*saturate(IN.worldNormal.y*1.4-.35)*step(.93,oc);
  o.Albedo=c*(.9+.2*g*.9)*lerp(.72,1,ao)*(1-wet*.3); o.Metallic=IN.sm.y; o.Smoothness=lerp(IN.sm.x*(1-.1*g),.8,wet*.7); o.Occlusion=ao*oc; o.Alpha=1; }
 ENDCG }
 FallBack "Diffuse" }
