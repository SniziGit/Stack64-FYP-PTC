Shader "Sprites/SpriteExtrudeLit_URP"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _SideTex("Side Texture", 2D) = "white" {}
        _Depth("Depth", Float) = 1
        _Color("Color", Color) = (1,1,1,1)
        _Metallic("Metallic", Range(0,1)) = 0
        _Smoothness("Smoothness", Range(0,1)) = 0.5
    }

    SubShader
    {
        Tags
        {
            "RenderType"="Transparent"
            "Queue"="Geometry"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector"="True"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        ZWrite On

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma geometry geom_standard
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : NORMAL;
            };

            struct v2g
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : NORMAL;
            };

            struct g2f
            {
                float4 vertex : SV_POSITION;
                float3 uv : TEXCOORD0;
                float3 normal : NORMAL;
                float3 worldPos : TEXCOORD1;
                float4 shadowCoord : TEXCOORD2;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_SideTex);
            SAMPLER(sampler_SideTex);

            float4 _MainTex_ST;
            float4 _SideTex_ST;
            float _Depth;
            float4 _Color;
            float _Metallic;
            float _Smoothness;

            v2g vert(appdata v)
            {
                v2g o;
                o.vertex = v.vertex;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.normal = v.normal;
                return o;
            }

            [maxvertexcount(18)]
            void geom_standard(triangle v2g IN[3], inout TriangleStream<g2f> triStream)
            {
                float3 v0 = IN[0].vertex.xyz;
                float3 v1 = IN[1].vertex.xyz;
                float3 v2 = IN[2].vertex.xyz;

                // Calculate polar coordinates for side texture mapping
                float2 v0td = normalize(float2(IN[0].uv.y - 0.5f, IN[0].uv.x - 0.5f));
                float2 v1td = normalize(float2(IN[1].uv.y - 0.5f, IN[1].uv.x - 0.5f));
                float2 v2td = normalize(float2(IN[2].uv.y - 0.5f, IN[2].uv.x - 0.5f));

                float v0d = atan2(v0td.y, v0td.x);
                float v1d = atan2(v1td.y, v1td.x);
                float v2d = atan2(v2td.y, v2td.x);

                float2 v0dtex0 = float2(v0d * _SideTex_ST.x + _SideTex_ST.z, 0 + _SideTex_ST.w);
                float2 v1dtex0 = float2(v1d * _SideTex_ST.x + _SideTex_ST.z, 0 + _SideTex_ST.w);
                float2 v2dtex0 = float2(v2d * _SideTex_ST.x + _SideTex_ST.z, 0 + _SideTex_ST.w);

                float2 v0dtex1 = float2(v0d * _SideTex_ST.x + _SideTex_ST.z, 1 * _SideTex_ST.y + _SideTex_ST.w);
                float2 v1dtex1 = float2(v1d * _SideTex_ST.x + _SideTex_ST.z, 1 * _SideTex_ST.y + _SideTex_ST.w);
                float2 v2dtex1 = float2(v2d * _SideTex_ST.x + _SideTex_ST.z, 1 * _SideTex_ST.y + _SideTex_ST.w);

                float3 normal = float3(0, 0, 1 * _Depth);
                g2f o;

                // Front face normal (facing camera)
                float3 frontNormal = TransformObjectToWorldNormal(float3(0, 0, -1));
                // Back face normal
                float3 backNormal = TransformObjectToWorldNormal(float3(0, 0, 1));

                // Draw Front Cap
                o.vertex = TransformObjectToHClip(v0);
                o.uv = float3(IN[0].uv, 0);
                o.normal = frontNormal;
                o.worldPos = TransformObjectToWorld(v0);
                o.shadowCoord = TransformWorldToShadowCoord(o.worldPos);
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(v1);
                o.uv = float3(IN[1].uv, 0);
                o.normal = frontNormal;
                o.worldPos = TransformObjectToWorld(v1);
                o.shadowCoord = TransformWorldToShadowCoord(o.worldPos);
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(v2);
                o.uv = float3(IN[2].uv, 0);
                o.normal = frontNormal;
                o.worldPos = TransformObjectToWorld(v2);
                o.shadowCoord = TransformWorldToShadowCoord(o.worldPos);
                triStream.Append(o);
                triStream.RestartStrip();

                // Draw Back Side
                o.vertex = TransformObjectToHClip(v1 + normal);
                o.uv = float3(IN[1].uv, 0);
                o.normal = backNormal;
                o.worldPos = TransformObjectToWorld(v1 + normal);
                o.shadowCoord = TransformWorldToShadowCoord(o.worldPos);
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(v0 + normal);
                o.uv = float3(IN[0].uv, 0);
                o.normal = backNormal;
                o.worldPos = TransformObjectToWorld(v0 + normal);
                o.shadowCoord = TransformWorldToShadowCoord(o.worldPos);
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(v2 + normal);
                o.uv = float3(IN[2].uv, 0);
                o.normal = backNormal;
                o.worldPos = TransformObjectToWorld(v2 + normal);
                o.shadowCoord = TransformWorldToShadowCoord(o.worldPos);
                triStream.Append(o);
                triStream.RestartStrip();

                // Draw Side Quad 1 (v0-v2 edge)
                float3 v02 = v2 - v0;
                float3 sideNormal1 = TransformObjectToWorldNormal(normalize(cross(v02, normal)));

                o.vertex = TransformObjectToHClip(v0);
                o.uv = float3(v0dtex0, 1);
                o.normal = sideNormal1;
                o.worldPos = TransformObjectToWorld(v0);
                o.shadowCoord = TransformWorldToShadowCoord(o.worldPos);
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(v2);
                o.uv = float3(v2dtex0, 1);
                o.normal = sideNormal1;
                o.worldPos = TransformObjectToWorld(v2);
                o.shadowCoord = TransformWorldToShadowCoord(o.worldPos);
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(v0 + normal);
                o.uv = float3(v0dtex1, 1);
                o.normal = sideNormal1;
                o.worldPos = TransformObjectToWorld(v0 + normal);
                o.shadowCoord = TransformWorldToShadowCoord(o.worldPos);
                triStream.Append(o);
                triStream.RestartStrip();

                o.vertex = TransformObjectToHClip(v2 + normal);
                o.uv = float3(v2dtex1, 1);
                o.normal = sideNormal1;
                o.worldPos = TransformObjectToWorld(v2 + normal);
                o.shadowCoord = TransformWorldToShadowCoord(o.worldPos);
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(v0 + normal);
                o.uv = float3(v0dtex1, 1);
                o.normal = sideNormal1;
                o.worldPos = TransformObjectToWorld(v0 + normal);
                o.shadowCoord = TransformWorldToShadowCoord(o.worldPos);
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(v2);
                o.uv = float3(v2dtex0, 1);
                o.normal = sideNormal1;
                o.worldPos = TransformObjectToWorld(v2);
                o.shadowCoord = TransformWorldToShadowCoord(o.worldPos);
                triStream.Append(o);
                triStream.RestartStrip();

                // Draw Side Quad 2 (v1-v0 edge)
                float3 v01 = v0 - v1;
                float3 sideNormal2 = TransformObjectToWorldNormal(normalize(cross(v01, normal)));

                o.vertex = TransformObjectToHClip(v1);
                o.uv = float3(v1dtex0, 1);
                o.normal = sideNormal2;
                o.worldPos = TransformObjectToWorld(v1);
                o.shadowCoord = TransformWorldToShadowCoord(o.worldPos);
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(v0);
                o.uv = float3(v0dtex0, 1);
                o.normal = sideNormal2;
                o.worldPos = TransformObjectToWorld(v0);
                o.shadowCoord = TransformWorldToShadowCoord(o.worldPos);
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(v0 + normal);
                o.uv = float3(v0dtex1, 1);
                o.normal = sideNormal2;
                o.worldPos = TransformObjectToWorld(v0 + normal);
                o.shadowCoord = TransformWorldToShadowCoord(o.worldPos);
                triStream.Append(o);
                triStream.RestartStrip();

                o.vertex = TransformObjectToHClip(v0 + normal);
                o.uv = float3(v0dtex1, 1);
                o.normal = sideNormal2;
                o.worldPos = TransformObjectToWorld(v0 + normal);
                o.shadowCoord = TransformWorldToShadowCoord(o.worldPos);
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(v1 + normal);
                o.uv = float3(v1dtex1, 1);
                o.normal = sideNormal2;
                o.worldPos = TransformObjectToWorld(v1 + normal);
                o.shadowCoord = TransformWorldToShadowCoord(o.worldPos);
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(v1);
                o.uv = float3(v1dtex0, 1);
                o.normal = sideNormal2;
                o.worldPos = TransformObjectToWorld(v1);
                o.shadowCoord = TransformWorldToShadowCoord(o.worldPos);
                triStream.Append(o);
                triStream.RestartStrip();
            }

            float4 SampleSpriteTexture(float3 uv)
            {
                if (uv.z == 0)
                    return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv.xy) * _Color;
                else
                    return SAMPLE_TEXTURE2D(_SideTex, sampler_SideTex, uv.xy) * _Color;
            }

            float4 frag(g2f i) : SV_Target
            {
                float4 albedo = SampleSpriteTexture(i.uv);
                float3 normal = normalize(i.normal);

                // URP Lighting
                Light mainLight = GetMainLight(i.shadowCoord);
                float3 lightDir = normalize(mainLight.direction);
                float NdotL = saturate(dot(normal, lightDir));

                // Sample shadow
                float shadowAttenuation = mainLight.shadowAttenuation;

                float3 diffuse = albedo.rgb * mainLight.color * NdotL * shadowAttenuation;
                float3 ambient = albedo.rgb * 0.3; // Simple ambient

                float3 finalColor = diffuse + ambient;

                return float4(finalColor, albedo.a);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma geometry geom_shadow
            #pragma fragment frag
            #pragma multi_compile_shadowcaster

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2g
            {
                float4 vertex : SV_POSITION;
            };

            struct g2f
            {
                float4 vertex : SV_POSITION;
            };

            float _Depth;

            v2g vert(appdata v)
            {
                v2g o;
                o.vertex = v.vertex;
                return o;
            }

            [maxvertexcount(18)]
            void geom_shadow(triangle v2g IN[3], inout TriangleStream<g2f> triStream)
            {
                float3 v0 = IN[0].vertex.xyz;
                float3 v1 = IN[1].vertex.xyz;
                float3 v2 = IN[2].vertex.xyz;
                float3 normal = float3(0, 0, 1 * _Depth);
                g2f o;

                // Draw Front Cap
                o.vertex = TransformObjectToHClip(ApplyShadowBias(v0, normal, _MainLightPosition));
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(ApplyShadowBias(v1, normal, _MainLightPosition));
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(ApplyShadowBias(v2, normal, _MainLightPosition));
                triStream.Append(o);
                triStream.RestartStrip();

                // Draw Back Side
                o.vertex = TransformObjectToHClip(ApplyShadowBias(v1 + normal, normal, _MainLightPosition));
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(ApplyShadowBias(v0 + normal, normal, _MainLightPosition));
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(ApplyShadowBias(v2 + normal, normal, _MainLightPosition));
                triStream.Append(o);
                triStream.RestartStrip();

                // Draw Side Quads (simplified for shadows)
                o.vertex = TransformObjectToHClip(ApplyShadowBias(v0, normal, _MainLightPosition));
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(ApplyShadowBias(v2, normal, _MainLightPosition));
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(ApplyShadowBias(v0 + normal, normal, _MainLightPosition));
                triStream.Append(o);
                triStream.RestartStrip();

                o.vertex = TransformObjectToHClip(ApplyShadowBias(v2 + normal, normal, _MainLightPosition));
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(ApplyShadowBias(v0 + normal, normal, _MainLightPosition));
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(ApplyShadowBias(v2, normal, _MainLightPosition));
                triStream.Append(o);
                triStream.RestartStrip();

                o.vertex = TransformObjectToHClip(ApplyShadowBias(v1, normal, _MainLightPosition));
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(ApplyShadowBias(v0, normal, _MainLightPosition));
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(ApplyShadowBias(v0 + normal, normal, _MainLightPosition));
                triStream.Append(o);
                triStream.RestartStrip();

                o.vertex = TransformObjectToHClip(ApplyShadowBias(v0 + normal, normal, _MainLightPosition));
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(ApplyShadowBias(v1 + normal, normal, _MainLightPosition));
                triStream.Append(o);

                o.vertex = TransformObjectToHClip(ApplyShadowBias(v1, normal, _MainLightPosition));
                triStream.Append(o);
                triStream.RestartStrip();
            }

            float4 frag(g2f i) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
