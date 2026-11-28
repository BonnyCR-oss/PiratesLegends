Shader "PirateLegends/PrototypeOcean"
{
 Properties
 {
     _DeepColor("Deep water", Color) = (0.018,0.19,0.29,1)
     _ShallowColor("Shallow water", Color) = (0.08,0.68,0.63,1)
     _FoamColor("Sea foam", Color) = (0.84,0.97,0.91,1)
     _WaveHeight("Wave height", Range(0,1)) = 0.14
     _IslandHeight("Island elevation", 2D) = "black" {}
     [NoScaleOffset] _SurfaceMap("Wave slopes (RG), variation (B)", 2D) = "gray" {}
     _SurfaceScale("Surface tile size (metres)", Float) = 24
     _NormalStrength("Small wave strength", Range(0,2)) = 0.55
     _Roughness("Water roughness", Range(0.05,0.7)) = 0.22
     _FoamStrength("Foam amount", Range(0,1)) = 0.65
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
  Pass
  {
   Tags { "LightMode"="UniversalForward" }
   ZWrite Off
   Cull Back
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _ADDITIONAL_LIGHTS
   #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

   TEXTURE2D(_IslandHeight);
   SAMPLER(sampler_IslandHeight);
   TEXTURE2D(_SurfaceMap);
   SAMPLER(sampler_SurfaceMap);
   CBUFFER_START(UnityPerMaterial)
       half4 _DeepColor, _ShallowColor, _FoamColor;
       float _WaveHeight;
       float _SurfaceScale, _NormalStrength, _Roughness, _FoamStrength;
   CBUFFER_END
   float4 _SeaState;
   float4 _ArchipelagoBounds;
   float4 _LightningState;
   float _NightAmount;
   float _CloudAmount;
   float _RainAmount;
   float4x4 _HullWorldToLocal;
   float4 _HullRange;
   float4 _HullWidths[17];
   static const float2 Swell = float2(.109, .057);
   static const float2 Crossing = float2(-.097, .176);
   static const float2 Chop = float2(.264, -.157);

   struct Attributes { float4 positionOS : POSITION; };
   struct Varyings
   {
       float4 positionCS : SV_POSITION;
       float3 world : TEXCOORD0;
       half fog : TEXCOORD1;
   };

   float GroundHeight(float2 p)
   {
       float2 size = _ArchipelagoBounds.zw > 1 ? _ArchipelagoBounds.zw : float2(256, 256);
       float2 minCorner = _ArchipelagoBounds.zw > 1 ? _ArchipelagoBounds.xy : float2(-128, -128);
       float2 uv = (p - minCorner) / size;
       float inside = step(0, uv.x) * step(0, uv.y) * step(uv.x, 1) * step(uv.y, 1);
       float height = SAMPLE_TEXTURE2D_LOD(_IslandHeight, sampler_IslandHeight, uv, 0).r * 64 - 12;
       return lerp(-12, height, inside);
   }

   float3 WavePhase(float2 p, float time)
   {
       return float3(dot(p, Swell), dot(p, Crossing), dot(p, Chop)) - time * float3(.79, 1.18, 1.62);
   }

   float WaveAmplitude(float ground)
   {
       float weatherSwell = lerp(1, 3.8, _SeaState.y) * lerp(1, 1.45, _CloudAmount);
       return _WaveHeight * weatherSwell * lerp(.32, 1, smoothstep(.2, 5.5, _SeaState.x - ground));
   }

   Varyings Vert(Attributes input)
   {
       Varyings output;
       float3 world = TransformObjectToWorld(input.positionOS.xyz);
       float time = lerp(_Time.y, _SeaState.z, _SeaState.w);
       float3 phase = WavePhase(world.xz, time);
       world.y += _SeaState.x + WaveAmplitude(GroundHeight(world.xz)) * dot(sin(phase), float3(1,.48,.23));
       output.positionCS = TransformWorldToHClip(world);
       output.world = world;
       output.fog = ComputeFogFactor(output.positionCS.z);
       return output;
   }

   half4 Frag(Varyings input) : SV_Target
   {
       float hullDistance = 100;
       float wake = 0;
       float time = lerp(_Time.y, _SeaState.z, _SeaState.w);
       float storm = _SeaState.y;
       float2 p = input.world.xz;
       // Filtered spectral slopes replace axis-aligned value noise. Different scales,
       // rotations and currents avoid a visible tile and remain stable at distance.
       float2 uv = p / max(_SurfaceScale, 1);
       float2 rotated = float2(.7986 * uv.x - .6018 * uv.y, .6018 * uv.x + .7986 * uv.y);
       half3 surfaceA = SAMPLE_TEXTURE2D(_SurfaceMap, sampler_SurfaceMap, uv + time * float2(-.012,.006)).rgb;
       half3 surfaceB = SAMPLE_TEXTURE2D(_SurfaceMap, sampler_SurfaceMap, rotated * 2.173 + time * float2(.009,-.014) + .37).rgb;
       half3 surfaceC = SAMPLE_TEXTURE2D(_SurfaceMap, sampler_SurfaceMap, uv * .413 + time * float2(-.004,-.003) + .71).rgb;
       float noise = surfaceA.b;
       float fine = surfaceB.b;
       if (_HullRange.z > .5)
       {
           float3 hullPosition = mul(_HullWorldToLocal, float4(input.world,1)).xyz;
           float2 local = hullPosition.xz;
           float endDistance = max(_HullRange.x - local.y, local.y - _HullRange.y);
           if (endDistance < 2)
           {
               float sample = saturate((local.y - _HullRange.x) / (_HullRange.y - _HullRange.x)) * 16;
               int station = min((int)sample, 15);
               float2 sides = lerp(_HullWidths[station].xy, _HullWidths[station + 1].xy, sample - station);
               // The hull flares above the calm waterline and narrows toward the keel.
               float taper = smoothstep(0, 1.6, min(sample, 16 - sample));
               float flare = (.16 + .32 * clamp(hullPosition.y + 5.85, -2.0, 2.6)) * taper;
               sides += float2(-flare, flare);
               hullDistance = max(endDistance, max(sides.x - local.x, local.x - sides.y));
               clip(hullDistance);
           }
           float speed = abs(_HullRange.w);
           float aft = _HullRange.w >= 0 ? _HullRange.x - local.y : local.y - _HullRange.y;
           float length = lerp(6, 72, speed);
           float spread = 1.7 + aft * .28;
           float kelvinArm = 1 - smoothstep(.25, 1.85, abs(abs(local.x - 1.03) - spread + (noise - .5) * .9));
           float centerTurbulence = (1 - smoothstep(.2, 2.2 + aft * .08, abs(local.x - 1.03))) * smoothstep(.22, .75, fine * .6 + noise * .4);
           float bowDist = _HullRange.w >= 0 ? local.y - (_HullRange.y - 3.5) : (_HullRange.x + 3.5) - local.y;
           float bowWave = (1 - smoothstep(-2.5, 4.5, abs(bowDist))) * (1 - smoothstep(.1, 3.2, abs(abs(local.x - 1.03) - 2.1 - max(0, -bowDist) * .35))) * speed * 1.35;
           wake = saturate(step(0, aft) * (1 - smoothstep(1, length, aft)) * (kelvinArm + centerTurbulence * .75) * speed * smoothstep(.20,.64,noise) + bowWave);
       }

       float ground = GroundHeight(p);
       float3 phase = WavePhase(p, time);
       float3 slopes = cos(phase);
       float crest = dot(sin(phase), float3(1,.48,.23));
       float amplitude = WaveAmplitude(ground);
       // Evaluate the waterline analytically in the fragment: interpolated mesh
       // heights expose the coarse ocean triangles in depth and foam masks.
       float surfaceHeight = _SeaState.x + amplitude * crest;
       float depth = max(0, surfaceHeight - ground);
       float3 surfacePosition = float3(p.x, surfaceHeight, p.y);
       float2 gradient = amplitude * (slopes.x * Swell + .48 * slopes.y * Crossing + .23 * slopes.z * Chop);
       float distanceToView = distance(_WorldSpaceCameraPos, input.world);
       float2 a = surfaceA.rg * 2 - 1;
       float2 b = surfaceB.rg * 2 - 1;
       b = float2(.7986 * b.x + .6018 * b.y, -.6018 * b.x + .7986 * b.y);
       float rippleFade = 1 - smoothstep(100, 550, distanceToView);
       // Raindrop micro-ripples across the water surface when raining
       float2 rainUV1 = p * 1.45 + float2(time * .8, -time * .6);
       float2 rainUV2 = p * 2.15 + float2(-time * .7, time * .9);
       float2 rainRings = (sin(rainUV1 * 6.2831) * cos(rainUV2 * 6.2831)) * _RainAmount * .38 * (1 - smoothstep(15, 95, distanceToView));
       float windChop = lerp(1, 1.38, _CloudAmount) * lerp(1, 1.85, storm);
       gradient += ((a * .72 + b * .36 + (surfaceC.rg * 2 - 1) * .24) * _NormalStrength * windChop + rainRings)
           * lerp(.6,1,saturate(depth)) * rippleFade;
       float3 normal = normalize(float3(-gradient.x, 1, -gradient.y));
       float3 view = normalize(GetWorldSpaceViewDir(surfacePosition));
       Light sun = GetMainLight();
       float NoV = saturate(dot(normal,view));
       float fresnel = .0204 + .9796 * pow(1 - NoV, 5);
       // Fully reach deep water before the finite terrain height-map boundary.
       float shallow = exp(-depth * .21) * (1 - smoothstep(5,8,depth));
       half3 deepTint = lerp(_DeepColor.rgb, half3(.010, .075, .115), saturate(_CloudAmount * .55 + storm * .65));
       half3 shallowTint = lerp(_ShallowColor.rgb, half3(.035, .32, .32), saturate(_CloudAmount * .45 + storm * .55));
       half3 color = lerp(deepTint, shallowTint, shallow);
       color *= lerp(1,.58,storm) * lerp(1,.78,_CloudAmount) * (.96 + surfaceC.b * .08) * lerp(1,.065,_NightAmount);
       color *= .86 + .14 * saturate(dot(normal,sun.direction));
       float3 reflectionDirection = reflect(-view,normal);
       half3 environment = GlossyEnvironmentReflection(reflectionDirection, _Roughness + storm * .12 + _CloudAmount * .06, 1);
       // Analytic sky tint is a gentle fallback before Unity's sky probe updates.
       half3 sky = lerp(half3(.43,.64,.72),half3(.18,.39,.61),saturate(reflectionDirection.y));
       sky = lerp(sky, half3(.22,.27,.33), saturate(_CloudAmount * .65 + storm * .5));
       environment = lerp(sky,environment,.8) * lerp(1,.58,storm) * lerp(1,.10,_NightAmount);
       color = lerp(color,environment,fresnel * .88);
       float3 halfway = normalize(sun.direction + view);
       float roughness = max(.06,_Roughness + storm * .10 + _CloudAmount * .05);
       float alpha2 = pow(roughness,4);
       float NoH = saturate(dot(normal,halfway));
       float denominator = NoH * NoH * (alpha2 - 1) + 1;
       float distribution = alpha2 / max(3.14159 * denominator * denominator,.00001);
       float k = (roughness + 1) * (roughness + 1) * .125;
       float NoL = saturate(dot(normal,sun.direction));
       float geometry = (NoV / max(NoV * (1-k)+k,.001)) * (NoL / max(NoL * (1-k)+k,.001));
       float specular = min(3.0,distribution * geometry * fresnel / max(4 * NoV,.04));
       color += specular * sun.color * lerp(.8,.25,saturate(storm + _CloudAmount * .45));
       if (_LightningState.w > .001)
       {
           float3 boltDir = normalize(float3(_LightningState.x, max(.22, _LightningState.y), _LightningState.z));
           float3 boltHalf = normalize(boltDir + view);
           float boltSpec = pow(saturate(dot(normal, boltHalf)), 42) * 2.4;
           float boltDiff = saturate(dot(normal, boltDir)) * .28;
           color += half3(.58, .78, 1.0) * _LightningState.w * (boltSpec * fresnel + boltDiff + fresnel * .22);
       }
       #if defined(_ADDITIONAL_LIGHTS)
        InputData inputData=(InputData)0;
        inputData.positionWS=surfacePosition;
        inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(input.positionCS);
        uint pixelLightCount=GetAdditionalLightsCount();
        LIGHT_LOOP_BEGIN(pixelLightCount)
         Light lamp=GetAdditionalLight(lightIndex,surfacePosition);
         float glint=pow(saturate(dot(reflect(-lamp.direction,normal),view)),36);
         color+=lamp.color*lamp.distanceAttenuation*(glint*.22+saturate(dot(normal,lamp.direction))*.018);
        LIGHT_LOOP_END
       #endif

       // Sparse broken foam in calm water; storm crests and the existing ship wake
       // retain weather/helm integration. fwidth softens sub-pixel shore bands.
       float aa = max(fwidth(depth) * 1.5,.08);
       float shoreBand = 1 - smoothstep(.12,.65 + aa,depth);
       float shorePattern = smoothstep(.28,.65,noise * .65 + fine * .35);
       float breakerDepth = .9 + .32 * sin(time * .9 + surfaceC.b * 5);
       float breakers = (1 - smoothstep(.10,.24 + aa,abs(depth-breakerDepth))) * smoothstep(.53,.75,noise);
       float whitecaps = smoothstep(.88,1.45,crest) * smoothstep(.50,.78,fine) * lerp(.025,.78,saturate(storm + _CloudAmount * .28));
       float hullFoam = (1 - smoothstep(.05,1.65,hullDistance)) * smoothstep(.30,.68,noise) * lerp(.18,.78,abs(_HullRange.w));
       float foam = saturate(shoreBand * shorePattern * .75 + breakers * .24 + whitecaps + hullFoam + wake * .88) * _FoamStrength;
       half3 foamTint = _FoamColor.rgb * lerp(1,.65,storm) * lerp(1,.13,_NightAmount) + half3(.55,.75,1.0) * (_LightningState.w * .45);
       color = lerp(color, foamTint, foam);
       return half4(MixFog(color,input.fog),1);
   }
   ENDHLSL
  }
 }
}
