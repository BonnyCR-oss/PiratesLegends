Shader "Pirate Legends/Menu/Animated Backdrop"
{
    Properties
    {
        _BaseMap ("Moonlit cove", 2D) = "black" {}
        _PortMap ("Lantern harbor", 2D) = "black" {}
        _DayMap ("Tropical lagoon", 2D) = "black" {}
        _StormMap ("Stormy sea", 2D) = "black" {}
        _BackdropIndex ("Backdrop index", Float) = 0
        _ReduceMotion ("Reduce motion", Float) = 0
        _Parallax ("Mouse parallax", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_PortMap);
            SAMPLER(sampler_PortMap);
            TEXTURE2D(_DayMap);
            SAMPLER(sampler_DayMap);
            TEXTURE2D(_StormMap);
            SAMPLER(sampler_StormMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _BackdropIndex;
                float _ReduceMotion;
                float4 _Parallax;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            float2 AnimateWater(float2 uv, float horizon, float time)
            {
                float water = 1.0 - smoothstep(horizon - 0.14, horizon, uv.y);
                float wave = sin(uv.y * 73.0 + uv.x * 16.0 - time * 2.9);
                float ripple = sin(uv.y * 145.0 - uv.x * 23.0 + time * 2.2);
                uv.x += water * (wave * 0.011 + ripple * 0.0035);
                uv.y += water * (wave * 0.0028 + ripple * 0.0016);
                return saturate(uv);
            }

            float WaveGlints(float2 uv, float horizon, float time)
            {
                float depth = horizon - uv.y;
                float water = smoothstep(0.0, 0.04, depth) * (1.0 - smoothstep(0.24, 0.40, depth));
                float travel = sqrt(max(depth, 0.0)) * 61.0 - time * 2.9;
                float bend = sin(uv.x * 24.0 + travel * 0.33) * 0.8;
                float crest = smoothstep(0.71, 0.98, sin(travel + bend));
                float patches = smoothstep(0.04, 0.74, sin(uv.x * 39.0 + travel * 0.83)
                    * sin(uv.x * 67.0 - travel * 0.52));
                return water * crest * patches;
            }

            float FloatingMotes(float2 uv, float time)
            {
                float motes = 0.0;
                for (int i = 0; i < 6; i++)
                {
                    float fi = (float)i;
                    float mx = frac(0.14 * fi + 0.07 + sin(time * (0.18 + fi * 0.03) + fi * 2.1) * 0.08 + time * 0.015);
                    float my = frac(0.17 * fi + time * (0.045 + fi * 0.008));
                    float d = length((uv - float2(mx, my)) * float2(1.77, 1.0));
                    float twinkle = 0.55 + 0.45 * sin(time * (3.2 + fi) + fi * 4.0);
                    motes += smoothstep(0.018, 0.002, d) * twinkle;
                }
                return saturate(motes);
            }

            float Gull(float2 uv, float2 center, float size, float phase)
            {
                float2 localUV = (uv - center) / size;
                localUV.y *= 0.56;
                float x = abs(localUV.x);
                if (x > 1.1 || abs(localUV.y) > 0.7)
                    return 0.0;

                float flap = sin(phase);
                float wingCurve = (flap * 0.43 + 0.18) * x + 0.16 * sin(x * 3.14) - 0.12 * x * x;
                float width = lerp(0.115, 0.025, x);
                float wing = (1.0 - smoothstep(width * 0.55, width, abs(localUV.y - wingCurve)))
                    * (1.0 - smoothstep(0.87, 1.0, x));
                float body = 1.0 - smoothstep(0.78, 1.0, length(localUV / float2(0.15, 0.16)));
                return max(wing, body);
            }

            float Flock(float2 uv, float time)
            {
                float crossing = frac((time + 3.0) / 14.0);
                float x = lerp(1.19, 0.02, crossing);
                float y = 0.76 + sin(crossing * 4.8) * 0.055;
                float flap = time * 8.7;
                float birds = Gull(uv, float2(x, y), 0.014, flap);
                birds = max(birds, Gull(uv, float2(x + 0.055, y + 0.038), 0.011, flap + 1.6));
                birds = max(birds, Gull(uv, float2(x + 0.103, y + 0.002), 0.009, flap + 3.2));
                return birds;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float motion = 1.0 - _ReduceMotion;
                float time = _Time.y * motion;

                // Smooth Ken Burns breathing zoom + subtle mouse parallax
                float breath = 1.0 - (0.018 + 0.012 * sin(time * 0.24)) * motion;
                float2 uv = (input.uv - 0.5) * breath + 0.5;
                uv += _Parallax.xy * (0.018 * motion);
                uv = saturate(uv);

                float horizon = 0.42;
                half3 glintColor = half3(0.018, 0.095, 0.125);
                half3 moteColor  = half3(0.45, 0.80, 0.95);
                half3 color;

                if (_BackdropIndex < 0.5)
                {
                    // Moonlit Cove: shimmering silver moonbeam + sea-mist motes
                    color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, AnimateWater(uv, horizon, time)).rgb;
                    float moonBeam = smoothstep(0.24, 0.0, abs(uv.x - 0.52)) * (1.0 - smoothstep(0.10, horizon + 0.05, uv.y));
                    color += moonBeam * (0.06 + 0.03 * sin(time * 1.9 + uv.y * 28.0)) * half3(0.45, 0.78, 1.0);
                }
                else if (_BackdropIndex < 1.5)
                {
                    // Lantern Harbor: warm flickering golden lantern embers
                    uv.y = saturate(uv.y - 0.045);
                    horizon = 0.34;
                    glintColor = lerp(half3(0.012, 0.048, 0.072), half3(0.18, 0.09, 0.025),
                        smoothstep(0.55, 0.95, uv.x));
                    moteColor = half3(1.0, 0.62, 0.22);
                    color = SAMPLE_TEXTURE2D(_PortMap, sampler_PortMap, AnimateWater(uv, horizon, time)).rgb;
                    float flicker = 0.035 * sin(time * 7.3) * sin(time * 3.1) * motion;
                    color += max(0.0, flicker) * smoothstep(0.45, 0.95, uv.x) * half3(1.0, 0.55, 0.18);
                }
                else if (_BackdropIndex < 2.5)
                {
                    // Tropical Lagoon: drifting sunlit god-rays + warm breeze clouds
                    glintColor = half3(0.15, 0.28, 0.26);
                    moteColor = half3(1.0, 0.92, 0.62);
                    float2 skyUV = uv;
                    skyUV.x += smoothstep(0.60, 0.96, uv.y) * sin(time * 0.16) * 0.016;
                    color = SAMPLE_TEXTURE2D(_DayMap, sampler_DayMap, AnimateWater(skyUV, horizon, time)).rgb;
                    float ray = pow(saturate(sin((uv.x * 5.5 - uv.y * 2.2) + time * 0.22)), 4.0) * smoothstep(0.35, 0.95, uv.y);
                    color += ray * 0.065 * half3(1.0, 0.92, 0.70);
                }
                else
                {
                    // Stormy Sea: driving rain + dramatic periodic cloud lightning sheet-flash!
                    glintColor = half3(0.07, 0.11, 0.16);
                    moteColor = half3(0.55, 0.78, 1.0);
                    color = SAMPLE_TEXTURE2D(_StormMap, sampler_StormMap, AnimateWater(uv, horizon, time * 1.6)).rgb;
                    float2 rainUV = float2((uv.x + uv.y * 0.22) * 112.0, uv.y * 11.5 + time * 6.2);
                    rainUV.y += sin(floor(rainUV.x) * 4.41) * 0.6;
                    float rain = (1.0 - smoothstep(0.025, 0.085, abs(frac(rainUV.x) - 0.5)))
                        * smoothstep(0.74, 0.96, frac(rainUV.y));
                    color += rain * motion * half3(0.085, 0.115, 0.16);

                    float flashCycle = frac(time * 0.14);
                    float bolt = smoothstep(0.92, 0.96, flashCycle) * (1.0 - smoothstep(0.96, 1.0, flashCycle));
                    float bolt2 = smoothstep(0.965, 0.98, flashCycle) * (1.0 - smoothstep(0.98, 1.0, flashCycle));
                    float skyMask = smoothstep(0.35, 0.88, uv.y) * smoothstep(0.7, 0.15, abs(uv.x - 0.32));
                    color += (bolt + bolt2 * 0.7) * skyMask * motion * half3(0.45, 0.65, 1.0);
                }

                color += WaveGlints(uv, horizon, time) * glintColor;
                color += FloatingMotes(uv, time) * moteColor * (0.28 * motion);

                // Rolling sea horizon mist
                float fogBand = smoothstep(0.26, 0.42, uv.y) * (1.0 - smoothstep(0.42, 0.55, uv.y));
                float fog = 0.034 * fogBand * smoothstep(-0.25, 0.84,
                    sin(uv.x * 14.0 + uv.y * 21.0 - time * 0.52) + 0.35 * sin(uv.x * 33.0 - time * 0.88));
                color += fog * half3(0.28, 0.55, 0.66);

                // Gliding seabirds silhouette
                color = lerp(color, half3(0.003, 0.009, 0.014), Flock(uv, time) * 0.84 * motion);

                // Subtle cinematic framing vignette
                float2 centered = (input.uv - 0.5) * 2.0;
                float vig = 1.0 - dot(centered, centered) * 0.22;
                color *= saturate(vig);

                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
