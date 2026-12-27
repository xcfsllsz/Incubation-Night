Shader "Incubation/Rain slate"
{
    Properties
    {
        _View("View", 2D)="black"{}
        _Indoors("Polished indoor floor",Float)=0
        _WardFinish("Ward vinyl (linear RGB, enabled)",Vector)=(0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Pixel
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_View); SAMPLER(sampler_View);
            CBUFFER_START(UnityPerMaterial)
                float4x4 _MirrorVP;
                float _RainClock;
                float _Indoors;
                float4 _WardFinish;
            CBUFFER_END
            struct Surface { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; float4 mirror : TEXCOORD1; };
            Surface Vertex(float3 pos:POSITION)
            {
                Surface o;
                o.wp=TransformObjectToWorld(pos);
                o.pos=TransformWorldToHClip(o.wp);
                o.mirror=mul(_MirrorVP,float4(o.wp,1));
                return o;
            }
            float2 seed(float2 p)
            {
                float3 k=frac(p.xyx * float3(.1031,.1030,.0973));
                k+=dot(k,k.yzx+33.33);
                return frac((k.xx+k.yz)*k.zy);
            }
            float noise2(float2 p)
            {
                float2 ip=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(seed(ip).x,seed(ip+float2(1,0)).x,f.x),
                            lerp(seed(ip+float2(0,1)).x,seed(ip+1).x,f.x),f.y);
            }
            float3 wave(float2 p,float speed)
            {
                float2 id=floor(p),h=seed(id);
                float2 dp=frac(p)-.5-(h-.5)*.45;
                float age=frac(_RainClock*speed+h.x+h.y);
                float r=length(dp);
                float diff=r-age*.25;
                float slope=sin(159*diff)*saturate(1-abs(diff)*24)*saturate(1-age)*saturate(age*14);
                return float3(dp*slope*7,max(0,slope));
            }
            // Wide, wet stone scatters the rail and shop lights vertically
            // beyond their sharp planar images. Intersect the reflected eye
            // ray with both curved side walls and widen by local surface noise.
            float3 reflectedGlow(float2 arc,float noise,float smoothness)
            {
                float3 eye=_WorldSpaceCameraPos;
                float2 e=float2(84-length(float2(eye.z,84-eye.x)),atan2(eye.z,84-eye.x)*84);
                float2 direction=arc-e;
                float side=sign(direction.x);
                float k=clamp(abs((side*3.12-e.x)/max(.05,abs(direction.x))),1,9);
                float d=e.y+direction.y*k+.24*noise;
                float h=eye.y*(k-1)+noise*.61;
                float spill;
                if(side>0)
                {
                    float shop=min(abs(d-10),abs(d-71));
                    float diffuser=saturate((2.83-shop)*.75);
                    spill=diffuser*(.29*exp2(-abs(h-2.4)*.88)+.11*exp2(-abs(h-.85)*1.8));
                }
                else
                {
                    float lamp=abs(frac((d-1)*.25+.5)-.5)*4;
                    spill=.25*exp2(-abs(h-.27)*2.7)*saturate((.95-lamp)*1.74);
                }
                return float3(1,.43,.09)*spill*(.32+smoothness*.73)*(.67+noise);
            }
            half4 Pixel(Surface i):SV_Target
            {
                float2 p=i.wp.xz;
                float2 arc=float2(84-length(float2(p.y,84-p.x)),atan2(p.y,84-p.x)*84);
                arc=lerp(arc,p,_Indoors);
                float3 v=_WorldSpaceCameraPos.xyz-i.wp;
                float dist=max(.1,length(v));
                v/=dist;
                float grazing=pow(1-saturate(v.y),3);
                float2 cell=arc/float2(1.32,1.9);
                float2 seamDist=abs(frac(cell+.5)-.5);
                float2 aa=max(fwidth(cell)*.7,.0005);
                float2 seamDetail=1-smoothstep(.002-aa,.002+aa,seamDist);
                float seam=max(seamDetail.x,seamDetail.y)*saturate(1-dist*.032);
                float rainfall=noise2(p*.97)+.28*noise2(p*3.5);
                float puddle=smoothstep(.37,.8,rainfall);
                float3 ripple=(wave(p*1.11,.87)+wave(p*1.62+16,.96))*saturate(1-dist*.052);
                ripple*=1-_Indoors;
                float grit=noise2(p*65);
                float2 drift=float2(grit-.5,noise2(float2(p.x*8,p.y*33)+_RainClock*.63)-.5);
                float2 uv=i.mirror.xy/max(i.mirror.w,.001)*.5+.5;
                float2 distortion=drift*float2(.004,.019)*lerp(1,.27,puddle)
                                 +ripple.xy*.024+seam*.004;
                float2 tap=uv+distortion*(1-.87*_Indoors);
                float3 r=SAMPLE_TEXTURE2D(_View,sampler_View,tap).rgb;
                r+=SAMPLE_TEXTURE2D(_View,sampler_View,tap+float2(.0007,.004)).rgb*.43;
                r+=SAMPLE_TEXTURE2D(_View,sampler_View,tap-float2(.0007,.004)).rgb*.43;
                r*=.538;
                float wet=.21+.35*puddle+.31*grazing;
                wet=lerp(wet,.18+.35*grazing,_Indoors);
                float3 baseColour=float3(.068,.125,.181)*(.49+.23*seed(floor(cell)).x+.29*rainfall+.17*grit);
                float3 c=lerp(baseColour,r,wet)+float3(.008,.017,.029);
                // Satin sheet flooring in the ward. Keep the curved outdoor
                // path, the transport level and the archive on their own finish.
                if(_WardFinish.w>.5)
                {
                    float edge=smoothstep(1.5,2.28,abs(p.x))*(1-smoothstep(2.4,3.6,abs(p.x)));
                    float mottling=.94+.055*grit+.05*noise2(p*4);
                    float3 vinyl=_WardFinish.rgb*mottling*(1-.27*edge);
                    float3 reflection=r/(1+.65*r);
                    c=lerp(vinyl,reflection,.075+.16*grazing);
                    seam*=.105;
                }
                if(_Indoors<.5)
                {
                    c*=.58+.14*grit+.14*puddle;
                    c+=reflectedGlow(arc,drift.y,puddle)*saturate(1-dist*.029);
                    c+=seam*float3(.035,.064,.092);
                }
                float stripe=1-smoothstep(.087,.094+fwidth(arc.x),abs(arc.x-.42));
                stripe+=.66*(1-smoothstep(.016,.025+fwidth(arc.x),abs(arc.x+3.17)));
                float arrow=abs(arc.x-.42);
                float chevron=abs(frac((arc.y+3+arrow*.8)/12)-.5);
                stripe+=step(arrow,.55)*step(chevron,.005);
                stripe*=1-_Indoors;
                c=lerp(c,lerp(float3(.93,.56,.11),r,.12+.24*grazing),saturate(stripe)*(.81+.15*grit));
                c*=1-seam*.74;
                c+=ripple.z*float3(.30,.53,.73)*(.39+puddle);
                c=lerp(c,unity_FogColor.rgb,saturate(1-exp2(-max(0,dist-5)*.015)));
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
