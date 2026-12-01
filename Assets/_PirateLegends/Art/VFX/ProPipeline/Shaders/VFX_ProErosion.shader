Shader "PirateLegends/VFX_ProErosion"
{
    Properties
    {
        _MainTex ("Flipbook / Main Texture", 2D) = "white" {}
        _NoiseTex ("Voronoi/Perlin Noise (RGB)", 2D) = "gray" {}
        [HDR] _BaseColor ("HDR Tint Color", Color) = (2.5, 1.2, 0.4, 1.0)
        [HDR] _EdgeColor ("HDR Erosion Edge Color", Color) = (4.0, 0.35, 0.08, 1.0)
        _EmissionIntensity ("HDR Intensity", Range(0.2, 12.0)) = 2.4
        _NoiseScale ("Noise UV Scale", Float) = 1.5
        _ScrollSpeed ("Noise Scroll (XY)", Vector) = (0.15, 0.65, 0, 0)
        _DistortStrength ("UV Heat Warp", Range(0.0, 0.35)) = 0.07
        _ErosionSoftness ("Erosion Softness", Range(0.02, 0.5)) = 0.14
        _EdgeWidth ("Glowing Edge Width", Range(0.0, 0.35)) = 0.12
        _SoftParticles ("Soft Particle Depth Fade", Range(0.0, 3.0)) = 0.65
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+40" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend [_SrcBlend] [_DstBlend]
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_MainTex);  SAMPLER(sampler_MainTex);
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4  _BaseColor;
                half4  _EdgeColor;
                half   _EmissionIntensity;
                float  _NoiseScale;
                float4 _ScrollSpeed;
                float  _DistortStrength;
                half   _ErosionSoftness;
                half   _EdgeWidth;
                float  _SoftParticles;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float2 noiseUV     : TEXCOORD1;
                float4 screenPos   : TEXCOORD2;
                half4  color       : COLOR;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.noiseUV = IN.uv * _NoiseScale + _Time.y * _ScrollSpeed.xy;
                OUT.screenPos = ComputeScreenPos(OUT.positionHCS);
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 noiseSample = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, IN.noiseUV).rgb;
                float2 warp = (noiseSample.rg - 0.5) * _DistortStrength;
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv + warp);

                // Organic noise-driven erosion controlled by particle lifetime alpha (IN.color.a)
                half mask = tex.a;
                half noiseVal = noiseSample.r * 0.65 + noiseSample.g * 0.35;
                half threshold = 1.0 - IN.color.a;
                half eroded = smoothstep(threshold - _ErosionSoftness, threshold + _ErosionSoftness, mask * (0.55 + 0.65 * noiseVal));

                // Glowing ember edge right along the dissolve frontier
                half edgeMask = saturate(smoothstep(threshold - _EdgeWidth, threshold + _EdgeWidth, mask * (0.55 + 0.65 * noiseVal)) - eroded);

                // Soft particle depth fade against terrain/characters
                float softFade = 1.0;
                if (_SoftParticles > 0.001)
                {
                    float2 suv = IN.screenPos.xy / max(IN.screenPos.w, 1e-5);
                    float rawDepth = SampleSceneDepth(suv);
                    float sceneZ = LinearEyeDepth(rawDepth, _ZBufferParams);
                    float partZ = IN.screenPos.w;
                    softFade = saturate((sceneZ - partZ) / _SoftParticles);
                }

                half3 hdrCol = tex.rgb * _BaseColor.rgb * IN.color.rgb * _EmissionIntensity;
                hdrCol += _EdgeColor.rgb * edgeMask * _EmissionIntensity * 1.35;

                half finalAlpha = saturate(eroded * softFade);
                return half4(hdrCol, finalAlpha);
            }
            ENDHLSL
        }
    }
}
