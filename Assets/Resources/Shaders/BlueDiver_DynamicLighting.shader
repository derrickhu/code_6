Shader "BlueDiver/DynamicLighting"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _DarknessColor ("Ambient Darkness Color", Color) = (0.006, 0.016, 0.038, 1)
        _DarknessAlpha ("Ambient Darkness Alpha", Range(0, 0.95)) = 0.15
        _BoatScreenUV ("Boat UV (xy) + Aspect (z) + Flicker (w)", Vector) = (0.5, 0.45, 0.5625, 1.0)
        _BoatDirAndRange ("Boat Dir (xy) + BeamLen (z) + ConeCos (w)", Vector) = (0, 1, 0.48, 0.82)
        _LighthouseUV ("Lighthouse UV (xy) + Radius (z) + Intensity (w)", Vector) = (0.5, 0.22, 0.24, 0.85)
        _MythicBeaconUV ("Mythic Beacon UV (xy) + Radius (z) + Intensity (w)", Vector) = (0.5, 0.65, 0.18, 0.0)
        _BossBeaconUV ("Boss Beacon UV (xy) + Radius (z) + Intensity (w)", Vector) = (0.7, 0.65, 0.20, 0.0)
        _LightningFlash ("Lightning Flash", Range(0, 1)) = 0.0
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
            Name "DynamicLightingPass"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                fixed4 color         : COLOR;
                float2 uv            : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
            };

            fixed4 _Color;
            float4 _ClipRect;
            fixed4 _DarknessColor;
            float _DarknessAlpha;
            float4 _BoatScreenUV;    // xy = boat uv (0..1), z = width/height aspect, w = flicker brightness (0..1)
            float4 _BoatDirAndRange; // xy = normalized heading dir, z = beam length (UV Y), w = cos(coneHalfAngle)
            float4 _LighthouseUV;    // xy = lighthouse uv, z = radius, w = strength
            float4 _MythicBeaconUV;  // xy = active mythic wreck uv, z = radius, w = strength
            float4 _BossBeaconUV;    // xy = active boss/telegraph uv, z = radius, w = strength
            float _LightningFlash;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float aspect = max(0.25, _BoatScreenUV.z);
                float2 uv = i.uv;

                // Aspect-corrected vector from boat to pixel
                float2 toPix = uv - _BoatScreenUV.xy;
                toPix.x *= aspect;
                float distBoat = length(toPix);

                // 1. Warm radial hull deck lantern glow around the trawler (tightens in oppressive storm!)
                float hullRadius = lerp(0.20, 0.120, saturate(_DarknessAlpha * 1.15));
                float hullLight = (1.0 - smoothstep(hullRadius * 0.22, hullRadius, distBoat)) * _BoatScreenUV.w;

                // 2. Real forward searchlight cone cutout (narrows, shortens & flickers in deep dangerous storm!)
                float2 dir = normalize(_BoatDirAndRange.xy + float2(0.0001, 0.0001));
                float2 toNorm = toPix / max(0.0001, distBoat);
                float cosAng = dot(toNorm, dir);
                float coneEdge = _BoatDirAndRange.w;
                float beamLen = max(0.10, _BoatDirAndRange.z);

                float angMask = smoothstep(coneEdge - 0.11, coneEdge + 0.06, cosAng);
                float distMask = 1.0 - smoothstep(beamLen * 0.18, beamLen, distBoat);
                float beamLight = angMask * distMask * _BoatScreenUV.w * 0.98;

                // 3. Southern Safe Lighthouse Emerald Beacon Hole (always glows like salvation through the storm!)
                float2 toLh = uv - _LighthouseUV.xy;
                toLh.x *= aspect;
                float distLh = length(toLh);
                float lhLight = (1.0 - smoothstep(_LighthouseUV.z * 0.2, _LighthouseUV.z, distLh)) * _LighthouseUV.w;

                // 4. Eerie Crimson/Gold Beacon Hole for Active Mythic Wreck & Boss Red Vortex (pierces storm darkness!)
                float2 toMy = uv - _MythicBeaconUV.xy;
                toMy.x *= aspect;
                float distMy = length(toMy);
                float myLight = (1.0 - smoothstep(_MythicBeaconUV.z * 0.2, _MythicBeaconUV.z, distMy)) * _MythicBeaconUV.w;

                float2 toBoss = uv - _BossBeaconUV.xy;
                toBoss.x *= aspect;
                float distBoss = length(toBoss);
                float bossLight = (1.0 - smoothstep(_BossBeaconUV.z * 0.2, _BossBeaconUV.z, distBoss)) * _BossBeaconUV.w;

                // Combine illumination punch-through
                float lit = saturate(max(max(hullLight, beamLight), max(lhLight, max(myLight, bossLight))));

                // Soft atmospheric outer vignette that intensifies dramatically in storms
                float2 centered = (uv - 0.5) * float2(1.18, 1.06);
                float vig = smoothstep(0.18, 0.78, length(centered));

                // Final darkness veil alpha: deep oppressive storm night outside, razor-clear inside searchlight & beacons!
                float baseDark = saturate(_DarknessAlpha * (0.82 + 0.42 * vig));
                float darkAlpha = baseDark * (1.0 - lit * 0.95) * (1.0 - _LightningFlash * 0.92);

                // Subtle warm amber inner edge glow along the searchlight beam + pale-cyan sky flash on lightning!
                fixed3 finalRgb = lerp(_DarknessColor.rgb, fixed3(0.76, 0.88, 1.0), _LightningFlash * 0.90);
                float finalAlpha = max(darkAlpha, _LightningFlash * 0.30);

                fixed4 outCol = fixed4(finalRgb, saturate(finalAlpha)) * i.color;
                #ifdef UNITY_UI_CLIP_RECT
                outCol.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                return outCol;
            }
            ENDCG
        }
    }
}
