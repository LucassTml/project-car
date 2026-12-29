// Window glass: tinted, mirror-like at shallow angles, dusty when the car is.
Shader "BR/CarGlass" {
 Properties { _Color("Tint",Color)=(.055,.085,.08,.30) _Dirt("Dirt",Range(0,1))=0 _Wb("Half wheelbase",Float)=1.2 [HideInInspector] _WashTex("Wash",2D)="white"{} [HideInInspector] _WashOn("Wash on",Float)=0 }
 SubShader { Tags{"Queue"="Transparent" "RenderType"="Transparent"} ZWrite Off Cull Off
 CGPROGRAM
 #pragma surface surf StandardSpecular alpha:premul vertex:vert
 #pragma target 3.5
 #include "CarCommon.cginc"
 half4 _Color; struct Input { float3 op; float3 on; float3 worldPos; float3 viewDir; float facing:VFACE; };
 void vert(inout appdata_full v,out Input o){ UNITY_INITIALIZE_OUTPUT(Input,o); o.op=CarPos(v); o.on=v.normal; }
 void surf(Input IN, inout SurfaceOutputStandardSpecular o){
  half f=IN.facing>0?1:-1; o.Normal=half3(0,0,f); half inside=f<0; half dust=saturate(_Dirt*(.12+.55*n31(IN.op*4)*n31(IN.op*19)*2)); half2 ws=WashAt(IN.op,normalize(IN.on)); dust*=ws.r; half fo=Suds(IN.op,ws.g); half wipe=1; o.Albedo=lerp(_Color.rgb,DirtCol(IN.op),dust); o.Specular=inside?.012:.06; o.Smoothness=lerp(.97,.3,dust); o.Alpha=saturate(_Color.a*(inside?.35:1)+dust*.55); o.Occlusion=RoomOcc(IN.worldPos); o.Albedo=lerp(o.Albedo,SudsCol(IN.op),fo); o.Alpha=lerp(o.Alpha,.96,fo); o.Smoothness=lerp(o.Smoothness,.45,fo);
 }
 ENDCG } }
