Shader "PirateLegends/VFX_HeatDistortion"
{
    Properties
    {
        _NoiseTex ("Voronoi/Perlin Noise (RGB)", 2D) = "gray" {}
        _Strength ("Refraction Strength", Range(0.0, 0.12)) = 0.035
        _ScrollSpeed ("Scroll Speed (XY)", Vector) = (0.12, 0.45, 0, 0)
        _Tint ("Subtle Energy Rim", Color) = (1.0, 0.72, 0.45, 0.18)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+90" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                float  _Strength;
                float4 _ScrollSpeed;
                half4  _Tint;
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
                float4 screenPos   : TEXCOORD1;
                half4  color       : COLOR;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.screenPos = ComputeScreenPos(OUT.positionHCS);
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 centered = (IN.uv - 0.5) * 2.0;
                float r = length(centered);
                float radialMask = saturate(1.0 - smoothstep(0.35, 1.0, r));
                float ringMask = exp(-pow((r - 0.72) * 5.0, 2.0));

                half2 n = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, IN.uv * 1.8 + _Time.y * _ScrollSpeed.xy).rg * 2.0 - 1.0;
                float2 offset = n * _Strength * radialMask * IN.color.a;

                float2 screenUV = IN.screenPos.xy / max(IN.screenPos.w, 1e-5);
                half3 refracted = SampleSceneColor(saturate(screenUV + offset));
                half3 col = refracted + _Tint.rgb * ringMask * _Tint.a * IN.color.a;

                return half4(col, saturate(radialMask * IN.color.a));
            }
            ENDHLSL
        }
    }
}
