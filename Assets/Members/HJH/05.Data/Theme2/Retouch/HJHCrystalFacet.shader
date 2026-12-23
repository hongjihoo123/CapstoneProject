Shader "HJH/Theme2/CrystalFacet"
{
    Properties
    {
        _BodyColor ("Body", Color) = (0.62, 0.62, 0.66, 1)
        _DeepColor ("Deep", Color) = (0.16, 0.16, 0.19, 1)
        _GlowColor ("Glow", Color) = (0.55, 0.22, 1.0, 1)
        _RimColor ("Rim", Color) = (0.72, 0.55, 1.0, 1)
        _GlowStrength ("Glow Strength", Range(0, 6)) = 1.6
        _GlowHeight ("Glow Falloff", Range(0.5, 8)) = 3
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.6
        _RimStrength ("Rim Strength", Range(0, 3)) = 0.7
        _SpecPower ("Spec Power", Range(8, 400)) = 120
        _SpecStrength ("Spec Strength", Range(0, 4)) = 1.2
        _InnerStrength ("Inner Facets", Range(0, 1)) = 0.45
        _EdgeColor ("Edge", Color) = (0.95, 0.93, 1, 1)
        _EdgeStrength ("Edge Strength", Range(0, 2)) = 0.6
        _Lift ("Baked Light Lift", Range(0, 1)) = 0.28
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BodyColor, _DeepColor, _GlowColor, _RimColor, _EdgeColor;
            float _EdgeStrength, _Lift;
            float _GlowStrength, _GlowHeight, _RimPower, _RimStrength, _SpecPower, _SpecStrength, _InnerStrength;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Assets/Members/HJH/05.Data/Theme2/Crystal/HJHCaveCommon.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 uv2 : TEXCOORD1;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 data : TEXCOORD2;
                float fog : TEXCOORD3;
                float3 edge : TEXCOORD4;
            };

            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                float3 pivot = TransformObjectToWorld(float3(0, 0, 0));
                o.data = float3(saturate(v.uv.y), v.uv2.x, frac(pivot.x * 0.137 + pivot.z * 0.291));
                o.edge = v.color.rgb;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            float Planes(float3 p)
            {
                float a = frac(dot(p, float3(1.7, 2.3, 0.9)) + CaveNoise(p * 1.6) * 1.4);
                float b = frac(dot(p, float3(-2.1, 1.1, 1.8)) + CaveNoise(p * 2.3 + 7.0) * 1.2);
                return smoothstep(0.35, 1.0, a) * 0.6 + smoothstep(0.55, 1.0, b) * 0.5;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float height = i.data.x;

                float3 inside = i.positionWS - view * 0.3 + n * 0.05;
                float near = Planes(inside * 0.9);
                float far = Planes((i.positionWS - view * 0.85) * 0.65 + 3.1);
                float inner = saturate(near * 0.7 + far * 0.5) * _InnerStrength;
                float tint = lerp(0.82, 1.14, frac(i.data.y * 3.7 + i.data.z));
                float3 albedo = lerp(_DeepColor.rgb, _BodyColor.rgb, saturate(height * 0.85 + 0.12 + inner)) * tint;

                float3 diffuse, spec;
                CaveLights(i.positionWS, i.positionCS, n, view, 0.9, _SpecPower, diffuse, spec);
                diffuse += float3(0.85, 0.75, 1.0) * _Lift;

                float fresnel = pow(1.0 - saturate(dot(n, view)), _RimPower);
                float core = pow(saturate(1.0 - height), _GlowHeight);
                float pulse = 1.0 + 0.1 * sin(_Time.y * 1.1 + i.data.z * 6.283);
                float e = min(i.edge.r, min(i.edge.g, i.edge.b));
                float edge = 1.0 - smoothstep(0.0, 0.065, e);
                float lum = dot(diffuse, float3(0.3, 0.55, 0.15));
                float lit = lum / (1.0 + lum);
                float facet = dot(n, normalize(float3(-0.75, 0.6, -0.2))) * 0.5 + 0.5;
                float tone = saturate(facet * 0.75 + lit * 0.45 - 0.12);
                float mid = smoothstep(0.3, 0.38, tone);
                float top = smoothstep(0.66, 0.74, tone);
                float3 midColor = lerp(_DeepColor.rgb, _BodyColor.rgb, 0.45);
                float3 ramp = lerp(lerp(_DeepColor.rgb, midColor, mid), _BodyColor.rgb, top);
                ramp *= lerp(0.72, 1.08, height) * tint * lerp(0.92, 1.12, inner);
                float3 hue = diffuse / max(lum, 0.001);
                ramp *= lerp(float3(1, 1, 1), saturate(hue), 0.25) * lerp(0.7, 1.15, lit);

                float3 color = ramp
                             + _GlowColor.rgb * core * _GlowStrength * pulse
                             + _RimColor.rgb * fresnel * _RimStrength
                             + _EdgeColor.rgb * edge * _EdgeStrength * (0.35 + top * 0.65)
                             + _EdgeColor.rgb * saturate(spec) * _SpecStrength;
                color = MixFog(color, i.fog);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 dir = normalize(_LightPosition - p);
                #else
                    float3 dir = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, dir)));
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                return TransformObjectToHClip(v.positionOS.xyz);
            }
            half4 Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
