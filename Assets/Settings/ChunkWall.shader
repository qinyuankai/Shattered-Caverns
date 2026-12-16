Shader "Shattered Caverns/Cave Background"
{
    Properties
    {
        [PerRendererData] _MainTex ("Background Sprite", 2D) = "white" {}
        [HideInInspector] _WorldBackdropTex ("World Backdrop", 2D) = "white" {}
        [ToggleUI] _UseOriginalSprite ("Use Original Sprite", Float) = 0
        _LightingInfluence ("Lighting Influence", Range(0, 1)) = 1
        [HideInInspector] _WorldBackdropOrigin ("World Backdrop Origin", Vector) = (0, 0, 0, 0)
        [HideInInspector] _WorldTileSize ("World Tile Size", Float) = 0
        [HideInInspector] _RendererColor ("Renderer tint", Color) = (1, 1, 1, 1)
        _WallTone ("Rock colour", Color) = (0.2, 0.2, 0.2, 1)
        _WallDetail ("Rock contrast", Range(0, 1)) = 0.7
        _EdgeWidth ("Exposed edge width", Range(0.01, 0.3)) = 0.12
        _OuterEdges ("Exposed sides (left, right, bottom, top)", Vector) = (1, 1, 1, 1)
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
            TEXTURE2D(_WorldBackdropTex);
            SAMPLER(sampler_WorldBackdropTex);
            half4 _RendererColor;
            CBUFFER_START(UnityPerMaterial)
                half4 _WallTone;
                half _WallDetail;
                float _EdgeWidth;
                float4 _OuterEdges;
                half _UseOriginalSprite;
                half _LightingInfluence;
                float _WorldTileSize;
                float4 _WorldBackdropOrigin;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half2 lightingUV : TEXCOORD1;
                half4 tint : COLOR;
            };

            Varyings Vert(float4 position : POSITION, float2 uv : TEXCOORD0, half4 tint : COLOR)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position.xyz);
                output.uv = _WorldTileSize > 0
                    ? (TransformObjectToWorld(position.xyz).xy - _WorldBackdropOrigin.xy) / _WorldTileSize
                    : uv;
                output.lightingUV = half2(ComputeScreenPos(output.position / output.position.w).xy);
                output.tint = tint * _RendererColor;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                half4 background = _WorldTileSize > 0
                    ? SAMPLE_TEXTURE2D(_WorldBackdropTex, sampler_WorldBackdropTex, uv)
                    : SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                if (_UseOriginalSprite < 0.5)
                {
                    float4 distanceToSide = float4(uv.x, 1 - uv.x, uv.y, 1 - uv.y);
                    float nearestSide = min(min(distanceToSide.x, distanceToSide.y), min(distanceToSide.z, distanceToSide.w));
                    float4 distanceToOutside = distanceToSide + (1 - _OuterEdges);
                    float outerDistance = min(min(distanceToOutside.x, distanceToOutside.y), min(distanceToOutside.z, distanceToOutside.w));
                    half3 reference = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(0.5, 0.5)).rgb;
                    half3 difference = background.rgb - reference;
                    half grain = dot(difference, half3(0.21, 0.72, 0.07));
                    half detail = _WallDetail * background.a * smoothstep(0, 0.055, nearestSide);
                    background.rgb = max(0, _WallTone.rgb + detail * (grain * 0.7 + difference * 0.3));
                    background.a = smoothstep(0, _EdgeWidth, outerDistance);
                }

                background *= input.tint;
                SurfaceData2D surfaceData;
                InputData2D inputData;
                InitializeSurfaceData(background.rgb, background.a, surfaceData);
                InitializeInputData(input.uv, input.lightingUV, inputData);
                half4 illuminated = CombinedShapeLightShared(surfaceData, inputData);
                return lerp(background, illuminated, _LightingInfluence);
            }
            ENDHLSL
        }
    }
}
