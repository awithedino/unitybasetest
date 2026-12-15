Shader "Escape/UI/CameraShutter"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _BladeColor ("Blade Color", Color) = (0.05, 0.06, 0.08, 1)
        _BladeAltColor ("Blade Alt Color", Color) = (0.085, 0.098, 0.125, 1)
        _SeamColor ("Seam Color", Color) = (0.20, 0.24, 0.31, 1)
        _RimColor ("Aperture Rim Color", Color) = (0.34, 0.40, 0.50, 1)
        _BladeCount ("Blade Count", Range(4, 12)) = 8
        _TwistRadians ("Twist Radians", Range(0, 1.5)) = 0.65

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
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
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
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _BladeColor;
            fixed4 _BladeAltColor;
            fixed4 _SeamColor;
            fixed4 _RimColor;
            float _BladeCount;
            float _TwistRadians;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float progress = saturate(i.color.a);
                if (progress <= 0.0001)
                {
                    return fixed4(0.0, 0.0, 0.0, 0.0);
                }

                float2 screenSize = max(_ScreenParams.xy, float2(1.0, 1.0));
                float aspect = screenSize.x / screenSize.y;
                float2 p = (i.vertex.xy / screenSize - 0.5) * float2(aspect, 1.0);
                float maxRadius = length(float2(aspect * 0.5, 0.5));

                float twist = progress * _TwistRadians;
                float s = sin(twist);
                float c = cos(twist);
                float2 pr = float2(c * p.x - s * p.y, s * p.x + c * p.y);

                float apertureR = lerp(maxRadius * 1.12, -0.015, progress);

                float n = max(4.0, floor(_BladeCount + 0.5));
                float sector = 6.2831853 / n;
                float angle = atan2(pr.y, pr.x);
                float sectorIdx = floor(angle / sector + 0.5);
                float localAngle = angle - sectorIdx * sector;

                float r = length(pr);
                float apothem = r * cos(localAngle);

                float aa = max(1.5 / screenSize.y, 0.0015);
                float bladeMask = smoothstep(apertureR - aa, apertureR + aa, apothem);

                float Rpos = max(apertureR, 0.0);
                float phi = angle - acos(clamp(Rpos / max(r, 0.0001), 0.0, 1.0));
                float bladeCoord = phi / sector;
                float bladeParity = fmod(abs(floor(bladeCoord)), 2.0);
                float wrappedFrac = frac(bladeCoord);
                float distToSeamAngle = min(wrappedFrac, 1.0 - wrappedFrac) * sector;
                float tangentLen = sqrt(max(r * r - Rpos * Rpos, 0.0));
                float seamDist = tangentLen * distToSeamAngle;
                float seamLine = 1.0 - smoothstep(0.0022 - aa, 0.0022 + aa, seamDist);

                float rimBand = (1.0 - smoothstep(0.0, 0.009 + aa, abs(apothem - apertureR))) * step(0.0, apertureR + 0.005);

                float radialDarken = saturate(1.0 - (r / maxRadius) * 0.35);
                float3 bladeCol = lerp(_BladeColor.rgb, _BladeAltColor.rgb, bladeParity) * lerp(0.78, 1.05, radialDarken);
                bladeCol = lerp(bladeCol, _SeamColor.rgb, seamLine * 0.85);
                bladeCol = lerp(bladeCol, _RimColor.rgb, rimBand * 0.90);

                return fixed4(bladeCol, bladeMask);
            }
            ENDCG
        }
    }
}
