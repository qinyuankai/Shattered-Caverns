Shader "Shattered Caverns/Spring Rain"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Rain Texture", 2D) = "white" {}
        _TileSize ("Texture Size in World Units", Float) = 4
        _FallSpeed ("Fall Speed in World Units per Second", Float) = 7.5
        _HorizontalSway ("Horizontal Sway in World Units", Float) = 0
        _EdgeFadeWidth ("Exposed Side Fade Width", Range(0, 0.5)) = 0.1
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
                float _TileSize;
                float _FallSpeed;
                float _HorizontalSway;
                float _EdgeFadeWidth;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 rainUV : TEXCOORD0;
                float3 cellEdges : TEXCOORD1;
            };

            Varyings Vert(float3 positionOS : POSITION, float3 cellEdges : TEXCOORD0)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(positionWS);
                float tileSize = max(_TileSize, 0.001);
                output.rainUV = positionWS.xy / tileSize;
                output.rainUV.y += frac(_Time.y * _FallSpeed / tileSize);
                output.cellEdges = cellEdges;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.rainUV;
                if (_HorizontalSway > 0.0)
                {
                    float phase = TWO_PI * frac(uv.x + 2.0 * uv.y);
                    float sway = sin(_Time.y + phase) * _HorizontalSway;
                    uv.x -= sway / max(_TileSize, 0.001);
                }

                half4 rain = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                float2 distanceToSides = float2(input.cellEdges.x, 1.0 - input.cellEdges.x);
                float2 fade = smoothstep(0.0, max(_EdgeFadeWidth, 0.0001), distanceToSides);
                fade = lerp(float2(1.0, 1.0), fade, input.cellEdges.yz);
                rain.a *= fade.x * fade.y;
                return rain;
            }
            ENDHLSL
        }
    }
}
