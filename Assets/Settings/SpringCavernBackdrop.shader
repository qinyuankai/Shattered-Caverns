Shader "Shattered Caverns/Spring Cavern Backdrop"
{
    Properties
    {
        [PerRendererData] _MainTex ("Backdrop sprite", 2D) = "white" {}
        _WaterBand ("Water height range (bottom, top)", Vector) = (0.167, 0.215, 0, 0)
        _WaterSpan ("Water width range (left, right)", Vector) = (0, 1, 0, 0)
        _FlowSpeed ("Flow speed", Range(0, 1)) = 0.65
        _RippleStrength ("Ripple strength", Range(0, 0.15)) = 0.09
        _DripArea ("Drips (centre X, spread, start Y, opacity)", Vector) = (0.5, 0.3, 0.55, 0)
        _LeafOpacity ("Floating leaf opacity", Range(0, 1)) = 0
        _MistOpacity ("Low mist opacity", Range(0, 1)) = 0
        _LightingInfluence ("2D lighting influence", Range(0, 1)) = 0
        _BackdropExposure ("Background brightness", Range(0.35, 1)) = 1
        _HorizontalSeamWidth ("Horizontal seam width", Range(0, 0.1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="False" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_0 __
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_1 __
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_2 __
            #pragma multi_compile USE_SHAPE_LIGHT_TYPE_3 __
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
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
            CBUFFER_START(UnityPerMaterial)
                float4 _WaterBand;
                float4 _WaterSpan;
                float4 _DripArea;
                float4 _MainTex_TexelSize;
                float _FlowSpeed, _RippleStrength, _HorizontalSeamWidth;
                float _LeafOpacity, _MistOpacity;
                half _LightingInfluence;
                half _BackdropExposure;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half2 lightingUV : TEXCOORD1;
            };

            Varyings Vert(float4 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position.xyz);
                output.uv = uv;
                output.lightingUV = half2(ComputeScreenPos(output.position / output.position.w).xy);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                half4 colour = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                float water = smoothstep(_WaterBand.x, _WaterBand.x + 0.006, uv.y)
                    * (1 - smoothstep(_WaterBand.y - 0.006, _WaterBand.y, uv.y));
                float waterSpan = smoothstep(_WaterSpan.x - 0.015, _WaterSpan.x, uv.x)
                    * (1 - smoothstep(_WaterSpan.y, _WaterSpan.y + 0.015, uv.x));
                water *= waterSpan;

                float flow = _Time.y * _FlowSpeed;
                const float tau = 6.2831853;
                float ripple = sin(uv.x * 18 * tau - flow * 4 + sin(uv.y * 103) * 1.5);
                float current = sin(uv.x * 7 * tau - flow * 2 + uv.y * 72);
                float crest = smoothstep(0.25, 0.95, ripple) * smoothstep(-0.4, 0.9, current);
                colour.rgb *= 1 + water * _RippleStrength * (crest - 0.2);

                float waterCentre = (_WaterBand.x + _WaterBand.y) * 0.5;
                if (_MistOpacity > 0)
                {
                    float drift = sin(uv.x * 3 * tau - flow * 0.7);
                    float height = uv.y - _WaterBand.y - 0.03 - drift * 0.012;
                    float haze = exp(-height * height * 1300) * (0.6 + 0.4 * drift) * waterSpan;
                    colour.rgb = lerp(colour.rgb, half3(0.43, 0.52, 0.55), haze * _MistOpacity);
                }

                if (_LeafOpacity > 0)
                {
                    float travel = uv.x * 8 - flow * 0.17;
                    float cell = floor(frac(travel / 8) * 8);
                    float leafHeight = lerp(_WaterBand.x, _WaterBand.y, 0.25 + 0.5 * frac(cell * 0.618));
                    float2 leaf = float2((frac(travel) - 0.5) / 0.018, (uv.y - leafHeight) / 0.0021);
                    float shape = 1 - smoothstep(0.43, 1.15, length(leaf));
                    colour.rgb = lerp(colour.rgb, half3(0.59, 0.35, 0.18), shape * water * _LeafOpacity);
                }

                if (_DripArea.w > 0)
                {
                    [unroll]
                    for (int i = 0; i < 4; i++)
                    {
                        float x = _DripArea.x + (i - 1.5) * _DripArea.y / 3;
                        float age = frac(flow * (0.55 + 0.065 * i) + 0.29 * i);
                        float y = lerp(_DripArea.z, waterCentre, saturate(age / 0.68));
                        float2 delta = uv - float2(x, y);
                        float drop = (1 - smoothstep(0.2, 1, length(delta / float2(0.0012, 0.007))))
                            * smoothstep(0, 0.1, age) * (1 - smoothstep(0.56, 0.68, age));
                        float impact = saturate((age - 0.66) / 0.34);
                        float ring = length((uv - float2(x, waterCentre)) / float2(0.017, 0.005));
                        float splash = (1 - smoothstep(0.08, 0.24, abs(ring - impact)))
                            * smoothstep(0.66, 0.72, age) * (1 - impact) * water;
                        colour.rgb = lerp(colour.rgb, half3(0.57, 0.68, 0.69), max(drop, splash) * _DripArea.w);
                    }
                }

                float distanceToSeam = min(uv.x, 1 - uv.x);
                if (distanceToSeam < _HorizontalSeamWidth)
                {
                    float halfTexel = _MainTex_TexelSize.x * 0.5;
                    half4 left = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(halfTexel, uv.y));
                    half4 right = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(1 - halfTexel, uv.y));
                    colour = lerp((left + right) * 0.5, colour, smoothstep(0, _HorizontalSeamWidth, distanceToSeam));
                }
                colour.rgb *= _BackdropExposure;
                if (_LightingInfluence > 0)
                {
                    SurfaceData2D surfaceData;
                    InputData2D inputData;
                    InitializeSurfaceData(colour.rgb, colour.a, surfaceData);
                    InitializeInputData(uv, input.lightingUV, inputData);
                    return lerp(colour, CombinedShapeLightShared(surfaceData, inputData), _LightingInfluence);
                }
                return colour;
            }
            ENDHLSL
        }
    }
}
