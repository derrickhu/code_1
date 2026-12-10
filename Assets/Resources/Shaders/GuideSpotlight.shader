Shader "Liangshan/GuideSpotlight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _RectSize ("Overlay Size (W, H)", Vector) = (1080, 1920, 0, 0)
        _HoleRect ("Hole (cx, cy, hw, hh)", Vector) = (0, 0, 120, 60)
        _HoleParams ("(radius, feather, rimW, vignette)", Vector) = (26, 14, 18, 0.14)
        _DimColor ("Dim Color", Color) = (0.025, 0.055, 0.105, 0.66)
        _RimColor ("Rim Glow Color", Color) = (1.0, 0.88, 0.48, 0.42)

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

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color  : COLOR;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos   : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv    : TEXCOORD0;
            };

            fixed4 _Color;
            float4 _RectSize;
            float4 _HoleRect;
            float4 _HoleParams;
            fixed4 _DimColor;
            fixed4 _RimColor;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Overlay local pixel coordinates centered at (0,0)
                float2 p = (i.uv - 0.5) * _RectSize.xy;
                float r = min(_HoleParams.x, min(_HoleRect.z, _HoleRect.w));
                float2 q = abs(p - _HoleRect.xy) - max(_HoleRect.zw - r, 0.0);
                float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;

                // Seamless feathered rounded cutout (0 inside hole, 1 outside)
                float feather = max(_HoleParams.y, 1.0);
                float mask = smoothstep(-feather * 0.25, feather, d);

                // Gentle cinematic radial vignette on the dimmed backdrop
                float2 vigUv = (i.uv - 0.5) * 2.0;
                float vig = 1.0 + dot(vigUv, vigUv) * _HoleParams.w;

                // Soft imperial-gold rim aura tightly hugging the rounded cutout perimeter
                float rimW = max(_HoleParams.z, 1.0);
                float rim = exp(-abs(d) / rimW) * smoothstep(-feather * 0.45, feather * 0.55, d + rimW * 0.35);

                float alphaScale = i.color.a;
                float dimA = saturate(_DimColor.a * mask * vig) * alphaScale;
                float rimA = saturate(_RimColor.a * rim) * alphaScale;

                float outA = saturate(dimA + rimA * (1.0 - dimA * 0.35));
                float3 outRgb = (_DimColor.rgb * dimA + _RimColor.rgb * rimA) / max(outA, 0.0001);
                return fixed4(outRgb, outA);
            }
            ENDCG
        }
    }
}
