Shader "Incubation/Porcelain and twill"
{
    Properties
    {
        [HideInInspector] _BaseColor("Color", Color) = (1,1,1,1)
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _Cutoff("Cutoff", Float) = 0.5
        [HideInInspector] _BaseMap("Base", 2D) = "white" {}
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        Pass
        {
            Name "Portrait"
            Tags {"LightMode"="UniversalForwardOnly"}
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _LIGHT_FALLOFF_QUADRATIC
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Varyings {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 dye : TEXCOORD2;
                float fog : TEXCOORD3;
            };
            Varyings Vert(float4 pos : POSITION, float3 normal : NORMAL, half4 paint : COLOR)
            {
                Varyings o;
                o.positionWS=TransformObjectToWorld(pos.xyz);
                o.positionCS=TransformWorldToHClip(o.positionWS);
                o.normalWS=TransformObjectToWorldNormal(normal);
                o.dye=paint;
                o.fog=ComputeFogFactor(o.positionCS.z);
                return o;
            }
            // The fourth vertex channel identifies skin. Broad soft light at the
            // terminator lets the alarm glow through fingers and along the jaw.
            half3 PortraitLight(Light source, half3 n, half3 v, half4 paint)
            {
                half cosine=dot(n,source.direction);
                half wrap=0.14h+paint.a*0.24h;
                half diffuse=saturate((cosine+wrap)/(1+wrap));
                half scattering=saturate(1-abs(cosine)*2.3h)*paint.a;
                half back=saturate(dot(-v,source.direction)*0.67h+0.33h);
                half rim=pow(1.0h-saturate(dot(n,v)),3.3h) * back;
                half3 energy=source.color*source.distanceAttenuation*(0.13h+0.87h*source.shadowAttenuation);
                half3 pigment=paint.rgb*(diffuse+half3(.16h,.038h,.016h)*scattering);
                return (pigment+rim*(.29h+.34h*paint.rgb))*energy;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 n=normalize(i.normalWS);
                half3 v=GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 indirect=max(half3(0.056,0.085,0.108),SampleSH(n));
                half3 c=i.dye.rgb*indirect;
                c+=PortraitLight(GetMainLight(TransformWorldToShadowCoord(i.positionWS)), n,v,i.dye);
                #if defined(_ADDITIONAL_LIGHTS) || USE_CLUSTER_LIGHT_LOOP
                InputData inputData=(InputData)0;
                inputData.positionWS=i.positionWS;
                inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
                uint count=GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light lamp=GetAdditionalLight(lightIndex,i.positionWS,half4(1,1,1,1));
                    c+=PortraitLight(lamp,n,v,i.dye);
                LIGHT_LOOP_END
                #endif
                // Half-alpha vertices are the child's near-camera hand. A warm
                // bounced fill keeps the cold rim from bleaching the knuckles.
                if(abs(i.dye.a-.5h)<.05h)
                {
                    half3 key=normalize(half3(.33h,.81h,.38h));
                    half sweep=saturate(.48h+.52h*dot(n,key));
                    half3 warmth=i.dye.rgb*half3(1.0h,.78h,.75h)*(.035h+.106h*sweep);
                    half day=saturate((indirect.r-.11h)*3.2h);
                    c=lerp(warmth,c*half3(1.09h,.84h,.74h),.22h+day*.56h);
                }
                return half4(MixFog(c,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
