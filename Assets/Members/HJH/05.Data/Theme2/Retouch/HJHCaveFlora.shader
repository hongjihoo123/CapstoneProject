Shader "HJH/Theme2/CaveFlora"
{
    Properties
    {
        _RootColor ("Root", Color) = (0.07, 0.07, 0.15, 1)
        _LeafViolet ("Leaf Violet", Color) = (0.5, 0.38, 0.68, 1)
        _LeafCyan ("Leaf Cyan", Color) = (0.2, 0.56, 0.6, 1)
        _GlowViolet ("Glow Violet", Color) = (0.95, 0.5, 1.6, 1)
        _GlowCyan ("Glow Cyan", Color) = (0.35, 1.5, 1.7, 1)
        _StemColor ("Stem", Color) = (0.4, 0.38, 0.58, 1)
        _Sway ("Sway", Range(0, 0.3)) = 0.06
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _RootColor, _LeafViolet, _LeafCyan, _GlowViolet, _GlowCyan, _StemColor;
            float _Sway;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; };
        float3 SwayWS(Attributes v)
        {
            float3 p = TransformObjectToWorld(v.positionOS.xyz);
            float t = _Time.y * 1.3 + p.x * 0.6 + p.z * 0.45;
            p.xz += float2(sin(t), cos(t * 0.8)) * _Sway * v.color.r * v.color.r;
            return p;
        }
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
            #pragma multi_compile_fog
            #include "Assets/Members/HJH/05.Data/Theme2/Crystal/HJHCaveCommon.hlsl"
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 data : TEXCOORD2;
                float fog : TEXCOORD3; float2 uv : TEXCOORD4;
            };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = SwayWS(v);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.data = v.color; o.uv = v.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 diffuse, spec;
                CaveLights(i.positionWS, i.positionCS, n, GetWorldSpaceNormalizeViewDir(i.positionWS), 0.6, 20, diffuse, spec);
                float lum = dot(diffuse, float3(0.3, 0.55, 0.15));
                float lit = lum / (0.7 + lum);
                float3 leaf = lerp(_LeafViolet.rgb, _LeafCyan.rgb, i.data.a);
                float tone = saturate(i.data.r * 0.75 + i.data.g * 0.35);
                float3 c = lerp(_RootColor.rgb, leaf, smoothstep(0.12, 0.5, tone));
                c = lerp(c, leaf * 1.55, smoothstep(0.72, 0.8, tone));
                float rib = 1.0 - smoothstep(0.03, 0.12, abs(i.uv.x - 0.5));
                c = lerp(c, leaf * 1.8, rib * 0.45);
                c = lerp(c, _StemColor.rgb * lerp(0.6, 1.0, i.data.r), i.uv.y);
                c *= lerp(0.55, 1.45, lit) * lerp(float3(1, 1, 1), diffuse / max(lum, 0.001), 0.15);
                float pulse = 0.85 + 0.15 * sin(_Time.y * 1.4 + i.data.g * 6.283);
                c = lerp(c, lerp(_GlowViolet.rgb, _GlowCyan.rgb, i.data.a) * pulse, i.data.b);
                return half4(MixFog(c, i.fog), 1);
            }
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
            float4 Vert(Attributes v) : SV_POSITION { return TransformWorldToHClip(SwayWS(v)); }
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
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformWorldToHClip(SwayWS(v));
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
