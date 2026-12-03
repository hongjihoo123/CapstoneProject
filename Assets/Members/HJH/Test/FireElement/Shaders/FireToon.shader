Shader "HJH/Test/FireToon"
{
    Properties
    {
        _MainTex ("Shape (G=light, A=density)", 2D) = "white" {}
        [HDR] _Dark ("Dark", Color) = (0.42, 0.05, 0.03, 1)
        [HDR] _Mid ("Mid", Color) = (1, 0.38, 0.06, 1)
        [HDR] _Light ("Light", Color) = (1, 0.72, 0.18, 1)
        [HDR] _Core ("Core", Color) = (1, 0.95, 0.7, 1)
        _Steps ("Steps (mid, light, core)", Vector) = (0.28, 0.55, 0.82, 0)
        _Soft ("Band Softness", Range(0.001, 0.2)) = 0.03
        _Edge ("Edge Softness", Range(0.001, 0.3)) = 0.05
        _Rim ("Dark Rim Width", Range(0, 0.5)) = 0.12
        _Glow ("Glow", Range(0, 4)) = 1.3
        _Additive ("Additive", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Dark;
                half4 _Mid;
                half4 _Light;
                half4 _Core;
                half4 _Steps;
                half _Soft;
                half _Edge;
                half _Rim;
                half _Glow;
                half _Additive;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half threshold = 1 - i.color.a;
                half d = tex.a - threshold;
                half mask = smoothstep(0, _Edge, d);
                half light = saturate(tex.g - threshold * 0.6);

                half3 col = _Dark.rgb;
                col = lerp(col, _Mid.rgb, smoothstep(_Steps.x - _Soft, _Steps.x + _Soft, light));
                col = lerp(col, _Light.rgb, smoothstep(_Steps.y - _Soft, _Steps.y + _Soft, light));
                col = lerp(col, _Core.rgb, smoothstep(_Steps.z - _Soft, _Steps.z + _Soft, light));
                half rim = 1 - smoothstep(_Rim, _Rim + _Edge, d);
                col = lerp(col, _Dark.rgb, rim);

                col *= i.color.rgb * _Glow;
                return half4(col * mask, mask * (1 - _Additive));
            }
            ENDHLSL
        }
    }
}
