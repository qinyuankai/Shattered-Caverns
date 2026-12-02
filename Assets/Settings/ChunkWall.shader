Shader "Shattered Caverns/Chunk Wall"
{
    Properties
    {
        [PerRendererData] _MainTex ("Wall sprite", 2D) = "white" {}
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            half4 _RendererColor;
            CBUFFER_START(UnityPerMaterial)
                half4 _WallTone;
                half _WallDetail;
                float _EdgeWidth;
                float4 _OuterEdges;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
            };

            Varyings Vert(float4 position : POSITION, float2 uv : TEXCOORD0, half4 tint : COLOR)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position.xyz);
                output.uv = uv;
                output.tint = tint * _RendererColor;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float4 distanceToSide = float4(uv.x, 1 - uv.x, uv.y, 1 - uv.y);
                float nearestSide = min(min(distanceToSide.x, distanceToSide.y), min(distanceToSide.z, distanceToSide.w));
                float4 distanceToOutside = distanceToSide + (1 - _OuterEdges);
                float outerDistance = min(min(distanceToOutside.x, distanceToOutside.y), min(distanceToOutside.z, distanceToOutside.w));
                half4 rock = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                half3 reference = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(0.5, 0.5)).rgb;
                half grain = dot(rock.rgb - reference, half3(0.21, 0.72, 0.07));
                half detail = _WallDetail * rock.a * smoothstep(0, 0.055, nearestSide);
                half3 colour = max(0, _WallTone.rgb + detail * (grain * 0.7 + (rock.rgb - reference) * 0.3));
                half alpha = smoothstep(0, _EdgeWidth, outerDistance);
                return half4(colour, alpha) * input.tint;
            }
            ENDHLSL
        }
    }
}
