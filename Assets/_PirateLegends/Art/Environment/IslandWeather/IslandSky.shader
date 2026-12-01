Shader "PirateLegends/IslandSky"
{
 Properties
 {
  [NoScaleOffset] _CloudMap("Cloud structure",2D)="gray"{}
  [NoScaleOffset] _Stars("Stars",2D)="black"{}
  _Daylight("Daylight",Range(0,1))=0
  _CloudCover("Cloud cover",Range(0,1))=0
  _Rain("Rain",Range(0,1))=0
  _LightDirection("Celestial light direction",Vector)=(.3,.7,-.5,0)
 }
 SubShader
 {
  Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
  Cull Off ZWrite Off
  Pass
  {
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_CloudMap);SAMPLER(sampler_CloudMap);
   TEXTURE2D(_Stars);SAMPLER(sampler_Stars);
   float _Daylight,_CloudCover,_Rain;
   float4 _LightDirection;
   float4 _LightningState; // xyz = normalized direction to bolt, w = flash intensity (0..1+)

   struct Varyings {float4 positionCS:SV_POSITION;float3 direction:TEXCOORD0;};
   Varyings Vert(float4 positionOS:POSITION)
   {Varyings o;o.positionCS=TransformObjectToHClip(positionOS.xyz);o.direction=positionOS.xyz;return o;}

   float SampleCloudDensity(float2 uv, float time, out float detail, out float billow)
   {
    float2 windA = time * float2(.0014, .00055);
    float2 windB = time * float2(-.0008, .0011);
    float baseA = SAMPLE_TEXTURE2D(_CloudMap, sampler_CloudMap, uv * .85 + windA).r;
    float baseB = SAMPLE_TEXTURE2D(_CloudMap, sampler_CloudMap, float2(uv.y, -uv.x) * 1.75 + windB + .37).r;
    float fineA = SAMPLE_TEXTURE2D(_CloudMap, sampler_CloudMap, uv * 3.85 + windA * 2.1 + .71).r;
    float fineB = SAMPLE_TEXTURE2D(_CloudMap, sampler_CloudMap, float2(-uv.y, uv.x) * 7.4 - windB * 2.8 + .19).r;
    billow = baseA * .62 + baseB * .38;
    detail = fineA * .65 + fineB * .35;
    return saturate(billow * .74 + detail * .26);
   }

   half4 Frag(Varyings i):SV_Target
   {
    float3 d = normalize(i.direction);
    float elevation = saturate(d.y);
    float night = 1 - _Daylight;
    float overcast = saturate(_CloudCover * .65 + _Rain * .35);

    // AAA Clear-to-Stormy Atmospheric Gradient (rich Rayleigh tropical blue, golden horizon scatter, deep indigo-slate storm)
    half3 clearHorizon = lerp(half3(.024, .048, .092), half3(.62, .80, .90), _Daylight);
    half3 clearZenith  = lerp(half3(.004, .012, .038), half3(.06, .30, .70), _Daylight);
    half3 stormHorizon = lerp(half3(.014, .022, .038), half3(.24, .30, .38), _Daylight);
    half3 stormZenith  = lerp(half3(.006, .010, .020), half3(.11, .16, .23), _Daylight);

    half3 horizon = lerp(clearHorizon, stormHorizon, overcast);
    half3 zenith  = lerp(clearZenith, stormZenith, overcast);
    half3 sky = lerp(horizon, zenith, pow(elevation, .44));

    // Celestial disk & HDR Mie scattering halo (triggers crisp ACES Bloom on clear skies!)
    float3 sunDir = normalize(_LightDirection.xyz);
    float alignment = dot(d, sunDir);
    float sunVis = pow(saturate(1 - _CloudCover * .88 - _Rain * .5), 1.6);
    float disk = smoothstep(lerp(.99962, .99984, _Daylight), lerp(.99980, .99995, _Daylight), alignment);
    float halo = pow(saturate(alignment), lerp(55, 220, _Daylight));
    float wideGlow = pow(saturate(alignment * .5 + .5), 5) * .28;
    sky += lerp(half3(.68, .82, 1.15), half3(8.5, 6.8, 4.4), _Daylight) * disk * sunVis;
    sky += lerp(half3(.05, .09, .18), half3(.62, .38, .18), _Daylight) * halo * lerp(1, .22, overcast);
    // Warm golden horizon haze facing sun during clear/partly cloudy skies
    sky += half3(.32, .18, .08) * _Daylight * pow(1 - elevation, 3.2) * pow(saturate(alignment * .5 + .5), 2.5) * (1 - overcast * .85);

    // Stars visible through gaps in the clouds at night
    float2 starUV = float2(atan2(d.z, d.x) / 6.283185 + .5, asin(clamp(d.y, -1, 1)) / 3.141593 + .5);
    half3 stars = SAMPLE_TEXTURE2D(_Stars, sampler_Stars, starUV).rgb;

    // Multi-layered curved cloud dome projection
    float domeY = max(.065, d.y + .11);
    float2 plane = d.xz / domeY;
    float2 uv = plane * .105;
    float detail, billow;
    float structure = SampleCloudDensity(uv, _Time.y, detail, billow);

    // Second high-altitude cirrus/stratus layer for depth
    float detailHigh, billowHigh;
    float highStruct = SampleCloudDensity(uv * .48 + .43, _Time.y * .55, detailHigh, billowHigh);

    // Directional derivative towards sun for volumetric self-shadowing
    float2 sunStep = sunDir.xz / max(.15, abs(sunDir.y) + .2) * .018;
    float d2, b2;
    float towardSun = SampleCloudDensity(uv + sunStep, _Time.y, d2, b2);
    float selfShadow = saturate(.5 + (towardSun - structure) * 4.2);

    float cutoff = lerp(.76, .18, _CloudCover);
    float edgeWidth = lerp(.16, .28, _CloudCover);
    float lowCloud = smoothstep(cutoff, cutoff + edgeWidth, structure);
    float highCloud = smoothstep(cutoff + .08, cutoff + .32, highStruct) * .55;
    float cloudMask = saturate(lowCloud + highCloud * (1 - lowCloud * .7)) * smoothstep(-.08, .09, d.y);

    // Star occlusion by actual cloud density
    sky += stars * night * night * smoothstep(0, .18, d.y) * (1 - cloudMask) * pow(1 - _CloudCover * .85, 1.5);

    // Volumetric cloud lighting: crisp HDR silver-lined tops, brooding dark storm bases
    half3 litTop = lerp(half3(.08, .12, .22), half3(1.12, 1.14, 1.18), _Daylight);
    half3 darkBase = lerp(half3(.010, .014, .025), half3(.19, .24, .30), _Daylight);
    darkBase = lerp(darkBase, lerp(half3(.005, .008, .016), half3(.10, .13, .18), _Daylight), _Rain);

    float verticalGrad = saturate(billow * .72 + detail * .28 - selfShadow * .46);
    half3 cloudColor = lerp(darkBase, litTop, verticalGrad);

    // Silver lining / forward scattering near sun/moon
    float silverLining = pow(saturate(alignment), 7) * (1 - lowCloud * .62) * lowCloud * 2.4;
    cloudColor += lerp(half3(.18, .26, .48), half3(1.35, 1.12, .78), _Daylight) * (silverLining + wideGlow * (1 - selfShadow));

    // In-cloud & bolt HDR lightning illumination when cloudy or raining
    float flash = _LightningState.w;
    if (flash > .001)
    {
     float3 boltDir = normalize(float3(_LightningState.x, max(.18, _LightningState.y), _LightningState.z));
     float boltAlign = saturate(dot(d, boltDir));
     float sheetGlow = pow(boltAlign, 4.5) * .85 + pow(boltAlign, 24) * 2.45;
     float internalVein = smoothstep(.32, .76, detail) * (1 - smoothstep(.70, .98, billow));
     half3 lightningTint = half3(.72, .92, 1.35) * flash;
     cloudColor += lightningTint * (sheetGlow * (.55 + internalVein * 1.85) + .18);
     sky += lightningTint * (pow(boltAlign, 10) * .72 + .10) * (1 - cloudMask * .38);
    }

    float distanceFade = smoothstep(-.05, .22, d.y);
    cloudColor = lerp(horizon * lerp(.88, .68, _Rain), cloudColor, distanceFade);
    sky = lerp(sky, cloudColor, cloudMask * lerp(.42, .99, saturate(_CloudCover + _Rain * .3)));
    sky = lerp(horizon * lerp(.72, .52, _Rain), sky, smoothstep(-.14, .03, d.y));
    return half4(sky, 1);
   }
   ENDHLSL
  }
 }
}