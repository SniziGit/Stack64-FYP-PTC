Shader "Custom/ToonHandDraw"
{
    Properties
    {
        _Albedo("Albedo Map", 2D)= "white" {}
        _BaseColor("Color", Color)= (0.5,0.5,0.5,1)
        _NormalMap("NormalMap", 2D)= "bump" {}
        _MetallicMap("Metallic Map", 2D) = "white" {}
        _EmissionMap("EmissionMap", 2D) = "black" {}
        _HandDrawLut("Hand Draw Lut", 2D) = "white" {}
        [Space]
        _Metallic("Metallic", Range(0,1)) = 1
        _SpecularStrength("SpecularStrength", Range(0, 1)) = 1
        _SpecularPow("SpecularPow", float) = 32
        [HDR]_SpecularColor("SpecularColor", Color) = (1,1,1,1)
        _Emission("Emission", Range(0,1)) = 0
        _ShadowStrength("Shadow Strength", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" "ShaderModel" = "4.5"}
        ZWrite on        

        Pass
        {
            Name "UniversalForward"
            Tags
            {
                "LightMode" = "UniversalForward"
            }
                Cull back
            HLSLPROGRAM             

            // Required to compile gles 2.0 with standard srp library
            #pragma prefer_hlslcc gles
            #pragma exclude_renderers d3d11_9x

            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
			#pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE

            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            
            #pragma vertex vert
            #pragma fragment frag


            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            TEXTURE2D(_Albedo); 
            SAMPLER(sampler_Albedo);
            TEXTURE2D(_NormalMap); 
            SAMPLER(sampler_NormalMap);
            TEXTURE2D(_MetallicMap);
            SAMPLER(sampler_MetallicMap);
            TEXTURE2D(_HandDrawLut); 
            SAMPLER(sampler_HandDrawLut);
            TEXTURE2D(_EmissionMap);
            SAMPLER(sampler_EmissionMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _SpecularColor;
                float _SpecularPow;
                float _SpecularStrength;
                float _Metallic;
                float _Emission;
                float _ShadowStrength;
            CBUFFER_END

            struct Attributes
            {     
                float4 positionOS   : POSITION;
                float3 normalOS     : NORMAL;
                float4 tangentOS    : TANGENT;
                float2 uv           : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            }; 

            struct Varyings
            {
                float2 uv            : TEXCOORD0;
                float3 normalWS      : TEXCOORD1;
                float3 tangentWS     : TEXCOORD2;
                float3 bitangentWS   : TEXCOORD3;
                float3 viewDirWS     : TEXCOORD4;
				float4 shadowCoord	 : TEXCOORD5;
				float4 fogCoord	     : TEXCOORD6;	
				float3 positionWS	 : TEXCOORD7;	
                float4 positionCS    : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.viewDirWS = GetCameraPositionWS() - output.positionWS;;
                output.uv = input.uv;
                output.normalWS = normalInput.normalWS;
                output.tangentWS = normalInput.tangentWS;
                output.bitangentWS = normalInput.bitangentWS;

                output.fogCoord = ComputeFogFactor(output.positionCS.z);
                return output;
            }
            
            float4 lightCal(float3 N, float3 B, float3 V, Light light, float4 albedo, float4 shadowCoord, float4 fogCoord, float metallic, float2 uv)
            {
                float3 L = light.direction;

                L = normalize(L);
                float3 H = normalize(V + L);

                float NdotH = saturate(dot(N, H));
                float NdotL = dot(N, L);

                float NdotL0 = (NdotL * 2 - 1) / 3;

                NdotL = NdotL * 0.5 + 0.5;

                float shadow = lerp(1 - _ShadowStrength, 1, MainLightRealtimeShadow(shadowCoord));

                float diffSampler = 0.2 * floor(NdotL * shadow * 2 / 0.2);

                // Use object UV coordinates for proper texture mapping
                float diff = diffSampler < 1 ? SAMPLE_TEXTURE2D(_HandDrawLut, sampler_HandDrawLut, float2(uv.x, saturate((uv.y % 0.2) * 0.95 + 0.005 + diffSampler))) : 1;

                NdotH = pow(NdotH, _SpecularPow) * 2;
                NdotH = NdotH > 2 ? 2 : NdotH;
                float specularSampler = 0.2 * floor((2 - NdotH * _SpecularStrength) / 0.2);
                specularSampler = saturate(specularSampler);

                float specular1 = specularSampler >= 0.99 ? 0 : float4(float3(1,1,1) - SAMPLE_TEXTURE2D(_HandDrawLut, sampler_HandDrawLut, float2(uv.x, saturate(((uv.y % 0.2) * 0.95 + 0.005) + specularSampler))).rgb, 1);

                //diffuse
                float3 diffuse = light.color.rgb * albedo * _BaseColor * diff * (1 - metallic);

                //specular
                float3 specularCol = lerp(float3(0.04, 0.04, 0.04), _SpecularColor, metallic);
                float3 specular = specularCol * specular1 * metallic * shadow;

                //ambient
                float3 ambient = SampleSH(N)*light.color.rgb * albedo;

                float attenuation = light.distanceAttenuation;

                float3  res = ((ambient + diffuse) * _BaseColor + specular) * attenuation;
                res = MixFog(res, fogCoord);
                return float4(res, albedo.a);
            }


            float4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float4 normalMap = SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.uv);
                float3 normalTS = UnpackNormalScale(normalMap, 1);
                float3x3 TBN = float3x3(input.tangentWS.xyz, input.bitangentWS.xyz, input.normalWS.xyz);
                float3 _normalWS = normalize(mul(normalTS, TBN));

                float2 uv = input.uv;
                float3 N = normalize(_normalWS.xyz);
                float3 B = normalize(input.bitangentWS.xyz);
                float3 V = normalize(input.viewDirWS.xyz);
                float3 L = normalize(_MainLightPosition.xyz);

                float4 albedo = SAMPLE_TEXTURE2D(_Albedo, sampler_Albedo, uv);

                float metallic = SAMPLE_TEXTURE2D(_MetallicMap, sampler_MetallicMap, uv).r * _Metallic;

				input.shadowCoord = TransformWorldToShadowCoord(input.positionWS);

                float4 res = lightCal(N, B, V, GetMainLight(), albedo, input.shadowCoord, input.fogCoord, metallic, uv);

                uint additionalLightsCount = GetAdditionalLightsCount();
                for (uint lightIndex = 0; lightIndex < additionalLightsCount; lightIndex++)
                {
                    Light additionalLight = GetAdditionalLight(lightIndex, input.positionWS, (half4)1.0);


                    res += lightCal(N, B, V, additionalLight, albedo, input.shadowCoord, input.fogCoord, metallic, uv);
                }
                float4 emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv) * _Emission;
                return res + emission;
            }
            ENDHLSL
        }
        
        
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        

                Pass
            {
                Name "DepthOnly"
                Tags{"LightMode" = "DepthOnly"}

                ZWrite On
                ColorMask 0

                HLSLPROGRAM
                #pragma exclude_renderers gles gles3 glcore
                #pragma target 4.5

                #pragma vertex DepthOnlyVertex
                #pragma fragment DepthOnlyFragment

                // -------------------------------------
                // Material Keywords
                #pragma shader_feature_local_fragment _ALPHATEST_ON

                //--------------------------------------
                // GPU Instancing
                #pragma multi_compile_instancing
                #pragma multi_compile _ DOTS_INSTANCING_ON

                #include "Packages/com.unity.render-pipelines.universal/Shaders/UnlitInput.hlsl"
                #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
                ENDHLSL
            }

                Pass
            {
                Name "DepthNormalsOnly"
                Tags{"LightMode" = "DepthNormalsOnly"}

                ZWrite On

                HLSLPROGRAM
                #pragma exclude_renderers gles gles3 glcore
                #pragma target 4.5

                #pragma vertex DepthNormalsVertex
                #pragma fragment DepthNormalsFragment

                // -------------------------------------
                // Material Keywords
                #pragma shader_feature_local_fragment _ALPHATEST_ON

                // -------------------------------------
                // Unity defined keywords
                #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT // forward-only variant

                //--------------------------------------
                // GPU Instancing
                #pragma multi_compile_instancing
                #pragma multi_compile _ DOTS_INSTANCING_ON

                #include "Packages/com.unity.render-pipelines.universal/Shaders/UnlitInput.hlsl"
                #include "Packages/com.unity.render-pipelines.universal/Shaders/UnlitDepthNormalsPass.hlsl"
                ENDHLSL
            }

    }
}
