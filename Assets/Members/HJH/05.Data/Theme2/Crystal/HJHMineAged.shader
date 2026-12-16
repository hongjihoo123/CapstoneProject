Shader "HJH/Theme2/MineAged"
{
    Properties
    {
        _Color ("Base", Color) = (0.3, 0.22, 0.16, 1)
        _Color2 ("Weathered / Rust", Color) = (0.45, 0.42, 0.4, 1)
        _Dust ("Stone Dust", Color) = (0.42, 0.4, 0.48, 1)
        [Toggle] _Iron ("Iron", Float) = 0
        _Wear ("Wear", Range(0,1)) = 0.6
        _BaseMap ("Base Map", 2D) = "white" {}
        _Metallic ("Metallic", Range(0,1)) = 0
        _Smoothness ("Smoothness", Range(0,1)) = 0.2
        _Bump ("Surface Bump", Range(0,2)) = 0.6
        _Reflect ("Reflection", Range(0,3)) = 1
        _ReflectColor ("Reflection Color", Color) = (0.55, 0.52, 0.75, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Color, _Color2, _Dust;
            float4 _BaseMap_ST, _ReflectColor;
            float _Iron, _Wear, _Metallic, _Smoothness, _Bump, _Reflect;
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
            #include "HJHCaveCommon.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 piece : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 data : TEXCOORD2;
                float4 uvp : TEXCOORD3;
                float3 positionOS : TEXCOORD4;
            };

            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.data = float2(v.color.r, ComputeFogFactor(p.positionCS.z));
                o.uvp = float4(v.uv, v.piece);
                o.positionOS = v.positionOS.xyz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float3 p = i.positionWS;
                float3 q = i.positionOS;
                float blot = CaveNoise(q * 2.6) * 0.65 + CaveNoise(q * 7.0) * 0.35;
                float fine = CaveNoise(q * 38.0);
                float3 albedo;
                float metal = 0, smooth = _Smoothness, height = 0;
                if (_Iron > 0.5)
                {
                    float rust = smoothstep(0.62 - _Wear * 0.3, 0.72 - _Wear * 0.2, blot + (fine - 0.5) * 0.25);
                    float streak = smoothstep(0.55, 0.8, CaveNoise(float3(q.x * 22.0, q.y * 2.5, q.z * 22.0))) * (1 - abs(n.y));
                    rust = saturate(rust + streak * _Wear * 0.7);
                    float3 rustCol = lerp(_Color2.rgb * 0.45, _Color2.rgb * 1.25, CaveNoise(q * 14.0));
                    albedo = lerp(_Color.rgb * lerp(0.75, 1.2, fine), rustCol, rust);
                    albedo *= 1 - 0.35 * step(0.78, CaveNoise(q * 26.0)) * rust;
                    metal = _Metallic * (1 - rust);
                    smooth = lerp(_Smoothness, 0.12, rust);
                    height = rust * 0.6 + CaveNoise(q * 18.0) * 0.4 + fine * 0.15;
                }
                else
                {
                    float2 uv = i.uvp.xy;
                    float s = i.uvp.z * 53.0;
                    float end = i.uvp.w;
                    float warp = CaveNoise(float3(uv.x * 2.2, uv.y * 7.0, s)) * 1.4;
                    float grain = CaveNoise(float3(uv.x * 1.6, uv.y * 42.0 + warp * 3.0, s));
                    float ring = frac((length(uv) + warp * 0.02) * 28.0);
                    grain = lerp(grain, ring, end);
                    float crack = smoothstep(0.7, 0.82, CaveNoise(float3(uv.x * 3.0, uv.y * 80.0 + warp * 2.0, s + 9.0)));
                    float silver = smoothstep(0.62 - _Wear * 0.3, 0.8, blot);
                    albedo = _Color.rgb * lerp(0.6, 1.3, grain) * lerp(0.75, 1.2, CaveHash(float3(s, 1, 2)));
                    albedo = lerp(albedo, _Color2.rgb * lerp(0.65, 1.15, grain), silver * _Wear);
                    albedo *= 1 - crack * 0.7 * (1 - end);
                    albedo *= 1 - end * 0.25;
                    metal = 0;
                    smooth = _Smoothness * lerp(0.6, 1.1, grain);
                    height = grain * 0.5 - crack * 0.8;
                    albedo *= lerp(1.0, 0.55, smoothstep(0.6, 0.85, CaveNoise(q * 1.7 + 4.0)) * _Wear);
                }
                float dust = smoothstep(0.55, 0.98, n.y) * smoothstep(0.3, 0.75, CaveNoise(q * 4.5 + 2.0)) * _Wear;
                albedo = lerp(albedo, _Dust.rgb * lerp(0.85, 1.1, fine), dust * 0.65);
                albedo *= i.data.x;
                albedo *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uvp.xy * _BaseMap_ST.xy + _BaseMap_ST.zw).rgb;
                metal *= 1 - dust;
                smooth *= 1 - dust * 0.8;
                float3 dpx = ddx(p), dpy = ddy(p);
                float3 r1 = cross(dpy, n), r2 = cross(n, dpx);
                float det = dot(dpx, r1);
                float3 grad = sign(det) * (ddx(height) * r1 + ddy(height) * r2);
                n = normalize(abs(det) * n - _Bump * 0.02 * grad);
                float3 diffuse, spec;
                float power = exp2(smooth * 8.0 + 2.0);
                CaveLights(p, i.positionCS, n, view, 0.3, power, diffuse, spec);
                float3 f0 = lerp(float3(0.04, 0.04, 0.04), albedo, metal);
                float3 r = reflect(-view, n);
                float3 env = _ReflectColor.rgb * (smoothstep(-0.2, 1.0, r.y) * 0.8 + 0.15);
                env += _ReflectColor.rgb * smoothstep(0.55, 0.85, CaveNoise(r * 3.0)) * 1.4;
                float fresnel = pow(1 - saturate(dot(n, view)), 4);
                float3 color = albedo * diffuse * (1 - metal * 0.6);
                color += spec * f0 * min((power + 8.0) * 0.08, 6.0) * smooth;
                color += env * (f0 + fresnel * smooth * 0.5) * smooth * _Reflect;
                color = MixFog(color, i.data.y);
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
