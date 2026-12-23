Shader "HJH/Theme2/CaveBelow"
{
    Properties
    {
        _Color ("Rock", Color) = (0.2, 0.19, 0.28, 1)
        _StrataColor ("Strata", Color) = (0.28, 0.26, 0.38, 1)
        _DeepColor ("Deep", Color) = (0.03, 0.035, 0.09, 1)
        _FadeTop ("Fade Top Y", Float) = -5
        _FadeBottom ("Fade Bottom Y", Float) = -16
        [HDR] _GlowColor ("Crevice Glow", Color) = (0, 0, 0, 1)
        _GlowTop ("Glow Top Y", Float) = -11
        _GlowBottom ("Glow Bottom Y", Float) = -14
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../Crystal/HJHCaveCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color, _StrataColor, _DeepColor, _GlowColor;
                float _FadeTop, _FadeBottom, _GlowTop, _GlowBottom;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float fog : TEXCOORD2; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            float Crag(float3 p)
            {
                float a = 1 - abs(2 * CaveNoise(p * 0.55) - 1), b = 1 - abs(2 * CaveNoise(p * 1.45 + 9.3) - 1);
                return a * a * 1.1 + b * b * 0.38;
            }
            float3 Bump(float3 p, float3 n)
            {
                const float e = 0.12;
                float h = Crag(p);
                float3 g = float3(Crag(p + float3(e, 0, 0)), Crag(p + float3(0, e, 0)), Crag(p + float3(0, 0, e))) - h;
                return normalize(n - (g - n * dot(g, n)) / e * 0.3);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 p = i.positionWS;
                float3 n = Bump(p, normalize(i.normalWS));
                float3 view = GetWorldSpaceNormalizeViewDir(p);
                float big = CaveNoise(p * float3(0.35, 1.8, 0.35));
                float grain = CaveNoise(p * 2.2) * 0.6 + CaveNoise(p * 6.5) * 0.4;
                float3 albedo = lerp(_Color.rgb, _StrataColor.rgb, smoothstep(0.35, 0.7, big));
                albedo *= lerp(0.7, 1.2, grain) * lerp(0.62, 1.12, smoothstep(0.15, 0.9, Crag(p))) * lerp(0.55, 1.1, smoothstep(0.35, 0.95, n.y));
                float3 diffuse, spec;
                CaveLights(p, i.positionCS, n, view, 0.35, 24.0, diffuse, spec);
                float fade = smoothstep(_FadeTop, _FadeBottom, p.y);
                float3 color = lerp(albedo * diffuse + spec * 0.04, _DeepColor.rgb, fade);
                float glow = smoothstep(_GlowTop, _GlowBottom, p.y);
                color += _GlowColor.rgb * glow * glow * lerp(0.6, 1.2, big);
                color = MixFog(color, i.fog);
                return half4(color, 1);
            }
            ENDHLSL
        }
        UsePass "HJH/Theme2/Rock/DEPTHONLY"
        UsePass "HJH/Theme2/Rock/DEPTHNORMALS"
    }
}
