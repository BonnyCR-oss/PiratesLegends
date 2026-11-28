Shader "PirateLegends/BladeFireVfx"
{
    Properties
    {
        _BaseMap ("Flame Noise", 2D) = "white" {}
        _CoreColor ("Hot Core Color", Color) = (1.0, 0.96, 0.65, 1.0)
        _MidColor ("Flame Orange Color", Color) = (1.0, 0.38, 0.03, 1.0)
        _OuterColor ("Crimson Edge Color", Color) = (0.75, 0.04, 0.0, 1.0)
        _Emission ("Emission Intensity", Range(1.0, 14.0)) = 6.5
        _ScrollSpeed ("Flame Speed", Vector) = (0.4, -3.2, 0, 0)
        _WaveAmp ("Flame Flutter Amp", Range(0.0, 0.04)) = 0.014
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+50" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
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
                half4 _MidColor;
                half4 _OuterColor;
                half _Emission;
                float4 _ScrollSpeed;
                half _WaveAmp;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float t = _Time.y;
                // Subtle live roaring flame flutter along the blade
                float3 pos = IN.positionOS.xyz;
                float flutter = sin(t * 19.0 + pos.y * 14.0) * cos(t * 13.0 - pos.y * 9.0);
                pos += IN.normalOS * (flutter * _WaveAmp * saturate(IN.uv.y * 1.4));
                float3 posWS = TransformObjectToWorld(pos);
                OUT.positionHCS = TransformWorldToHClip(posWS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDirWS = GetWorldSpaceViewDir(posWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y;
                float2 uv1 = IN.uv * float2(1.4, 2.2) + _ScrollSpeed.xy * t;
                float2 uv2 = IN.uv * float2(2.4, 3.6) + float2(-_ScrollSpeed.x * 1.3, _ScrollSpeed.y * 1.45) * t;
                half n1 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv1).r;
                half n2 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv2).r;
                half flame = saturate(n1 * 0.65 + n2 * 0.55);

                // Taper cleanly at hilt (v=0) and tip (v=1)
                half tipFade = smoothstep(0.0, 0.16, IN.uv.y) * smoothstep(1.0, 0.72, IN.uv.y);
                half edgeMask = smoothstep(0.18, 0.85, flame * (0.65 + 0.55 * tipFade));

                float3 N = normalize(IN.normalWS);
                float3 V = normalize(IN.viewDirWS);
                half fresnel = pow(1.0 - abs(dot(N, V)), 1.6);

                half3 col = lerp(_OuterColor.rgb, _MidColor.rgb, saturate(flame * 1.4));
                col = lerp(col, _CoreColor.rgb, saturate(pow(flame, 2.2) * 1.35 + fresnel * 0.35));
                half alpha = saturate(edgeMask * tipFade * (0.72 + 0.45 * fresnel));
                return half4(col * _Emission, alpha);
            }
            ENDHLSL
        }
    }
}
