// Cel-shaded look for the characters: two-tone light and shade, a soft rim light, an optional
// hair highlight, and an inverted-hull outline whose width stays constant on screen.
Shader "SeatSeven/Toon"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _ShadeColor ("Shade Color", Color) = (0.78, 0.7, 0.82, 1)
        _ShadeStep ("Shade Step", Range(-1, 1)) = 0.05
        _ShadeSoft ("Shade Softness", Range(0.001, 0.5)) = 0.05
        _RimColor ("Rim Color (alpha = strength)", Color) = (1, 0.96, 0.9, 0.35)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3.5
        _HighlightColor ("Highlight Color (alpha = strength)", Color) = (1, 1, 1, 0)
        _HighlightSize ("Highlight Size", Range(0, 0.5)) = 0.08
        _OutlineColor ("Outline Color", Color) = (0.2, 0.13, 0.17, 1)
        _OutlineWidth ("Outline Width", Range(0, 0.02)) = 0.0035
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
        _SurfaceKind ("Cloth / Face / Hair", Float) = 0
        _TipColor ("Hair Tip Color", Color) = (1, 1, 1, 1)
        _TipBlend ("Hair Gradient", Range(0, 1)) = 0
        _RingY ("Hair Highlight Height", Float) = 0.06
        _RingWidth ("Hair Highlight Width", Float) = 0.025
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _ShadeColor;
            half _ShadeStep;
            half _ShadeSoft;
            half4 _RimColor;
            half _RimPower;
            half4 _HighlightColor;
            half _HighlightSize;
            half4 _OutlineColor;
            float _OutlineWidth;
            half _Cutoff;
            half _SurfaceKind;
            half4 _TipColor;
            half _TipBlend;
            half _RingY;
            half _RingWidth;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardToon"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half fog : TEXCOORD3;
                float3 positionOS : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fog = ComputeFogFactor(position.positionCS.z);
                output.positionOS = input.positionOS.xyz;
                return output;
            }

            half Band(half x)
            {
                return smoothstep(_ShadeStep - _ShadeSoft, _ShadeStep + _ShadeSoft, x);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                half isFace = step(0.5h, _SurfaceKind) * (1.0h - step(1.5h, _SurfaceKind));
                half isHair = step(1.5h, _SurfaceKind);
                half tip = smoothstep(0.45h, 0.95h, input.uv.y) * _TipBlend * isHair;
                albedo.rgb = lerp(albedo.rgb, _TipColor.rgb, tip * 0.7h);
                half3 normal = normalize(input.normalWS);
                half3 viewDir = SafeNormalize(GetWorldSpaceViewDir(input.positionWS));

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half shadow = smoothstep(0.35h, 0.65h, mainLight.shadowAttenuation);
                half lit = Band(dot(normal, mainLight.direction)) * shadow;
                // Keep painted eyes readable as the face turns; avoid hard sphere-shaped nose shadows.
                lit = lerp(lit, 0.85h + 0.15h * lit, isFace);
                half3 lightColor = mainLight.color;
                half3 ambient = max(unity_AmbientSky.rgb, half3(0.0h, 0.0h, 0.0h));

                // Two tones: full colour in the light, the shade colour in shadow, both topped up by the ambient light.
                half3 direct = lightColor * lerp(_ShadeColor.rgb, half3(1.0h, 1.0h, 1.0h), lit);
                half3 color = albedo.rgb * min(direct * 0.82h + ambient * 0.4h + 0.08h, half3(1.22h, 1.22h, 1.22h));

                // A crisp highlight band, used on hair.
                half3 halfDir = SafeNormalize(mainLight.direction + viewDir);
                half spec = smoothstep(1.0h - _HighlightSize - 0.015h, 1.0h - _HighlightSize, dot(normal, halfDir)) * lit;
                color += _HighlightColor.rgb * _HighlightColor.a * spec * lightColor;
                half ring = 1.0h - smoothstep(_RingWidth * 0.4h, max(_RingWidth, 0.001h),
                    abs(input.positionOS.y - _RingY + input.positionOS.x * input.positionOS.x * 1.8h));
                color += _HighlightColor.rgb * ring * isHair * 0.13h * saturate(normal.z * 0.7h + 0.3h);

                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light light = GetAdditionalLight(lightIndex, input.positionWS);
                    half band = Band(dot(normal, light.direction));
                    color += albedo.rgb * light.color * light.distanceAttenuation * lerp(0.25h, 0.65h, band) * 0.32h;
                LIGHT_LOOP_END
                #endif

                half rim = pow(1.0h - saturate(dot(normal, viewDir)), _RimPower);
                color += _RimColor.rgb * _RimColor.a * rim * (0.35h + 0.65h * lit);

                color = MixFog(color, input.fog);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SeatSevenOutline" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex VertOutline
            #pragma fragment FragOutline
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half fog : TEXCOORD0;
            };

            Varyings VertOutline(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                float4 position = TransformObjectToHClip(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float2 normalCS = mul((float3x3)GetWorldToHClipMatrix(), normalWS).xy;
                float2 offset = normalCS / max(length(normalCS), 1e-4) * _OutlineWidth * position.w;
                offset.x *= _ScreenParams.y / _ScreenParams.x;
                position.xy += offset;
                // A zero width means no outline: push the shell outside the screen.
                if (_OutlineWidth <= 0.0) position = float4(2.0, 2.0, 2.0, 1.0);
                output.positionCS = position;
                output.fog = ComputeFogFactor(position.z);
                return output;
            }

            half4 FragOutline(Varyings input) : SV_Target
            {
                return half4(MixFog(_OutlineColor.rgb, input.fog), 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
