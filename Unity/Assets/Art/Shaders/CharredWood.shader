Shader "Werewolf/CharredWood"
{
 Properties { _Coal("Coal bed", Float)=0 }
 SubShader {
 Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
 Pass {
 Tags { "LightMode"="UniversalForward" }
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 struct A { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; };
 struct V { float4 p:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; };
 CBUFFER_START(UnityPerMaterial)
 float _Coal;
 CBUFFER_END
 float hash(float3 p) { return frac(sin(dot(p,float3(127.1,311.7,74.7)))*43758.5453); }
 V vert(A i) { V o;o.p=TransformObjectToHClip(i.p.xyz);o.world=TransformObjectToWorld(i.p.xyz);o.normal=TransformObjectToWorldNormal(i.n);return o; }
 half4 frag(V i):SV_Target {
 float3 p=i.world*float3(29,16,29);float3 cell=floor(p), f=frac(p);
 float nearest=10,second=10;
 for(int z=-1;z<=1;z++) for(int y=-1;y<=1;y++) for(int x=-1;x<=1;x++) {
 float3 offset=float3(x,y,z);float3 rnd=float3(hash(cell+offset),hash(cell+offset+13.7),hash(cell+offset+27.1));
 float d=length(offset+rnd*.8+.1-f);
 if(d<nearest) {second=nearest;nearest=d;} else second=min(second,d);
 }
 float crack=1-smoothstep(.012,.06,second-nearest);
 float heat=saturate(1-length(i.world.xz)*1.65)* (1-smoothstep(.25,.75,i.world.y));
 float variation=.55+.45*sin(i.world.x*26+i.world.z*18+sin(_Time.y*.75+i.world.y*18));
 float glow=crack*pow(heat,2.2)*variation;
 glow=lerp(glow,heat*(.18+.82*crack)*variation,_Coal);
 Light sun=GetMainLight();float3 n=normalize(i.normal);
 float3 light=SampleSH(n)+sun.color*saturate(dot(n,sun.direction));
 float ash=hash(floor(i.world*105));
 float3 body=lerp(float3(.014,.009,.006),float3(.058,.042,.029),ash)*(.25+light);
 return half4(body+float3(1.8,.25,.012)*glow,1);
 }
 ENDHLSL
 }
 }
}
