Shader "PirateLegends/IslandNature"
{
 Properties
 {
  _BaseColor("Tint", Color)=(1,1,1,1)
  [NoScaleOffset] _DetailTex("Surface grain",2D)="gray"{}
  _Grain("Grain strength",Range(0,1))=.16
  _Wind("Wind sway",Range(0,.5))=.12
  _Translucency("Leaf translucency",Range(0,1))=.22
  [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull",Float)=0
 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Cull [_Cull]
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
  TEXTURE2D(_DetailTex);SAMPLER(sampler_DetailTex);
  float _RainAmount;
  CBUFFER_START(UnityPerMaterial)
   half4 _BaseColor;float _Grain,_Wind,_Translucency,_Cull;
  CBUFFER_END
  struct Attributes
  {
   float4 positionOS:POSITION;float3 normalOS:NORMAL;half4 color:COLOR;
   UNITY_VERTEX_INPUT_INSTANCE_ID
  };
  float3 WindPosition(float3 p,float mask)
  {
   float slow=sin(p.x*.31+p.z*.19+_Time.y*.83);
   float gust=sin(p.x*.12-p.z*.27+_Time.y*1.17);
   p.xz+=float2(1,.38)*(slow*.7+gust*.3)*_Wind*mask*(1+_RainAmount);
   p.y+=sin(p.z*.7+_Time.y*1.4)*_Wind*mask*.13;return p;
  }
  ENDHLSL
  Pass
  {
   Name "ForwardLit"
   Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_instancing
   #pragma multi_compile _ _ADDITIONAL_LIGHTS
   #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
   #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   struct Varyings
   {
    float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;
    half4 color:TEXCOORD2;half fog:TEXCOORD3;
    UNITY_VERTEX_INPUT_INSTANCE_ID
   };
   Varyings Vert(Attributes i)
   {
    Varyings o;UNITY_SETUP_INSTANCE_ID(i);UNITY_TRANSFER_INSTANCE_ID(i,o);
    o.world=WindPosition(TransformObjectToWorld(i.positionOS.xyz),i.color.a);
    o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(i.normalOS);
    o.color=i.color;o.fog=ComputeFogFactor(o.positionCS.z);return o;
   }
   half4 Frag(Varyings i,FRONT_FACE_TYPE face:FRONT_FACE_SEMANTIC):SV_Target
   {
    UNITY_SETUP_INSTANCE_ID(i);
    half3 n=normalize(i.normal)*IS_FRONT_VFACE(face,1,-1);
    float3 blend=pow(abs(n),4);blend/=max(dot(blend,1),.001);
    half grain=SAMPLE_TEXTURE2D(_DetailTex,sampler_DetailTex,i.world.yz*.6).r*blend.x
      +SAMPLE_TEXTURE2D(_DetailTex,sampler_DetailTex,i.world.xz*.6).r*blend.y
      +SAMPLE_TEXTURE2D(_DetailTex,sampler_DetailTex,i.world.xy*.6).r*blend.z;
    half3 albedo=i.color.rgb*_BaseColor.rgb*(1+(grain-.5)*_Grain);
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
    half NoL=saturate(dot(n,sun.direction));half diffuse=lerp(NoL,(NoL+.22)/1.22,i.color.a*.5);
    half3 ambient=max(SampleSH(n),half3(.001,.001,.001));
    half3 color=albedo*(ambient+sun.color*diffuse*sun.shadowAttenuation);
    half back=pow(saturate(dot(-n,sun.direction)),2)*_Translucency*i.color.a;
    color+=albedo*sun.color*back*lerp(.4,1,sun.shadowAttenuation);
    #if defined(_ADDITIONAL_LIGHTS)
     InputData inputData=(InputData)0;
     inputData.positionWS=i.world;
     inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
     uint pixelLightCount=GetAdditionalLightsCount();
     LIGHT_LOOP_BEGIN(pixelLightCount)
      Light lamp=GetAdditionalLight(lightIndex,i.world,half4(1,1,1,1));
      color+=albedo*lamp.color*saturate(dot(n,lamp.direction))*lamp.distanceAttenuation*lamp.shadowAttenuation;
     LIGHT_LOOP_END
    #endif
    return half4(MixFog(color,i.fog),1);
   }
   ENDHLSL
  }
  Pass
  {
   Name "ShadowCaster"
   Tags {"LightMode"="ShadowCaster"}
   ZWrite On ZTest LEqual ColorMask 0
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex ShadowVert
   #pragma fragment ShadowFrag
   #pragma multi_compile_instancing
   #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
   float3 _LightDirection;float3 _LightPosition;
   struct ShadowVaryings {float4 positionCS:SV_POSITION;};
   ShadowVaryings ShadowVert(Attributes i)
   {
    UNITY_SETUP_INSTANCE_ID(i);ShadowVaryings o;
    float3 p=WindPosition(TransformObjectToWorld(i.positionOS.xyz),i.color.a);
    float3 n=TransformObjectToWorldNormal(i.normalOS);
    #if _CASTING_PUNCTUAL_LIGHT_SHADOW
     float3 d=normalize(_LightPosition-p);
    #else
     float3 d=_LightDirection;
    #endif
    o.positionCS=ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p,n,d)));return o;
   }
   half4 ShadowFrag(ShadowVaryings i):SV_Target {return 0;}
   ENDHLSL
  }
  Pass
  {
   Name "DepthOnly"
   Tags {"LightMode"="DepthOnly"}
   ZWrite On ColorMask R
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex DepthVert
   #pragma fragment DepthFrag
   #pragma multi_compile_instancing
   float4 DepthVert(Attributes i):SV_POSITION
   {UNITY_SETUP_INSTANCE_ID(i);return TransformWorldToHClip(WindPosition(TransformObjectToWorld(i.positionOS.xyz),i.color.a));}
   half DepthFrag():SV_Target {return 0;}
   ENDHLSL
  }
 }
}
