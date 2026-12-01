Shader "PirateLegends/CoronaBlackSky"
{
    Properties
    {
        _ZenithColor   ("Pitch Black Zenith", Color) = (0.012, 0.010, 0.018, 1.0)
        _CloudDark     ("Storm Cloud Dark", Color)   = (0.045, 0.025, 0.032, 1.0)
        _CloudCrimson  ("Blood Cloud Underglow", Color) = (0.48, 0.035, 0.045, 1.0)
        _FlashColor    ("Red Lightning Flash", Color)   = (1.0, 0.14, 0.12, 1.0)
        _CloudSpeed    ("Cloud Drift Speed", Float)  = 0.035
        _Flash         ("Thunder Flash", Range(0, 1.5)) = 0.0
        _Visibility    ("Dome Opacity", Range(0, 1)) = 1.0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-20" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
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
                float3 localDir : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _CloudDark;
                half4 _CloudCrimson;
                half4 _FlashColor;
                float _CloudSpeed;
                half _Flash;
                half _Visibility;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                float2x2 rot = float2x2(0.8, 0.6, -0.6, 0.8);
                for (int i = 0; i < 5; i++)
                {
                    v += a * vnoise(p);
                    p = mul(rot, p) * 2.04 + float2(17.1, 31.7);
                    a *= 0.5;
                }
                return v;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                // Pass un-normalized local position scaled to unit sphere for 100% facet-free fragment interpolation
                OUT.localDir = IN.positionOS.xyz / float3(1320.0, 840.0, 1320.0);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.localDir);
                float h = saturate(dir.y); // 0 at sea rim, 1 at zenith

                // Project onto billowing storm ceiling
                float2 skyUV = dir.xz / (h + 0.26);
                float t = _Time.y * _CloudSpeed;

                float n1 = fbm(skyUV * 1.5 + float2(t, t * 0.65));
                float n2 = fbm(skyUV * 3.2 - float2(t * 1.3, -t * 0.85) + n1 * 0.75);
                float clouds = saturate(n1 * 0.62 + n2 * 0.38);

                // Dramatic crimson storm cracks + distant crackling red sky-lightning veins!
                float ridge = 1.0 - abs(n2 * 2.0 - 1.0);
                float vein = pow(saturate(ridge), 11.0) * smoothstep(0.16, 0.72, h);
                float crackle = pow(saturate(1.0 - abs(fbm(skyUV * 6.0 + float2(0.0, _Time.y * 0.15)) * 2.0 - 1.0)), 22.0);
                float skyBoltPulse = pow(saturate(sin(_Time.y * 3.7 + n1 * 18.0)), 14.0);
                float pulse = 0.45 + 0.55 * sin(_Time.y * 1.7 + n1 * 9.0);

                // Base pitch-black sky blended with brooding charcoal clouds & crimson fissures
                half3 col = lerp(_ZenithColor.rgb, _CloudDark.rgb, smoothstep(0.28, 0.82, clouds));
                half horizonGlow = pow(1.0 - h, 3.2) * (0.35 + 0.65 * clouds);
                col += _CloudCrimson.rgb * (horizonGlow * 0.65 + vein * pulse * 0.90);
                col += _FlashColor.rgb * (crackle * skyBoltPulse * 2.4 * smoothstep(0.15, 0.65, h));

                // Intense red thundercloud illumination during 3D red lightning strikes
                float flashMask = smoothstep(0.32, 0.85, clouds) * (0.45 + 0.55 * vein);
                col += _FlashColor.rgb * _Flash * flashMask * 1.45;

                // Smoothly fade only at the very bottom rim so it blends naturally with sea fog
                float rimFade = smoothstep(0.0, 0.14, h);
                float alpha = saturate(rimFade * 0.985) * _Visibility;
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
