Shader "PirateLegends/EscarchaIce"
{
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        _BaseColor ("Ice Tint", Color) = (0.68, 0.90, 1.0, 1.0)
        _DeepColor ("Subsurface Deep Ice", Color) = (0.06, 0.34, 0.62, 1.0)
        _RimColor ("Fresnel Frost Rim", Color) = (0.78, 0.96, 1.0, 1.0)
        _RimPower ("Rim Power", Range(1.0, 6.0)) = 2.6
        _RimStrength ("Rim Strength", Range(0.0, 3.0)) = 1.35
        _GlowStrength ("Internal Glow", Range(0.0, 2.0)) = 0.42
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float2 uv          : TEXCOORD2;
                float  fogFactor   : TEXCOORD3;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _DeepColor;
                half4 _RimColor;
                half _RimPower;
                half _RimStrength;
                half _GlowStrength;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs nrm   = GetVertexNormalInputs(IN.normalOS);
                OUT.positionHCS = pos.positionCS;
                OUT.positionWS  = pos.positionWS;
                OUT.normalWS    = nrm.normalWS;
                OUT.uv          = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor   = ComputeFogFactor(pos.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 N = normalize(IN.normalWS);
                half3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                Light mainLight = GetMainLight();
                half3 L = normalize(mainLight.direction);
                half3 H = normalize(L + V);

                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                half ndl = saturate(dot(N, L) * 0.65 + 0.35);
                half spec = pow(saturate(dot(N, H)), 64.0) * 1.15;
                half fresnel = pow(1.0 - saturate(dot(N, V)), _RimPower);

                // Subsurface scattering feel: deep glacial cyan in shadows, sparkling frost on rim & sun-facing facets
                half3 col = lerp(_DeepColor.rgb, tex.rgb * _BaseColor.rgb, ndl);
                col += mainLight.color * (spec + _DeepColor.rgb * _GlowStrength);
                col += _RimColor.rgb * (fresnel * _RimStrength);
                col = MixFog(col, IN.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
