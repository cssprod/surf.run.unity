Shader "SurfRun/Cove" {
 Properties {
  _MainTex ("Paint", 2D) = "white" {}
  _Color ("Tint", Color) = (1,1,1,1)
  _Ocean ("Ocean", Float) = 0
  _Sea ("Sea", Color) = (0,0.3,0.6,1)
  _Sky ("Sky", Color) = (1,0.6,0.4,1)
  _Biome ("Biome", Float) = 0
  _Symbol ("Symbol", Float) = 0
  _Travel ("Travel", Float) = 0
 }
 SubShader {
  Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
  Cull Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _Color;
   float _Ocean, _Travel, _Biome, _Symbol;
   half4 _Sea, _Sky;
   struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0; float3 normal:TEXCOORD1; };
   V vert(appdata_base v) {
    V o;
    o.p = UnityObjectToClipPos(v.vertex);
    o.uv = v.texcoord.xy;
    o.normal = UnityObjectToWorldNormal(v.normal);
    return o;
   }
   half4 frag(V i):SV_Target {
    if (_Ocean > .5) {
     float x = i.uv.x, z = i.uv.y + _Travel;
     float ripple = sin(z*.54 + x*17.)*.04 + sin(x*49. + z*.14)*.025;
     float edge = abs(x) + ripple;
     half3 water = lerp(half3(.018,.20,.48), half3(.015,.74,.78), saturate(edge+.15));
     if (_Biome > .5) water = _Sea.rgb*(.8 + edge*.7 + ripple);
     if (_Biome == 2) water += half3(.02,.75,.62)*smoothstep(.94,1.,sin(x*22.+z*.19+ripple*7.));
     if (_Biome == 3) water += .21*smoothstep(.78,1.,sin(z*1.4+x*16.+ripple*12.));
     if (_Biome == 5) water += half3(.85,.21,.02)*smoothstep(.8,1.,sin(x*19.+z*.21+ripple*16.));
     water += .13 * smoothstep(.965,1.,sin(42.*x + ripple*9. + z*.09));
     water = lerp(water,half3(.85,1,1),smoothstep(.89,.98,edge));
     return half4(lerp(water,_Sky.rgb,smoothstep(70.,145.,i.uv.y)),1);
    }
    float2 q = i.uv*2.-1.;
    if (_Symbol == 10) {
     if (q.y > 0.) clip(1.-dot(q,q));
     else clip(.45+cos(10.*q.x+q.y));
    }
    if (_Symbol == 9 || _Symbol == 14) clip(.88-abs(q.x)-.65*abs(q.y));
    if (_Symbol == 12) clip(.3+.5*step(.1,q.y)-abs(q.x));
    if (_Symbol == 15) clip(.96-abs(q.x)-.35*q.y);
    if (_Symbol == 13 || _Symbol == 16 || _Symbol == 17) clip(.28-abs(q.y+.8*abs(q.x)-.4));
    half4 c = tex2D(_MainTex,i.uv)*_Color;
    clip(c.a-.35);
    c.rgb *= .84+.16*saturate(dot(i.normal,float3(-.3,.8,-.5)));
    return c;
   }
   ENDCG
  }
 }
}
