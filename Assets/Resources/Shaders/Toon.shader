// Anime shading. Used plainly (props: _Color, _MainTex, _Outline...) and by the baked characters (_Char = 1), whose vertex data says what is what:
// colour.r = surface (0 skin, .25 cloth, .5 hair, .75 metal, 1 eyes/glow), colour.g = outline width, colour.b = own shadow, tangent.xyz = smoothed normal, uv2 = angel ring coordinate.
// Girl.cs feeds per person: _Sun (is the head in the sun), nearest lamps (_LP/_LC), head axes.
Shader "BR/Toon" {
 Properties { _Color("Color",Color)=(1,1,1,1) _MainTex("Tex",2D)="white"{} _Shade("Shade",Color)=(.82,.7,.76,1) _Cutoff("Cutoff",Range(0,1))=.5
  _Rim("Rim",Range(0,1))=.25 _Outline("Outline",Range(0,.01))=.0010 _OutlineColor("OutlineColor",Color)=(.25,.12,.16,1)
  _Src("Src",Float)=1 _Dst("Dst",Float)=0 _ZW("ZWrite",Float)=1 _Cull("Cull",Float)=2 _Unlit("Unlit",Range(0,1))=0
  _Char("Character",Float)=0 _Face("Face",Float)=0 _Sun("In the sun",Range(0,1))=1 _Lamps("Has lamps",Float)=0 _Studio("Studio light",Range(0,1))=0 _Glow("Glow",Range(0,4))=0 _Ring("Hair ring",Range(0,1))=.5 _Dye("Cloth dye",Color)=(1,1,1,1) }
 SubShader { Tags{"RenderType"="Opaque"}
 CGINCLUDE
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 #include "AutoLight.cginc"
 #include "Common.cginc"
 sampler2D _MainTex; float4 _MainTex_ST; fixed4 _Color,_Shade,_OutlineColor; float _Cutoff,_Rim,_Outline,_Unlit,_Char,_Face,_Sun,_Lamps,_Studio,_Glow,_Ring;
 float4 _LP[3],_LC[3]; fixed4 _Dye;
 float3 Ambient(float3 w){ return max(ShadeSH9(float4(0,1,0,1)),ShadeSH9(float4(0,-.2,0,1)))*lerp(.45,1,RoomOcc(w)); }
 float3 Soft(float3 l){ float m=max(l.r,max(l.g,l.b)); return m>.58?l*((.58+(m-.58)/(1+(m-.58)*3.3))/m):l; }  // never burns out
 ENDCG
 Pass { Tags{"LightMode"="ForwardBase"} Cull [_Cull] ZWrite [_ZW] Blend [_Src] [_Dst], One OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex v
 #pragma fragment f
 #pragma multi_compile_fwdbase
 #pragma target 3.5
 #pragma multi_compile_fog
 struct a{float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; float2 uv2:TEXCOORD1; fixed4 col:COLOR;};
 struct o{float4 pos:SV_POSITION; float4 u:TEXCOORD0; float3 n:TEXCOORD1; float3 w:TEXCOORD2; float3 pl:TEXCOORD5; fixed4 c:COLOR; SHADOW_COORDS(3) UNITY_FOG_COORDS(4)};
 struct appv{float4 vertex;};
 o v(a i){ o x; UNITY_INITIALIZE_OUTPUT(o,x); x.pos=UnityObjectToClipPos(i.vertex); x.u=float4(TRANSFORM_TEX(i.uv,_MainTex),i.uv2); x.n=UnityObjectToWorldNormal(i.normal); x.w=mul(unity_ObjectToWorld,i.vertex).xyz; x.c=i.col;
  #ifdef VERTEXLIGHT_ON
  if(_Lamps<.5&&_Studio<.5) x.pl=Shade4PointLights(unity_4LightPosX0,unity_4LightPosY0,unity_4LightPosZ0,unity_LightColor[0].rgb,unity_LightColor[1].rgb,unity_LightColor[2].rgb,unity_LightColor[3].rgb,unity_4LightAtten0,x.w,x.n);
  #endif
  a v=i; TRANSFER_SHADOW(x); UNITY_TRANSFER_FOG(x,x.pos); return x; }
 // two soft steps: 1 lit, .5 shade, 0 deep shade
 float Ramp(float h){ return smoothstep(.47,.545,h)*.55+smoothstep(.24,.34,h)*.45; }
 fixed4 f(o i,fixed face:VFACE):SV_Target{
  fixed4 c=tex2D(_MainTex,i.u.xy)*_Color; clip(c.a-_Cutoff);
  float3 n=normalize(i.n)*(face>0?1:-1), V=normalize(_WorldSpaceCameraPos-i.w), L=normalize(_WorldSpaceLightPos0.xyz+float3(0,1e-4,0));
  float k=i.c.r, skin=_Char*step(k,.12), hair=_Char*step(.4,k)*step(k,.6), metal=_Char*step(.65,k)*step(k,.85), eye=max(_Char*step(.9,k),_Unlit), cloth=1-max(max(skin,hair),max(metal,eye));
  c.rgb*=lerp(1,_Dye.rgb,cloth*_Char); c.rgb=lerp(c.rgb,pow(c.rgb,1.22),skin); UNITY_LIGHT_ATTENUATION(at,i,i.w);
  float3 sun=_LightColor0.rgb*(1-_Studio); float occ=RoomOcc(i.w);
  if(_Char>.5){ at=lerp(at,_Sun,_Face); at=min(at,lerp(1,_Sun,.0)); if(_Face>.5){ L=normalize(float3(L.x,L.y*.45,L.z)); } }
  float nl=dot(n,L)*.5+.5; float r=Ramp(nl*lerp(1,.96,cloth))*lerp(1,i.c.b,_Char);
  float lit=r*lerp(.0,1,at);
  // coloured shade: warm on skin, cool violet on cloth and hair
  float3 sh1=_Char>.5?skin*float3(.90,.66,.62)+hair*float3(.70,.60,.74)+metal*float3(.6,.62,.72)+eye*float3(.86,.80,.86)+cloth*float3(.70,.65,.80):_Shade.rgb;
  float3 sh2=_Char>.5?sh1*lerp(float3(.74,.72,.84),float3(.88,.80,.82),skin):_Shade.rgb*.85;
  float3 tone=lerp(sh2,sh1,saturate(lit*2+ .55*step(.01,r)*(1-at)+.15)); tone=lerp(tone,1,smoothstep(.5,1,lit));
  float edge=smoothstep(.45,.75,lit)*(1-smoothstep(.75,1,lit)); tone=lerp(tone,tone*float3(1.10,.86,.78),edge*skin);       // light bleeding through skin
  float3 amb=Ambient(i.w)*(1-_Studio);
  float open=lerp(.18,1,occ);                                                    // little sunlight reaches a room
  float3 li=tone*(sun*lerp(.26*open,.64,lerp(at*.75+.25*at*r,at,.5))+amb*.78);
  // lamps
  float3 lamp=i.pl*.7;
  if(_Lamps>.5||_Studio>.5) for(int q=0;q<3;q++){ float3 d=_LP[q].xyz-i.w; float dd=dot(d,d); float rg=_LP[q].w; float x=saturate(1-dd*rg*rg); x*=x; d/=sqrt(dd+1e-4); if(_Face>.5) d=normalize(float3(d.x,d.y*.4,d.z)); float h=dot(n,d)*.5+.5; lamp+=_LC[q].rgb*(x/(1+dd*rg*rg*5))*lerp(sh1*.62,1,smoothstep(.42,.58,h)); }
  li+=lamp; li=Soft(li); li=max(li,float3(.115,.12,.17)+.05*skin);
  float lum=dot(li,float3(.3,.59,.11));
  float3 vn=n; float fres=1-saturate(dot(n,V)); float3 key=sun*at*open+lamp*.9+amb*.35+_Studio*.35;
  float rim=smoothstep(.62,.82,fres)*(.35+.65*saturate(dot(n,L)*.8+.45))*saturate(n.y*.6+.7);
  float3 col=c.rgb*li;
  if(_Char>.5){
   // hair: angel ring that slides with the view, broken up per strand, plus a soft sheen
   if(hair>.5){ float id=i.u.w, el=i.u.z; float jag=sin(id*37.7)*.035+sin(id*91.3+1)*.022+sin(id*13)*.03; float e0=.40+V.y*.34; float w=.055+.03*sin(id*23+2); float front=saturate(dot(n,V)*1.5-.25);
    float ring=smoothstep(w,w*.35,abs(el-e0-jag))*front; float ring2=smoothstep(.02,.004,abs(el-e0+.13-jag*.8))*front*.5; float3 hc=lerp(c.rgb,1,.55)*lerp(1,normalize(c.rgb+.05)*1.6,.35); col+=hc*(ring+ring2)*_Ring*.62*li*lerp(.45,1,saturate(lit+.3)); 
    float3 H=normalize(L+V); col+=c.rgb*pow(saturate(1-abs(dot(H,float3(0,1,0))-n.y*.35)),6)*.10*key; }
   if(metal>.5){ float3 R=reflect(-V,n); float g=smoothstep(-.1,.15,R.y)*.55+smoothstep(.45,.6,R.y)*.5+smoothstep(.0,-.5,R.y)*.12; float3 H=normalize(L+V); col=c.rgb*li*(.45+g*.95)+smoothstep(.93,.97,dot(n,H))*key*.8; }
   if(eye>.5) col=c.rgb*max(li*1.16,lerp(.34,.5,_Studio))+c.rgb*_Glow*step(.9,k)*(1-_Face);
   if(skin>.5){ col+=c.rgb*float3(.22,.05,.03)*smoothstep(.35,.95,fres)*lum*.7; }
   col+=rim*_Rim*key*lerp(c.rgb*.9+.12,1,.35)*(cloth*.55+hair*.6+skin*.38);
  } else { col=lerp(col+rim*_Rim*key*.5,c.rgb*max(li,.55),_Unlit); }
  c.rgb=col; UNITY_APPLY_FOG(i.fogCoord,c); return c; }
 ENDCG }
 Pass { Name "OUTLINE" Tags{"LightMode"="Always"} Cull Front ZWrite [_ZW] Blend [_Src] [_Dst], One OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex v
 #pragma fragment f
 #pragma multi_compile_fog
 struct o{float4 pos:SV_POSITION; float3 u:TEXCOORD0; float4 li:TEXCOORD2; UNITY_FOG_COORDS(1)};
 o v(appdata_full i){ o x; float3 w=mul(unity_ObjectToWorld,i.vertex).xyz; float dist=distance(w,_WorldSpaceCameraPos)*1.75/abs(UNITY_MATRIX_P[1][1]); float3 n=UnityObjectToWorldNormal(_Char>.5?i.tangent.xyz:i.normal);
  float wd=_Outline*clamp(dist*.52,.22,2.6)*(_Char>.5?i.color.g*2:1), px=.8*distance(w,_WorldSpaceCameraPos)/(_ScreenParams.y*abs(UNITY_MATRIX_P[1][1]))*2, wn=wd; if(wd>1e-6) wd=max(wd,px); wd*=saturate((30-distance(w,_WorldSpaceCameraPos))/5); w+=n*wd; x.pos=mul(UNITY_MATRIX_VP,float4(w,1));
  // where there is no outline, sit just behind the surface. Never throw single corners off the screen: triangles that are half on, half off become long streaks.
  if(wd<=1e-5){
  #if UNITY_REVERSED_Z
   x.pos.z-=.0004*x.pos.w;
  #else
   x.pos.z+=.0004*x.pos.w;
  #endif
  }
  x.u=float3(TRANSFORM_TEX(i.texcoord,_MainTex),saturate(wn/max(wd,1e-6)*saturate((30-dist)*.1))); float3 l=Ambient(w)*.8+_LightColor0.rgb*lerp(.12,.5,_Sun)*RoomOcc(w); if(_Lamps>.5) for(int q=0;q<3;q++){ float3 d=_LP[q].xyz-w; float dd=dot(d,d)*_LP[q].w*_LP[q].w; float a=saturate(1-dd); l+=_LC[q].rgb*a*a/(1+5*dd)*.7; } x.li=float4(lerp(saturate(l),.95,_Studio),i.color.r); UNITY_TRANSFER_FOG(x,x.pos); return x; }
 fixed4 f(o i):SV_Target{ fixed4 c=tex2D(_MainTex,i.u.xy); clip(c.a-_Cutoff); float3 t=c.rgb; if(_Char>.5) t=lerp(t*.72,lerp(t*t*.42,t*float3(.62,.34,.32),step(i.li.w,.12)),i.u.z); else t=t*_Color.rgb*_OutlineColor.rgb; c.rgb=t*max(i.li.rgb,.12); UNITY_APPLY_FOG(i.fogCoord,c); return c; }
 ENDCG }
 Pass { Tags{"LightMode"="ShadowCaster"} Cull Off
 CGPROGRAM
 #pragma vertex v
 #pragma fragment f
 #pragma multi_compile_shadowcaster
 struct o{V2F_SHADOW_CASTER; float2 u:TEXCOORD1;};
 o v(appdata_base v){ o x; TRANSFER_SHADOW_CASTER_NORMALOFFSET(x) x.u=v.texcoord; return x; }
 fixed4 f(o i):SV_Target{ clip(tex2D(_MainTex,i.u).a*_Color.a-max(_Cutoff,.001)); SHADOW_CASTER_FRAGMENT(i) }
 ENDCG }
 } }
