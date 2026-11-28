Shader "PirateLegends/EnemyEnergyVfx"
{
    Properties
    {
        _NoiseTex ("Energy Noise", 2D) = "white" {}
        _CoreColor ("Core Hot Color", Color) = (1.0, 0.82, 0.35, 1.0)
        _EdgeColor ("Outer Energy Color", Color) = (1.0, 0.22, 0.04, 1.0)
        _ScrollSpeed ("Noise Scroll (XY, ZW)", Vector) = (0.35, 1.15, -0.25, 0.72)
        _FresnelPower ("Fresnel Rim Power", Range(0.2, 6.0)) = 2.2
        _FresnelStrength ("Fresnel Rim Strength", Range(0.0, 3.0)) = 1.4
        _BaseFill ("Center Fill Opacity", Range(0.0, 1.0)) = 0.25
        _Emission ("HDR Emission", Range(0.5, 8.0)) = 3.2
        _Fade ("Lifetime Dissolve Fade", Range(0.0, 1.0)) = 1.0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardEnergy"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float3 worldPos    : TEXCOORD1;
                float3 worldNormal : TEXCOORD2;
            };

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _NoiseTex_ST;
                half4 _CoreColor;
                half4 _EdgeColor;
                float4 _ScrollSpeed;
                half _FresnelPower;
                half _FresnelStrength;
                half _BaseFill;
                half _Emission;
                half _Fade;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 wp = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.worldPos = wp;
                OUT.worldNormal = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionHCS = TransformWorldToHClip(wp);
                OUT.uv = TRANSFORM_TEX(IN.uv, _NoiseTex);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y;
                float2 pUV = IN.worldPos.xz * 0.35 + IN.worldPos.y * 0.28 + IN.uv * 0.6;
                half n1 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, pUV + _ScrollSpeed.xy * t).r;
                half n2 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, pUV * 1.65 + _ScrollSpeed.zw * t).r;
                half energy = saturate(n1 * 0.58 + n2 * 0.58);

                float3 viewDir = normalize(_WorldSpaceCameraPos - IN.worldPos);
                half ndotv = abs(dot(normalize(IN.worldNormal), viewDir));
                half fresnel = pow(saturate(1.0 - ndotv), _FresnelPower) * _FresnelStrength;

                // Dissolve smoothly using noise as _Fade goes from 1 -> 0
                half dissolve = smoothstep(1.0 - _Fade * 1.15, 1.0 - _Fade * 0.55 + 0.25, energy + fresnel * 0.35);
                half alpha = saturate((_BaseFill * energy + fresnel * (0.55 + 0.45 * energy)) * dissolve * _Fade);

                half3 col = lerp(_EdgeColor.rgb, _CoreColor.rgb, saturate(energy * 0.75 + fresnel * 0.45));
                col *= _Emission;
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
