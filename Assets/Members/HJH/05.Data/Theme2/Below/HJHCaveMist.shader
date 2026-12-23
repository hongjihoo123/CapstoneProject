Shader "HJH/Theme2/CaveMist"
{
    Properties
    {
        _ColorA ("Thin", Color) = (0.2, 0.24, 0.42, 0.25)
        _ColorB ("Thick", Color) = (0.5, 0.58, 0.8, 0.85)
        _Scale ("Scale", Float) = 0.06
        _Flow ("Flow", Vector) = (0.03, 0.02, 0, 0)
        _Soft ("Soft Depth (m)", Float) = 2.5
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-90" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _ColorA, _ColorB, _Flow;
                float _Scale, _Soft;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float fog : TEXCOORD1; };

            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }
            float Fbm(float2 p) { float v = 0, a = 0.5; for (int k = 0; k < 4; k++) { v += a * Noise(p); p = p * 2.03 + 17.1; a *= 0.5; } return v; }

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(positionOS.xyz);
                o.positionCS = p.positionCS; o.positionWS = p.positionWS;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.positionWS.xz * _Scale + i.positionWS.y * 3.7, t = _Time.y * _Flow.xy;
                float2 w = float2(Fbm(uv + t), Fbm(uv - t + 5.2));
                float m = smoothstep(0.32, 0.72, Fbm(uv * 1.3 + w * 1.6 + t));
                float2 suv = i.positionCS.xy / _ScaledScreenParams.xy;
                float3 behind = ComputeWorldSpacePosition(suv, SampleSceneDepth(suv), UNITY_MATRIX_I_VP);
                float soft = saturate((i.positionWS.y - behind.y) / _Soft);
                float4 c = lerp(_ColorA, _ColorB, m);
                return half4(MixFog(c.rgb, i.fog), c.a * soft);
            }
            ENDHLSL
        }
    }
}
