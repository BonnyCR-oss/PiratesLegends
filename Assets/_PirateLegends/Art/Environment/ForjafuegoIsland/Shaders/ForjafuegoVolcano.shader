Shader "PirateLegends/ForjafuegoVolcano"
{
    Properties
    {
        _BaseMap ("Basalt Albedo", 2D) = "gray" {}
        _BumpMap ("Basalt Normal", 2D) = "bump" {}
        _LavaMap ("Lava Noise Map", 2D) = "white" {}
        _RockTint ("Volcanic Basalt Tint", Color) = (0.72, 0.74, 0.78, 1.0)
        _LavaWhite ("White-Hot Crater Core", Color) = (1.0, 0.96, 0.78, 1.0)
        _LavaCore ("Molten Magma Core", Color) = (1.0, 0.56, 0.08, 1.0)
        _LavaEdge ("Deep Crimson Lava Edge", Color) = (0.95, 0.12, 0.01, 1.0)
        _Emission ("HDR Lava Emission", Range(1.0, 14.0)) = 6.8
        _FlowSpeed ("Lava Flow Speed", Float) = 0.28
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "DisableBatching"="True" }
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

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_LavaMap); SAMPLER(sampler_LavaMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4  _RockTint;
                half4  _LavaWhite;
                half4  _LavaCore;
                half4  _LavaEdge;
                half   _Emission;
                float  _FlowSpeed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float3 localPos    : TEXCOORD1;
                float3 worldPos    : TEXCOORD2;
                float3 worldNormal : TEXCOORD3;
                float3 worldTangent : TEXCOORD4;
                float3 worldBitangent : TEXCOORD5;
                float  fogFactor   : TEXCOORD6;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.localPos = IN.positionOS.xyz;
                OUT.worldPos = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(OUT.worldPos);
                VertexNormalInputs nrm = GetVertexNormalInputs(IN.normalOS, IN.tangentOS);
                OUT.worldNormal = nrm.normalWS;
                OUT.worldTangent = nrm.tangentWS;
                OUT.worldBitangent = nrm.bitangentWS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float hNorm = saturate((IN.localPos.y + 6.0) / 92.0);
                float ang = atan2(IN.localPos.z, IN.localPos.x);

                // 1. REALISTIC DARK VOLCANIC CHARCOAL-SLATE ROCK (cool obsidian-grey, NOT brown mud!)
                float2 detailUV = IN.worldPos.xz * 0.045 + float2(0.0, IN.worldPos.y * 0.055);
                half lumaA = dot(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb, half3(0.3, 0.59, 0.11));
                half lumaB = dot(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, detailUV).rgb, half3(0.3, 0.59, 0.11));
                half rockGrain = saturate(lerp(lumaA, lumaB, 0.45));

                half3 darkSlate  = half3(0.055, 0.058, 0.068) + rockGrain * half3(0.11, 0.112, 0.125);
                half3 summitChar = half3(0.025, 0.026, 0.032) + rockGrain * half3(0.06, 0.062, 0.070);
                half3 rockAlb = lerp(darkSlate, summitChar, smoothstep(0.30, 0.85, hNorm)) * _RockTint.rgb;

                // Sharp tangent-space Normal Map for craggy rock facets
                half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv * 1.5), 2.1);
                half3x3 TBN = half3x3(normalize(IN.worldTangent), normalize(IN.worldBitangent), normalize(IN.worldNormal));
                half3 N = normalize(mul(nTS, TBN));

                Light mainLight = GetMainLight();
                half ndl = saturate(dot(N, mainLight.direction));
                half slopeAO = saturate(0.42 + 0.58 * N.y);
                half3 litRock = rockAlb * (mainLight.color * (ndl * 0.95 + 0.12) + half3(0.14, 0.15, 0.18)) * slopeAO;

                // 2. REFERENCE-MATCHED INCANDESCENT LAVA CASCADING & BRANCHING FROM THE SUMMIT CRATER!
                float t = _Time.y * _FlowSpeed;
                float2 uvFlow1 = float2(ang * 3.8, hNorm * 5.2 + t);
                float2 uvFlow2 = float2(ang * 9.5 + 0.27, hNorm * 11.0 + t * 1.65);
                half n1 = SAMPLE_TEXTURE2D(_LavaMap, sampler_LavaMap, uvFlow1).r;
                half n2 = SAMPLE_TEXTURE2D(_LavaMap, sampler_LavaMap, uvFlow2 + n1 * 0.18).g;
                half nFine = SAMPLE_TEXTURE2D(_LavaMap, sampler_LavaMap, float2(ang * 18.0, hNorm * 16.0 + t * 2.1)).b;

                // Primary bright lava cascades pouring over the upper rim
                float warp1 = ang + sin(hNorm * 11.0) * 0.12 + (n1 - 0.5) * 0.16;
                float mainStreams = pow(saturate(1.0 - abs(sin(warp1 * 3.0 + 0.45)) * 4.2), 2.2);
                // Secondary delicate branching glowing filaments fanning outward from the top (like the reference photo!)
                float warp2 = ang + (n2 - 0.5) * 0.24;
                float fineVeins = pow(saturate(1.0 - abs(sin(warp2 * 11.0 + n1 * 4.5)) * 5.8), 2.6) * (0.45 + 0.85 * nFine);

                // Taper down smoothly from top crater — lower 35% of volcano stays pure dark rock!
                float mainReach = smoothstep(0.32 + (n1 - 0.5) * 0.16, 0.84, hNorm);
                float veinReach = smoothstep(0.46 + (n2 - 0.5) * 0.18, 0.88, hNorm);

                // Blinding white-hot overflow ONLY inside the crater mouth & spilled channels (keeps outer jagged peak tips dark rocky silhouette!)
                float rHoriz = length(IN.localPos.xz);
                float craterCore = smoothstep(26.0, 15.0, rHoriz) * smoothstep(0.76, 0.88, hNorm);
                float lipOverflow = smoothstep(29.0, 21.0, rHoriz) * smoothstep(0.84, 0.94, hNorm + (n1 - 0.5) * 0.08);

                float lavaIntensity = saturate(max(max(mainStreams * mainReach, fineVeins * veinReach * 0.92), max(craterCore, lipOverflow * 0.95)));

                // Color gradient matching reference: White-hot at crater mouth -> bright orange-gold -> deep fiery red at cool tips!
                half heat = saturate(lavaIntensity * 0.85 + lipOverflow * 0.65 + craterCore * 0.85 + n2 * 0.25 - (1.0 - hNorm) * 0.35);
                half3 lavaCol = lerp(_LavaEdge.rgb, _LavaCore.rgb, smoothstep(0.15, 0.68, heat));
                lavaCol = lerp(lavaCol, _LavaWhite.rgb, smoothstep(0.72, 0.98, heat));
                half pulse = 0.90 + 0.14 * sin(_Time.y * 2.8 + hNorm * 10.0);
                lavaCol *= (_Emission * pulse);

                // Fiery red glow reflecting onto the dark rock right beside the lava & upper rim
                half glowBounce = saturate(mainStreams * mainReach * 0.65 + smoothstep(0.76, 0.98, hNorm) * 0.45) * (1.0 - lavaIntensity);
                half3 rockPart = litRock + _LavaEdge.rgb * glowBounce * 1.15;
                // Keep fog very light on the giant distant volcano rock and ZERO fog on the incandescent lava!
                half3 foggedRock = lerp(rockPart, MixFog(rockPart, IN.fogFactor), 0.28);
                half3 col = lerp(foggedRock, lavaCol, smoothstep(0.08, 0.38, lavaIntensity));
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
