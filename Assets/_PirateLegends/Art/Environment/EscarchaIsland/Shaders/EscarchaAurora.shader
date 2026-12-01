Shader "PirateLegends/EscarchaAurora"
{
    Properties
    {
        _ColorA ("Emerald Aurora", Color) = (0.14, 0.98, 0.68, 1.0)
        _ColorB ("Arctic Cyan", Color) = (0.20, 0.78, 1.0, 1.0)
        _ColorC ("Violet Crown", Color) = (0.58, 0.28, 1.0, 1.0)
        _Speed ("Wave Speed", Float) = 0.35
        _Intensity ("Intensity", Range(0.5, 4.0)) = 2.2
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
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ColorA;
                half4 _ColorB;
                half4 _ColorC;
                float _Speed;
                half  _Intensity;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 p = IN.positionOS.xyz;
                float t = _Time.y * _Speed;
                p.z += sin(IN.uv.x * 9.0 + t * 1.4) * 14.0 + cos(IN.uv.x * 4.5 - t) * 8.0;
                p.y += sin(IN.uv.x * 6.0 + t * 0.9) * 5.0;
                OUT.positionHCS = TransformObjectToHClip(p);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * _Speed;
                float u = IN.uv.x;
                float v = IN.uv.y;

                // Vertical shimmering aurora curtains (streaks rising upward)
                float streak1 = sin(u * 26.0 + t * 1.8 + sin(u * 7.0 - t) * 2.0) * 0.5 + 0.5;
                float streak2 = sin(u * 48.0 - t * 2.4 + cos(u * 13.0 + t) * 1.5) * 0.5 + 0.5;
                float curtain = pow(saturate(streak1 * 0.65 + streak2 * 0.55), 1.8);

                // Soft fade at bottom, top, and left/right edges so zero hard quad borders ever appear!
                float edgeX = smoothstep(0.0, 0.16, u) * smoothstep(1.0, 0.84, u);
                float edgeY = smoothstep(0.0, 0.22, v) * pow(smoothstep(1.0, 0.08, v), 1.4);

                half3 col = lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(0.15, 0.65, v));
                col = lerp(col, _ColorC.rgb, smoothstep(0.55, 0.95, v));

                float alpha = curtain * edgeX * edgeY * 0.72;
                return half4(col * _Intensity, alpha);
            }
            ENDHLSL
        }
    }
}
