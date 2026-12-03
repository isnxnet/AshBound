Shader "Ashbound/URP/LightShaft2D"
{
    Properties
    {
        _MainTex ("Shaft Texture", 2D) = "white" {}
        [HDR] _Color ("Shaft Tint", Color) = (0.70, 0.80, 1.0, 0.22)
        _StreakSpeed ("Streak Speed", Float) = 0.22
        _PulseSpeed ("Pulse Speed", Float) = 0.75
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha One
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex UnlitVertex
            #pragma fragment UnlitFragment

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            #pragma multi_compile_instancing

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _StreakSpeed;
                float _PulseSpeed;
            CBUFFER_END

            Varyings UnlitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 UnlitFragment(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                float shimmer = 0.94 + 0.06 * sin(input.uv.x * 14.0 - _Time.y * _StreakSpeed * 0.39 + input.uv.y * 4.0);
                float breathe = 0.97 + 0.03 * sin(_Time.y * _PulseSpeed * 0.55 + input.uv.x * 3.14159);
                float lateral = smoothstep(0.0, 0.19, input.uv.x) * smoothstep(0.0, 0.19, 1.0 - input.uv.x);
                float height = smoothstep(0.01, 0.37, input.uv.y) * smoothstep(0.0, 0.11, 1.0 - input.uv.y);
                half4 res = tex * input.color;
                res.a *= saturate(shimmer * breathe * lateral * height);
                return res;
            }
            ENDHLSL
        }
    }
}
