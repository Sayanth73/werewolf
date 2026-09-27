Shader "Werewolf/VillagePaving"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1,1,1,1)
        _Smoothness("Smoothness", Range(0,1)) = 0.12
        _Metallic("Metallic", Range(0,1)) = 0
        // LitInput provides this constant-buffer slot. No occlusion map is enabled,
        // so the slot can control colour variation without a second material buffer.
        _OcclusionStrength("Surface Variation", Range(0,0.16)) = 0.07
        // Existing URP Lit slot, used without a normal-map keyword or texture.
        _BumpScale("Earth Grain", Range(0,1)) = 0
        [HideInInspector] _Cutoff("Alpha Cutoff", Range(0,1)) = 0.5
        [HideInInspector] _Cull("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit" }
        LOD 250

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex LitPassVertex
            #pragma fragment PavingFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            // Continuous, low-frequency value noise in world space: no UV seams,
            // texture assets, directional bands, or screen-space sparkle.
            half HashCell(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            half SoftNoise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                half a = lerp(HashCell(cell), HashCell(cell + float2(1,0)), f.x);
                half b = lerp(HashCell(cell + float2(0,1)), HashCell(cell + float2(1,1)), f.x);
                return lerp(a, b, f.y);
            }

            float EarthHeight(float2 p, float detailFade)
            {
                return SoftNoise(p * 4.0 + 17.4) * 0.012
                    + SoftNoise(p * 25.0 + 9.3) * (0.004 * detailFade);
            }

            void PavingFragment(Varyings input, out half4 outColor : SV_Target0)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                SurfaceData surfaceData;
                InitializeStandardLitSurfaceData(input.uv, surfaceData);
                float2 ground = input.positionWS.xz;
                half broad = SoftNoise(ground * 0.36);
                half stone = SoftNoise(ground * 1.8 + 37.2);
                half variation = ((broad - 0.5h) * 1.25h + (stone - 0.5h) * 0.75h) * _OcclusionStrength;
                surfaceData.albedo *= 1.0h + variation;
                surfaceData.smoothness = min(surfaceData.smoothness + variation * 0.17h, 0.23h);

                InputData inputData;
                InitializeInputData(input, surfaceData.normalTS, inputData);
                if (_BumpScale > 0.01h)
                {
                    // Fade centimetre-scale grain with pixel footprint, avoiding
                    // distant shimmer. Large compacted patches remain readable.
                    float footprint = max(length(ddx(ground)), length(ddy(ground)));
                    half grainFade = 1.0h - smoothstep(0.012, 0.05, footprint);
                    half clods = SoftNoise(ground * 4.0 + 17.4) - 0.5h;
                    half grain = SoftNoise(ground * 25.0 + 9.3) - 0.5h;
                    surfaceData.albedo *= 1.0h + _BumpScale * (clods * 0.65h + grain * grainFade * 0.35h);
                    surfaceData.smoothness = 0.04h;
                    float h = EarthHeight(ground, grainFade);
                    float dx = (EarthHeight(ground + float2(0.012,0), grainFade) - h) / 0.012;
                    float dz = (EarthHeight(ground + float2(0,0.012), grainFade) - h) / 0.012;
                    float3 gradient = float3(dx, 0, dz);
                    gradient -= inputData.normalWS * dot(gradient, inputData.normalWS);
                    inputData.normalWS = normalize(inputData.normalWS - gradient * _BumpScale);
                }
                InitializeBakedGIData(input, inputData);
                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                outColor = half4(color.rgb, 1);
            }
            ENDHLSL
        }

        // The imported stone geometry, not its tint, defines silhouettes and depth.
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack "Universal Render Pipeline/Lit"
}
