Shader "LostPassenger/ComicToon"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _MainTex ("Main Texture", 2D) = "white" {}
        _ShadowTint ("Shadow Tint", Color) = (0.28, 0.25, 0.42, 1)
        _RimColor ("Rim Color", Color) = (1, 0.92, 0.65, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3.2
        _RimIntensity ("Rim Intensity", Range(0, 1.5)) = 0.35
        _EmissionColor ("Emission Color", Color) = (0,0,0,0)
        _OutlineColor ("Outline Color", Color) = (0.11, 0.14, 0.19, 1)
        _OutlineWidth ("Outline Width", Range(0, 0.08)) = 0.022
        _UseOutline ("Use Outline (1=on)", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Name "ToonForward"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _MainTex_ST;
                half4 _ShadowTint;
                half4 _RimColor;
                half _RimPower;
                half _RimIntensity;
                half4 _EmissionColor;
                half4 _OutlineColor;
                half _OutlineWidth;
                half _UseOutline;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogCoord : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs posInputs = GetVertexPositionInputs(v.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(v.normalOS);
                o.positionCS = posInputs.positionCS;
                o.positionWS = posInputs.positionWS;
                o.normalWS = normInputs.normalWS;
                o.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 N = normalize(i.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(i.positionWS));

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float NdotL = dot(N, mainLight.direction) * mainLight.shadowAttenuation;

                // Crisp 3-band comic cel-shading ramp!
                half band;
                if (NdotL > 0.45) band = 1.05;
                else if (NdotL > 0.06) band = 0.78;
                else band = 0.42;

                half3 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb;
                half3 litColor = (_BaseColor.rgb * texColor) * lerp(_ShadowTint.rgb, mainLight.color, band);

                // Warm specular pop on bright surfaces
                float3 H = normalize(mainLight.direction + V);
                float spec = step(0.92, dot(N, H) * mainLight.shadowAttenuation);
                litColor += mainLight.color * spec * 0.22;

                // Crisp silhouette rim light so Peter & enemies POP off the ground!
                float fresnel = pow(1.0 - saturate(dot(N, V)), _RimPower);
                float rimMask = smoothstep(0.45, 0.55, fresnel);
                litColor += _RimColor.rgb * rimMask * _RimIntensity;

                // Emission (glowing eyes, gold coins, lanterns)
                litColor += _EmissionColor.rgb;

                litColor = MixFog(litColor, i.fogCoord);
                return half4(litColor, 1.0);
            }
            ENDHLSL
        }

        // Inverted-hull inked comic outline pass!
        Pass
        {
            Name "ComicOutline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vertOutline
            #pragma fragment fragOutline
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _MainTex_ST;
                half4 _ShadowTint;
                half4 _RimColor;
                half _RimPower;
                half _RimIntensity;
                half4 _EmissionColor;
                half4 _OutlineColor;
                half _OutlineWidth;
                half _UseOutline;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float fogCoord : TEXCOORD0;
            };

            Varyings vertOutline(Attributes v)
            {
                Varyings o;
                float3 n = normalize(v.normalOS);
                float3 pos = v.positionOS.xyz + n * (_OutlineWidth * _UseOutline);
                VertexPositionInputs posInputs = GetVertexPositionInputs(pos);
                o.positionCS = posInputs.positionCS;
                o.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return o;
            }

            half4 fragOutline(Varyings i) : SV_Target
            {
                clip(_UseOutline - 0.5);
                half3 col = MixFog(_OutlineColor.rgb, i.fogCoord);
                return half4(col, 1.0);
            }
            ENDHLSL
        }

        // ShadowCaster so characters & pyramids still cast crisp shadows!
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vertShadow(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                return o;
            }

            half4 fragShadow(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
