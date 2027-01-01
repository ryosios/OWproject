Shader "UnityCity/Plaster"
{
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
  Pass
  {
   Tags { "LightMode"="SRPDefaultUnlit" }
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct V { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; float4 tint:TEXCOORD3; float4 mask:COLOR; float4 effects:TEXCOORD2; float2 profile:TEXCOORD1; };
   struct F { float4 p:SV_POSITION; float3 n:TEXCOORD4; float2 uv:TEXCOORD0; float4 tint:TEXCOORD3; float4 mask:COLOR; float4 effects:TEXCOORD2; float2 profile:TEXCOORD1; };
   F vert(V v)
   {
       F o;
       o.p=TransformObjectToHClip(v.p.xyz);
       o.n=TransformObjectToWorldNormal(v.n);
       o.uv=v.uv;
       o.tint=v.tint;
       o.mask=v.profile.x>.5?v.effects:v.mask;
       o.effects=0;
       o.profile=v.profile;
       return o;
   }
   half4 frag(F i):SV_Target
   {
       float grain=frac(52.982*frac(dot(floor(i.uv*64)+i.profile.y,float2(.06711,.00583))));
       float light=.64+.36*dot(normalize(i.n),normalize(float3(-.45,.85,-.4)));
       float3 baseColor=i.tint.rgb;
       float flecks=smoothstep(.22,.79,grain);
       baseColor=lerp(baseColor,float3(.29,.072,.022),i.mask.r*flecks);
       baseColor=lerp(baseColor,float3(.44,.40,.35),i.mask.b*flecks);
       baseColor*=1-i.mask.g*(.45+.38*grain);
       baseColor=lerp(baseColor,float3(.65,.59,.47),i.mask.a*(.24+.36*grain));
       return half4(baseColor*light,1);
   }
   ENDHLSL
  }
 }
}
