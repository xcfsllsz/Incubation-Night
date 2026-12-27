Shader "Incubation/Downpour"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Pixel
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _RingMood;
                float _RainClock;
            CBUFFER_END
            struct Stream { float3 pos : POSITION; float2 uv:TEXCOORD0; float4 seed:COLOR; };
            struct Raster { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 ink:COLOR; };
            Raster Vertex(Stream i)
            {
                Raster o;
                float3 p=i.pos;
                float3 s=i.seed.xyz;
                float t=_RainClock;
                float2 uv=i.uv;
                float3 right=UNITY_MATRIX_V[0].xyz;
                float3 up=UNITY_MATRIX_V[1].xyz;
                float3 worldPos;
                float4 ink;
                if(i.seed.w<.5)
                {
                    // Each strip wraps independently around the observer. Indoors the
                    // entire volume stays outside the window, including lateral gusts.
                    float street=_RingMood.z;
                    float3 span=lerp(float3(29,27,23),float3(36,28,36),street);
                    float3 fall=float3(-1.04*t,-t*(11+s.x*10),.4*t);
                    // Wrap along the facade in local space. Keep the rain fixed
                    // against the buildings as the eye moves past each window.
                    float3 eye=TransformWorldToObject(_WorldSpaceCameraPos.xyz);
                    float3 centre=float3(eye.x,0,16.45);
                    float3 drops=(frac(p+(fall-centre*float3(1,0,0))/span)-.5)*span;
                    worldPos=street>.5 ? (frac(p+fall/span)-.5)*span+_WorldSpaceCameraPos.xyz
                                       : TransformObjectToWorld(drops+centre);
                    float d=distance(worldPos,_WorldSpaceCameraPos);
                    float lengthY=(.073+.253*s.y)*(.53+s.x*.7);
                    float width=max(.003,d*.00072);
                    worldPos+=right*width*uv.x+float3(.057,1,-.024)*uv.y*lengthY;
                    float alpha=(.15+.27*s.z)*saturate((d-.5)*.44)*saturate((26-d)*.096);
                    ink=float4(float3(.57,.82,1.1)*(1-_RingMood.y*.37),alpha);
                }
                else if(i.seed.w<1.5)
                {
                    float age=frac(p.x+t*1.54);
                    float3 jet=float3(-age*3.7,age*(-.76+(p.y-.5)*1.11),age*(.52+(p.z-.5)*1.93));
                    worldPos=TransformObjectToWorld(jet)+(.055+age*.42)*(right*uv.x+up*uv.y);
                    ink=float4(.61,.77,.88,.17*(1-age)*saturate(age*25));
                }
                else if(i.seed.w<2.5)
                {
                    worldPos=TransformObjectToWorld(p)+float3(sin(t*.08+s.z*19)*3,cos(t*.15+s.x*9),0);
                    worldPos+=(right*uv.x+up*uv.y*.53)*(6+12*s.x);
                    float3 col=lerp(float3(.28,.52,.67)*(1-.67*_RingMood.y),float3(1.3,1,.6),_RingMood.x);
                    ink=float4(col,.28);
                }
                else
                {
                    worldPos=TransformObjectToWorld(p)+(right*uv.x+up*uv.y)*s.z;
                    ink=float4(1,.54,.18,.24);
                }
                o.pos=TransformWorldToHClip(worldPos);
                o.uv=uv;
                o.ink=ink;
                return o;
            }
            half4 Pixel(Raster i):SV_Target
            {
                float fade=saturate(1-dot(i.uv,i.uv));
                return half4(i.ink.rgb,fade*fade*i.ink.a);
            }
            ENDHLSL
        }
    }
}
