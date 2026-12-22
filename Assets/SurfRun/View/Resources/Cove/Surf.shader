Shader "SurfRun/Cove" {
 Properties {
  _MainTex ("Paint", 2D) = "white" {}
  _Color ("Tint", Color) = (1,1,1,1)
  _Ocean ("Ocean", Float) = 0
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
   float _Ocean, _Travel;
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
     water += .13 * smoothstep(.965,1.,sin(42.*x + ripple*9. + z*.09));
     water = lerp(water,half3(.85,1,1),smoothstep(.89,.98,edge));
     return half4(lerp(water,half3(1,.67,.42),smoothstep(70.,145.,i.uv.y)),1);
    }
    half4 c = tex2D(_MainTex,i.uv)*_Color;
    clip(c.a-.35);
    c.rgb *= .84+.16*saturate(dot(i.normal,float3(-.3,.8,-.5)));
    return c;
   }
   ENDCG
  }
 }
}
