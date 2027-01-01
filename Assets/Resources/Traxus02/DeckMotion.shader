Shader "ProjectBlood/Traxus Deck Motion"
{
    Properties
    {
        [PerRendererData] _MainTex("Lower Deck", 2D) = "white" {}
        _WheelA("West Wheel (degrees/s)", Range(-10, 10)) = 5
        _WheelB("East Wheel (degrees/s)", Range(-10, 10)) = -4
        _LampPeriod("Lamp Period (s)", Range(6, 20)) = 9.6
        _PulseSeconds("Lamp Pulse (s)", Range(0.1, 0.7)) = 0.56
        _LampColor("Lamp Surface", Color) = (0.65, 0.44, 0.25, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex DeckVertex
            #pragma fragment DeckFragment
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_0 __
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_1 __
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_2 __
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_3 __
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl"
            #if USE_SHAPE_LIGHT_TYPE_0
                SHAPE_LIGHT(0)
            #endif
            #if USE_SHAPE_LIGHT_TYPE_1
                SHAPE_LIGHT(1)
            #endif
            #if USE_SHAPE_LIGHT_TYPE_2
                SHAPE_LIGHT(2)
            #endif
            #if USE_SHAPE_LIGHT_TYPE_3
                SHAPE_LIGHT(3)
            #endif
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(deck_linear_clamp_sampler);
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                float _WheelA, _WheelB, _LampPeriod, _PulseSeconds;
                half4 _LampColor;
            CBUFFER_END

            struct DeckData
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 lightingUV : TEXCOORD1;
                float4 rotation : TEXCOORD2;
            };

            DeckData DeckVertex(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                DeckData o;
                o.position = TransformObjectToHClip(position);
                o.uv = uv;
                o.lightingUV = ComputeScreenPos(o.position / o.position.w).xy;
                // Scaled game time keeps both wheels still when the game pauses.
                float2 angle = radians(float2(_WheelA, _WheelB) * _Time.y);
                sincos(angle, o.rotation.xy, o.rotation.zw);
                return o;
            }

            half4 DeckFragment(DeckData i) : SV_Target
            {
                // Pixel centres in TraxusDecks.cjs coordinates, repeated by the tiled sprite.
                float2 p = floor(float2(i.uv.x, 1-i.uv.y) * _MainTex_TexelSize.zw) + 0.5;
                bool west = p.x < 384;
                float2 hub = west ? float2(130,119) : float2(632,402);
                float2 d = p - hub;
                // Keep the spindle markings and the race still. The orange jaws occupy
                // radii 0.31R to 0.82R in lockWheel(), with R = 68 source pixels.
                float r2 = dot(d,d);
                if (r2 > 21*21 && r2 < 55.76*55.76)
                {
                    float2 sc = west ? i.rotation.xz : i.rotation.yw;
                    // Keep the output grid snapped. Interpolate only the moving source
                    // inside each pixel so diagonal edges don't sparkle at low speed.
                    p = hub + (d * sc.y + float2(d.y,-d.x) * sc.x) * min(1.0, 54.5 * rsqrt(r2));
                }
                float2 uv = p * _MainTex_TexelSize.xy;
                half4 paint = SAMPLE_TEXTURE2D(_MainTex, deck_linear_clamp_sampler, float2(uv.x,1-uv.y));
                if (paint.a < 0.98)
                {
                    float phase = (1.0 - paint.a) * (255.0 / 128.0);
                    float distance = abs(frac(_Time.y / _LampPeriod - phase + 0.5) - 0.5);
                    float pulse = 1 - smoothstep(0, _PulseSeconds * 0.5, distance * _LampPeriod);
                    paint.rgb = lerp(paint.rgb, _LampColor.rgb, pulse);
                }
                // Lamps use ordinary lit albedo. They never emit through the dark-room mask.
                SurfaceData2D surface;
                InputData2D input;
                InitializeSurfaceData(paint.rgb, 1, surface);
                InitializeInputData(i.uv, i.lightingUV, input);
                return CombinedShapeLightShared(surface, input);
            }
            ENDHLSL
        }
    }
}
