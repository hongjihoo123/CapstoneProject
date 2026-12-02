Shader "HJH/Fx/HealFall"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.204, 0.627, 0.541, 1)
        _Light ("Light", Color) = (0.408, 0.863, 0.745, 1)
        _Foam ("Foam", Color) = (0.839, 1, 0.933, 1)
        _Intensity ("Intensity", Range(0.5, 3)) = 1.15
        _Alpha ("Alpha", Range(0, 1)) = 0.78
        _Speed ("Speed", Float) = 1.8
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Deep;
                float4 _Light;
                float4 _Foam;
                float _Intensity;
                float _Alpha;
                float _Speed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionOS : TEXCOORD0; float3 normalOS : TEXCOORD1; float shade : TEXCOORD2; half fog : TEXCOORD3; };

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.positionOS = input.positionOS.xyz;
                o.normalOS = input.normalOS;
                o.shade = input.color.r * 2.0;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 p = i.positionOS;
                float t = _Time.y * _Speed;
                float flat01 = smoothstep(0.75, 0.95, abs(normalize(i.normalOS).y));
                float across = (p.x + p.z * 0.6) * 26.0;
                float streak = Noise(float2(across, p.y * 4.0 + t * 3.0)) * 0.65 + Noise(float2(across * 0.5, p.y * 9.0 + t * 5.0)) * 0.35;
                float ripple = Noise(p.xz * 9.0 + float2(t, -t * 0.7)) * Noise(p.xz * 13.0 - float2(t * 0.6, t));
                float wave = lerp(streak, ripple * 1.7, flat01);

                half3 color = lerp(_Deep.rgb, _Light.rgb, saturate(wave + (i.shade - 0.8)));
                float foam = smoothstep(0.62, 0.82, wave);
                color = lerp(color, _Foam.rgb, foam) * _Intensity;
                float alpha = saturate(_Alpha + foam * 0.2);
                return half4(MixFog(color, i.fog), alpha);
            }
            ENDHLSL
        }
    }
}
