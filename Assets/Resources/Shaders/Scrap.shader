// Old car bodies: vertex colour = paint, vertex alpha = how rusty. Rust and grime come from one tiling texture projected from world space. Seen from both sides (open shells have no inner skin).
Shader "BR/Scrap" {
 Properties { _MainTex("Rust",2D)="white"{} _BumpMap("Normal",2D)="bump"{} _Arm("Paint grime, Rust roughness, Rust mask",2D)="white"{} _Scale("Metres per repeat",Float)=1.6 _Bump("Bump",Float)=1 }
 SubShader { Tags{"RenderType"="Opaque"} Cull Off LOD 300
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
 #pragma target 3.5
 #include "Common.cginc"
 sampler2D _MainTex,_BumpMap,_Arm; float _Wet,_Scale,_Bump;
 struct Input { float3 worldPos; float4 color:COLOR; float face:VFACE; float3 worldNormal; INTERNAL_DATA };
 void vert(inout appdata_full v){ float3 a=abs(v.normal.y)>.9?float3(1,0,0):float3(0,1,0); v.tangent=float4(normalize(cross(a,v.normal)),1); }
 void surf(Input IN, inout SurfaceOutputStandard o){
  float3 N=normalize(WorldNormalVector(IN,float3(0,0,1))); float3 p=IN.worldPos/_Scale, w=pow(abs(N),6); w/=w.x+w.y+w.z;
  half3 c=tex2D(_MainTex,p.zy).rgb*w.x+tex2D(_MainTex,p.xz).rgb*w.y+tex2D(_MainTex,p.xy).rgb*w.z, r=tex2D(_Arm,p.zy).rgb*w.x+tex2D(_Arm,p.xz).rgb*w.y+tex2D(_Arm,p.xy).rgb*w.z;
  half3 n=UnpackNormal(tex2D(_BumpMap,abs(N.y)>.6?p.xz:abs(N.x)>.6?p.zy:p.xy)); half a=IN.color.a, big=n31(IN.worldPos*1.7)*.6+n31(IN.worldPos*4.3)*.4;
  half k=smoothstep(-.06,.09,a*1.25-.12-lerp(r.b,big,.45)); half edge=saturate(k*(1-k)*4);
  half3 paint=GammaToLinearSpace(IN.color.rgb)*lerp(.45,1.08,r.r); half dust=saturate(N.y*.6+.1)*.28; paint=lerp(paint,half3(.32,.24,.16),dust*(1-r.r*.5));
  half3 rust=c*lerp(.75,1.15,big); o.Albedo=lerp(paint,rust,k)*(1-edge*.3); n.xy*=_Bump*lerp(.12,1,k); n.z=max(n.z,.2); o.Normal=normalize(half3(n.xy,n.z*(IN.face>0?1:-1)));
  float oc=RoomOcc(IN.worldPos), wet=_Wet*saturate(N.y*1.4-.35)*step(.93,oc); o.Metallic=0; o.Smoothness=lerp(lerp(.46*r.r,1-r.g,k),.8,wet*.6); o.Albedo*=(1-wet*.3)*(IN.face>0?1:.45); o.Occlusion=oc*(IN.face>0?1:.5); o.Alpha=1; }
 ENDCG }
 FallBack "Diffuse" }
