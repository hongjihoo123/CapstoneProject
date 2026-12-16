Shader "HJH/Test/FireSheet"
{
    Properties
    {
        [HDR] _Core ("Core", Color) = (1, 0.92, 0.55, 1)
        [HDR] _Mid ("Mid", Color) = (1, 0.5, 0.1, 1)
        [HDR] _Edge ("Edge", Color) = (0.75, 0.12, 0.02, 1)
        _Scale ("Noise Scale", Float) = 2.2
        _Stretch ("Vertical Stretch", Float) = 0.5
        _Speed ("Rise Speed", Float) = 1.3
        _Burn ("Burn Height", Range(0, 2)) = 0.8
        _Intensity ("Intensity", Float) = 1.6
        _Fade ("Fade", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Core;
                half4 _Mid;
                half4 _Edge;
                float _Scale;
                float _Stretch;
                float _Speed;
                half _Burn;
                half _Intensity;
                half _Fade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float height : TEXCOORD2;
            };

            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float Noise(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x),
                         lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                    lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x),
                         lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            float Fbm(float3 p)
            {
                return (Noise(p) * 0.5 + Noise(p * 2.03) * 0.25 + Noise(p * 4.01) * 0.125) / 0.875;
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs pos = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.height = saturate(v.positionOS.y);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 p = i.positionWS * float3(_Scale, _Scale * _Stretch, _Scale);
                p.y -= _Time.y * _Speed;
                float n = Fbm(p) * 0.75 + Fbm(p * 2.1 + 7.3) * 0.45;

                float flame = n * 1.35 - i.height * _Burn + 0.05;
                flame = smoothstep(0.2, 0.75, flame);

                half3 col = lerp(_Edge.rgb, _Mid.rgb, smoothstep(0.0, 0.5, flame));
                col = lerp(col, _Core.rgb, smoothstep(0.6, 1.0, flame));

                float3 view = normalize(GetWorldSpaceViewDir(i.positionWS));
                float facing = saturate(dot(normalize(i.normalWS), view));
                float edge = smoothstep(0.0, 0.55, facing - (n - 0.5) * 0.5);
                half a = flame * edge * _Intensity * _Fade;
                return half4(col * a, 0);
            }
            ENDHLSL
        }
    }
}
