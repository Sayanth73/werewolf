Shader "Werewolf/CampfireParticle"
{
 Properties {
  _MainTex("Original flame flipbook", 2D) = "white" {}
  _Mode("0 flame, 1 smoke, 2 ember", Float) = 0
 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
  Blend SrcAlpha OneMinusSrcAlpha
  ZWrite Off Cull Off
  Pass {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct Attributes { float4 positionOS:POSITION; float4 color:COLOR; float4 uv:TEXCOORD0; float blend:TEXCOORD1; };
   struct Varyings { float4 positionCS:SV_POSITION; float4 color:COLOR; float4 uv:TEXCOORD0; float blend:TEXCOORD1; };
   TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
   CBUFFER_START(UnityPerMaterial)
   float _Mode;
   CBUFFER_END
   Varyings vert(Attributes i) { Varyings o; o.positionCS=TransformObjectToHClip(i.positionOS.xyz); o.color=i.color; o.uv=i.uv; o.blend=i.blend; return o; }
   half4 frag(Varyings i):SV_Target {
    if (_Mode < .5) {
     half4 a=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv.xy);
     half4 b=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv.zw);
     return lerp(a,b,saturate(i.blend))*i.color;
    }
    float2 q=i.uv.xy*2-1;
    float r=length(q);
    float alpha=pow(saturate(1-r*r),_Mode > 1.5 ? 2.0 : 2.7);
    return half4(i.color.rgb,alpha*i.color.a);
   }
   ENDHLSL
  }
 }
}
