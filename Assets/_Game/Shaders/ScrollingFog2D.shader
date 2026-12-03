Shader "Ashbound/URP/ScrollingFog2D"
{
    Properties
    {
        _MainTex ("Fog Texture", 2D) = "white" {}
        _Color ("Fog Tint", Color) = (0.55, 0.65, 0.82, 0.24)
        _ScrollSpeed ("Scroll Speed (XY)", Vector) = (0.045, 0.0, 0, 0)
        _WaveSpeed ("Wave Speed", Float) = 0.85
        _WaveAmp ("Wave Amplitude", Range(0.0, 0.15)) = 0.035
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha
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
                float4 _ScrollSpeed;
                float _WaveSpeed;
                float _WaveAmp;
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
                float2 uv = input.uv;
                uv.x += _Time.y * _ScrollSpeed.x;
                uv.y += _Time.y * _ScrollSpeed.y + sin(uv.x * 6.28318 + _Time.y * _WaveSpeed) * _WaveAmp;
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                half4 res = tex * input.color;
                return res;
            }
            ENDHLSL
        }
    }
}
