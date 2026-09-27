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

            fixed4 _TopColor, _HorizonColor, _GroundColor, _SunColor;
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

            fixed4 frag(v2f input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float crown = smoothstep(-0.04, 0.68, direction.y);
                float lower = smoothstep(-0.22, 0.07, direction.y);
                float3 sky = lerp(_GroundColor.rgb, _HorizonColor.rgb, lower);
                sky = lerp(sky, _TopColor.rgb, crown);
                float sunAlignment = dot(direction, normalize(_SunDirection.xyz));
                float disc = smoothstep(0.9985, 0.9997, sunAlignment);
                float halo = pow(saturate(sunAlignment), 48.0) * 0.16;
                sky += _SunColor.rgb * (disc + halo) * _SunVisibility;
                return fixed4(sky * _Exposure, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
