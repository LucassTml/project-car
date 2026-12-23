// Photo-scanned tiling surfaces, projected from world space (no UVs needed, never stretched). For things that do not move.
Shader "BR/Pbr" {
 Properties { _Color("Tint",Color)=(1,1,1,1) _MainTex("Albedo",2D)="white"{} _BumpMap("Normal",2D)="bump"{} _Arm("AO Rough Metal",2D)="white"{} _Scale("Metres per repeat",Float)=2 _Bump("Bump",Float)=1 _Smooth("Smoothness x",Float)=1 _Sat("Texture colour amount",Range(0,1))=1 _Emission("Emission",Color)=(0,0,0,0) }
 SubShader { Tags{"RenderType"="Opaque"} LOD 300
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
 #pragma target 3.5
 #include "Common.cginc"
 sampler2D _MainTex,_BumpMap,_Arm; float _Wet; fixed4 _Color; float _Scale,_Bump,_Smooth,_Sat; half4 _Emission;
 struct Input { float3 worldPos; float4 color:COLOR; float3 worldNormal; INTERNAL_DATA };
 void vert(inout appdata_full v){ float3 a=abs(v.normal.y)>.9?float3(1,0,0):float3(0,1,0); v.tangent=float4(normalize(cross(a,v.normal)),1); }
 void surf(Input IN, inout SurfaceOutputStandard o){
  float3 T=WorldNormalVector(IN,float3(1,0,0)),B=WorldNormalVector(IN,float3(0,1,0)),N=normalize(WorldNormalVector(IN,float3(0,0,1)));
  float3 p=IN.worldPos/_Scale, w=pow(abs(N),8); w/=w.x+w.y+w.z; float3 s=sign(N);
  float2 ux=float2(p.z*s.x,p.y), uy=p.xz, uz=float2(-p.x*s.z,p.y);
  half4 c=0; half3 r=0; half3 nx=half3(0,0,1),ny=nx,nz=nx;
  if(w.x>.01){ c+=tex2D(_MainTex,ux)*w.x; r+=tex2D(_Arm,ux).rgb*w.x; nx=UnpackNormal(tex2D(_BumpMap,ux)); }
  if(w.y>.01){ c+=tex2D(_MainTex,uy)*w.y; r+=tex2D(_Arm,uy).rgb*w.y; ny=UnpackNormal(tex2D(_BumpMap,uy)); }
  if(w.z>.01){ c+=tex2D(_MainTex,uz)*w.z; r+=tex2D(_Arm,uz).rgb*w.z; nz=UnpackNormal(tex2D(_BumpMap,uz)); }
  nx.xy*=_Bump; ny.xy*=_Bump; nz.xy*=_Bump;
  float3 d=float3(0,nx.y,nx.x*s.x)*w.x+float3(ny.x,0,ny.y)*w.y+float3(-nz.x*s.z,nz.y,0)*w.z;
  float3 wn=normalize(N+d); o.Normal=normalize(float3(dot(wn,normalize(T)),dot(wn,normalize(B)),dot(wn,N)));
  half ao=IN.color.r; half l=dot(c.rgb,half3(.3,.59,.11)); c.rgb=lerp(l.xxx,c.rgb,_Sat);
  float big=n31(IN.worldPos*.23)*.7+n31(IN.worldPos*1.1)*.3; // breaks up visible tiling
  o.Albedo=c.rgb*_Color.rgb*lerp(.86,1.1,big)*lerp(.72,1,ao); o.Smoothness=saturate((1-r.g)*_Smooth); o.Metallic=r.b; float oc=RoomOcc(IN.worldPos); float wet=_Wet*saturate(N.y*1.4-.35)*step(.93,oc); float pud=smoothstep(.5,.62,n31(IN.worldPos*.55)*.65+n31(IN.worldPos*1.9)*.35); o.Albedo*=1-wet*.38; o.Smoothness=lerp(o.Smoothness,lerp(.62,.96,pud),wet); o.Normal=normalize(lerp(o.Normal,float3(dot(N,normalize(T)),dot(N,normalize(B)),1),wet*pud*.92)); o.Occlusion=r.r*ao*oc; o.Emission=_Emission.rgb*c.rgb; o.Alpha=1;
 }
 ENDCG }
 FallBack "Diffuse" }
