// BlinnPhong.shader  (URP, hand-written HLSL) - used on the orrery
//   ambient  = albedo * SH(N)                         light from the sky / light probes
//   diffuse  = albedo * lightColor * max(0, N.L)      Lambert
//   specular = specColor * lightColor * max(0, N.H)^shininess,  H = normalize(L + V)   Blinn-Phong
// N comes from a normal map stored in tangent space, turned into world space with T, B, N.
Shader "Orrery/BlinnPhong"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1,1,1,1)
        [Normal] _BumpMap ("Normal Map", 2D) = "bump" {}
        _SpecularColor ("Specular Color", Color) = (1,1,1,1)
        _Shininess ("Shininess", Range(2, 256)) = 48
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,0)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            // compile versions with and without the main light's shadow map
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            float4 _BumpMap_ST;
            half4 _BaseColor, _SpecularColor, _EmissionColor;
            half _Shininess;

            struct Attributes                      // per-vertex data from the mesh (object space)
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;       // w = +1 or -1: which way the bitangent points
                float2 uv         : TEXCOORD0;
            };

            struct Varyings                        // passed from vertex to fragment shader
            {
                float4 positionCS : SV_POSITION;   // clip space
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;     // world space
                float3 normalWS   : TEXCOORD2;
                float4 tangentWS  : TEXCOORD3;
            };

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);    // Model matrix
                OUT.positionCS = TransformWorldToHClip(OUT.positionWS);        // View * Projection
                OUT.normalWS   = TransformObjectToWorldNormal(IN.normalOS);
                OUT.tangentWS  = float4(TransformObjectToWorldDir(IN.tangentOS.xyz), IN.tangentOS.w);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BumpMap);                       // tiling + offset
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                // Normal map: tangent space -> world space with the TBN vectors
                float3 N0 = normalize(IN.normalWS);
                float3 T  = normalize(IN.tangentWS.xyz);
                float3 B  = cross(N0, T) * IN.tangentWS.w;
                half3 n   = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv));  // 0..1 -> -1..1
                float3 N  = normalize(n.x * T + n.y * B + n.z * N0);

                Light light = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));  // the moon + its shadow
                float3 L = light.direction;                                  // towards the light
                float3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);     // towards the camera
                float3 H = normalize(L + V);                                 // half vector
                half shadow = light.shadowAttenuation;                       // 0 = in shadow

                half NdotL = saturate(dot(N, L));
                half3 diffuse  = _BaseColor.rgb * light.color * NdotL * shadow;
                half3 specular = _SpecularColor.rgb * light.color * pow(saturate(dot(N, H)), _Shininess) * shadow * (NdotL > 0);
                half3 ambient  = _BaseColor.rgb * SampleSH(N);

                return half4(ambient + diffuse + specular + _EmissionColor.rgb, 1);
            }
            ENDHLSL
        }

        // Borrow URP's own passes for casting shadows and for the depth pre-pass
        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Lit/DEPTHNORMALS"
    }
}
