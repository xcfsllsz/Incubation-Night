Shader "Incubation/Contact"
{
    // Analytic ground and tabletop contact, independent of which Unlit
    // shader variants are retained in a standalone build.
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float3 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 p:TEXCOORD0; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS=TransformObjectToHClip(v.positionOS);
                o.p=v.uv*2.0-1.0;
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                half f=saturate(1.0-dot(i.p,i.p));
                return half4(0.001,0.0025,0.004,0.74*f*f*f);
            }
            ENDHLSL
        }
    }
}
