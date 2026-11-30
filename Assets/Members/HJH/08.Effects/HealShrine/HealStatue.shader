Shader "HJH/Fx/HealStatue"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _Saturation ("Saturation", Range(0, 2)) = 1.05
        _Brightness ("Brightness", Range(0.5, 2)) = 1.1
        _ShadowColor ("Self Light", Color) = (0.62, 0.68, 0.74, 1)
        _ShadowThreshold ("Shadow Threshold", Range(-1, 1)) = 0.0
        _ShadowSoftness ("Shadow Edge Softness", Range(0.001, 0.5)) = 0.2
        _ReceiveShadow ("Receive Shadow", Range(0, 1)) = 0.6
        _RimColor ("Rim Color", Color) = (0.75, 1, 0.85, 1)
        _RimPower ("Rim Width", Range(0.5, 8)) = 3
        _RimStrength ("Rim Strength", Range(0, 2)) = 0.2
        _Simplify ("Mip Bias", Range(0, 4)) = 0
        _OutlineWidth ("Outline Width", Range(0, 0.01)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _Fade ("Fade", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Assets/Members/HJH/08.Effects/Stylized/MapToon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; half fog : TEXCOORD3; };

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                DitherClip(i.positionCS);
                half4 base = SampleBase(i.uv);
                half luma = dot(base.rgb, half3(0.299, 0.587, 0.114));
                half3 albedo = max(0, lerp(luma.xxx, base.rgb, _Saturation)) * _Brightness;

                float3 n = normalize(i.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));

                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half shadow = lerp(1.0, light.shadowAttenuation, _ReceiveShadow);
                half lit = smoothstep(_ShadowThreshold - _ShadowSoftness, _ShadowThreshold + _ShadowSoftness, dot(n, light.direction)) * shadow;
                half facing = saturate(dot(n, normalize(v + float3(0, 0.8, 0))));
                half3 total = _ShadowColor.rgb * (0.72 + 0.45 * facing) + SampleSH(n) * 0.5 + light.color * lit * 0.55;

            #if defined(_ADDITIONAL_LIGHTS)
                half3 extra = 0;
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS);
                    extra += l.color * l.distanceAttenuation * saturate(dot(n, l.direction) * 0.6 + 0.4);
                LIGHT_LOOP_END
                total += extra / (1.0 + extra) * 0.5;
            #endif

                half3 color = albedo * total;
                half rim = pow(saturate(1.0 - dot(n, v)), _RimPower);
                color += _RimColor.rgb * smoothstep(0.35, 0.6, rim) * _RimStrength * albedo;

                return half4(MixFog(color, i.fog), 1);
            }
            ENDHLSL
        }

        UsePass "HJH/Map/Toon/SHADOWCASTER"
        UsePass "HJH/Map/Toon/DEPTHONLY"
        UsePass "HJH/Map/Toon/DEPTHNORMALS"
    }
}
