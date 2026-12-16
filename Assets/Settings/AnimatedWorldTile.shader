Shader "Shattered Caverns/Animated World Tile"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Texture Atlas", 2D) = "white" {}
        _TileSize ("Texture Size in World Units", Float) = 5
        _AtlasGrid ("Atlas Columns and Rows", Vector) = (7, 4, 0, 0)
        _FrameCount ("Frame Count", Float) = 28
        _FramesPerSecond ("Frames Per Second", Float) = 9
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Tags { "LightMode"="Universal2D" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_TexelSize;
                float4 _AtlasGrid;
                float _TileSize;
                float _FrameCount;
                float _FramesPerSecond;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 worldXY : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.worldXY = positionWS.xy;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 grid = max(_AtlasGrid.xy, 1.0);
                float frameCount = clamp(_FrameCount, 1.0, grid.x * grid.y);
                float frame = floor(fmod(_Time.y * max(_FramesPerSecond, 0.0), frameCount));
                float2 frameSlot = float2(fmod(frame, grid.x), grid.y - 1.0 - floor(frame / grid.x));
                float2 framePixels = _MainTex_TexelSize.zw / grid;
                float2 pixel = floor(frac(input.worldXY / max(_TileSize, 0.001)) * framePixels);
                float2 uv = (frameSlot * framePixels + pixel + 0.5) * _MainTex_TexelSize.xy;
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
            }
            ENDHLSL
        }
    }
}
