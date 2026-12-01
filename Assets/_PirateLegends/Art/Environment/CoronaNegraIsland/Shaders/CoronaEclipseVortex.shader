Shader "PirateLegends/CoronaEclipseVortex"
{
    Properties
    {
        _InnerColor ("Eclipse Core", Color) = (0.04, 0.01, 0.06, 1.0)
        _RingColor  ("Blood Crimson", Color) = (1.0, 0.10, 0.08, 1.0)
        _OuterColor ("Cursed Violet", Color) = (0.45, 0.04, 0.36, 1.0)
        _Speed ("Spin Speed", Float) = 0.55
        _Intensity ("Intensity", Range(1.0, 6.0)) = 3.2
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+60" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionHCS : SV_POSITION; float2 uv : TEXCOORD0; };

            CBUFFER_START(UnityPerMaterial)
                half4 _InnerColor;
                half4 _RingColor;
                half4 _OuterColor;
                float _Speed;
                half _Intensity;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 p = (IN.uv - 0.5) * 2.0;
                float r = length(p);
                float a = atan2(p.y, p.x);
                float t = _Time.y * _Speed;

                float swirl = sin(a * 5.0 - r * 11.0 + t * 2.4) * 0.5 + 0.5;
                float swirl2 = sin(a * 9.0 - r * 16.0 - t * 3.1) * 0.5 + 0.5;
                float ring = exp(-pow((r - 0.36) * 5.2, 2.0));
                float darkCore = smoothstep(0.32, 0.14, r);
                float outerFade = smoothstep(1.0, 0.25, r);

                half3 col = lerp(_OuterColor.rgb, _RingColor.rgb, saturate(ring * 1.4 + swirl * 0.65));
                col *= (0.75 + 0.75 * swirl2) * _Intensity;
                col = lerp(col, _InnerColor.rgb, darkCore);

                float alpha = saturate((ring * 0.95 + swirl * outerFade * 0.72 + darkCore * 0.96) * smoothstep(1.0, 0.78, r));
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
