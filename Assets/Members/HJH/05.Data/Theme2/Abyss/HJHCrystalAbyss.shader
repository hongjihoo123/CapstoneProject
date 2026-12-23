Shader "HJH/Theme2/CrystalAbyss"
{
    Properties
    {
        _DeepColor ("Deep", Color) = (0.02, 0.015, 0.06, 1)
        _MidColor ("Mid", Color) = (0.13, 0.05, 0.3, 1)
        _HotColor ("Hot", Color) = (0.15, 0.7, 0.85, 1)
        _VeinColor ("Vein", Color) = (0.75, 0.45, 1.0, 1)
        _Scale ("Noise Scale", Float) = 0.045
        _Flow ("Flow Speed", Float) = 0.035
        _FlowDir ("Flow Dir (xz)", Vector) = (0.6, 0.0, 0.8, 0)
        _Intensity ("Intensity", Range(0, 6)) = 1.1
        _HotAmount ("Hot Amount", Range(0, 1)) = 0.22
        _VeinWidth ("Vein Width", Range(0.005, 0.2)) = 0.06
        _VeinStrength ("Vein Strength", Range(0, 4)) = 1.1
        _Sparkle ("Sparkle", Range(0, 3)) = 0.8
        _FoamColor ("Foam Color", Color) = (0.82, 0.88, 1, 0.9)
        _FoamWidth ("Foam Width (m)", Range(0, 1)) = 0.06
        _FoamBreak ("Foam Breakup", Range(0, 1)) = 0.55
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-100" }

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _DeepColor, _MidColor, _HotColor, _VeinColor, _FlowDir, _FoamColor;
                float _Scale, _Flow, _Intensity, _HotAmount, _VeinWidth, _VeinStrength, _Sparkle, _FoamWidth, _FoamBreak;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float fog : TEXCOORD1;
            };

            float2 hash2(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3 - 2 * f);
                float a = hash2(i).x, b = hash2(i + float2(1, 0)).x;
                float c = hash2(i + float2(0, 1)).x, d = hash2(i + float2(1, 1)).x;
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float fbm(float2 p)
            {
                float v = 0, a = 0.5;
                for (int k = 0; k < 5; k++) { v += a * vnoise(p); p = p * 2.03 + 17.1; a *= 0.5; }
                return v;
            }

            float2 voronoiEdge(float2 p)
            {
                float2 n = floor(p), f = frac(p);
                float d1 = 8, d2 = 8;
                for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    float2 g = float2(i, j);
                    float2 o = hash2(n + g);
                    float d = length(g + o - f);
                    if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
                }
                return float2(d1, d2 - d1);
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Flow;
                float2 dir = normalize(_FlowDir.xz + 1e-4);
                float2 uv = i.positionWS.xz * _Scale;

                float2 warp = float2(fbm(uv * 1.1 + t * dir * 0.6), fbm(uv * 1.1 - t * dir.yx * 0.5 + 5.2));
                float base = fbm(uv + warp * 1.8 + t * dir);
                float slow = fbm(uv * 0.4 - t * 0.35 * dir + 11.0);

                float3 col = lerp(_DeepColor.rgb, _MidColor.rgb, smoothstep(0.35, 0.85, base) * (0.45 + 0.55 * slow));

                float r1 = 1 - abs(2 * fbm(uv * 1.7 + warp * 1.3 + t * dir * 1.4) - 1);
                float r2 = 1 - abs(2 * fbm(uv * 3.1 - warp * 0.9 + t * dir * 2.0 + 3.7) - 1);
                float lines = pow(saturate(r1), 1.0 / max(_VeinWidth, 0.005)) + 0.5 * pow(saturate(r2), 1.4 / max(_VeinWidth, 0.005));
                lines *= smoothstep(0.35, 0.75, slow + base * 0.35);
                col += _VeinColor.rgb * lines * _VeinStrength;

                float hot = smoothstep(1 - _HotAmount, 1.0, base * 0.55 + slow * 0.6);
                col += _HotColor.rgb * hot * (0.6 + 0.4 * r1);

                float2 sp = i.positionWS.xz * 0.9;
                float2 cell = floor(sp);
                float2 r = hash2(cell);
                float tw = 0.5 + 0.5 * sin(_Time.y * (1.5 + r.x * 3) + r.y * 6.28);
                float dot_ = 1 - smoothstep(0.0, 0.06, length(frac(sp) - r));
                col += _HotColor.rgb * dot_ * step(0.95, r.x) * tw * _Sparkle;

                col *= _Intensity;

                float2 suv = i.positionCS.xy / _ScaledScreenParams.xy;
                float3 behind = ComputeWorldSpacePosition(suv, SampleSceneDepth(suv), UNITY_MATRIX_I_VP);
                float depth = i.positionWS.y - behind.y;
                float wob = vnoise(i.positionWS.xz * 1.3 + _Time.y * 0.12) * 0.65 + vnoise(i.positionWS.xz * 4.1 - _Time.y * 0.2) * 0.35;
                float width = _FoamWidth * lerp(1, 0.25 + 1.5 * wob, _FoamBreak);
                float aa = max(fwidth(i.positionWS.x) + fwidth(i.positionWS.z), 0.01);
                float foam = (1 - smoothstep(width, width + aa, depth)) * step(-0.05, depth) * _FoamColor.a;
                col = lerp(col, _FoamColor.rgb, foam);
                col = MixFog(col, i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
