Shader "Incubation/Terraces"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Pixel
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _RingMood;
            CBUFFER_END
            struct Stream { float3 pos : POSITION; float3 normal : NORMAL; float4 paint : COLOR; };
            struct Surface
            {
                float4 pos : SV_POSITION;
                float3 wp : TEXCOORD0;
                float3 n : TEXCOORD1;
                float4 paint : TEXCOORD2;
            };
            Surface Vertex(Stream v)
            {
                Surface o;
                o.wp = TransformObjectToWorld(v.pos);
                o.pos = TransformWorldToHClip(o.wp);
                o.n = TransformObjectToWorldNormal(v.normal);
                o.paint = float4(SRGBToLinear(v.paint.rgb), v.paint.a);
                return o;
            }
            float hash31(float3 p)
            {
                p=frac(p*.1031);
                p+=dot(p,p.yzx+19.19);
                return frac((p.x+p.y)*p.z);
            }
            half4 Pixel(Surface i) : SV_Target
            {
                float3 n=normalize(i.n), view=_WorldSpaceCameraPos.xyz-i.wp;
                float dist=max(.01,length(view));
                view/=dist;
                float sun=_RingMood.x, night=_RingMood.y, street=_RingMood.z;
                float3 key=normalize(lerp(float3(-.48,.85,.34),float3(.68,.36,.52),sun));
                float diffuse=.22+.86*saturate(.26+.74*dot(key,n))+.24*n.y;
                float3 tint=lerp(float3(.65,.87,1.17),float3(2.45,1.72,1.17),sun);
                float3 albedo=i.paint.rgb;
                float3 c=albedo * tint * max(.29,diffuse) * (1-.52*night+.235*street);
                float edge=pow(saturate(1-abs(dot(n,view))),4.0);
                float3 sheen=lerp(float3(.12,.24,.32),float3(.81,.63,.36),sun);
                c+=sheen*(.24*edge+.46*pow(saturate(dot(reflect(-view,n),key)),24))*(1-.62*night);
                // Luminaires are built into the mesh. Alpha stores lamp output.
                c+=albedo*i.paint.w*5.5*(1-.47*sun);
                if(street>.5 && dist<45)
                {
                    float arc=atan2(i.wp.z,84-i.wp.x)*84;
                    float side=84-length(float2(i.wp.z,84-i.wp.x));
                    float windowDist=min(abs(arc-10),abs(arc-71));
                    float3 d=float3(max(0,windowDist-1.55),i.wp.y-2.06,side-4.25);
                    float warm=1.58/(1.12+dot(d,d)*1.45);
                    float3 lamp=float3(frac(arc/4)*4-2,i.wp.y-.59,side+3.63);
                    warm+=.73/(.31+dot(lamp,lamp)*1.7);
                    c+=float3(1,.51,.24)*warm*(albedo+.011);
                    c+=float3(.26,.34,.45)*albedo;
                    c*=1+.055*(hash31(floor(i.wp*182))-.5);
                }
                float3 fog=lerp(float3(.19,.414,.65),float3(1.32,1.02,.61),sun)*(1-.75*night+.105*street);
                fog=lerp(fog,unity_FogColor.rgb,.29);
                float farWall=smoothstep(11,73,dist);
                float bank=sin(i.wp.x*.36+i.wp.y*.128)+sin(i.wp.z*.48-i.wp.y*.15);
                fog*=1+.042*bank*farWall;
                // Blue light scattered beneath the elevated railway.
                float mist=exp2(-abs(i.wp.y+2)*.13);
                fog+=float3(.065,.151,.219)*mist*street;
                float heightHaze=saturate((-i.wp.y-4)*.028);
                float haze=1-exp2(-max(0,dist-3)*lerp(.023,.027,street)-heightHaze*heightHaze*2);
                haze=saturate(haze*(1-.41*i.paint.w));
                c=lerp(c,fog,haze);
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
