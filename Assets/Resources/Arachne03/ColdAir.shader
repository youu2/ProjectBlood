Shader "ProjectBlood/Arachne Cold Air"
{
    Properties
    {
        [PerRendererData] _MainTex("Frost mask", 2D) = "black" {}
        _Field("Fog field", 2D) = "gray" {}
        _Tint("Cold air", Color) = (.52,.75,.96,1)
        _Fog("Mist opacity", Range(0,.35)) = .22
        _Drift("Drift (tiles/s)", Range(0,1.5)) = .58
        _Frost("Edge frost", Range(0,1)) = .55
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex AirVertex
            #pragma fragment AirFragment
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
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_Field);
            SAMPLER(sampler_Field);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Fog, _Drift, _Frost;
            CBUFFER_END

            struct AirData
            {
                float4 position : SV_POSITION;
                float2 world : TEXCOORD0;
                float2 screen : TEXCOORD1;
            };

            AirData AirVertex(float3 position : POSITION)
            {
                AirData o;
                o.position = TransformObjectToHClip(position);
                o.world = TransformObjectToWorld(position).xy;
                o.screen = ComputeScreenPos(o.position / o.position.w).xy;
                return o;
            }

            half4 AirFragment(AirData i) : SV_Target
            {
                // Two layers of world-space clouds. Quantise positions, not time, to hold the deck's pixel grid.
                float2 p = floor(i.world * 24) / 24;
                float t = _Time.y * _Drift;
                float2 uv = (p - float2(t, .12*t)) / float2(32,18);
                half3 bank = SAMPLE_TEXTURE2D(_Field, sampler_Field, uv).rgb;
                float2 eddy = (p + float2(.43*t, -.11*t)) / float2(21,8) + (bank.br-.5)*.32;
                half3 curl = SAMPLE_TEXTURE2D(_Field, sampler_Field, eddy).rgb;
                float2 trail = (p-float2(.71*t,-.09*t))/float2(13,5) + curl.rb*.24;
                half streak = SAMPLE_TEXTURE2D(_Field, sampler_Field, trail).g;
                half density = smoothstep(.385,.655,bank.r*.58+curl.g*.42);
                half wisps = smoothstep(.36,.68,streak*.62+curl.b*.38+.31*(bank.g-.5));
                half fog = _Fog * (.018 + density*(.29+.69*wisps));
                SurfaceData2D surface;
                InputData2D input;
                InitializeSurfaceData(_Tint.rgb, 1, surface);
                InitializeInputData(i.screen, i.screen, input);
                half3 light = CombinedShapeLightShared(surface, input).rgb;

                // The rim belongs to the lens. Keep a faint glint outside the player's light cone.
                half3 mask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.screen).rgb;
                half glint = .88+.12*sin(_Time.y*.93+dot(i.screen,float2(15,9)));
                half crystal = saturate(mask.g*.58+mask.b*.68*glint);
                half rim = _Frost * saturate(.62*mask.r+crystal);
                // Keep the fine crystals away from the health meter, minimap and ammunition.
                float top = smoothstep(.75,.96,i.screen.y);
                float right = smoothstep(.71,.95,i.screen.x);
                rim *= 1-.62*max(top*(1-smoothstep(.30,.49,i.screen.x)),right*(1-smoothstep(.12,.27,i.screen.y)+top));
                half3 ice = lerp(half3(.11,.32,.56),half3(.62,.88,1),crystal);
                half exposure = saturate(light.g*2.7);
                // Premultiply once. Unlit world fog contributes no colour or silhouette in the dark.
                fog *= exposure;
                return half4(ice*rim*(.15+.85*exposure) + light*fog*(1-rim),rim+fog*(1-rim));
            }
            ENDHLSL
        }
    }
}
