using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class RainGame {
    // The three stations follow the positions of the supply carts in Transit.
    // The ceiling light beyond the last cart is a turn into a blind freight door.
    enum Flight { None, WardRun, Relay, Through, Screen, Sprint, Lost }
    Flight flight;
    sealed class Sentinel {
        public Transform feet;
        public Light lamp;
        public AudioSource servo;
        public LineRenderer ray;
        public readonly LineRenderer[] strips=new LineRenderer[6];
        public readonly V[] trace=new V[41];
        public float x,z;
        public V Eye => feet.TransformPoint(new V(0,1.58f,.41f));
    }
    Sentinel lead;
    Sentinel[] watchers;
    Material scanPaint;
    float gap,lockOn,beamLeft,alarmHeat;
    bool detecting,concealed,inLane;
    int scanRetries,runRetries;

    void ResetPursuit(){
        if(flight!=Flight.None){
            chasing=false;StopPressure();testVelocity=V.zero;
        }
        if(scanPaint)Destroy(scanPaint);
        scanPaint=null;lead=null;watchers=null;
        gap=lockOn=beamLeft=alarmHeat=0;
        scanRetries=runRetries=0;
        concealed=inLane=detecting=false;
        flight=Flight.None;
    }
    LineRenderer Laser(Transform mount,int count,float width){
        var lr=Node<LineRenderer>("红外定位",mount);
        lr.useWorldSpace=true;lr.sharedMaterial=scanPaint;
        lr.positionCount=count;lr.alignment=LineAlignment.View;
        lr.startWidth=lr.endWidth=width;
        lr.shadowCastingMode=ShadowCastingMode.Off;lr.receiveShadows=false;
        lr.enabled=false;return lr;
    }
    Sentinel BuildUnit(float x,float z,bool scanner){
        var a=new Sentinel{x=x,z=z,feet=Transit.Robot(inWard?room.transform:room.transit.transform)};
        a.feet.SetPositionAndRotation(v(x,0,z),Q.Euler(0,scanner?180:0,0));
        var l=a.lamp=Node<Light>("收容组探照灯",a.feet);
        l.type=LightType.Spot;l.shadows=scanner?LightShadows.Hard:LightShadows.None;
        l.shadowBias=.03f;l.shadowNormalBias=.12f;
        l.color=Hex("FF3220");l.range=scanner?10:7.8f;
        l.spotAngle=scanner?108:52;l.innerSpotAngle=scanner?61:29;
        l.transform.localPosition=v(0,1.55f,.44f);
        l.transform.localRotation=Q.Euler(17,0,0);l.intensity=scanner?0:9;
        var servo=a.servo=Node<AudioSource>("静压驱动",a.feet);
        servo.clip=sounds["hum"];servo.loop=true;
        servo.spatialBlend=.88f;servo.rolloffMode=AudioRolloffMode.Linear;
        servo.maxDistance=inWard?23:9;servo.minDistance=.9f;servo.dopplerLevel=.24f;
        servo.volume=scanner?.14f:.33f;servo.pitch=scanner?.8f:.67f;
        servo.Play();
        if(scanner){
            a.ray=Laser(a.feet,2,.009f);
            for(int i=0;i<a.strips.Length;i++)a.strips[i]=Laser(a.feet,2,.023f);
        }
        return a;
    }
    static V LimitRay(V origin,V destination){
        V ray=destination-origin;
        if(Physics.Raycast(origin,ray,out var hit,ray.magnitude,~0,QueryTriggerInteraction.Ignore))
            return hit.point - ray.normalized*.025f;
        return destination;
    }
    // The swept stripe bends around the cart instead of drawing on the floor
    // under it. The independent eye-to-eye ray is the actual detection test.
    void MoveScanner(Sentinel a,float seconds,bool lit){
        float sweep=Sin(seconds*2.72f+a.z*.43f);
        float side=Sign(a.x);
        float x=a.x+.35f*Sin(seconds*1.13f+a.z);
        V at=v(x,0,a.z);
        a.feet.SetPositionAndRotation(at,Q.Euler(0,180+side*23+sweep*11,0));
        a.ray.enabled=lit;
        foreach(var strip in a.strips)strip.enabled=false;
        a.servo.pitch=lit?1.23f+.17f*sweep:.72f;
        a.lamp.intensity=lit?(reduced?6:12):0;
        if(!lit)return;
        var o=a.Eye;
        float front=a.z-3.3f+1.8f*sweep;
        for(int j=0;j<a.trace.Length;j++){
            V p=v(Lerp(-4.44f,4.44f,j/(a.trace.Length-1f)),.034f,front);
            a.trace[j]=LimitRay(o,p);
        }
        // At an occlusion edge never connect the lit cart to the distant
        // floor. Such a segment would float through the shadow used as cover.
        int start=0,count=0;
        for(int j=1;j<=a.trace.Length;j++){
            if(j<a.trace.Length&&(a.trace[j]-a.trace[j-1]).sqrMagnitude<.23f)continue;
            if(j-start>1&&count<a.strips.Length){
                var strip=a.strips[count++];
                strip.positionCount=j-start;
                for(int i=start;i<j;i++)strip.SetPosition(i-start,a.trace[i]);
                strip.enabled=true;
            }
            start=j;
        }
        a.ray.SetPosition(0,o);
        a.ray.SetPosition(1,LimitRay(o,v(sweep*3.96f,.037f,front)));
    }
    void SenseLane(float seconds,bool lit){
        inLane=false;concealed=false;
        bool exposed=false;
        foreach(var a in watchers){
            MoveScanner(a,seconds,lit);
            float distance=a.z-body.position.z;
            if(distance<.18f||distance>5.65f)continue;
            inLane=true;
            V toMe=lens.position-a.Eye;
            if(!Physics.Raycast(a.Eye,toMe,out var obstruction,toMe.magnitude,~0,
                    QueryTriggerInteraction.Ignore)||obstruction.collider==motor)
                exposed=true;
        }
        concealed=inLane&&!exposed;
    }
    void PursuitHud(){
        if(flight==Flight.None)return;
        if(alarmHeat>0)Fill("B61910",alarmHeat*(reduced?.08f:.19f));
        bool screen=flight==Flight.Screen;
        if(flight==Flight.Lost){
            Box(new Rect(576,337,448,78),"18090A",.93f);
            Txt(new Rect(576,337,448,78),inWard?"0712　已被收容":"0712　已被定位",29,Red,Mid,true);
            return;
        }
        bool urgent=screen?detecting&&!concealed&&inLane:gap<4;
        string tint=urgent?Red:screen&&concealed?Mint:Rust;
        string message;
        if(screen){
            string state=detecting?(concealed?"已遮挡":inLane?"识别中":"扫描中"):beamLeft<.8f?"即将扫描":"换位";
            message=state+"      "+beamLeft.ToString("0.0")+" 秒";
        }else message="收容机　"+gap.ToString("0.0")+" 米";
        Box(new Rect(627,126,346,55),"06131C",.91f);
        Txt(new Rect(627,126,346,53),message,22,tint,Mid);
        Box(new Rect(627,179,346,3),Dust,.21f);
        Box(new Rect(627,179,346*(screen?lockOn:1-Clamp01(gap/12)),3),tint);
        if(assist&&screen&&aside==""){
            var tip=detecting?(concealed||!inLane?"等红光熄灭，再跑向下一辆车。":"快躲进灭菌车背后的阴影！"):
                "按住 Shift 冲向下一处青色虚线。";
            Txt(new Rect(345,765,910,59),tip,23,Milk,Mid,true);
        }
    }

    // Scripted play still traverses the same colliders, scanner and prompt
    // tests. No interaction is awarded merely for reaching a waypoint.
    void FleeTo(V next,float tolerance=.26f){
        if(!autoTest)return;
        V delta=next-body.position;delta.y=0;
        if(delta.magnitude<tolerance){testVelocity=V.zero;return;}
        testVelocity=V.ClampMagnitude(delta/.31f,SprintSpeed);
        AimAt(lens.position+delta.normalized*4);
    }
    void FlightTarget(string id,string objective,string action,float hold){
        targets.Clear();chosen=null;used=prompt="";fill=0;
        targets.Add(Spot(id,action,hold,2.46f));
        task=objective;LogCheck("SEEK "+id);
    }
    void OperateSwitch(V approach){
        if(autoTest){
            var target=targets[0];
            rehearsalGoal=target;
            if(Visible(target)){
                testVelocity=V.zero;AimAt(target.at);
            }else FleeTo(approach,.08f);
            // TestUse also verifies the aim, distance and unobstructed view.
            chasing=false;
        }
        Scan();
        chasing=true;
    }
    IEnumerator Recapture(string stage,string tip){
        flight=Flight.Lost;testVelocity=V.zero;Free(false);distress=1;
        LogCheck("PURSUIT RETRY "+stage);Sfx("deny",.82f);Sfx("lock",.66f);
        alarmHeat=1;yield return Sec(.64f);yield return Fade(1,.35f);
        errorTime=0;errors++;aside="";used="";
        lockOn=alarmHeat=0;StopPressure();yield return Sec(.35f);
        blockInput=true;Notice(tip,3.2f);
    }

    void CloseIn(Sentinel drone,float speed,float delay,float time){
        V to=body.position-drone.feet.position;to.y=0;
        gap=to.magnitude;
        if(gap>.005f){
            var here=drone.feet.position;
            V aim=new V(body.position.x,0,body.position.z);
            // Cut across the centre of the opening instead of clipping
            // straight through a frame if the player turns after the gate.
            float door=flight==Flight.Sprint?37:16;
            if(here.z<door-.62f&&aim.z>door)aim=v(0,0,door-.24f);
            else if(here.z<=door+.66f&&aim.z>=door)aim.x=Clamp(aim.x,-.77f,1.24f);
            if(here.z<12.4f&&aim.z-here.z>2)aim.x=Clamp(aim.x,-1.97f,1.97f);
            var pos=V.MoveTowards(here,aim,Time.deltaTime*speed*Clamp01((time-delay)*1.6f));
            drone.feet.SetPositionAndRotation(pos,Q.LookRotation(to));
        }
        ChaseFeedback(drone);
    }
    void ChaseFeedback(Sentinel drone){
        var near=1-InverseLerp(.82f,inWard?15:8,gap);
        distress=.39f+near*.55f;alarmHeat=near*near*.58f;
        drone.servo.pitch=.84f+near*.38f;
        drone.servo.volume=.34f+near*.28f;
        drone.lamp.intensity=6+8*near;
    }

    IEnumerator WardOrder(){
        yield return Say(809);
        yield return Say(732,733);
    }

    // The dock opens behind the two wrist readers. Turn between them before
    // entering the aisle so the unit cannot cut through the checkout machine.
    bool HuntInWard(V dock,ref int leg,float travel){
        V here=lead.feet.position,player=body.position;player.y=0;
        while(travel>0){
            float step=Min(travel,.18f);travel-=step;
            V aim=player;
            if(leg==0)aim=v(0,0,dock.z);
            else if(leg==1)aim=v(0,0,.86f);
            // If the doctor doubles back into the lobby, use the same gap
            // on the way out and flank the reader from behind.
            else if(player.z<.32f&&Abs(player.x)>1.7f&&Abs(here.x)<1.95f){
                aim=here.z>dock.z+.05f?v(0,0,dock.z):v(Sign(player.x)*2.2f,0,dock.z);
            }
            else if(Abs(player.z-here.z)>2)aim.x=Clamp(aim.x,-.55f,.55f);
            V next=V.MoveTowards(here,aim,step);
            if(leg<2&&next==aim)leg++;
            if(next!=here){
                V face=V.Slerp((next-here).normalized,(player-here).normalized,
                    InverseLerp(2.4f,1.12f,Dist(here,player)));
                lead.feet.SetPositionAndRotation(next,Q.LookRotation(face));
                here=next;
            }
            if(Dist(here,player)<1.08f)break;
        }
        gap=Dist(here,player);ChaseFeedback(lead);
        return gap<1.08f;
    }

    IEnumerator WardEscape(){
        V dock=W.P("dock"),lift=W.P("lift");
        chasing=true;
        lead=BuildUnit(dock.x,dock.z,false);
        lead.feet.rotation=Q.LookRotation(V.left);
        LogCheck("WARD UNIT");
        var order=StartCoroutine(WardOrder());
        V start=dock+V.left*1.25f;
        yield return Slide(lead.feet,dock,start,.78f);
        yield return Shot("06_Positive");
        CloseReview();
        V reveal=lead.Eye-Up*.26f;
        if(reduced)Frame(lens.position,reveal,54);
        else yield return Dolly(lens.position,reveal,54,.32f);
        yield return Shot("06_Lockdown");yield return Sec(.44f);
        V ahead=v(0,lens.position.y-1.6f,lift.z);
        if(reduced)Frame(lens.position,ahead,zoom);
        else yield return Dolly(lens.position,ahead,zoom,.48f);
        AimAt(ahead);
        int failures=0;
        for(;;){
            if(failures>0){
                Spawn(v(0,0,1.56f),0);Free(false);
                lead.feet.SetPositionAndRotation(start,Q.LookRotation(V.left));
                yield return Fade(0,.42f);
            }
            flight=Flight.WardRun;gap=Dist(body.position,start);
            FlightTarget("lift","按住 Shift，沿青色箭头冲到走廊尽头的货梯","扳下货梯开关",.48f);
            Free(true);
            int leg=0;
            float time=0,speed=Max(3.5f,(assist?5.78f:6.04f)-failures*.4f);
            bool halfway=false,approaching=false;
            while(used!="lift"){
                yield return null;if(paused)continue;
                time+=Time.deltaTime;
                float travel=Time.deltaTime*speed*Clamp01((time-.65f)*1.7f);
                if(HuntInWard(dock,ref leg,travel))break;
                if(!approaching&&body.position.z>lift.z-10){
                    approaching=true;task="按住 E，扳下货梯左侧的开关";
                    if(autoTest)StartCoroutine(Shot("06_Approach"));
                }
                if(autoTest&&!halfway&&body.position.z>26){
                    halfway=true;StartCoroutine(Shot("06_Sprint"));
                }
                if(autoTest&&alternate&&failures==0){
                    testVelocity=V.zero;AimAt(lead.Eye);
                }else if(autoTest&&body.position.z<lift.z-6)FleeTo(v(0,0,lift.z-4));
                else{
                    OperateSwitch(v(lift.x+.24f,0,lift.z-1.65f));
                    W.PullLift(used=="lift"?1:fill);
                }
            }
            if(used=="lift")break;
            failures++;
            Free(false);testVelocity=V.zero;W.PullLift(0);
            if(!reduced)Frame(lens.position,lead.Eye,zoom);
            yield return Shot("06_Caught");
            yield return Recapture("WARD","按住 Shift 沿青色箭头跑，开关在货梯左侧。");
        }
        LogCheck("USE lift");Free(false);testVelocity=V.zero;
        lead.servo.Stop();lead.lamp.enabled=false;
        flight=Flight.None;chasing=false;alarmHeat=0;
        Sfx("lock");StopPressure();
        yield return Shot("06_Lift");
        V threshold=v(0,eyes,Ward.EndZ-2.4f);
        V sign=v(0,1.65f,Ward.EndZ+2.52f);
        Sfx("slide");
        if(!reduced)StartCoroutine(Dolly(threshold,sign,zoom,.48f));
        else Frame(threshold,sign,zoom);
        for(float t=0;t<.64f;t+=Time.deltaTime){
            W.OpenLift(SmoothStep(0,1,t/.64f));yield return null;
        }
        W.OpenLift(1);Physics.SyncTransforms();
        yield return Shot("06_LiftOpen");
        // After the switch takes, step across the open threshold with the
        // real controller. Keep the reduced-motion camera on two still views.
        motor.Move(v(-body.position.x,0,threshold.z-body.position.z));
        for(float t=0;t<.74f;){
            yield return null;if(paused)continue;
            t+=Time.deltaTime;
            float z=SmoothStep(threshold.z,Ward.EndZ+1.24f,t/.74f);
            motor.Move(v(0,-2*Time.deltaTime,z-body.position.z));
            if(!reduced)Frame(body.position+Up*eyes,sign,zoom);
        }
        Frame(body.position+Up*eyes,sign,zoom);
        LogCheck("WARD ABOARD");
        Sfx("slide",.66f);
        for(float t=0;t<.36f;t+=Time.deltaTime){
            W.OpenLift(SmoothStep(1,0,t/.36f));yield return null;
        }
        W.OpenLift(0);Sfx("lock",.67f);
        yield return order;
    }

    IEnumerator CrossBulkhead(){
        room.transit.Seal(true);
        Spawn(V.zero,0);Free(false);
        lead=BuildUnit(0,-3.72f,false);
        // The second bay can be seen as soon as the first shutter lifts.
        watchers=new Sentinel[3];
        for(int i=0;i<3;i++){
            var a=watchers[i]=BuildUnit(i==1?-2.55f:2.55f,23.25f+5*i,true);
            var collider=a.feet.gameObject.AddComponent<CapsuleCollider>();
            collider.center=v(0,1,0);
            collider.height=2;collider.radius=.37f;
            MoveScanner(a,.27f,false);
        }
        Frame(lens.position,lead.Eye,48);
        distress=.77f;Sfx("buzz",.61f);
        yield return Reveal();yield return Shot("07_Unit");yield return Sec(.62f);
        if(reduced)Frame(lens.position,lens.position+V.forward,zoom);
        else yield return Dolly(lens.position,lens.position+V.forward,zoom,.54f);
        for(;;){
            flight=Flight.Relay;gap=3.72f;
            lead.feet.SetPositionAndRotation(v(0,0,-3.72f),Q.identity);
            Spawn(V.zero,0);Free(false);
            if(runRetries>0){room.transit.Seal(true);yield return Fade(0,.48f);}
            else Notice("收容机已锁定你的腕带。按住 Shift 跑！",3.7f);
            FlightTarget("relay","跑向黄黑闸门，扳动左侧的手柄","打开隔离闸",.38f);
            Free(true);
            float time=0,delay=1.68f;
            float speed=Max(1.69f,(assist?2.89f:3.06f)-runRetries*.31f);
            while(body.position.z<16.95f){
                yield return null;if(paused)continue;
                time+=Time.deltaTime;
                CloseIn(lead,speed,delay,time);
                if(gap<1.07f)break;
                if(flight==Flight.Relay){
                    OperateSwitch(v(-1.28f,0,13.58f));
                    if(used=="relay"){
                        LogCheck("USE relay");
                        flight=Flight.Through;
                        room.transit.Seal(false);Sfx("slide",.74f);Sfx("switch");
                        targets.Clear();chosen=null;prompt="";fill=0;
                        task="穿过闸门";delay=time+1.22f;
                    }
                }else FleeTo(v(0,0,17.64f));
            }
            if(body.position.z>=16.95f)break;
            runRetries++;
            yield return Recapture("RELAY","按住 Shift 快跑。左侧手柄打开后，立刻冲过去。");
        }
        Free(false);testVelocity=V.zero;
        room.transit.Seal(true);
        lead.servo.Stop();lead.lamp.enabled=false;
        Sfx("lock",.8f);LogCheck("PURSUIT SEALED");
        flight=Flight.None;alarmHeat=0;distress=.32f;aside="";
    }

    // Sweeps leave enough time for a diagonal run between two carts. The
    // rehearsal deliberately crosses each cart's shadow, not a straight lane.
    static readonly V[] transferRoute={
        v(-2.12f,0,19.6f), v(.58f,0,19.62f), v(.54f,0,22.2f),
        v(2.12f,0,24.6f), v(-.58f,0,24.62f), v(-.54f,0,27.2f),
        v(-2.12f,0,29.6f), v(.58f,0,29.62f), v(.54f,0,32.2f),
        v(0,0,35.8f)
    };
    void AutoCross(ref int stop,ref bool waited){
        if(!autoTest)return;
        // The alternate run is allowed to be seen on the first attempt.
        if(alternate&&scanRetries==0){FleeTo(v(.85f,0,19.5f));return;}
        if(stop<transferRoute.Length-1 && Dist(body.position,transferRoute[stop])<.36f){
            if(stop%3==0){
                if(detecting)waited=true;
                if(!waited||detecting){
                    testVelocity=V.zero;AimAt(watchers[stop/3].Eye);return;
                }
                waited=false;
            }
            stop++;
        }
        FleeTo(transferRoute[stop]);
    }
    IEnumerator CrossInspection(){
        flight=Flight.Screen;detecting=true;beamLeft=1.3f;
        task="守在车后，趁探照灯熄灭时换位";
        SenseLane(.27f,true);Sfx("buzz",.51f);
        if(autoTest)AimAt(v(.69f,1.35f,22.7f));
        yield return Shot("07_Beam");yield return Sec(1.12f);
        for(;;){
            if(scanRetries>0){
                Spawn(v(0,0,17.05f),0);Free(false);
                SenseLane(.3f,false);detecting=false;flight=Flight.Screen;
                yield return Fade(0,.43f);
            }
            Free(true);
            float clearTime=(assist||autoTest?3.92f:3.53f)+Min(1.45f,.45f*scanRetries);
            float onTime=2.46f,clock=0;
            int stop=0;bool waited=false;
            detecting=false;beamLeft=clearTime;
            Sfx("switch",.38f);
            task="穿过巡检区，躲在灭菌车后避开红光";
            while(body.position.z<34.66f){
                yield return null;if(paused)continue;
                float dt=Time.deltaTime;
                clock+=dt;
                float cycle=Repeat(clock,clearTime+onTime);
                if(detecting!=(cycle>=clearTime)){
                    detecting=!detecting;
                    Sfx(detecting?"buzz":"switch",detecting?.59f:.37f);
                }
                beamLeft=(detecting?clearTime+onTime:clearTime)-cycle;
                SenseLane(clock,detecting);
                bool threatened=inLane&&detecting&&!concealed;
                float dwell=(assist?.86f:.66f)+Min(.55f,scanRetries*.17f);
                lockOn=MoveTowards(lockOn,threatened?1:0,dt*(threatened?1/dwell:1.72f));
                alarmHeat=lockOn;
                distress=lockOn>.02f?.7f+lockOn*.27f:detecting?.53f:.32f;
                if(lockOn>=1)break;
                AutoCross(ref stop,ref waited);
            }
            if(lockOn<1)break;
            scanRetries++;yield return Recapture("SCREEN","红光扫来时，躲到灭菌车后挡住镜头。");
        }
        foreach(var unit in watchers){
            unit.ray.enabled=false;
            foreach(var strip in unit.strips)strip.enabled=false;
            unit.lamp.intensity=0;unit.servo.Stop();
        }
        Free(false);testVelocity=V.zero;
        flight=Flight.None;alarmHeat=0;LogCheck("PURSUIT CLEAR");
    }

    IEnumerator LastSprint(){
        var guard=watchers[2];
        guard.servo.Play();Sfx("deny",.86f);
        guard.feet.GetComponent<CapsuleCollider>().enabled=false;
        guard.feet.SetPositionAndRotation(v(2.5f,0,32.69f),Q.identity);
        flight=Flight.Sprint;
        gap=Dist(guard.feet.position,body.position);distress=.85f;
        FlightTarget("shutter","冲过前面的门，拉开右侧的检修闸","拉动检修闸",.47f);
        Notice("身后的巡检机调头了。跑！",3);
        if(autoTest)AimAt(v(.48f,1.47f,44));
        yield return Shot("07_Run");
        int failures=0;
        for(;;){
            if(failures>0){
                Spawn(v(0,0,35),0);Free(false);flight=Flight.Sprint;
                guard.feet.SetPositionAndRotation(v(2.5f,0,32.69f),Q.identity);
                gap=Dist(guard.feet.position,body.position);
                yield return Fade(0,.4f);
                FlightTarget("shutter","拉开走廊尽头右侧的检修闸","拉动检修闸",.47f);
            }
            Free(true);
            float time=0;
            float speed=Max(1.7f,(assist?3.17f:3.36f)-failures*.38f);
            while(used!="shutter"){
                yield return null;if(paused)continue;
                time+=Time.deltaTime;
                CloseIn(guard,speed,1.65f+Min(1,failures*.3f),time);
                if(gap<1.07f)break;
                OperateSwitch(v(1.5f,0,44.83f));
            }
            if(used=="shutter")break;
            failures++;
            yield return Recapture("SPRINT","冲过门以后，按住 E 拉动右侧闸柄。");
        }
        LogCheck("USE shutter");testVelocity=V.zero;Free(false);
        Sfx("slide",.86f);yield return Fade(1,.26f);
        guard.servo.Stop();Sfx("lock",.67f);yield return Sec(.85f);
    }
    IEnumerator Pursuit(){
        yield return Place("Transit",true);
        chasing=true;
        scanPaint=new Material(Resources.Load<Material>("Glow")){name="虹膜扫线"};
        scanPaint.SetColor("_BaseColor",new Color(2.2f,.043f,.011f));
        LogCheck("PURSUIT BEGIN");
        yield return CrossBulkhead();
        yield return CrossInspection();
        yield return LastSprint();
        LogCheck("PURSUIT EXIT");
        ResetPursuit();
    }
}

