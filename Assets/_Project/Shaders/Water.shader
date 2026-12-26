// Water.shader  (URP, hand-written HLSL) - the fountain water
// - Transparent: blended over what's behind it, doesn't write depth
// - Scrolling UVs: two copies of a noise texture move in different directions over time
// - Fresnel rim: brighter and more opaque at grazing angles, F = (1 - N.V)^power,
//   showing the fountain's Reflection Probe there
Shader "Orrery/Water"
{
    Properties
    {
        _NoiseTex ("Noise", 2D) = "gray" {}
        _DeepColor ("Deep Color", Color) = (0.05, 0.2, 0.3, 1)
        _ShallowColor ("Shallow Color", Color) = (0.2, 0.55, 0.65, 1)
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 3
        _Alpha ("Alpha", Range(0, 1)) = 0.6
        _Scroll ("Scroll Speed", Vector) = (0.03, 0.02, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha    // colour = src * alpha + background * (1 - alpha)
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            half4 _DeepColor, _ShallowColor;
            half _FresnelPower, _Alpha;
            float4 _Scroll;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings   { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; };

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(OUT.positionWS);
                OUT.normalWS   = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                // Animated UVs: uv + speed * time (_Time.y = seconds). The second layer moves the other way.
                half a = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, IN.uv + _Scroll.xy * _Time.y).r;
                half b = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, IN.uv * 1.7 - _Scroll.xy * _Time.y).r;
                half3 color = lerp(_DeepColor.rgb, _ShallowColor.rgb, (a + b) * 0.5);

                // Fresnel: N.V is 1 looking straight down, about 0 when looking across the surface
                float3 N = normalize(IN.normalWS);
                float3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                half fresnel = pow(1.0 - saturate(dot(N, V)), _FresnelPower);

                // Reflection Probe colour in the mirrored view direction, added at the rim
                half3 reflection = GlossyEnvironmentReflection(reflect(-V, N), 0.05, 1.0);
                color += reflection * fresnel;

                return half4(color, saturate(_Alpha + fresnel));
            }
            ENDHLSL
        }
    }
}
