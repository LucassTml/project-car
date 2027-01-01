// Outside walls and roofs of houses (World/Casario.cs): one material for every colour. Vertex colour = paint, alpha = baked shade.
// Walls: uv = metres above the ground, metres below the top of the wall (dust below, rain marks above). _Uv 1 = roofs: uv is the texture coordinate.
Shader "BR/Reboco" {
 Properties { _Color("Tint",Color)=(1,1,1,1) _MainTex("Albedo",2D)="white"{} _BumpMap("Normal",2D)="bump"{} _Arm("AO Rough Metal",2D)="white"{} _Scale("Metres per repeat",Float)=3 _Bump("Bump",Float)=1 _Smooth("Smoothness x",Float)=1 _Sat("Texture colour amount",Range(0,1))=1 _Uv("Uses uv",Float)=0 _Gain("Light",Float)=1 }
 SubShader { Tags{"RenderType"="Opaque"} LOD 300
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
 #pragma target 3.5
 #include "Common.cginc"
 sampler2D _MainTex,_BumpMap,_Arm; float _Wet; fixed4 _Color; float _Scale,_Bump,_Smooth,_Sat,_Uv,_Gain;
 struct Input { float3 worldPos; float4 color:COLOR; float2 hw; float2 pl; float up; };
 void vert(inout appdata_full v,out Input o){ UNITY_INITIALIZE_OUTPUT(Input,o); float3 n=UnityObjectToWorldNormal(v.normal), w=mul(unity_ObjectToWorld,v.vertex).xyz;
  float3 t=abs(n.y)>.9?float3(1,0,0):normalize(cross(n,float3(0,1,0))); float3 b=abs(n.y)>.9?float3(0,0,1):float3(0,1,0); if(_Uv>.5) t=normalize(cross(n,float3(0,1,0))+float3(1e-4,0,0));
  o.pl=_Uv>.5?v.texcoord.xy:float2(dot(w,t),dot(w,b)); o.hw=v.texcoord.xy; o.up=n.y; v.tangent=float4(mul((float3x3)unity_WorldToObject,t),1); }
 void surf(Input IN, inout SurfaceOutputStandard o){
  float2 q=IN.pl/_Scale; half3 c=tex2D(_MainTex,q).rgb, r=tex2D(_Arm,q).rgb; half3 nn=UnpackNormal(tex2D(_BumpMap,q)); nn.xy*=_Bump; o.Normal=normalize(nn);
  half ao=IN.color.a; half l=dot(c,half3(.3,.59,.11)); c=lerp(l.xxx,c,_Sat)*_Gain; half3 paint=GammaToLinearSpace(IN.color.rgb);
  float big=n31(IN.worldPos*.23)*.7+n31(IN.worldPos*1.1)*.3; half3 a=c*paint*lerp(.82,1.1,big);
  if(_Uv<.5){
   float s=n31(float3(IN.pl.x*3.1,IN.worldPos.y*.35,3)), s2=n31(float3(IN.pl.x*9,IN.worldPos.y*.8,9));
   float run=saturate(1-IN.hw.y/(.5+s*2.6))*saturate(s*1.5-.35)*(.55+.45*s2);        // rain marks from the top
   float dust=saturate(1-IN.hw.x/(.28+.75*n31(IN.worldPos*1.7)));                     // splashes of earth at the bottom
   float bare=smoothstep(.735,.80,n31(IN.worldPos*.9+17)*.72+n31(IN.worldPos*4.3)*.28)*saturate(1.9-IN.hw.x*.55); // paint that came off
   a=lerp(a,c*half3(.50,.47,.42),bare*.7); a=lerp(a,c*half3(.20,.19,.165),run*.42); a=lerp(a,c*half3(.33,.235,.15),dust*.42); }
  else { float m=smoothstep(.55,.8,n31(IN.worldPos*.55+5)*.6+n31(IN.worldPos*3.1)*.4); a=lerp(a,c*half3(.20,.19,.15),m*.55); }
  float oc=RoomOcc(IN.worldPos), wet=_Wet*saturate(IN.up*1.4-.35)*step(.93,oc);
  o.Albedo=a*lerp(.62,1,ao)*(1-wet*.35)*_Color.rgb; o.Smoothness=lerp(saturate((1-r.g)*_Smooth),.75,wet*.7); o.Metallic=0; o.Occlusion=r.r*ao*oc; o.Alpha=1; }
 ENDCG }
 FallBack "Diffuse" }
