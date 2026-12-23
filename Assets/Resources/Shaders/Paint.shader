// Car paint: base coat with metal flake under a clear coat, second colour for two-tone bodies, dust, mud and rust.
// Vertex colour: r = shade of folded edges, g = second colour.
Shader "BR/Paint" {
 Properties { _Color("Color",Color)=(.8,.1,.1,1) _Color2("Second",Color)=(.9,.9,.85,1) _Flake("Flake",Range(0,1))=.3 _Glossiness("Smooth",Range(0,1))=.93 _Dirt("Dirt",Range(0,1))=0 _Rust("Rust",Range(0,1))=0 _Fade("Sun fade",Range(0,1))=0 _Wb("Half wheelbase",Float)=1.2 }
 SubShader { Tags{"RenderType"="Opaque"} LOD 200
 CGPROGRAM
 #pragma surface surf StandardSpecular fullforwardshadows addshadow vertex:vert
 #pragma target 3.5
 #include "../Models/cars/CarCommon.cginc"
 fixed4 _Color,_Color2; half _Flake,_Glossiness,_Rust,_Fade;
 struct Input { float3 op; float3 on; float3 worldPos; float3 viewDir; float4 vc; };
 void vert(inout appdata_full v,out Input o){ UNITY_INITIALIZE_OUTPUT(Input,o); o.vc=v.color; o.op=CarPos(v); o.on=v.normal; }
 void surf(Input IN, inout SurfaceOutputStandardSpecular o){
  half3 c=lerp(_Color.rgb,_Color2.rgb,step(.5,IN.vc.g)); half ndv=saturate(dot(normalize(IN.viewDir),o.Normal));
  float dist=length(_WorldSpaceCameraPos-IN.worldPos); half fl=h31(floor(IN.op*900)); half fine=saturate(1-dist/7)*_Flake;
  half3 base=c*lerp(1,.55+.45*ndv*ndv,_Flake); base+=c*fine*(fl-.5)*.55; o.Emission=0;
  half spec=.05+_Flake*.05+.12*pow(1-ndv,4); half sm=_Glossiness;
  half3 n=normalize(IN.on); half up=saturate(n.y);
  // faded roof and bonnet of cars that live in the sun
  half fd=_Fade*up*saturate(n31(IN.op*2.3)*1.3); base=lerp(base,lerp(dot(base,.333).xxx,1,.35)*.9,fd*.55); sm=lerp(sm,.45,fd);
  half r=RustMask(IN.op,n,_Rust); half rt=n31(IN.op*70); half3 rc=lerp(half3(.16,.055,.02),half3(.42,.17,.055),rt); base=lerp(base,rc,r); sm=lerp(sm,.12,r); spec=lerp(spec,.02,r);
  half d=DirtMask(IN.op,n); base=lerp(base,DirtCol(IN.op),d); sm=lerp(sm,.1,saturate(d*1.35)); spec=lerp(spec,.015,d);
  half ed=lerp(.25,1,IN.vc.r); o.Albedo=base*ed; o.Specular=spec*ed; o.Smoothness=sm; o.Occlusion=RoomOcc(IN.worldPos)*ed; o.Alpha=1;
 }
 ENDCG }
 FallBack "Diffuse" }
