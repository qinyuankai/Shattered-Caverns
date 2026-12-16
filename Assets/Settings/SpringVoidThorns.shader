Shader "Shattered Caverns/Spring Void Thorns"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Thorn Texture", 2D) = "white" {}
        _TileSize ("Texture Size in World Units", Float) = 5
        _GlintStrength ("Leaf Glint Strength", Range(0, 1)) = 0.13
        _GlintSpeed ("Leaf Glint Speed", Float) = 4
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
                float _GlintStrength;
                float _GlintSpeed;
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
                half4 thorn = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.worldXY / max(_TileSize, 0.001));
                float phase = dot(input.worldXY, float2(0.76, 0.48)) + _Time.y * _GlintSpeed;
                half wave = 0.5 + 0.5 * sin(phase);
                half leaf = smoothstep(0.0, 0.08, thorn.g - thorn.r) * smoothstep(0.25, 0.4, thorn.g);
                half glint = leaf * _GlintStrength * wave * wave * wave * wave;
                thorn.rgb = lerp(thorn.rgb, half3(0.78, 0.8, 0.55), glint);
                return thorn;
            }
            ENDHLSL
        }
    }
}
