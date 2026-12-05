Shader "LightEscape/HiddenNumberBlock"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.3, 0.3, 0.3, 1)
        _Ambient ("Base Brightness", Range(0, 1)) = 0.15
        _Kd ("Diffuse Kd", Range(0, 2)) = 0.3

        _BackgroundKs ("Background Ks", Range(0, 5)) = 0
        _TextKs ("Text Ks", Range(0, 5)) = 3
        _Shininess ("Shininess", Range(1, 128)) = 16

        _MaskTex ("Number Mask", 2D) = "black" {}

        _NumberCenter ("Number Center XY", Vector) = (0.3, 0.65, 0, 0)
        _NumberSize ("Number Area Size", Range(0.02, 1)) = 0.2
        _NumberRotation ("Number Rotation", Range(-180, 180)) = 20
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
            Name "HiddenNumberBlockForward"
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
                float3 positionOS : TEXCOORD2;
                float frontFace : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_MaskTex);
            SAMPLER(sampler_MaskTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _NumberCenter;

                float _Ambient;
                float _Kd;
                float _BackgroundKs;
                float _TextKs;
                float _Shininess;

                float _NumberSize;
                float _NumberRotation;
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

                OUT.positionOS = IN.positionOS.xyz;

                // Only the local -Z face of Unity's default Cube.
                OUT.frontFace =
                    IN.normalOS.x > 0.5 ? 1.0 : 0.0;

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

                // Unity's default Cube spans -0.5 to +0.5.
                // Convert its front-face position to 0..1 coordinates.
                float2 faceUV = float2(IN.positionOS.z, IN.positionOS.y) + 0.5;

                // Position and size of the hidden number area.
                float2 offset =
                    (faceUV - _NumberCenter.xy)
                    / max(_NumberSize, 0.001);

                // Inverse rotation for sampling the rotated mask.
                float angle = radians(_NumberRotation);
                float s = sin(angle);
                float c = cos(angle);

                float2 maskUV = float2(
                    c * offset.x + s * offset.y,
                    -s * offset.x + c * offset.y
                ) + 0.5;

                float inside =
                    step(0.0, maskUV.x)
                    * step(maskUV.x, 1.0)
                    * step(0.0, maskUV.y)
                    * step(maskUV.y, 1.0);

                float mask = SAMPLE_TEXTURE2D(
                    _MaskTex,
                    sampler_MaskTex,
                    maskUV
                ).r;

                // No repeated digits on the other five faces.
                mask *= inside * step(0.5, IN.frontFace);

                float3 toLight =
                    _PuzzleLightPosition.xyz - IN.positionWS;

                float distanceToLight = length(toLight);

                float3 L =
                    toLight / max(distanceToLight, 0.0001);

                float3 N = normalize(IN.normalWS);

                float3 V = SafeNormalize(
                    GetCameraPositionWS() - IN.positionWS
                );

                float cosAngle = dot(
                    normalize(_PuzzleLightDirection.xyz), -L
                );

                float cosInner = _PuzzleLightSettings.z;
                float cosOuter = _PuzzleLightSettings.w;

                float cone = saturate(
                    (cosAngle - cosOuter)
                    / max(cosInner - cosOuter, 0.0001)
                );

                cone = cone * cone * (3.0 - 2.0 * cone);

                float rangeFade =
                    saturate(1.0 - distanceToLight / range);

                float attenuation =
                    rangeFade * rangeFade
                    / (1.0 + distanceToLight * distanceToLight);

                float diffuse = saturate(dot(N, L));

                float3 R = reflect(-L, N);

                float specular = pow(
                    saturate(dot(R, V)),
                    _Shininess
                );

                specular *= step(0.0001, diffuse);

                float ks = lerp(
                    _BackgroundKs, _TextKs, mask
                );

                float visibility = 0.15 + 0.85 * specular;

                float3 reflection =
                    _Kd * baseColor * diffuse
                    + ks * visibility;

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