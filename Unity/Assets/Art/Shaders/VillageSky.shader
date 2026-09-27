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
        _CloudDriftSpeed ("Cloud drift (radians per second)", Range(0, 0.01)) = 0.0028
        [NoScaleOffset] _CloudNormals ("Original Blender cloud atlas (normal XYZ, coverage A)", 2D) = "black" {}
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
            float _SunVisibility, _Exposure, _CloudDriftSpeed;
            sampler2D _CloudNormals;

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

            // Four original Blender sculptures, packed as linear world normals and
            // coverage. Projection is angular, so the sky cannot move with the seats.
            // The atlas camera looks along +Y, with +Z up; its visible normals have -Y.
            float4 cloudBank(float2 angles, float2 center, float2 halfSize,
                float2 tile, float mirror, float3 sunDirection, float daylight, float3 sky)
            {
                float longitude = angles.x - center.x;
                longitude = atan2(sin(longitude), cos(longitude));
                float2 q = float2(longitude, angles.y - center.y) / halfSize;
                float inside = step(abs(q.x), 0.995) * step(abs(q.y), 0.995);
                float2 uv = float2(q.x * mirror, q.y) * 0.5 + 0.5;
                float4 sampleValue = tex2D(_CloudNormals, (saturate(uv) + tile) * 0.5);
                float alpha = sampleValue.a * inside;
                float3 n = normalize(sampleValue.rgb * 2.0 - 1.0);
                n.x *= mirror;
                float sl = sin(center.x), cl = cos(center.x);
                float se = sin(center.y), ce = cos(center.y);
                float3 right = float3(cl, 0, -sl);
                float3 up = float3(-sl * se, ce, -cl * se);
                float3 away = float3(sl * ce, se, cl * ce);
                float3 worldNormal = right * n.x + up * n.z + away * n.y;
                float diffuse = smoothstep(-0.35, 0.85, dot(worldNormal, sunDirection));
                float upperBounce = saturate(n.z * 0.5 + 0.5);
                float illumination = saturate(0.12 + 0.70 * diffuse + 0.18 * upperBounce);
                float3 dayColor = lerp(float3(0.24, 0.32, 0.43),
                    float3(0.86, 0.83, 0.76), illumination);
                // Haze reduces contrast for low, distant banks; all colours follow
                // the existing public lighting transition, never private role state.
                dayColor = lerp(sky, dayColor, smoothstep(0.04, 0.28, center.y) * 0.9);
                float3 nightColor = sky * 0.80 + float3(0.009, 0.013, 0.023) * (0.5 + illumination);
                return float4(lerp(nightColor, dayColor, daylight),
                    alpha * lerp(0.48, 0.96, daylight));
            }

            void compositeCloud(inout float3 sky, inout float coverage, float4 bank)
            {
                sky = lerp(sky, bank.rgb, bank.a);
                coverage = bank.a + coverage * (1.0 - bank.a);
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

                // Composed banks: unequal silhouettes, gaps, and smaller fragments
                // near the horizon. Continuous wind affects only the banks, never the stars
                // or public day/night state. Wrapped longitude has no reset at the seam.
                float drift = _Time.y * _CloudDriftSpeed;
                float2 skyAngles = float2(atan2(direction.x, direction.z), asin(direction.y));
                float3 baseSky = sky;
                float cloud = 0.0;
                compositeCloud(sky, cloud, cloudBank(skyAngles, float2(-2.62 + drift * 0.91, 0.42), float2(0.58, 0.32), float2(0, 0), 1, sunDirection, daylight, baseSky));
                compositeCloud(sky, cloud, cloudBank(skyAngles, float2(-1.42 + drift * 0.65, 0.24), float2(0.44, 0.18), float2(1, 1), -1, sunDirection, daylight, baseSky));
                compositeCloud(sky, cloud, cloudBank(skyAngles, float2(-0.28 + drift * 1.0, 0.43), float2(0.48, 0.30), float2(0, 1), 1, sunDirection, daylight, baseSky));
                compositeCloud(sky, cloud, cloudBank(skyAngles, float2(0.73 + drift * 0.72, 0.24), float2(0.34, 0.16), float2(0, 1), 1, sunDirection, daylight, baseSky));
                compositeCloud(sky, cloud, cloudBank(skyAngles, float2(1.43 + drift * 1.12, 0.54), float2(0.43, 0.26), float2(1, 0), -1, sunDirection, daylight, baseSky));
                compositeCloud(sky, cloud, cloudBank(skyAngles, float2(2.64 + drift * 0.58, 0.31), float2(0.67, 0.23), float2(1, 1), 1, sunDirection, daylight, baseSky));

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
