Shader "HJH/Theme2/CaveFall"
{
    Properties
    {
        _Deep ("Water", Color) = (0.02, 0.2, 0.34, 0.9)
        _Line ("Streak", Color) = (0.45, 0.9, 1, 1)
        _Speed ("Speed", Float) = 0.9
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-80" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Deep, _Line;
                float _Speed;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };
            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv; o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float fall = i.uv.y, t = _Time.y * _Speed;
                float a = Noise(float2(i.uv.x * 14, fall * 3 - t * 3)), b = Noise(float2(i.uv.x * 34 + 7, fall * 5 - t * 4.4));
                float streak = smoothstep(0.48, 0.72, a * 0.6 + b * 0.4 + 0.12 * fall);
                float side = min(i.uv.x, 1 - i.uv.x);
                float edge = smoothstep(0.0, 0.08, side + (a - 0.5) * 0.08);
                float rim = 1 - smoothstep(0.05, 0.12, side);
                float foam = smoothstep(0.82, 1.0, fall + (b - 0.5) * 0.22);
                float3 c = lerp(_Deep.rgb, _Line.rgb, saturate(streak * 0.7 + rim * 0.9 + foam));
                return half4(MixFog(c, i.fog), lerp(_Deep.a, 1, streak) * edge);
            }
            ENDHLSL
        }
    }
}
