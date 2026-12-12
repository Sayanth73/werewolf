Shader "Werewolf/AlmaLit"
{
    Properties
    {
        _BaseColor("glTF baseColorFactor (linear)", Vector) = (1,1,1,1)
        [Toggle] _UseVertexColor("Primitive has COLOR_0", Float) = 1
        _WeaveStrength("Subtle fabric albedo variation", Range(0,0.03)) = 0
        _Metallic("glTF metallicFactor", Range(0,1)) = 0
        _Smoothness("1 - glTF roughnessFactor", Range(0,1)) = 0.5
        _EmissionColor("glTF effective emission (linear HDR)", Vector) = (0,0,0,1)
        [HideInInspector] _Cull("Cull", Float) = 0
        [HideInInspector] _Surface("Surface", Float) = 0
        [HideInInspector] _Cutoff("Cutoff", Range(0,1)) = 0.5
        [HideInInspector] _BaseMap("Base Map", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" }
        LOD 250
        Cull Off
        ZWrite On

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex AlmaVertex
            #pragma fragment AlmaFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _EmissionColor;
                half _Metallic;
                half _Smoothness;
                half _UseVertexColor;
                half _WeaveStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv1 : TEXCOORD1;
                float2 uv2 : TEXCOORD2;
                float3 bindPosition : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                float4 shadowCoord : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                half3 vertexLighting : TEXCOORD4;
                DECLARE_LIGHTMAP_OR_SH(lightmapUV, vertexSH, 5);
                float3 bindPosition : TEXCOORD7;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings AlmaVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normal = GetVertexNormalInputs(input.normalOS);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = normal.normalWS;
                output.color = input.color;
                output.bindPosition = input.bindPosition;
                output.shadowCoord = GetShadowCoord(position);
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                output.vertexLighting = VertexLighting(position.positionWS, normal.normalWS);
                OUTPUT_LIGHTMAP_UV(input.uv1, unity_LightmapST, output.lightmapUV);
                OUTPUT_SH(normal.normalWS, output.vertexSH);
                return output;
            }

            half4 AlmaFragment(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                // Backfaces need the reversed normal for correct two-sided lighting.
                half3 normalWS = NormalizeNormalPerPixel(input.normalWS * (IS_FRONT_VFACE(face, 1.0h, -1.0h)));
                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.normalWS = normalWS;
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                #if defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                    lighting.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #else
                    lighting.shadowCoord = input.shadowCoord;
                #endif
                lighting.fogCoord = input.fogFactor;
                lighting.vertexLighting = input.vertexLighting;
                lighting.bakedGI = SAMPLE_GI(input.lightmapUV, input.vertexSH, normalWS);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                lighting.shadowMask = SAMPLE_SHADOWMASK(input.lightmapUV);

                SurfaceData surface = (SurfaceData)0;
                // COLOR_0 is glTF linear vertex data. A missing channel uses white only
                // when the importer explicitly sets _UseVertexColor to zero.
                surface.albedo = _BaseColor.rgb * lerp(half3(1,1,1), input.color.rgb, saturate(_UseVertexColor));
                [branch] if (_WeaveStrength > 0)
                {
                    // TEXCOORD3 holds bind-space metres. Fade the phase by its pixel footprint
                    // before evaluating sine, avoiding shimmer as the character recedes.
                    float3 phase = input.bindPosition * 520.0;
                    float3 footprint = fwidth(phase);
                    half fade = saturate(1.0 - max(footprint.x, max(footprint.y, footprint.z)) / 3.14159265);
                    half weave = (sin(phase.x) * sin(phase.y) + sin(phase.y) * sin(phase.z) + sin(phase.z) * sin(phase.x)) / 3.0;
                    surface.albedo *= 1.0 + _WeaveStrength * fade * weave;
                }
                surface.alpha = 1;
                surface.metallic = _Metallic;
                surface.specular = half3(0,0,0);
                surface.smoothness = _Smoothness;
                surface.normalTS = half3(0,0,1);
                surface.occlusion = 1;
                surface.emission = _EmissionColor.rgb;
                half4 result = UniversalFragmentPBR(lighting, surface);
                result.rgb = MixFog(result.rgb, lighting.fogCoord);
                return half4(result.rgb, 1);
            }
            ENDHLSL
        }

        // These URP passes use _Cull=0 and the same opaque geometry. They do not
        // change the vertex tint, which affects lighting but not depth or shadows.
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack "Universal Render Pipeline/Lit"
}
