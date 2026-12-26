// Water.shader  (URP, hand-written HLSL, used on the fountain water surface)
// - Transparent: alpha blending, no depth writes, drawn after opaque objects
// - Animated UVs: two layers of a noise texture scroll in different directions (UV + speed * time)
// - Fresnel rim: more reflective/opaque at grazing angles: F = (1 - N.V)^power
// - Reflects the fountain Reflection Probe, weighted by F
Shader "Orrery/Water"
{
    Properties
    {
        _NoiseTex ("Noise (R)", 2D) = "gray" {}
        _DeepColor ("Deep Color", Color) = (0.05, 0.20, 0.30, 1)
        _ShallowColor ("Shallow Color", Color) = (0.20, 0.55, 0.65, 1)
        [HDR] _RimColor ("Fresnel Rim Color", Color) = (0.7, 0.85, 1.0, 1)
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 3
        _Alpha ("Base Alpha", Range(0, 1)) = 0.55
        _ScrollA ("Scroll Speed A (uv/s)", Vector) = (0.03, 0.02, 0, 0)
        _ScrollB ("Scroll Speed B (uv/s)", Vector) = (-0.02, 0.035, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardWater"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha   // result = src * a + dst * (1 - a)
            ZWrite Off                        // transparent surfaces must not hide what's behind them
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _NoiseTex_ST;
                half4  _DeepColor, _ShallowColor, _RimColor;
                half   _FresnelPower, _Alpha;
                float4 _ScrollA, _ScrollB;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
            };

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(OUT.positionWS);
                OUT.normalWS   = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _NoiseTex);
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                // Animated UVs: _Time.y = seconds since start. Two layers moving in different
                // directions at different scales, so the pattern never visibly repeats.
                float2 uvA = IN.uv + _ScrollA.xy * _Time.y;
                float2 uvB = IN.uv * 1.7 + _ScrollB.xy * _Time.y;
                half noise = (SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uvA).r +
                              SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uvB).r) * 0.5;

                // Fresnel: N.V = 1 looking straight down (see into the water), about 0 at grazing angles (rim)
                float3 N = normalize(IN.normalWS);
                float3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                half fresnel = pow(1.0 - saturate(dot(N, V)), _FresnelPower);

                // Base colour from the noise, plus bright "glints" on the noise peaks
                half3 color = lerp(_DeepColor.rgb, _ShallowColor.rgb, noise);
                color += smoothstep(0.62, 0.75, noise) * 0.35;

                // Simple lighting so the water matches the dusk scene: ambient + main light
                Light mainLight = GetMainLight();
                color *= SampleSH(N) + mainLight.color * saturate(dot(N, mainLight.direction));

                // Reflection: sample the Reflection Probe around the fountain (unity_SpecCube0)
                // along the mirrored view vector R = reflect(-V, N), weighted by the Fresnel term.
                half3 R = reflect(-V, N);
                half3 reflection = GlossyEnvironmentReflection(R, 0.05h, 1.0h);   // (dir, roughness, occlusion)

                // Add the rim + reflection on top and make grazing angles more opaque
                color += (_RimColor.rgb + reflection) * fresnel;
                half alpha = saturate(_Alpha + fresnel);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
