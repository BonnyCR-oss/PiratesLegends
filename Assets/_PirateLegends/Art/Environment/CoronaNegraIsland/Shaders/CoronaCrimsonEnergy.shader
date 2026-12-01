Shader "PirateLegends/CoronaCrimsonEnergy"
{
    Properties
    {
        _BaseMap ("Noise", 2D) = "white" {}
        _CoreColor ("Core Color", Color) = (1.0, 0.22, 0.12, 1.0)
        _EdgeColor ("Dark Violet Edge", Color) = (0.55, 0.02, 0.28, 1.0)
        _PulseSpeed ("Pulse Speed", Float) = 2.2
        _Emission ("Emission", Range(1.0, 8.0)) = 4.2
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

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionHCS : SV_POSITION; float3 posWS : TEXCOORD0; float3 nrmWS : TEXCOORD1; float2 uv : TEXCOORD2; float fog : TEXCOORD3; };

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _CoreColor;
                half4 _EdgeColor;
                float _PulseSpeed;
                half _Emission;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs p = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs n = GetVertexNormalInputs(IN.normalOS);
                OUT.positionHCS = p.positionCS;
                OUT.posWS = p.positionWS;
                OUT.nrmWS = n.normalWS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fog = ComputeFogFactor(p.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * _PulseSpeed;
                half n1 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv + float2(0.0, t * 0.12)).r;
                half3 N = normalize(IN.nrmWS);
                half3 V = normalize(GetWorldSpaceViewDir(IN.posWS));
                half fres = pow(1.0 - saturate(dot(N, V)), 2.2);
                half pulse = 0.78 + 0.22 * sin(t + IN.posWS.y * 0.25);
                half3 col = lerp(_EdgeColor.rgb, _CoreColor.rgb, saturate(n1 * 0.8 + fres * 0.65)) * (_Emission * pulse);
                col = MixFog(col, IN.fog);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
