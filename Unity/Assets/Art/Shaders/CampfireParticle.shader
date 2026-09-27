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
   float noise2(float2 p) {
    float2 c=floor(p), f=frac(p);f=f*f*(3-2*f);
    float4 h=frac(sin(float4(dot(c,float2(127.1,311.7)),dot(c+float2(1,0),float2(127.1,311.7)),dot(c+float2(0,1),float2(127.1,311.7)),dot(c+1,float2(127.1,311.7))))*43758.5453);
    return lerp(lerp(h.x,h.y,f.x),lerp(h.z,h.w,f.x),f.y);
   }
   float2 warp(float2 uv,float seed) {
    float2 cell=floor(uv*8), q=frac(uv*8);
    float t=_Time.y;
    float2 a=float2(noise2(q*float2(3,5)+float2(seed,-t*1.1)),noise2(q*4+float2(seed+7,-t*.87)))-.5;
    float2 b=float2(noise2(q*float2(7,9)+float2(-t*.21+seed,-t*1.7)),noise2(q*8+float2(seed+23,-t*1.4)))-.5;
    float strength=smoothstep(.08,.8,q.y);
    q+= (a*.19+b*.085)*strength;
    return (cell+clamp(q,.006,.994))/8;
   }
   half4 frag(Varyings i):SV_Target {
    if (_Mode < .5) {
     half4 a=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,warp(i.uv.xy,i.color.b*47));
     half4 b=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,warp(i.uv.zw,i.color.b*47));
     half4 flame=lerp(a,b,saturate(i.blend));
     flame.a=pow(flame.a,1.35); flame.rgb*=1.55;
     return flame*i.color;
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
