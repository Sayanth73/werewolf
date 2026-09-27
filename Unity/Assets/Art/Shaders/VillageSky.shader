Shader "Werewolf/VillageSky"
{
    Properties
    {
        _TopColor ("Sky crown", Color) = (0.27, 0.49, 0.73, 1)
        _HorizonColor ("Horizon", Color) = (0.89, 0.65, 0.44, 1)
        _GroundColor ("Lower horizon", Color) = (0.34, 0.38, 0.43, 1)
        _SunColor ("Sun", Color) = (1, 0.91, 0.70, 1)
        _SunDirection ("Sun direction", Vector) = (0, 0.8, 0.6, 0)
        _SunVisibility ("Sun visibility", Range(0, 1)) = 1
        _Exposure ("Exposure", Range(0, 4)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _TopColor, _HorizonColor, _GroundColor, _SunColor;
            float4 _SunDirection;
            float _SunVisibility, _Exposure;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };

            v2f vert(appdata input)
            {
                v2f output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.direction = mul((float3x3)unity_ObjectToWorld, input.vertex.xyz);
                return output;
            }

            // Small, fixed world-space fields: no texture, time input or animated grain.
            float hash21(float2 samplePosition)
            {
                float3 value = frac(float3(samplePosition.xyx) * 0.1031);
                value += dot(value, value.yzx + 33.33);
                return frac((value.x + value.y) * value.z);
            }

            float hash31(float3 samplePosition)
            {
                float3 value = frac(samplePosition * 0.1031);
                value += dot(value, value.yzx + 33.33);
                return frac((value.x + value.y) * value.z);
            }

            float valueNoise(float2 samplePosition)
            {
                float2 cell = floor(samplePosition);
                float2 fraction = frac(samplePosition);
                fraction = fraction * fraction * (3.0 - 2.0 * fraction);
                float lower = lerp(hash21(cell), hash21(cell + float2(1, 0)), fraction.x);
                float upper = lerp(hash21(cell + float2(0, 1)),
                    hash21(cell + float2(1, 1)), fraction.x);
                return lerp(lower, upper, fraction.y);
            }

            float4 frag(v2f input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float3 sunDirection = normalize(_SunDirection.xyz);
                float sunlight = saturate(_SunVisibility);
                float daylight = smoothstep(0.12, 0.85, sunlight);
                float crown = smoothstep(0.02, 0.82, direction.y);
                float lower = smoothstep(-0.20, 0.11, direction.y);
                float3 sky = lerp(_GroundColor.rgb, _HorizonColor.rgb, lower);
                sky = lerp(sky, _TopColor.rgb, crown);

                float sunAlignment = saturate(dot(direction, sunDirection));
                float horizonHaze = exp2(-9.0 * abs(direction.y));
                sky += _SunColor.rgb * pow(sunAlignment, 8.0) * horizonHaze * sunlight * 0.13;
                float sunDisc = smoothstep(0.9983, 0.9996, sunAlignment);
                float sunHalo = pow(sunAlignment, 48.0) * 0.16;
                sky += _SunColor.rgb * (sunDisc + sunHalo) * sunlight;

                // Four fixed scales form readable masses with torn edges and open blue gaps.
                float2 cloudUv = direction.xz / max(direction.y + 0.28, 0.20) * 2.15;
                float broad = valueNoise(cloudUv * 0.92 + float2(1.9, 4.1));
                float middle = valueNoise(cloudUv * 2.14 + float2(8.3, -2.7));
                float detail = valueNoise(cloudUv * 4.62 + float2(-4.5, 6.2));
                float wisps = valueNoise(cloudUv * 8.73 + float2(5.1, -3.4));
                float field = broad * 0.55 + middle * 0.27 + detail * 0.13 + wisps * 0.05;
                float cloudEdge = smoothstep(0.43, 0.57, field);
                float cloudCore = smoothstep(0.52, 0.64, field);
                float altitudeMask = smoothstep(0.01, 0.13, direction.y);
                float cloud = cloudEdge * altitudeMask;
                float facingSun = saturate(dot(direction, sunDirection) * 0.5 + 0.5);
                float overheadLight = smoothstep(0.06, 0.52, direction.y);
                float cloudLight = saturate(0.35 + facingSun * 0.34 +
                    overheadLight * 0.23 + (detail - 0.5) * 0.12);
                float3 dayCloud = lerp(float3(0.55, 0.62, 0.70),
                    float3(1.02, 1.03, 1.02), cloudLight);
                dayCloud += _SunColor.rgb * pow(sunAlignment, 5.0) * 0.06;
                float3 nightCloud = sky * 0.57 + float3(0.019, 0.026, 0.043);
                sky = lerp(sky, lerp(nightCloud, dayCloud, daylight),
                    cloud * lerp(0.46, 0.82 + 0.16 * cloudCore, daylight));

                // Sparse fixed stars and a muted moon appear only as daylight recedes.
                float night = (1.0 - sunlight) * (1.0 - sunlight) *
                    smoothstep(0.04, 0.18, direction.y);
                float3 starGrid = direction * 95.0;
                float3 starLocal = frac(starGrid) - 0.5;
                float chance = hash31(floor(starGrid));
                float starRadius = max(0.09,
                    max(length(ddx(starGrid)), length(ddy(starGrid))) * 0.52);
                float star = saturate((chance - 0.985) * 67.0) *
                    (1.0 - smoothstep(0.035, starRadius, length(starLocal)));
                sky += float3(0.72, 0.81, 1.0) * star * night * (1.0 - cloud * 0.9) * 0.43;
                float3 moonDirection = normalize(float3(-sunDirection.x + 0.22,
                    max(0.36, -sunDirection.y), -sunDirection.z + 0.12));
                float moonAlignment = saturate(dot(direction, moonDirection));
                float moonDisc = smoothstep(0.9991, 0.9997, moonAlignment);
                float moonHalo = pow(moonAlignment, 180.0) * 0.07;
                sky += float3(0.49, 0.60, 0.77) * (moonDisc * 0.68 + moonHalo) *
                    night * (1.0 - cloud * 0.75);

                return float4(sky * _Exposure, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
