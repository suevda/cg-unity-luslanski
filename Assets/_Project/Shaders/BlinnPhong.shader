// BlinnPhong.shader  (URP, hand-written HLSL, used on the orrery)
// Lighting model, all in world space:
//   ambient  = albedo * SH(N)                       (light probes / skybox ambient)
//   diffuse  = albedo * lightColor * max(0, N.L)    (Lambert)
//   specular = specColor * lightColor * max(0, N.H)^shininess   (Blinn-Phong, H = normalize(L + V))
// N comes from a tangent-space normal map, rotated into world space with the TBN matrix.
Shader "Orrery/BlinnPhong"
{
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        _BaseColor ("Color", Color) = (1,1,1,1)
        [Normal] _BumpMap ("Normal Map (tangent space)", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Float) = 1
        _SpecularColor ("Specular Color", Color) = (1,1,1,1)
        _Shininess ("Shininess (exponent)", Range(2, 256)) = 48
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,0)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        // Shared by all passes. Putting the material properties in the UnityPerMaterial
        // constant buffer makes the shader compatible with the SRP Batcher (fewer CPU draw costs).
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4  _BaseColor;
            half4  _SpecularColor;
            half4  _EmissionColor;
            half   _BumpScale;
            half   _Shininess;
        CBUFFER_END
        ENDHLSL

        // ---------------------------------------------------------------- main lighting pass
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            // Variants so the main light's shadow map is sampled (with or without cascades, soft or hard)
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

            struct Attributes                 // per-vertex input from the mesh
            {
                float4 positionOS : POSITION; // OS = object space
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;  // w = +-1, the handedness of the bitangent
                float2 uv         : TEXCOORD0;
            };

            struct Varyings                   // interpolated vertex -> fragment
            {
                float4 positionCS : SV_POSITION;  // CS = clip space
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;    // WS = world space
                float3 normalWS   : TEXCOORD2;
                float4 tangentWS  : TEXCOORD3;
            };

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                // MVP chain: Model (object -> world), then View * Projection (world -> clip)
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(OUT.positionWS);
                // Normals use the inverse-transpose of the model matrix (correct under non-uniform scale)
                OUT.normalWS   = TransformObjectToWorldNormal(IN.normalOS);
                OUT.tangentWS  = float4(TransformObjectToWorldDir(IN.tangentOS.xyz),
                                        IN.tangentOS.w * GetOddNegativeScale());
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);   // applies material tiling (xy) and offset (zw)
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                // --- Normal mapping: build the TBN basis (re-normalize after interpolation) ---
                float3 Ng = normalize(IN.normalWS);                  // geometric normal
                float3 T  = normalize(IN.tangentWS.xyz);
                float3 B  = cross(Ng, T) * IN.tangentWS.w;            // bitangent
                // Sample the map: RGB in 0..1 -> vector in -1..1, scaled by _BumpScale
                half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv), _BumpScale);
                // Tangent space -> world space: N = x*T + y*B + z*N
                float3 N = normalize(nTS.x * T + nTS.y * B + nTS.z * Ng);

                // --- The four lighting vectors ---
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light  mainLight   = GetMainLight(shadowCoord);      // the "moon" directional light
                float3 L = mainLight.direction;                       // surface -> light
                float3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS); // surface -> camera
                float3 H = normalize(L + V);                          // half vector

                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb * _BaseColor.rgb;
                half  attenuation = mainLight.distanceAttenuation * mainLight.shadowAttenuation; // 0 in shadow

                // Lambert diffuse
                half NdotL = saturate(dot(N, L));
                half3 diffuse = albedo * mainLight.color * NdotL * attenuation;

                // Blinn-Phong specular (only where the light actually hits the surface)
                half NdotH = saturate(dot(N, H));
                half3 specular = _SpecularColor.rgb * mainLight.color * pow(NdotH, _Shininess)
                                 * attenuation * step(0.0001, NdotL);

                // Ambient from spherical harmonics (light probes or the sky)
                half3 ambient = albedo * SampleSH(N);

                return half4(ambient + diffuse + specular + _EmissionColor.rgb, 1);
            }
            ENDHLSL
        }

        // ---------------------------------------------------------------- shadow map pass
        // Renders the object's depth from the LIGHT's point of view so it can cast shadows.
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back

            HLSLPROGRAM
            #pragma vertex shadowVert
            #pragma fragment shadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW   // point/spot lights
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;   // set by URP for directional lights
            float3 _LightPosition;    // set by URP for point/spot lights

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };

            float4 shadowVert (Attributes IN) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normalWS   = TransformObjectToWorldNormal(IN.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDir = normalize(_LightPosition - positionWS);
            #else
                float3 lightDir = _LightDirection;
            #endif
                // ApplyShadowBias pushes the vertex away along L (depth bias) and inward along N
                // (normal bias), using the per-light Bias / Normal Bias values. Prevents shadow acne.
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDir));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);   // keep casters behind the near plane
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return positionCS;
            }

            half4 shadowFrag () : SV_Target { return 0; }
            ENDHLSL
        }

        // ---------------------------------------------------------------- depth pre-pass
        // Needed when URP renders a depth prepass (depth priming, SSAO); otherwise the object would disappear.
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R

            HLSLPROGRAM
            #pragma vertex depthVert
            #pragma fragment depthFrag
            float4 depthVert (float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 depthFrag () : SV_Target { return 0; }
            ENDHLSL
        }

        // ---------------------------------------------------------------- depth + normals (used by SSAO)
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex dnVert
            #pragma fragment dnFrag
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings   { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings dnVert (Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }
            half4 dnFrag (Varyings IN) : SV_Target { return half4(normalize(IN.normalWS), 0); }
            ENDHLSL
        }
    }
    FallBack Off
}
