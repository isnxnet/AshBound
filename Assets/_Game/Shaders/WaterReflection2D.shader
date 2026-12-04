Shader "Ashbound/URP/WaterReflection2D"
{
    Properties
    {
        [PerRendererData] _MainTex ("Reflection Sprite", 2D) = "white" {}
        _Color ("Water Tint", Color) = (.35, .70, .78, .38)
        _RippleAmplitude ("Ripple Amplitude", Range(0, .03)) = .008
        _RippleSpeed ("Ripple Speed", Range(0, 4)) = 1.45
        _RippleFrequency ("Ripple Frequency", Range(4, 80)) = 42
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _RippleAmplitude;
                half _RippleSpeed;
                half _RippleFrequency;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonUnlitVertex(input);
                output.color = input.color * unity_SpriteColor * _Color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float ripple = sin(uv.y * _RippleFrequency - _Time.y * _RippleSpeed);
                uv.x += ripple * _RippleAmplitude * (.3 + .7 * uv.y);
                half4 reflection = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv) * input.color;
                reflection.a *= (1 - smoothstep(.02, .88, uv.y)) * (.8 + .2 * ripple);
                return reflection;
            }
            ENDHLSL
        }
    }
}
