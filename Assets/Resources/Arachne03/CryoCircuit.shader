Shader "ProjectBlood/Arachne Cryo Circuit"
{
    Properties
    {
        [PerRendererData] _MainTex("Deck", 2D) = "white" {}
        _Mist("Vapour (8 x 6)", 2D) = "black" {}
        [Toggle] _Room("Room floor", Float) = 0
        _Cycle("Vent period (s)", Range(2.5,9)) = 4
        _Fog("Vapour opacity", Range(0,0.35)) = 0.18
        _Tint("Ice", Color) = (0.48,0.71,0.95,1)
        _Stroke("Piston travel (px)", Range(0,16)) = 14
        _Flow("Coolant speed (px/s)", Range(0,38)) = 23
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
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_Mist);
            SAMPLER(sampler_Mist);
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                float _Room, _Cycle, _Fog, _Stroke, _Flow;
                half4 _Tint;
            CBUFFER_END

            struct DeckData
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 lightingUV : TEXCOORD1;
                float phase : TEXCOORD2;
            };

            DeckData DeckVertex(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                DeckData o;
                o.position = TransformObjectToHClip(position);
                o.uv = uv;
                o.lightingUV = ComputeScreenPos(o.position / o.position.w).xy;
                // Scaled time and a stable room offset. Do not use camera coordinates.
                float2 origin = GetObjectToWorldMatrix()._m03_m13;
                o.phase = _Time.y / max(_Cycle, 0.1) + _Room * frac(dot(origin, float2(.071,.133)));
                return o;
            }

            half Vapour(float2 d, float phase)
            {
                float2 q = d + float2(24,82);
                if (any(q < 0) || any(q >= float2(128,96))) return 0;
                float frame = floor(frac(phase) * 48);
                float2 cell = float2(fmod(frame,8), floor(frame / 8));
                float2 uv = (q + cell * float2(128,96)) / float2(1024,576);
                return SAMPLE_TEXTURE2D_LOD(_Mist, sampler_Mist, float2(uv.x,1-uv.y),0).a;
            }

            half4 DeckFragment(DeckData i) : SV_Target
            {
                float2 size = _MainTex_TexelSize.zw;
                float2 p = floor(float2(i.uv.x, 1-i.uv.y) * size) + 0.5;
                half4 paint = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float phase = i.phase;
                float2 nozzle;
                if (_Room > .5)
                {
                    // Vents in zone() start at x=47. Mirror the drift into the room.
                    float2 side = step(size * .5, p);
                    float2 edge = lerp(p,size-p,side);
                    nozzle = float2(edge.x-51, p.y-lerp(176,size.y-144,side.y));
                    phase += dot(side, float2(.31,.47));
                }
                else
                {
                    // Same 192 x 256 grid as Tools/ArachneDecks.cjs. Movement stops at the clamps.
                    float column = floor(p.x / 192);
                    float offset = column < 1 ? 18 : column < 2 ? -16 : column < 3 ? 7 : -4;
                    // Wrap the upper vapour trail into the previous tile with the same time offset.
                    float2 shifted = p + float2(0,64-offset);
                    float2 cell = floor(shifted / float2(192,256));
                    float2 d = shifted - cell * float2(192,256) - float2(96,102);
                    cell.y = fmod(cell.y,3);
                    phase += dot(cell, float2(.421,.273));
                    nozzle = float2(d.x * (1-2*fmod(cell.x+cell.y,2)), d.y+5);
                    half code = round(paint.a * 255);
                    if (code == 128 || code == 160)
                    {
                        float travel = frac((p.y + (code==128 ? 1 : -1) * _Time.y * _Flow) / 192);
                        paint.rgb *= 1 + .68 * (1-smoothstep(.02,.28,abs(travel-.5)));
                    }
                    if (code == 200)
                    {
                        float pulse = 1-smoothstep(0,.09,abs(frac(phase)-.18));
                        paint.rgb *= 1 + 2.3 * pulse;
                    }
                    float shaft = abs(d.x);
                    if (shaft >= 11 && shaft < 39 && d.y >= -6 && d.y < 10)
                    {
                        float lift = smoothstep(.04,.31,frac(phase)) - smoothstep(.43,.9,frac(phase));
                        float band = shaft - 12 - floor(lift * _Stroke + .5);
                        if (band >= 0 && band < 9)
                        {
                            paint.rgb = half3(.032,.062,.142);
                            if (band<1 || band>8 || d.y>7) paint.rgb *= .25;
                            else if (d.y < -3 || band<3) paint.rgb *= 1.9;
                        }
                    }
                }
                paint.rgb = lerp(paint.rgb, _Tint.rgb, _Fog * Vapour(nozzle,phase));
                // Both vapour and machinery are lit albedo, never additive lights in the dark.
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
