Shader "Werewolf/VillageSky"
{
    Properties
    {
        _TopColor ("Sky crown", Color) = (0.37, 0.54, 0.68, 1)
        _HorizonColor ("Horizon", Color) = (0.64, 0.73, 0.78, 1)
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
            float hash31(float3 samplePosition)
            {
                float3 value = frac(samplePosition * 0.1031);
                value += dot(value, value.yzx + 33.33);
                return frac((value.x + value.y) * value.z);
            }

            float softMinimum(float a, float b)
            {
                float h = saturate(0.5 + 0.5 * (b - a) / 0.28);
                return lerp(b, a, h) - 0.28 * h * (1.0 - h);
            }

            // Joined volumes share one underside and continuous shading: no flat
            // cloud icons or bright overlapping discs. All shapes stay world-fixed.
            float2 cloudBank(float2 skyAngles, float2 center, float2 size, float variant)
            {
                float longitude = skyAngles.x - center.x;
                longitude = atan2(sin(longitude), cos(longitude));
                float2 p = float2(longitude, skyAngles.y - center.y) / size;
                p.y += 0.08 * sin(p.x * 2.2 + variant);
                float shape = length((p - float2(-0.61, -0.12)) / float2(0.68, 0.50));
                shape = softMinimum(shape, length((p - float2(0.48, -0.06)) / float2(0.76, 0.61)));
                shape = softMinimum(shape, length((p - float2(-0.18 + 0.20 * sin(variant), 0.13)) /
                    float2(0.62, 0.72 + 0.10 * cos(variant))));
                shape = softMinimum(shape, length((p - float2(0.91, -0.16)) / float2(0.38, 0.30)));
                shape += 0.016 * sin(p.x * 16.0 + variant) * sin(p.y * 13.0);
                float alpha = 1.0 - smoothstep(0.89, 1.06, shape);
                float volume = sqrt(saturate(1.0 - shape * shape));
                float light = saturate(0.36 + 0.40 * p.y - 0.06 * p.x + 0.30 * volume);
                return float2(alpha, alpha * light);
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
                sky += _SunColor.rgb * pow(sunAlignment, 8.0) * horizonHaze * sunlight * 0.07;
                float sunDisc = smoothstep(0.9983, 0.9996, sunAlignment);
                float sunHalo = pow(sunAlignment, 48.0) * 0.10;
                sky += _SunColor.rgb * (sunDisc + sunHalo) * sunlight;

                // Unequal, elongated banks leave the roofline and most of the sky clear.
                float2 skyAngles = float2(atan2(direction.x, direction.z), asin(direction.y));
                float2 cloudField = cloudBank(skyAngles, float2(-2.61, 0.42), float2(0.20, 0.105), 0.3);
                float2 bank = cloudBank(skyAngles, float2(-1.37, 0.57), float2(0.14, 0.087), 1.9);
                cloudField = bank + cloudField * (1.0 - bank.x);
                bank = cloudBank(skyAngles, float2(-0.18, 0.39), float2(0.23, 0.095), 3.2);
                cloudField = bank + cloudField * (1.0 - bank.x);
                bank = cloudBank(skyAngles, float2(1.18, 0.53), float2(0.17, 0.108), 4.6);
                cloudField = bank + cloudField * (1.0 - bank.x);
                bank = cloudBank(skyAngles, float2(2.48, 0.37), float2(0.21, 0.078), 5.4);
                cloudField = bank + cloudField * (1.0 - bank.x);
                float cloud = cloudField.x * smoothstep(0.10, 0.22, direction.y);
                float volumeLight = cloudField.y / max(0.001, cloudField.x);
                float3 dayCloud = lerp(float3(0.37, 0.46, 0.54),
                    float3(0.79, 0.80, 0.77), volumeLight);
                float3 nightCloud = sky * 0.68 + float3(0.015, 0.021, 0.034);
                sky = lerp(sky, lerp(nightCloud, dayCloud, daylight),
                    cloud * lerp(0.36, 0.86, daylight));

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
