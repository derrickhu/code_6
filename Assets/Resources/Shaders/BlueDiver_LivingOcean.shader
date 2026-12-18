Shader "BlueDiver/LivingOcean"
{
    Properties
    {
        [PerRendererData] _MainTex ("Ocean Tile", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _StormIntensity ("Storm Intensity", Range(0, 1)) = 0.0
        _LightningFlash ("Lightning Flash", Range(0, 1)) = 0.0
        _WorldOrigin ("World Center & Size", Vector) = (0, 0, 1400, 1400)
        _ScrollOffset ("Endless Voyage Scroll XY + BiomeDepth Z", Vector) = (0, 0, 0, 0)
        _CalmTint ("Calm Bay Tint", Color) = (0.78, 1.24, 1.18, 1)
        _MidTint ("Mid Fog Tint", Color) = (0.44, 0.74, 0.90, 1)
        _AbyssTint ("Abyss Storm Tint", Color) = (0.24, 0.34, 0.56, 1)
        _FoamColor ("Whitecap Foam Color", Color) = (0.86, 0.97, 1.0, 1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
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
            Name "LivingOceanPass"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                fixed4 color         : COLOR;
                float2 uv            : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                float2 localWorldXY  : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _ClipRect;
            float _StormIntensity;
            float _LightningFlash;
            float4 _WorldOrigin; // xy = center in sim world, zw = rect size in sim px
            float4 _ScrollOffset; // xy = endless voyage distance scrolled (px), z = biome depth 0..1
            fixed4 _CalmTint;
            fixed4 _MidTint;
            fixed4 _AbyssTint;
            fixed4 _FoamColor;

            // Fast GPU hash / value noise for organic turbulent storm foam without extra texture fetches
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
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                // Endless forward-scrolling world coordinates locked 1:1 to screen geometry + voyage scroll!
                o.localWorldXY = (v.texcoord - 0.5) * _WorldOrigin.zw + _WorldOrigin.xy + _ScrollOffset.xy;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 wp = i.localWorldXY;
                float storm = saturate(_StormIntensity);

                // 1. 3-Biome Open-Sea Latitude & Storm Depth Gradient (calm turquoise bay -> misty strait -> dark abyssal north!)
                float geoDepth = smoothstep(-760.0, 1360.0, wp.y);
                float depth01 = saturate(max(_ScrollOffset.z, geoDepth));
                float geoMid = smoothstep(0.10, 0.50, depth01);
                float geoNorth = smoothstep(0.52, 0.92, depth01);
                float localChurn = saturate(max(storm, geoNorth * 0.85 + geoMid * 0.25));

                fixed3 biomeCol = lerp(_CalmTint.rgb, _MidTint.rgb, geoMid);
                biomeCol = lerp(biomeCol, _AbyssTint.rgb, saturate(geoNorth * 0.90 + storm * 0.45));

                // 2. Dual Opposing Gerstner-Style Rolling Ocean Swells (slow serene ripples in calm bay -> violent racing swells in storm!)
                float t = _Time.y;
                float spd1 = lerp(0.85, 2.55, localChurn);
                float spd2 = lerp(0.65, 2.05, localChurn);

                float2 pTile = wp / 340.0; // Natural hand-painted tile repeat scale
                float swellPhase1 = dot(wp, float2(0.0145, 0.0115)) - t * spd1;
                float swellPhase2 = dot(wp, float2(-0.0105, 0.0165)) - t * spd2 * 1.15;
                float swellPhase3 = dot(wp, float2(0.0260, -0.0190)) + t * spd1 * 0.80;

                float s1 = sin(swellPhase1 + 0.65 * sin(wp.y * 0.008 + t * 0.7));
                float s2 = cos(swellPhase2 + 0.55 * cos(wp.x * 0.009 - t * 0.6));
                float s3 = sin(swellPhase3);

                float waveHeight = s1 * 0.48 + s2 * 0.36 + s3 * 0.16; // -1..+1

                // Dynamic UV flow + real wave refraction distortion on the hand-painted ocean tile!
                float distortAmp = lerp(0.014, 0.048, localChurn);
                float2 uvFlow1 = pTile + float2(t * lerp(0.025, 0.115, localChurn), -t * lerp(0.018, 0.088, localChurn));
                float2 uvWarp1 = uvFlow1 + float2(s1, s2) * distortAmp;

                float2 uvFlow2 = pTile * 1.38 + float2(-t * lerp(0.020, 0.090, localChurn), -t * lerp(0.030, 0.125, localChurn));
                float2 uvWarp2 = uvFlow2 + float2(s2, -s1) * (distortAmp * 0.85);

                fixed3 texA = tex2D(_MainTex, uvWarp1).rgb;
                fixed3 texB = tex2D(_MainTex, uvWarp2).rgb;
                fixed3 waterTex = lerp(texA, texB, 0.44);

                // 3. Wave Trough Shadowing vs Moonlit Wave Ridge Specular Shading (3D rolling ocean swells!)
                float troughDepth = lerp(0.15, 0.46, localChurn);
                float waveNorm = saturate(waveHeight * 0.5 + 0.5);
                float shadeFactor = lerp(1.0 - troughDepth, 1.0 + troughDepth * 0.90, waveNorm);

                fixed3 col = waterTex * biomeCol * 1.54 * shadeFactor;

                // Subtle eerie crimson abyssal underglow in deep north wave troughs
                float abyssGlow = saturate(geoNorth * 0.65 + storm * 0.40) * smoothstep(0.10, 0.90, -waveHeight);
                col += fixed3(0.14, 0.016, 0.030) * abyssGlow;

                // 4. Painterly Hand-Painted Wave-Crest Foam & Delicate Thin Ridge Threads (ZERO white blobs / ZERO icebergs!)
                // Extract the hand-painted wave brushstrokes directly from bg_ocean_tile's own luminous crests!
                float paintedCrestA = smoothstep(0.24, 0.34, texA.b);
                float paintedCrestB = smoothstep(0.24, 0.34, texB.b);
                float paintedCrest = saturate(max(paintedCrestA, paintedCrestB * 0.85));

                // Ultra-thin curved ridge thread along primary & secondary swell crests (narrow Gaussian line, NEVER a filled blob!)
                float2 wRot = float2(dot(wp, float2(0.80, 0.60)), dot(wp, float2(-0.60, 0.80)));
                float fineBreak = vnoise(float2(wRot.x * 0.055 + t * 0.9, wRot.y * 0.024 - t * 0.45));
                float thinLine1 = exp(-pow((s1 - 0.84) * 11.0, 2.0)) * smoothstep(0.32, 0.78, fineBreak);
                float thinLine2 = exp(-pow((s2 - 0.86) * 12.0, 2.0)) * smoothstep(0.38, 0.82, 1.0 - fineBreak);
                float ridgeThreads = saturate(thinLine1 + thinLine2 * 0.72);

                // Calm turquoise bay: soft crystalline aquamarine glint along painted wave strokes
                fixed3 calmShimmer = fixed3(0.28, 0.84, 0.88) * paintedCrest * smoothstep(0.05, 0.85, waveHeight) * (1.0 - localChurn * 0.75) * 0.36;
                col += calmShimmer;

                // Storm teal swell shoulders rising right beneath foaming crests
                fixed3 stormShoulder = fixed3(0.12, 0.44, 0.58) * smoothstep(0.18, 0.80, waveHeight) * localChurn * 0.42;
                col += stormShoulder;

                // Combine painterly stroke whitecaps + delicate lacy ridge threads (natural translucent seafoam, max 0.62)
                float foamAmt = saturate(
                    paintedCrest * smoothstep(-0.15, 0.72, waveHeight) * lerp(0.16, 0.58, localChurn)
                    + ridgeThreads * lerp(0.10, 0.38, localChurn));
                col = lerp(col, _FoamColor.rgb, foamAmt);

                // 5. Sky Lightning Flash Specular Shimmer Across Every Wave Crest!
                if (_LightningFlash > 0.001)
                {
                    float boltGlint = saturate(0.30 + smoothstep(0.05, 0.78, waveHeight) * 0.75 + foamAmt * 0.65);
                    col += fixed3(0.58, 0.76, 0.96) * _LightningFlash * boltGlint * 0.72;
                }

                fixed4 outCol = fixed4(col, 1.0) * i.color;
                #ifdef UNITY_UI_CLIP_RECT
                outCol.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(outCol.a - 0.001);
                #endif
                return outCol;
            }
            ENDCG
        }
    }
}
