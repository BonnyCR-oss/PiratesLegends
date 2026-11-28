Shader "PirateLegends/FireSlashVfx"
{
    Properties
    {
        _BaseMap ("Flame Noise", 2D) = "white" {}
        _CoreColor ("Incandescent Core", Color) = (1.0, 0.98, 0.78, 1.0)
        _MidColor ("Roaring Fire Orange", Color) = (1.0, 0.36, 0.02, 1.0)
        _OuterColor ("Crimson Flame Tips", Color) = (0.68, 0.03, 0.0, 1.0)
        _Emission ("HDR Emission", Range(1.0, 16.0)) = 8.5
        _Fade ("Alpha Fade", Range(0.0, 1.0)) = 1.0
        _Progress ("Slash Wipe Progress", Range(0.0, 1.5)) = 1.0
        _Scroll ("Noise Scroll", Vector) = (-2.4, -1.8, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+60" "RenderPipeline"="UniversalPipeline" }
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
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _CoreColor;
                half4 _MidColor;
                half4 _OuterColor;
                half _Emission;
                half _Fade;
                half _Progress;
                float4 _Scroll;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y;
                float2 uv = IN.uv;

                // Dual-octave turbulent fire noise scrolling along & outward from the slash arc
                float2 nUV1 = uv * float2(2.6, 1.8) + _Scroll.xy * t;
                float2 nUV2 = uv * float2(5.2, 3.2) + float2(_Scroll.x * 1.6, -_Scroll.y * 1.3) * t;
                half n1 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, nUV1).r;
                half n2 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, nUV2).r;
                half fireNoise = saturate(n1 * 0.65 + n2 * 0.55);

                // Progressive directional slash wipe along u (0..1)
                half headMask = smoothstep(_Progress + 0.08, _Progress - 0.14, uv.x);
                half tailMask = smoothstep(max(0.0, _Progress - 1.05), max(0.01, _Progress - 0.35), uv.x);
                half arcEnds = smoothstep(0.0, 0.12, uv.x) * smoothstep(1.0, 0.85, uv.x);

                // Radial profile: sharp blazing cutting edge near v = 0.78..0.95, ragged flame tongues trailing inward toward v = 0
                half radialCore = exp(-pow((uv.y - 0.82) / 0.16, 2.0));
                half flameTongues = smoothstep(0.10, 0.92, uv.y) * smoothstep(1.0, 0.86, uv.y);
                half distorted = saturate(flameTongues * (0.45 + 1.15 * fireNoise) + radialCore * 0.75);

                // Dissolve fire cleanly into jagged flame licks as _Fade drops
                half dissolve = smoothstep(1.0 - _Fade * 1.15, 1.0 - _Fade * 0.25 + 0.18, distorted);

                // Realistic Blackbody Fire Gradient: white-yellow cutting edge -> roaring orange -> crimson outer licks
                half3 col = lerp(_OuterColor.rgb, _MidColor.rgb, smoothstep(0.18, 0.62, distorted));
                col = lerp(col, _CoreColor.rgb, smoothstep(0.58, 0.96, radialCore * 0.85 + fireNoise * 0.45));

                half alpha = saturate(dissolve * headMask * tailMask * arcEnds * _Fade);
                return half4(col * _Emission, alpha);
            }
            ENDHLSL
        }
    }
}
