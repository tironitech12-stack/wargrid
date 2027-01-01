using UnityEngine;
using System.Collections.Generic;
using UnityEngine.AI;
namespace Wargrid {
public class Operator:MonoBehaviour {
    public const int MaxHealth=150, KitHealing=55;
    public int id,team,hp=MaxHealth,slot,kills,damageDealt,shots,hits,target=-1;
    public int MedicalKits{get;private set;}=1;
    internal const float HealSeconds=2.4f;
    internal float healingUntil,spawnShield;
    internal bool Healing=>healingUntil>0;
    internal void ResetVitals(){MedicalKits=1;healingUntil=0;Airborne=false;LandingTime=0;}
    internal bool StartHealing(float now){
        if(!Alive||Healing||hp>=MaxHealth||MedicalKits==0||Gun.finish>now||Traversal!=TraversalKind.None)return false;
        healingUntil=now+HealSeconds;return true;
    }
    internal void HealTick(float now){
        if(!Healing)return;
        if(!Alive||Traversal!=TraversalKind.None){healingUntil=0;return;}
        if(now<healingUntil)return;
        hp=Mathf.Min(hp+KitHealing,MaxHealth);
        MedicalKits--;healingUntil=0;
    }
    public int burstLeft;
    public float dodgeUntil,dodgeSpeed;
    public float vertical,think,shootAt,blind,lastSeen,plan,angle,step,hurt,stuck,dropLock;
    public Vector3 goal,heading,old,seen,patrol;
    public float patrolUntil,blockedSince;
    public bool low;
    internal bool humanPlayer;
    internal float lanPitch;
    internal Vector3 replicaVelocity;
    internal void Replica(Vector3 pos,float facing,bool crouching,bool air,float dy,float landing,float strength,int kits,float dt){
        Vector3 delta=pos-Pos;
        replicaVelocity=delta/Mathf.Max(dt,.001f);
        low=crouching;Airborne=air;vertical=dy;LandingTime=landing;LandingStrength=strength;
        airTime=air?airTime+dt:0;
        MedicalKits=kits;angle=facing;
        SetHeight(low?1.28f:TraversalMotor.StandingHeight);
        transform.SetPositionAndRotation(pos,Quaternion.Euler(0,facing,0));
        Footstep(delta,dt,!air);
    }
    internal int cash,assists,deaths,vest;
    internal bool helmet,primary=true;
    internal readonly int[] inventory=new int[4];
    public Magazine[] guns=Magazine.Loadout();
    public Magazine Gun=>guns[slot];
    public CharacterController motor;
    public Transform suit,arm,left,right;
    public Vector3 Pos=>transform.position;
    readonly (float time,Vector3 point)[] trail=new (float,Vector3)[16];
    int samples;
    internal void Track(float now){
        if(samples>0&&now-trail[(samples-1)%trail.Length].time<.012f)return;
        trail[samples++%trail.Length]=(now,Pos);
    }
    internal Vector3 PastOffset(float stamp){
        for(int n=0;n<Mathf.Min(samples,trail.Length);n++){
            var sample=trail[(samples-1-n)%trail.Length];
            if(sample.time>stamp)continue;
            return Vector3.ClampMagnitude(sample.point-Pos,1.25f);
        }
        return Vector3.zero;
    }
    internal float lean,fallYaw;
    Vector3 UprightEye=>Pos+Vector3.up*(Traversal!=TraversalKind.None?.89f:low?1.06f:1.59f);
    float Reach=>low?.22f:.32f;
    public Vector3 Eye=>UprightEye+transform.right*(lean*Reach)-Vector3.up*(lean*lean*.06f);
    internal void Lean(float request,float dt){
        if(Airborne||Traversal!=TraversalKind.None){lean=0;return;}
        lean=Mathf.MoveTowards(lean,Mathf.Clamp(request,-1,1),dt*6);
        if(Mathf.Abs(lean)<.001f)return;
        var offset=Eye-UprightEye;
        for(int i=0;i<2;i++){
            var start=UprightEye-Vector3.up*(i*.24f);
            if(Physics.CheckSphere(start,.145f,Morro.Mask,QueryTriggerInteraction.Ignore)){lean=0;return;}
            if(Physics.SphereCast(start,.145f,offset.normalized,out var hit,offset.magnitude,Morro.Mask,QueryTriggerInteraction.Ignore)){
                float safe=Mathf.Max(0,hit.distance-.025f)/offset.magnitude;
                lean=Mathf.Sign(lean)*Mathf.Min(Mathf.Abs(lean),safe*offset.magnitude/Reach);
            }
        }
    }
    public bool Alive=>hp>0;
    public void Setup(Morro m,int number,int side,Vector3 start){
        district=m;id=number;team=side;transform.position=start;gameObject.layer=Morro.Body;
        motor=gameObject.AddComponent<CharacterController>();motor.radius=.37f;motor.height=1.87f;motor.center=Vector3.up*.935f;motor.stepOffset=.32f;motor.skinWidth=.035f;
        suit=new GameObject("Uniforme").transform;suit.SetParent(transform,false);
        string shirt=side==0?"316A89":"B54B33",kit="262C32",pants=side==0?"4C594C":"675346";
        Transform Box(Vector3 p,Vector3 s,string c)=>m.Part(suit,p,s,c);
        Box(new(0,1.23f,0),new(.57f,.6f,.39f),shirt);
        Box(new(0,1.17f,0),new(.59f,.48f,.45f),kit);
        Box(new(0,1.23f,-.27f),new(.47f,.47f,.18f),"343B41");
        for(int i=-1;i<=1;i++)Box(new(i*.09f,1.3f,-.366f),new(.06f,.13f,.022f),"FFAA22").localEulerAngles=new(0,0,-24);
        Box(new(0,1.62f,0),new(.36f,.38f,.36f),"A97554");
        m.Part(suit,new(0,1.75f,-.025f),new(.47f,.33f,.49f),pants,PrimitiveType.Sphere);
        Box(new(0,1.72f,-.025f),new(.439f,.095f,.446f),kit);
        Box(new(0,1.49f,0),new(.44f,.13f,.41f),"4A4935");
        Box(new(0,.93f,0),new(.62f,.105f,.456f),kit);
        Box(new(0,1.065f,-.34f),new(.455f,.12f,.115f),"1E2429");
        for(int k=-1;k<=1;k++){
            Box(new(k*.17f,1.095f,.244f),new(.147f,.227f,.101f),"45473C");
            Box(new(k*.17f,1.15f,.303f),new(.145f,.057f,.027f),"262925");
        }
        Box(new(0,1.7f,.16f),new(.45f,.065f,.32f),pants);
        Box(new(0,1.61f,.17f),new(.38f,.10f,.08f),kit);
        for(int s=-1;s<=1;s+=2){
            Box(new(s*.213f,1.62f,-.039f),new(.064f,.154f,.137f),"242927");
            Box(new(s*.203f,1.348f,-.212f),new(.092f,.34f,.075f),"161E21").localEulerAngles=new(0,0,-s*13);
            Box(new(s*.289f,1.05f,-.14f),new(.104f,.21f,.214f),"45473C");
            Box(new(s*.39f,1.377f,.103f),new(.113f,.12f,.191f),side==0?"65BEEE":"FF7141");
            var leg=new GameObject("Perna").transform;leg.SetParent(suit,false);leg.localPosition=new(s*.155f,.92f,0);
            if(s<0)left=leg;else right=leg;
            m.Part(leg,new(0,-.42f,0),new(.27f,.84f,.32f),pants);
            m.Part(leg,new(0,-.82f,.045f),new(.28f,.19f,.43f),kit);
            m.Part(leg,new(0,-.48f,.16f),new(.22f,.26f,.08f),kit);
            Box(new(s*.347f,1.35f,.11f),new(.19f,.23f,.43f),shirt).localEulerAngles=new(22,0,0);
            Box(new(s*.30f,1.26f,.38f),new(.16f,.16f,.39f),"BB835F").localEulerAngles=new(-18,s<0?45:-15,0);
        }
        arm=Box(new(.22f,1.4f,.55f),new(.155f,.19f,.83f),kit);
        Box(new(.22f,1.395f,.818f),new(.09f,.09f,.38f),"151C21");
        Box(new(.22f,1.23f,.57f),new(.094f,.272f,.145f),"31343A").localEulerAngles=new(-14,0,0);
        Box(new(.22f,1.55f,.48f),new(.115f,.12f,.18f),"192228");
        old=start;think=number*.007f;
    }
    Morro district;
    AudioSource footstepSource;
    AudioClip walkStep,runStep;
    float stridePhase=.48f,stepDelay,gaitSpeed;
    bool alternateStep;

    public void SetFootstepClips(AudioClip walking,AudioClip running){
        if(!walking&&!running)return;
        walkStep=walking;runStep=running;
        footstepSource=gameObject.AddComponent<AudioSource>();
        footstepSource.playOnAwake=false;
        footstepSource.spatialBlend=1f;
        footstepSource.dopplerLevel=0f;
        footstepSource.rolloffMode=AudioRolloffMode.Linear;
        footstepSource.minDistance=1.5f;
        footstepSource.maxDistance=16f;
        footstepSource.priority=id==0?64:160;
    }

    void Footstep(Vector3 displacement,float dt,bool grounded){
        if(!footstepSource||dt<=0f)return;
        displacement.y=0f;
        float distance=displacement.magnitude;
        stepDelay=Mathf.Max(0,stepDelay-dt);
        if(!Alive||!grounded||distance>2.5f||Traversal!=TraversalKind.None){
            gaitSpeed=0;stridePhase=.48f;
            return;
        }
        // Average network interpolation bursts before choosing walk or sprint.
        gaitSpeed=Mathf.Lerp(gaitSpeed,Mathf.Min(distance/dt,18),1-Mathf.Exp(-10*dt));
        float speed=gaitSpeed;
        if(distance<.3f*dt||speed<.55f){
            stridePhase=Mathf.MoveTowards(stridePhase,.48f,dt*2);
            return;
        }
        bool running=!low&&speed>=6.2f;
        float stride=low?1.27f:running?2.16f:Mathf.Lerp(1.45f,1.96f,Mathf.InverseLerp(3,5.25f,speed));
        stridePhase=Mathf.Min(1.25f,stridePhase+distance/stride);
        if(stridePhase<1f||stepDelay>0)return;
        stridePhase-=1;
        stepDelay=running?.24f:low?.42f:.32f;
        var game=Match.Instance;
        if(running)game.Dust(Pos);
        bool local=game.IsListener(this);
        var listener=game.SceneCamera.transform.position;
        float range=(Pos-listener).sqrMagnitude;
        if(!local&&range>=256)return;
        int ground=district.ground.Footing(Pos);
        alternateStep=!alternateStep;
        float pitch=ground switch{0=>.94f,2=>.89f,3=>1.05f,4=>.88f,_=>1f};
        float volume=(low?.10f:running?.38f:.24f)*(ground switch{0=>.83f,2=>.61f,_=>1f});
        if(!local){
            volume*=1f/(1f+.025f*range);
            if(Physics.Linecast(listener,Eye,Morro.Mask,QueryTriggerInteraction.Ignore))volume*=.38f;
        }
        if(!local&&game.Friendly(this)){volume*=.77f;pitch*=.96f;}
        if(ground==3||ground==0||ground==4)game.SurfaceStep(Pos,ground,volume);
        footstepSource.spatialBlend=local?0f:1f;
        footstepSource.priority=local?64:160;
        footstepSource.pitch=pitch*(alternateStep?.978f:1.022f)*(1+.022f*Mathf.Sin(step*3.7f+id));
        var clip=runStep&&(running||!walkStep)?runStep:walkStep;
        footstepSource.PlayOneShot(clip,volume);
    }

    const float JumpSpeed=6f, Gravity=18f, SafeFallDistance=3f, DamagePerMeter=8f;
    public const float LandingDuration=.24f;
    float fallPeak,airTime;
    public bool Airborne{get;private set;}
    public float AirBlend=>Mathf.SmoothStep(0f,1f,airTime/.09f);
    public float LandingTime{get;private set;}
    public float LandingStrength{get;private set;}
    readonly TraversalMotor traversal=new();
    bool compact;
    internal TraversalKind replicaTraversal;
    internal float replicaProgress;
    internal Vector3 replicaContact,replicaForward;
    public TraversalKind Traversal=>replicaTraversal!=TraversalKind.None?replicaTraversal:traversal.Kind;
    public float TraversalProgress=>replicaTraversal!=TraversalKind.None?replicaProgress:traversal.Progress;
    public Vector3 TraversalContact=>replicaTraversal!=TraversalKind.None?replicaContact:traversal.Contact;
    public Vector3 TraversalForward=>replicaTraversal!=TraversalKind.None?replicaForward:traversal.Forward;
    void SetHeight(float height){
        if(Mathf.Approximately(motor.height,height))return;
        motor.height=height;motor.center=Vector3.up*height*.5f;
    }
    public int Move(Vector3 v,bool crouch,bool jump,float yaw,float dt,bool allowTraversal=false){
        bool wasGrounded=motor.isGrounded;
        var facing=Quaternion.Euler(0,yaw,0);
        if(Traversal==TraversalKind.None&&allowTraversal&&jump&&!crouch&&
           (wasGrounded||Airborne&&vertical>-5f)&&Vector3.Dot(v,facing*Vector3.forward)>-.10f&&
           traversal.TryStart(motor,facing*Vector3.forward,wasGrounded)){
            compact=true;SetHeight(TraversalMotor.CompactHeight);
            motor.stepOffset=0f;
            if(!Airborne)fallPeak=Pos.y;
            Airborne=true;LandingTime=0f;vertical=0f;
            suit.localScale=new Vector3(1f,.68f,1f);
        }
        if(Traversal!=TraversalKind.None){
            transform.rotation=Quaternion.LookRotation(TraversalForward);
            traversal.Step(motor,dt);
            if(Traversal==TraversalKind.None){
                // Standing is restored only if the full controller still fits.
                compact=!TraversalMotor.Clear(motor,Pos,TraversalMotor.StandingHeight);
                if(!compact){SetHeight(crouch?1.28f:TraversalMotor.StandingHeight);motor.stepOffset=.32f;}
                fallPeak=Mathf.Max(fallPeak,Pos.y);
            }
            return 0;
        }
        if(compact&&TraversalMotor.Clear(motor,Pos,crouch?1.28f:TraversalMotor.StandingHeight)){
            compact=false;motor.stepOffset=.32f;
        }
        low=crouch||compact;
        SetHeight(compact?TraversalMotor.CompactHeight:low?1.28f:TraversalMotor.StandingHeight);
        transform.rotation=facing;
        bool takeoff=wasGrounded&&jump&&!low;
        if(wasGrounded)vertical=takeoff?JumpSpeed:-2f;
        var origin=transform.position;
        vertical-=Gravity*dt;
        float impactSpeed=Mathf.Max(0f,-vertical);
        var collision=motor.Move((v+Vector3.up*vertical)*dt);
        if((collision&CollisionFlags.Above)!=0&&vertical>0f)vertical=0f;
        bool grounded=motor.isGrounded&&!takeoff;
        int fallDamage=0;
        LandingTime=Mathf.Max(0f,LandingTime-dt);
        if(!grounded){
            fallPeak=Mathf.Max(Airborne?fallPeak:origin.y,Pos.y);
            airTime+=dt;
            LandingTime=0f;
        }else if(Airborne){
            float distance=Mathf.Max(0f,fallPeak-Pos.y);
            if(distance>.32f&&impactSpeed>3f){
                LandingTime=LandingDuration;
                LandingStrength=Mathf.Lerp(.42f,1f,Mathf.InverseLerp(.45f,4.5f,distance));
            }
            fallDamage=Mathf.CeilToInt(Mathf.Clamp((distance-SafeFallDistance)*DamagePerMeter,0f,MaxHealth));
            airTime=0f;
        }
        Airborne=!grounded;
        Footstep(Pos-origin,dt,wasGrounded&&grounded);
        step+=v.magnitude*dt*2.3f;
        float a=Mathf.Sin(step)*Mathf.Min(31,v.magnitude*7);
        float recovery=LandingTime>0f?Mathf.Sin(LandingTime/LandingDuration*Mathf.PI)*LandingStrength:0f;
        float tuck=1f-Mathf.InverseLerp(-12f,0f,vertical);
        suit.localScale=new(1,(low?.68f:1f)-recovery*.10f,1);
        left.localEulerAngles=new(Mathf.Lerp(a,-Mathf.Lerp(43f,15f,tuck),AirBlend),0,0);
        right.localEulerAngles=new(Mathf.Lerp(-a,Mathf.Lerp(25f,8f,tuck),AirBlend),0,0);
        arm.localScale=new(.155f,.19f,slot==1?.42f:slot==0?.83f:.68f);
        return fallDamage;
    }
}
// Bake the generated district once, only in sessions that simulate bots.
public sealed class Streets {
    NavMeshData mesh;
    NavMeshDataInstance handle;
    readonly NavMeshPath path=new();
    readonly Vector3[] corners=new Vector3[64];
    public Streets(bool paulista=false){
        Physics.SyncTransforms();
        var area=new Bounds(new Vector3(0,7,0),new Vector3(166,paulista?32:20,paulista?218:164));
        var sources=new List<NavMeshBuildSource>();
        NavMeshBuilder.CollectSources(area,Morro.Mask,NavMeshCollectGeometry.PhysicsColliders,0,new List<NavMeshBuildMarkup>(),sources);
        var settings=NavMesh.GetSettingsByIndex(0);
        settings.agentRadius=.45f;settings.agentHeight=1.88f;settings.agentClimb=.30f;
        settings.overrideVoxelSize=true;settings.voxelSize=.11f;
        settings.minRegionArea=1;
        mesh=NavMeshBuilder.BuildNavMeshData(settings,sources,area,Vector3.zero,Quaternion.identity);
        if(mesh)handle=NavMesh.AddNavMeshData(mesh);
    }
    public void Dispose(){
        if(handle.valid)handle.Remove();
        if(mesh)Object.Destroy(mesh);
    }
    public Vector3 Next(Vector3 from,Vector3 to){
        if(!handle.valid||!NavMesh.SamplePosition(from,out var start,1.8f,NavMesh.AllAreas)||
           !NavMesh.SamplePosition(to,out var end,3,NavMesh.AllAreas)||
           !NavMesh.CalculatePath(start.position,end.position,NavMesh.AllAreas,path))return to;
        int count=path.GetCornersNonAlloc(corners);
        for(int i=1;i<count;i++){
            var d=corners[i]-from;d.y=0;
            if(d.sqrMagnitude>.26f||i==count-1)return corners[i];
        }
        return end.position;
    }
}
}
