// Anime shading. Used plainly (props: _Color, _MainTex, _Outline...) and by the baked characters (_Char = 1), whose vertex data says what is what:
// colour.r = surface (0 skin, .25 cloth, .5 hair, .75 metal, 1 eyes/glow), colour.g = outline width, colour.b = own shadow, tangent.xyz = smoothed normal, uv2 = angel ring coordinate.
// Girl.cs feeds per person: _Sun (is the head in the sun), nearest lamps (_LP/_LC), head axes.
Shader "BR/Toon" {
 Properties { _Color("Color",Color)=(1,1,1,1) _MainTex("Tex",2D)="white"{} _Shade("Shade",Color)=(.82,.7,.76,1) _Cutoff("Cutoff",Range(0,1))=.5
  _Rim("Rim",Range(0,1))=.25 _Outline("Outline",Range(0,.01))=.0010 _OutlineColor("OutlineColor",Color)=(.25,.12,.16,1)
  _Src("Src",Float)=1 _Dst("Dst",Float)=0 _ZW("ZWrite",Float)=1 _Cull("Cull",Float)=2 _Unlit("Unlit",Range(0,1))=0
  _Char("Character",Float)=0 _Far("Plain shading",Float)=0 _Face("Face",Float)=0 _Sun("In the sun",Range(0,1))=1 _Lamps("Has lamps",Float)=0 _Studio("Studio light",Range(0,1))=0 _Glow("Glow",Range(0,4))=0 _Ring("Hair ring",Range(0,1))=.5 _Dye("Cloth dye",Color)=(1,1,1,1) _HairA("Hair dye dark (a = amount)",Color)=(0,0,0,0) _HairB("Hair dye light",Color)=(1,1,1,1) _Glove("Gloves (a = on)",Color)=(0,0,0,0) }
 SubShader { Tags{"RenderType"="Opaque"}
 CGINCLUDE
 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 #include "AutoLight.cginc"
 #include "Common.cginc"
 sampler2D _MainTex; float4 _MainTex_ST; fixed4 _Color,_Shade,_OutlineColor; float _Cutoff,_Rim,_Outline,_Unlit,_Char,_Face,_Sun,_Lamps,_Studio,_Glow,_Ring;
 float4 _LP[3],_LC[3]; fixed4 _Dye,_HairA,_HairB,_Glove;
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
 // Far people and slow PCs: same colours, one lamp, no highlights, no rim.
 float _Far;
 fixed4 Plain(o i,fixed4 c,float3 n,float3 L,float at,float occ){
  float k=i.c.r, skin=step(k,.12), hair=step(.4,k)*step(k,.6), cloth=step(.12,k)*step(k,.4), g=max(c.r,max(c.g,c.b))+.02; c.rgb*=lerp(1,_Dye.rgb,cloth);
  if(hair*_HairA.a>.5) c.rgb=lerp(_HairA.rgb,_HairB.rgb,saturate(dot(c.rgb,float3(.3,.59,.11))*1.25-.12));
  at=lerp(at,_Sun,_Face); float h=min(dot(n,L)*.5+.5,lerp(.18,1,i.c.b)), lit=smoothstep(.45,.54,h)*at; float3 sh=c.rgb*lerp(lerp(1,saturate(c.rgb/g),.4)*float3(.74,.70,.86),float3(.95,.76,.73),skin);
  float3 li=_LightColor0.rgb*lerp(.30*lerp(.18,1,occ),.66,lit*.8+.2*at)+Ambient(i.w)*.8; if(_Lamps>.5) for(int q=0;q<2;q++){ float3 d=_LP[q].xyz-i.w; float dd=dot(d,d)*_LP[q].w*_LP[q].w, x=saturate(1-dd); li+=_LC[q].rgb*(x*x/(1+dd*5))*.8; }
  li=max(Soft(li),float3(.125,.13,.18)); c.rgb=lerp(sh,c.rgb,lit)*li*(1+hair*.12); return c; }
 // Characters: one wide clean light area, a coloured edge and one saturated shade that never turns grey.
 fixed4 Person(o i,fixed4 c,float3 n,float3 V,float3 L,float at,float occ){
  float k=i.c.r, skin=step(k,.12), hair=step(.4,k)*step(k,.6), metal=step(.65,k)*step(k,.85), eye=max(step(.9,k),_Unlit), cloth=1-max(max(skin,hair),max(metal,eye)), gloss=i.c.a*cloth;
  if(skin*i.c.a*_Glove.a>.5){ skin=0; cloth=1; gloss=.25; c.rgb=_Glove.rgb*lerp(.82,1.06,dot(c.rgb,.33)); }
  if(hair*_HairA.a>.5){ float hl=dot(c.rgb,float3(.3,.59,.11)); c.rgb=lerp(_HairA.rgb,_HairB.rgb,saturate(hl*1.25-.12))*lerp(.9,1.12,hl); }
  float3 sun=_LightColor0.rgb*(1-_Studio); c.rgb*=lerp(1,_Dye.rgb,cloth);
  at=lerp(at,_Sun,_Face); if(_Studio>.5){ L=normalize(_LP[0].xyz-i.w); at=1; } if(_Face>.5) L=normalize(float3(L.x,L.y*.30,L.z)); if(hair>.5) L=normalize(float3(L.x,L.y*.7,L.z));
  float h=dot(n,L)*.5+.5, own=i.c.b; h=min(h,lerp(.18,1,own));                      // baked creases fall into the shade first
  float soft=skin*.055+hair*.02; float day=smoothstep(.455-soft,.525+soft,h), deep=1-smoothstep(.16,.36,h); float lit=day*at;
  // shade = own colour squared a little (richer), tinted: peach on skin, violet on cloth, deep hue on hair
  float g=dot(c.rgb,float3(.3,.59,.11)); float3 sq=c.rgb*lerp(1,saturate(c.rgb/(max(c.r,max(c.g,c.b))+.02)),.42);
  float3 sh1=c.rgb*skin*float3(.955,.765,.735)+sq*hair*float3(.76,.68,.83)+sq*cloth*float3(.76,.72,.88)+c.rgb*metal*float3(.62,.64,.76)+c.rgb*eye*float3(.93,.88,.94);
  float3 sh2=sh1*lerp(float3(.80,.78,.90),float3(.93,.84,.86),skin);
  float3 col=lerp(lerp(sh1,sh2,deep),c.rgb,lit); float top=smoothstep(.70,.80,h)*lit, low=(1-_Face)*(1-_Studio)*saturate(-(i.w.y-unity_ObjectToWorld._m13)*1.15);   // fully lit planes get a third, lighter tone; colour cools towards the feet
  col*=1+top*(cloth*.10+skin*(1-_Face)*.05+hair*.05); col*=lerp(1,float3(.80,.79,.91),low*(cloth+skin*.45));
  float edge=lit*(1-lit)*4; col=lerp(col,c.rgb*float3(1.10,.80,.72),edge*skin*.75); col=lerp(col,sq*float3(1.02,.90,.98),edge*cloth*.35);   // light bleeding through at the border
  float3 amb=Ambient(i.w)*(1-_Studio); float open=lerp(.18,1,occ);
  float3 li=sun*lerp(.30*open,.66,lit*.8+.2*at)+amb*.80, lamp=i.pl*.7, back=0;
  if(_Lamps>.5||_Studio>.5) for(int q=0;q<3;q++){ float3 d=_LP[q].xyz-i.w; float dd=dot(d,d), rg=_LP[q].w, x=saturate(1-dd*rg*rg); x*=x; d/=sqrt(dd+1e-4); if(_Face>.5) d=normalize(float3(d.x,d.y*.35,d.z)); float hh=dot(n,d)*.5+.5; float3 e=_LC[q].rgb*(x/(1+dd*rg*rg*5)); lamp+=e*lerp(float3(.60,.52,.58)+.10*skin*float3(1,.2,.1),1,smoothstep(.40-soft,.56+soft,hh)); back+=e*saturate(-dot(d,V)); }
  li+=lamp; li=Soft(li); li=max(li,float3(.125,.13,.18)+.05*skin); float lum=dot(li,float3(.3,.59,.11)); col*=li;
  float nv=saturate(dot(n,V)), fres=1-nv; float3 key=sun*at*open+lamp*.9+amb*.35+_Studio*.35, H=normalize(L+V);
  if(hair>.5){
   // highlight band that slides with the view: crisp on top, melting downwards, broken up per lock; a fainter one below
   float id=i.u.w, el=i.u.z, jag=sin(id*37.7)*.020+sin(id*91.3+1)*.012+sin(id*13)*.022, e0=.43+V.y*.32, y=el-e0-jag, w=.075+.02*sin(id*23+2), front=smoothstep(.12,.62,nv);
   float band=smoothstep(-w,-.005,y)*(1-smoothstep(.006,.022,y))*front, low=smoothstep(.028,.0,abs(y+.17))*front*.35;
   float3 hc=lerp(c.rgb/(max(c.r,max(c.g,c.b))+.05),1,.42); col+=hc*(band*(.55+.45*saturate(y/w+1))+low)*_Ring*1.05*li*lerp(.40,1,lit);
   col*=lerp(1,.80,smoothstep(.15,-.35,dot(n,normalize(V+float3(0,.6,0)))));       // inner side of the locks
   col+=c.rgb*hair*pow(fres,3)*.16*key; }
  if(metal>.5){ float3 R=reflect(-V,n); float m=smoothstep(-.1,.15,R.y)*.55+smoothstep(.45,.6,R.y)*.5+smoothstep(.0,-.5,R.y)*.12; col=c.rgb*li*(.45+m*.95)+smoothstep(.93,.97,dot(n,H))*key*.8+c.rgb*pow(fres,3)*.4*key; }
  if(gloss>.01){ float3 R=reflect(-V,n); float s=smoothstep(.86,.95,dot(n,H)), sky=smoothstep(.25,.75,R.y)*.22+smoothstep(.70,.76,R.y)*.12; col+=(s*.42*lit+sky*(.35+.65*lit))*gloss*key*lerp(1,c.rgb*2,.35); }
  col+=(c.rgb*.85+.05)*cloth*(1-gloss)*pow(fres,2.2)*(.16+.26*lit)*key;               // nap of the fabric
  if(eye>.5) col=c.rgb*max(li*1.18,lerp(.36,.55,_Studio))+c.rgb*_Glow*step(.9,k)*(1-_Face);
  if(skin>.5) col+=c.rgb*float3(.26,.07,.05)*smoothstep(.35,.95,fres)*lum*.7+smoothstep(.90,.99,dot(n,H))*key*c.rgb*.05*(1-_Face);
  // rim: a clean line on the lit side, and light from behind catches the outline
  float rim=smoothstep(.64,.73,fres)*saturate(n.y*.5+.75); float side=saturate(dot(n,L)*.9+.35); float3 rc=lerp(c.rgb*1.35+.05,1,.38*lerp(.30,1,saturate(g*2)));   // dark cloth gets a coloured edge, not a white line
  col+=rim*rc*_Rim*(key*(.25+.85*side)+amb*.25*open+back*1.4)*(cloth*.55+hair*.60+skin*lerp(.42,.22,_Face));
  c.rgb=col; return c; }
 fixed4 f(o i,fixed face:VFACE):SV_Target{
  fixed4 c=tex2D(_MainTex,i.u.xy)*_Color; clip(c.a-_Cutoff);
  float3 n=normalize(i.n)*(face>0?1:-1), V=normalize(_WorldSpaceCameraPos-i.w), L=normalize(_WorldSpaceLightPos0.xyz+float3(0,1e-4,0)); UNITY_LIGHT_ATTENUATION(at,i,i.w); float occ=RoomOcc(i.w);
  if(_Char>.5){ if(_Far>.5) c=Plain(i,c,n,L,at,occ); else c=Person(i,c,n,V,L,at,occ); UNITY_APPLY_FOG(i.fogCoord,c); return c; }
  float3 sun=_LightColor0.rgb*(1-_Studio); float r=Ramp(dot(n,L)*.5+.5), lit=r*at; float3 sh1=_Shade.rgb, sh2=_Shade.rgb*.85, tone=lerp(sh2,sh1,saturate(lit*2+.55*step(.01,r)*(1-at)+.15)); tone=lerp(tone,1,smoothstep(.5,1,lit));
  float3 amb=Ambient(i.w)*(1-_Studio); float open=lerp(.18,1,occ); float3 li=tone*(sun*lerp(.26*open,.64,lerp(at*.75+.25*at*r,at,.5))+amb*.78), lamp=i.pl*.7;
  if(_Lamps>.5||_Studio>.5) for(int q=0;q<3;q++){ float3 d=_LP[q].xyz-i.w; float dd=dot(d,d); float rg=_LP[q].w; float x=saturate(1-dd*rg*rg); x*=x; d/=sqrt(dd+1e-4); float h=dot(n,d)*.5+.5; lamp+=_LC[q].rgb*(x/(1+dd*rg*rg*5))*lerp(sh1*.62,1,smoothstep(.42,.58,h)); }
  li+=lamp; li=Soft(li); li=max(li,float3(.115,.12,.17)); float fres=1-saturate(dot(n,V)); float3 key=sun*at*open+lamp*.9+amb*.35+_Studio*.35; float rim=smoothstep(.62,.82,fres)*(.35+.65*saturate(dot(n,L)*.8+.45))*saturate(n.y*.6+.7);
  float3 col=c.rgb*li; col=lerp(col+rim*_Rim*key*.5,c.rgb*max(li,.55),_Unlit);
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
 fixed4 f(o i):SV_Target{ fixed4 c=tex2D(_MainTex,i.u.xy); clip(c.a-_Cutoff); float3 t=c.rgb; if(_Char>.5){ float3 q=t*saturate(t/(max(t.r,max(t.g,t.b))+.03)); t=lerp(t*.72,lerp(q*float3(.40,.32,.44),t*float3(.66,.33,.30),step(i.li.w,.12)),i.u.z); } else t=t*_Color.rgb*_OutlineColor.rgb; c.rgb=t*max(i.li.rgb,.12); UNITY_APPLY_FOG(i.fogCoord,c); return c; }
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
