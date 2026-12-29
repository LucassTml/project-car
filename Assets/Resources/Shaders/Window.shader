// Windows somebody lives behind (merged, one material for the whole map). Every window has its own hour to switch the light on and to go to bed, some watch television. The hour comes from World/Vivo.cs.
// Vertex colour: r = baked shade, g and b = random numbers of the window. Without them (g = 1) a number is made from the place.
Shader "BR/Window" {
 Properties { _Color("Glass by day",Color)=(.17,.23,.27,1) }
 SubShader { Tags{"RenderType"="Opaque"} LOD 200
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow
 #pragma target 3.5
 #include "Common.cginc"
 fixed4 _Color; float _Hora;
 struct Input { float3 worldPos; float4 color:COLOR; };
 float h1(float3 p){ return frac(sin(dot(p,float3(12.99,78.23,37.7)))*4375.5); }
 void surf(Input IN, inout SurfaceOutputStandard o){
  float3 c=floor(IN.worldPos/3.1+.01); float a=IN.color.g<.998?IN.color.g:h1(c), b=IN.color.g<.998?IN.color.b:h1(c+7);
  float on=17.7+a*2.4, off=21.4+b*4.6, h=_Hora<6?_Hora+24:_Hora, early=step(5+a,_Hora)*step(_Hora,6.2+b*.6)*step(.55,a);
  float lit=saturate(smoothstep(on,on+.03,h)*(1-smoothstep(off,off+.03,h))*step(.12,frac(a*7+b*3))+early), tv=step(.74,frac(a*5.3+b*9.1));
  float t=_Time.y+a*40, f=.55+.45*step(.35,frac(sin(floor(t*1.7))*43.7))*(.75+.25*sin(t*9)); half3 warm=lerp(half3(1,.45,.13),half3(1,.63,.30),frac(b*13)), tel=lerp(half3(.25,.45,1),half3(.6,.75,1),frac(sin(floor(t*.9)+a)*17.3))*f*.8;
  o.Albedo=_Color.rgb*lerp(.72,1,IN.color.r); o.Smoothness=.86; o.Metallic=.1; o.Emission=lit*lerp(warm*.78,tel*.7,tv)*lerp(.75,1,IN.color.r); o.Alpha=1; }
 ENDCG }
 FallBack "Diffuse" }
