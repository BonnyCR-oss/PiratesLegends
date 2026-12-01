Shader "PirateLegends/ForjafuegoLava"
{
    Properties
    {
        _BaseMap ("Lava Albedo", 2D) = "white" {}
        _CoreColor ("Hot Magma Core", Color) = (1.0, 0.68, 0.14, 1.0)
        _EdgeColor ("Molten Edge", Color) = (0.95, 0.20, 0.01, 1.0)
        _CrustColor ("Cooling Basalt Crust", Color) = (0.06, 0.05, 0.05, 1.0)
        _FlowSpeed ("Flow Speed (XY=Layer1, ZW=Layer2)", Vector) = (0.025, 0.11, -0.035, 0.07)
        _EmissionStrength ("HDR Emission Strength", Range(1.0, 10.0)) = 4.5
        _PulseSpeed ("Thermal Pulse Speed", Range(0.2, 6.0)) = 1.8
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
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float fogFactor : TEXCOORD2;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _CoreColor;
                half4 _EdgeColor;
                half4 _CrustColor;
                float4 _FlowSpeed;
                half _EmissionStrength;
                half _PulseSpeed;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 wp = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.worldPos = wp;
                OUT.positionHCS = TransformWorldToHClip(wp);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y;
                float2 baseUV = IN.worldPos.xz * 0.16 + IN.uv * 0.35;
                float2 uv1 = baseUV + _FlowSpeed.xy * t;
                float2 uv2 = baseUV * 1.85 + _FlowSpeed.zw * t;

                half3 s1 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv1).rgb;
                half3 s2 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv2 + s1.rg * 0.22).rgb;

                // More realistic cooled obsidian crust with fiery molten fissures rather than flat yellow fill
                half rawHeat = s1.r * 0.56 + s2.r * 0.52 - 0.22;
                half heat = saturate(rawHeat);
                half pulse = 0.85 + 0.18 * sin(t * _PulseSpeed + IN.worldPos.x * 0.42 + IN.worldPos.z * 0.31);

                half crustMask = smoothstep(0.28, 0.58, heat);
                half coreMask  = smoothstep(0.66, 0.92, heat);

                half3 col = lerp(_CrustColor.rgb, _EdgeColor.rgb, crustMask);
                col = lerp(col, _CoreColor.rgb, coreMask);

                // Dark basalt crust stays dark; molten cracks & core glow warmly in HDR
                half glowWeight = crustMask * 0.72 + coreMask * 1.15;
                half3 emissive = col * glowWeight * (_EmissionStrength * pulse);
                half3 finalCol = col * 0.32 + emissive;
                finalCol = MixFog(finalCol, IN.fogFactor);
                return half4(finalCol, 1.0);
            }
            ENDHLSL
        }
    }
}
