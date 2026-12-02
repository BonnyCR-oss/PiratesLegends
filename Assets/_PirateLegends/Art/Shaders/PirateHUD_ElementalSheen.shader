Shader "PirateLegends/UI/ElementalSheen"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _SheenColor ("Sheen Color", Color) = (1,0.92,0.72,1)
        _SheenSpeed ("Sheen Speed", Range(0, 3)) = 0.42
        _SheenWidth ("Sheen Width", Range(0.02, 0.5)) = 0.14
        _SheenStrength ("Sheen Strength", Range(0, 1.5)) = 0.45
        _PulseSpeed ("Pulse Speed", Range(0, 6)) = 2.0
        _PulseStrength ("Pulse Strength", Range(0, 0.5)) = 0.08
        _RimGlow ("Rim Glow", Color) = (1,0.65,0.2,0)

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPos : TEXCOORD1;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _SheenColor;
            fixed4 _RimGlow;
            float _SheenSpeed;
            float _SheenWidth;
            float _SheenStrength;
            float _PulseSpeed;
            float _PulseStrength;
            float4 _ClipRect;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.worldPos = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.texcoord);
                fixed4 col = tex * i.color;
                col.a *= UnityGet2DClipping(i.worldPos.xy, _ClipRect);

                // Smooth sweeping diagonal specular glint across ornate brass & liquid bars
                float cycle = frac(_Time.y * _SheenSpeed);
                float sweepPos = cycle * 3.0 - 1.0;
                float diag = i.texcoord.x * 0.80 + i.texcoord.y * 0.38;
                float band = 1.0 - smoothstep(0.0, _SheenWidth, abs(diag - sweepPos));
                float luma = dot(tex.rgb, float3(0.299, 0.587, 0.114));
                float pulse = 1.0 + sin(_Time.y * _PulseSpeed) * _PulseStrength;

                // Glint catches brighter metallic highlights much more naturally
                col.rgb = col.rgb * pulse + _SheenColor.rgb * (band * _SheenStrength * (0.35 + luma * 0.85));
                col.rgb += _RimGlow.rgb * _RimGlow.a * (0.5 + 0.5 * sin(_Time.y * 2.6 + i.texcoord.x * 4.0));
                return col;
            }
            ENDCG
        }
    }
}
