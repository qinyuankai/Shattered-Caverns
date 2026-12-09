Shader "Hidden/Shattered Caverns/Max Shape Light"
{
    Properties
    {
        [HideInInspector] _SrcBlend ("Source Blend", Float) = 1
        [HideInInspector] _DstBlend ("Destination Blend", Float) = 1
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Blend [_SrcBlend] [_DstBlend]
            BlendOp Max
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local SPRITE_LIGHT __
            #pragma multi_compile_local USE_NORMAL_MAP __
            #pragma multi_compile_local LIGHT_QUALITY_FAST __

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl"

            half4 _LightColor;
            half _InverseHDREmulationScale;
            half _FalloffDistance;

            #if SPRITE_LIGHT
            TEXTURE2D(_CookieTex);
            SAMPLER(sampler_CookieTex);
            #else
            half _FalloffIntensity;
            float4 _WinterCellFalloff;
            TEXTURE2D(_FalloffLookup);
            SAMPLER(sampler_FalloffLookup);
            #endif

            NORMALS_LIGHTING_VARIABLES
            SHADOW_VARIABLES

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 shape : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half2 sampleUV : TEXCOORD0;
                SHADOW_COORDS(TEXCOORD1)
                NORMALS_LIGHTING_COORDS(TEXCOORD2, TEXCOORD3)
                #if !SPRITE_LIGHT
                float2 positionOS : TEXCOORD4;
                #endif
            };

            Varyings Vert(Attributes vertex)
            {
                Varyings output = (Varyings)0;
                float3 position = vertex.positionOS;
                position.xy += vertex.shape.xy * _FalloffDistance;
                output.positionCS = TransformObjectToHClip(position);

                #if SPRITE_LIGHT
                output.sampleUV = vertex.uv;
                #else
                output.sampleUV = half2(vertex.shape.a, _FalloffIntensity);
                output.positionOS = position.xy;
                #endif

                float4 worldPosition = float4(TransformObjectToWorld(position), 1);
                TRANSFER_NORMALS_LIGHTING(output, worldPosition)
                TRANSFER_SHADOWS(output)
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 light = _LightColor * _InverseHDREmulationScale;

                #if SPRITE_LIGHT
                half4 cookie = SAMPLE_TEXTURE2D(_CookieTex, sampler_CookieTex, input.sampleUV);
                light *= cookie * cookie.a;
                #else
                half2 falloffUV = input.sampleUV;
                if (_WinterCellFalloff.x > 0)
                {
                    clip(0.5 - input.positionOS.y);
                    float belowCore = -input.positionOS.y - 0.5;
                    float sideWidth = belowCore >= 0.0 ? _WinterCellFalloff.x - 0.5 : _WinterCellFalloff.w;
                    float outsideCore = abs(input.positionOS.x) - 0.5;
                    clip(sideWidth - outsideCore);
                    clip(_WinterCellFalloff.y - belowCore);
                    float sideFade = saturate(outsideCore / max(sideWidth, 0.0001));
                    float bottomFade = saturate(belowCore / max(_WinterCellFalloff.y, 0.0001));
                    bottomFade += _WinterCellFalloff.z * bottomFade * (1.0 - bottomFade);
                    falloffUV.x = (1.0 - sideFade) * (1.0 - bottomFade);
                }

                light *= SAMPLE_TEXTURE2D(_FalloffLookup, sampler_FalloffLookup, falloffUV).r;
                #endif

                APPLY_NORMALS_LIGHTING(input, light);
                APPLY_SHADOWS(input, light, _ShadowIntensity);
                return light;
            }
            ENDHLSL
        }
    }
}
