Shader "PirateLegends/TormentariaElectric"
{
    Properties
    {
        _BaseMap ("Energy Map", 2D) = "white" {}
        _CoreColor ("Core Color", Color) = (0.72, 0.96, 1.0, 1.0)
        _RimColor ("Rim Color", Color) = (0.14, 0.56, 1.0, 1.0)
        _EmissionStrength ("Emission Strength", Range(0.5, 12.0)) = 4.2
        _ScrollSpeed ("Scroll Speed", Vector) = (0.18, 0.55, 0, 0)
        _PulseSpeed ("Pulse Speed", Range(0.5, 10.0)) = 3.8
        _FresnelPower ("Fresnel Power", Range(0.5, 6.0)) = 2.4
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 viewDirWS : TEXCOORD2;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _CoreColor;
                half4 _RimColor;
                half _EmissionStrength;
                float4 _ScrollSpeed;
                half _PulseSpeed;
                half _FresnelPower;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(posWS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDirWS = GetWorldSpaceViewDir(posWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y;
                float2 uv1 = IN.uv + _ScrollSpeed.xy * t;
                float2 uv2 = IN.uv * 1.75 - _ScrollSpeed.xy * (t * 1.35);
                half3 e1 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv1).rgb;
                half3 e2 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv2).rgb;
                half energy = saturate((e1.b * 0.65 + e2.g * 0.65) * 1.15);

                float3 N = normalize(IN.normalWS);
                float3 V = normalize(IN.viewDirWS);
                half fresnel = pow(1.0 - saturate(dot(N, V)), _FresnelPower);

                half pulse = 0.78 + 0.22 * sin(t * _PulseSpeed + IN.uv.y * 8.0);
                half flicker = 0.88 + 0.12 * sin(t * 23.0 + IN.uv.x * 14.0);
                half3 col = lerp(_RimColor.rgb, _CoreColor.rgb, saturate(energy * 0.85 + fresnel * 0.45));
                col *= _EmissionStrength * pulse * flicker * (0.45 + 0.85 * energy + 0.6 * fresnel);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
