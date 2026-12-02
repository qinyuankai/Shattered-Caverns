Shader "Shattered Caverns/Cave Backdrop"
{
    Properties
    {
        [PerRendererData] _MainTex ("Backdrop sprite", 2D) = "white" {}
        _SourceRock ("Original rock midtone", Color) = (0.11, 0.17, 0.25, 1)
        _Rock ("Rock midtone", Color) = (0.18, 0.15, 0.14, 1)
        _Moss ("Moss midtone", Color) = (0.16, 0.16, 0.12, 1)
        _Reflection ("Water reflection midtone", Color) = (0.16, 0.16, 0.15, 1)
        _Waterline ("Height of water reflections", Range(0, 1)) = 0.28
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
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _SourceRock, _Rock, _Moss, _Reflection;
                float _Waterline;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(float4 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position.xyz);
                output.uv = uv;
                return output;
            }

            half GreenShare(half3 colour)
            {
                return colour.g / max(colour.g + colour.b, 0.0001);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 source = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half light = Luminance(source.rgb) / max(Luminance(_SourceRock.rgb), 0.0001);
                half moss = smoothstep(0.035, 0.17, GreenShare(source.rgb) - GreenShare(_SourceRock.rgb));
                half water = (1 - smoothstep(_Waterline - 0.06, _Waterline + 0.06, input.uv.y))
                    * smoothstep(1.2, 2.2, light);
                half3 tone = lerp(_Rock.rgb, _Reflection.rgb, water);
                tone = lerp(tone, _Moss.rgb, moss);
                return half4(tone * light, source.a);
            }
            ENDHLSL
        }
    }
}
