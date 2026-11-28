Shader "Custom/OutlinePostProcessing"
{
	Properties 
	{
	    [HideInInspector]_MainTex ("Base (RGB)", 2D) = "white" {}
		_Delta ("Line Thickness", Range(0.0005, 0.0025)) = 0.001		
		
		
        _NormalThreshold("Normal Threshold", float) = 0.1
        _DepthThreshold("Depth Threshold", float) = 0.1
	}
	SubShader 
	{
		Tags { "RenderType"="Opaque" }
		LOD 200
		
		Pass
		{
            Name "Toon Outline"
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            
            TEXTURE2D(_CameraDepthTexture);
            SAMPLER(sampler_CameraDepthTexture);
            TEXTURE2D(_CameraNormalsTexture);
            SAMPLER(sampler_CameraNormalsTexture);
            

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            float _Delta;            ;
            float _NormalThreshold;
            float _DepthThreshold;
            
            struct Attributes
            {
                float4 positionOS       : POSITION;
                float2 uv               : TEXCOORD0;
            };

            struct Varyings
            {
                float2 uv        : TEXCOORD0;
                float4 vertex : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            
            float SampleDepth(float2 uv)
            {
#if defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED)
                return SAMPLE_TEXTURE2D_ARRAY(_CameraDepthTexture, sampler_CameraDepthTexture, uv, unity_StereoEyeIndex).r;
#else
                return SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, sampler_CameraDepthTexture, uv);
#endif
            }
            
            float sobel (float2 uv) 
            {
                float2 delta = float2(_Delta, _Delta);
                
                float hr = 0;
                float vt = 0;
                
                hr += SampleDepth(uv + float2(-1.0, -1.0) * delta) *  1.0;
                hr += SampleDepth(uv + float2( 1.0, -1.0) * delta) * -1.0;
                hr += SampleDepth(uv + float2(-1.0,  0.0) * delta) *  2.0;
                hr += SampleDepth(uv + float2( 1.0,  0.0) * delta) * -2.0;
                hr += SampleDepth(uv + float2(-1.0,  1.0) * delta) *  1.0;
                hr += SampleDepth(uv + float2( 1.0,  1.0) * delta) * -1.0;
                
                vt += SampleDepth(uv + float2(-1.0, -1.0) * delta) *  1.0;
                vt += SampleDepth(uv + float2( 0.0, -1.0) * delta) *  2.0;
                vt += SampleDepth(uv + float2( 1.0, -1.0) * delta) *  1.0;
                vt += SampleDepth(uv + float2(-1.0,  1.0) * delta) * -1.0;
                vt += SampleDepth(uv + float2( 0.0,  1.0) * delta) * -2.0;
                vt += SampleDepth(uv + float2( 1.0,  1.0) * delta) * -1.0;
                
                
                
                return sqrt(hr * hr + vt * vt);
            }
            float3 SampleNormal(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_CameraNormalsTexture, sampler_CameraNormalsTexture, uv).rgb;
            }
            
            float sobelNormal(float2 uv)
            {
                float2 delta = float2(_Delta, _Delta);
                float3 hr = 0;
                float3 vt = 0;
                hr += SampleNormal(uv + float2(-1.0, -1.0) * delta) * 1.0;
                hr += SampleNormal(uv + float2(1.0, -1.0) * delta) * -1.0;
                hr += SampleNormal(uv + float2(-1.0, 0.0) * delta) * 2.0;
                hr += SampleNormal(uv + float2(1.0, 0.0) * delta) * -2.0;
                hr += SampleNormal(uv + float2(-1.0, 1.0) * delta) * 1.0;
                hr += SampleNormal(uv + float2(1.0, 1.0) * delta) * -1.0;

                vt += SampleNormal(uv + float2(-1.0, -1.0) * delta) * 1.0;
                vt += SampleNormal(uv + float2(0.0, -1.0) * delta) * 2.0;
                vt += SampleNormal(uv + float2(1.0, -1.0) * delta) * 1.0;
                vt += SampleNormal(uv + float2(-1.0, 1.0) * delta) * -1.0;
                vt += SampleNormal(uv + float2(0.0, 1.0) * delta) * -2.0;
                vt += SampleNormal(uv + float2(1.0, 1.0) * delta) * -1.0;

                return sqrt(hr * hr + vt * vt);                
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                output.vertex = vertexInput.positionCS;
                output.uv = input.uv;
                
                return output;
            }
            
            half4 frag (Varyings input) : SV_Target 
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                
                float s_depth = saturate(sobel(input.uv));
                s_depth = s_depth > _DepthThreshold ? s_depth : 0;
                float s_normal = saturate(sobelNormal(input.uv));
                s_normal = s_normal > _NormalThreshold ? s_normal : 0;
                float s = pow(1 - max(s_depth, s_normal),300);

                half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                return col * s;

            }
            
			#pragma vertex vert
			#pragma fragment frag
			
			ENDHLSL
		}
	} 
	FallBack "Diffuse"
}
