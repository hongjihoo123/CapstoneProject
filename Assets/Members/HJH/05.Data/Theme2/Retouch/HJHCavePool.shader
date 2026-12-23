Shader "HJH/Theme2/CavePool"
{
    Properties
    {
        _Center ("Center XZ, Shore Radius", Vector) = (47, 32, 4.67, 0)
        _Box ("Box Dir XY, Half Along, Half Across", Vector) = (0, 0, 0, 0)
        _Deep ("Deep", Color) = (0.03, 0.12, 0.26, 1)
        _Shallow ("Shallow", Color) = (0.06, 0.4, 0.5, 1)
        _Ripple ("Ripple", Color) = (0.16, 0.6, 0.72, 1)
        _Shore ("Shore Line", Color) = (0.35, 1.25, 1.4, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Center, _Box, _Deep, _Shallow, _Ripple, _Shore;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; };
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float fog : TEXCOORD1; };
        Varyings Vert(Attributes v)
        {
            Varyings o;
            o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.fog = ComputeFogFactor(o.positionCS.z);
            return o;
        }
        ENDHLSL
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Assets/Members/HJH/05.Data/Theme2/Crystal/HJHCaveCommon.hlsl"
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.positionWS.xz;
                float2 d = p - _Center.xy;
                float t = _Time.y;
                float wob = CaveNoise(float3(p * 0.9, t * 0.25)) - 0.5;
                float across = abs(dot(d, float2(-_Box.y, _Box.x)));
                float shore = (_Box.w > 0 ? _Box.w - across : _Center.z - length(d)) + wob * (_Box.w > 0 ? 0.22 : 0.35);
                float depth = saturate(shore / (_Box.w > 0 ? 2.2 : 3.6));
                float bandNoise = (CaveNoise(float3(p * 0.55, t * 0.12)) - 0.5) * 0.35;
                float k = saturate(1.0 - depth + bandNoise);
                float3 c = lerp(_Deep.rgb, lerp(_Deep.rgb, _Shallow.rgb, 0.45), smoothstep(0.15, 0.4, k));
                c = lerp(c, _Shallow.rgb, smoothstep(0.5, 0.75, k));

                float2 q = p + float2(CaveNoise(float3(p * 0.7, t * 0.2)), CaveNoise(float3(p * 0.7 + 9.0, t * 0.2))) * 1.4;
                float w = abs(CaveNoise(float3(q * 0.75, t * 0.15)) - 0.5);
                float ripple = (1.0 - smoothstep(0.012, 0.035, w)) * smoothstep(0.35, 0.7, CaveNoise(float3(p * 0.4 + 3.0, t * 0.1)));
                c = lerp(c, _Ripple.rgb, ripple * 0.4);

                float ring = 1.0 - smoothstep(0.02, 0.1, abs(shore - 0.2));
                float ring2 = (1.0 - smoothstep(0.02, 0.09, abs(shore - 0.7 - 0.15 * sin(t * 0.8)))) * 0.3 * smoothstep(0.42, 0.62, CaveNoise(float3(p * 0.8, t * 0.2)));
                c += _Shore.rgb * (ring + ring2);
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
            half4 Frag(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target { return half4(0, 1, 0, 0); }
            ENDHLSL
        }
    }
}
