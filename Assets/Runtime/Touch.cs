using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
public partial class RainGame {
    sealed class Focus {
        public V at;
        public string id,verb;
        public float reach,seconds;
    }
    readonly List<Focus> targets=new();
    Focus chosen;
    string used;
    V Loc(string id)=>inTransit?room.transit.P(id):inWard?W.P(id):id switch{
        "dispenser"=>Ring.Point(10,2.6f)+Up*1.11f,
        "dispenserFar"=>Ring.Point(71,2.6f)+Up*1.11f,
        "gate"=>Ring.Point(97.35f)+Up*1.25f,
        "guardian"=>she.Face.position,
        "supply"=>H.P("parcel"),
        "entry"=>H.P(id)+V.forward*.22f,
        "closet"=>H.P(id)+V.forward*.52f,
        "history" or "caseA" or "caseB" or "verify"=>room.vault.P(id),
        _=>H.P(id)
    };
    Focus Spot(string id,string verb,float seconds=0,float reach=2.12f)=>new Focus{id=id,at=Loc(id),verb=verb,seconds=seconds,reach=reach};
    IEnumerator Go(string id,string description,string verb,float seconds=0,float reach=2.12f)=>Seek(description,Spot(id,verb,seconds,reach));
    IEnumerator Seek(string description,params Focus[] options){
        task=description;targets.Clear();targets.AddRange(options);used="";chosen=null;fill=0;prompt="";
        Free(true);ResetRoute();LogCheck("SEEK "+options[0].id);
        while(used==""){
            yield return null;
            if(paused)continue;
            Scan();
            if(timeLeft>0){timeLeft-=Time.deltaTime;if(timeLeft<=0){timeLeft=0;used="timeout";}}
        }
        LogCheck("USE "+used);Free(false);testVelocity=V.zero;
        // Keep footsteps and the current sentence going while the reader
        // clears the door. Don't leave the swipe target active a second time.
        if(used=="gate"){
            Sfx("slide");Free(true);
            Notice("已通过入院门禁",2);
        }
    }
    bool Visible(Focus f){
        V ray=f.at-lens.position;
        if(ray.magnitude>f.reach)return false;
        if(Physics.Raycast(lens.position,ray,out var hit,ray.magnitude,~0,QueryTriggerInteraction.Ignore)&&hit.collider!=motor){
            var s=hit.collider.bounds.size; float depth=ray.magnitude-hit.distance;
            if(s.y>=2.1f&&Min(s.x,s.z)<.49f&&Max(s.x,s.z)>.89f)return depth<.059f;
            return depth<=.49f||(s.y<3&&Max(s.x,s.z)<3.8f&&(hit.collider.ClosestPoint(f.at)-f.at).sqrMagnitude<.009f);
        }
        return true;
    }
    void Scan(){
        Focus best=null;float max=.926f;
        foreach(var f in targets){
            V path=f.at-lens.position;float d=V.Dot(lens.forward,path.normalized);
            if(d>max&&Visible(f)){max=d;best=f;}
        }
        if(best!=chosen)fill=0;
        chosen=best;
        prompt=best==null?"":(best.seconds>0?"按住  E   ":"E   ")+best.verb;
        if(best==null)return;
        if(walkingThought)prompt+="（略过心声）";
        bool scripted=autoTest&&TestUse(best);
        if(best.seconds>0)fill=(holding||scripted)?Clamp01(fill+Time.deltaTime/best.seconds):0;
        if(best.seconds>0?fill>=1:press||scripted){used=best.id;fill=0;Sfx("button",.22f);}
    }
    IEnumerator Look(string what,float hold,float limit=45){
        task=what;float t=0;
        while(t<hold){
            yield return null;if(paused)continue;
            float angle=V.Angle(lens.forward,she.Face.position-lens.position);
            if(autoTest)lens.LookAt(she.Face);
            if(angle<=limit)t+=Time.deltaTime;else t=Max(0,t-Time.deltaTime*.65f);
            if(!autoTest&&mouse!=null) {
                lookX=Clamp(lookX+mouse.delta.ReadValue().x*sensitivity,-34,34);
                lookY=Clamp(lookY-mouse.delta.ReadValue().y*sensitivity,-19,40);
                lens.rotation=Quaternion.Euler(lookY,180+lookX,0);
            }
            fill=t/hold;
        }
        task="";fill=0;
    }
    IEnumerator Slide(Transform t,V a,V b,float seconds,float lift=0){
        for(float f=0;f<seconds;f+=Time.deltaTime){float q=SmoothStep(0,1,f/seconds);t.position=V.Lerp(a,b,q)+Up*(Sin(PI*q)*lift);yield return null;}
        t.position=b;
    }
    IEnumerator FocusOn(V p,float fov=37){
        yield return Dolly(lens.position,p,fov,.56f);
    }
    IEnumerator Back(){
        yield return Dolly(body.position+Up*eyes,body.position+Up*eyes+Quaternion.Euler(pitch,yaw,0)*V.forward,zoom,.45f);
    }
    void Arm(float x,float y,float z,float roll=0,float scl=1){
        if(!hand)hand=Guardian.ChildHand(lens);
        hand.gameObject.SetActive(true);
        hand.localScale=V.one*scl;hand.localPosition=v(x,y,z);hand.localRotation=Quaternion.Euler(13,0,roll);
    }
    void Release(){if(hand)hand.gameObject.SetActive(false);}
}

