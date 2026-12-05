Shader "LightEscape/PuzzleFlashlight"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.65, 0.65, 0.65, 1)
        _Ambient ("Base Brightness", Range(0, 1)) = 0.15
        _Kd ("Diffuse Kd", Range(0, 2)) = 1
        _Ks ("Specular Ks", Range(0, 2)) = 0.5
        _Shininess ("Shininess", Range(1, 128)) = 32
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "PuzzleForward"
            Tags { "LightMode" = "UniversalForwardOnly" }

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Ambient;
                float _Kd;
                float _Ks;
                float _Shininess;
            CBUFFER_END

            float4 _PuzzleLightPosition;
            float4 _PuzzleLightDirection;
            float4 _PuzzleLightColor;
            float4 _PuzzleLightSettings;

            Varyings vert(Attributes IN)
            {
                Varyings OUT = (Varyings)0;

                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                OUT.positionCS =
                    TransformObjectToHClip(IN.positionOS.xyz);

                OUT.positionWS =
                    TransformObjectToWorld(IN.positionOS.xyz);

                OUT.normalWS =
                    TransformObjectToWorldNormal(IN.normalOS);

                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float3 baseColor = _BaseColor.rgb;
                float3 result = baseColor * _Ambient;

                float intensity = _PuzzleLightSettings.x;
                float range = _PuzzleLightSettings.y;

                if (intensity <= 0.0 || range <= 0.0)
                    return half4(result, 1.0);

                // Surface -> light
                float3 toLight =
                    _PuzzleLightPosition.xyz - IN.positionWS;

                float distanceToLight = length(toLight);
                float3 L = toLight / max(distanceToLight, 0.0001);

                float3 N = normalize(IN.normalWS);
                float3 V = SafeNormalize(
                    GetCameraPositionWS() - IN.positionWS
                );

                // Compare the spotlight axis with light -> surface.
                float cosAngle = dot(
                    normalize(_PuzzleLightDirection.xyz), -L
                );

                float cosInner = _PuzzleLightSettings.z;
                float cosOuter = _PuzzleLightSettings.w;

                float cone = saturate(
                    (cosAngle - cosOuter) /
                    max(cosInner - cosOuter, 0.0001)
                );

                cone = cone * cone * (3.0 - 2.0 * cone);

                // Smooth range cutoff and distance attenuation.
                float rangeFade =
                    saturate(1.0 - distanceToLight / range);

                float attenuation =
                    rangeFade * rangeFade /
                    (1.0 + distanceToLight * distanceToLight);

                float diffuse = saturate(dot(N, L));

                float3 R = reflect(-L, N);
                float specular = pow(
                    saturate(dot(R, V)), _Shininess
                );

                // No specular reflection on the unlit back face.
                specular *= step(0.0001, diffuse);

                float3 reflection =
                    _Kd * baseColor * diffuse
                    + _Ks * specular;

                result +=
                    _PuzzleLightColor.rgb
                    * intensity
                    * cone
                    * attenuation
                    * reflection;

                return half4(result, 1.0);
            }

            ENDHLSL
        }
    }
}