using UnityEngine;
using System.Collections.Generic;
namespace Wargrid {
public class Operator:MonoBehaviour {
    public const int MaxHealth=180, KitHealing=55;
    public int id,team,hp=MaxHealth,slot,kills,target=-1;
    public int MedicalKits{get;private set;}=2;
    public int UseMedicalKit(){
        if(!Alive||hp>=MaxHealth||MedicalKits<=0)return 0;
        int recovered=Mathf.Min(KitHealing,MaxHealth-hp);
        hp+=recovered;MedicalKits--;
        return recovered;
    }
    public float vertical,think,shootAt,blind,lastSeen,plan,angle,step,hurt,stuck,dropLock;
    public Vector3 goal,heading,old,seen;
    public bool low;
    public Magazine[] guns=Magazine.Loadout();
    public Magazine Gun=>guns[slot];
    public CharacterController motor;
    public Transform suit,arm,left,right;
    public Vector3 Pos=>transform.position;
    public Vector3 Eye=>Pos+Vector3.up*(low?1.06f:1.59f);
    public bool Alive=>hp>0;
    public void Setup(Morro m,int number,int side,Vector3 start){
        id=number;team=side;transform.position=start;gameObject.layer=Morro.Body;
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
    AudioSource footstepSource;
    AudioClip walkStep,runStep;
    float stridePhase=.72f;
    bool alternateStep;

    public void SetFootstepClips(AudioClip walking,AudioClip running){
        if(!walking&&!running)return;
        walkStep=walking;runStep=running;
        footstepSource=gameObject.AddComponent<AudioSource>();
        footstepSource.playOnAwake=false;
        footstepSource.spatialBlend=1f;
        footstepSource.dopplerLevel=0f;
        footstepSource.rolloffMode=AudioRolloffMode.Linear;
        footstepSource.minDistance=4f;
        footstepSource.maxDistance=24f;
        footstepSource.priority=id==0?64:160;
    }

    void Footstep(Vector3 displacement,float dt,bool grounded){
        if(!footstepSource||dt<=0f)return;
        displacement.y=0f;
        float distance=displacement.magnitude;
        if(!grounded||distance<.45f*dt){stridePhase=.72f;return;}
        float speed=distance/dt;
        bool running=!low&&speed>=5.6f;
        var clip=running&&runStep?runStep:walkStep;
        if(!clip){stridePhase=.72f;return;}
        float stride=running?1.58f:low?.94f:1.48f;
        stridePhase+=distance/stride;
        if(stridePhase<1f)return;
        stridePhase-=1f;
        alternateStep=!alternateStep;
        footstepSource.pitch=alternateStep?1.04f:.96f;
        float volume=low?.28f:running?.65f:.56f;
        footstepSource.PlayOneShot(clip,volume*(id==0?1f:.8f));
    }

    public void Move(Vector3 v,bool crouch,bool jump,float yaw,float dt){
        low=crouch;motor.height=low?1.28f:1.87f;motor.center=Vector3.up*motor.height*.5f;
        suit.localScale=new(1,low?.68f:1,1);
        transform.rotation=Quaternion.Euler(0,yaw,0);
        bool wasGrounded=motor.isGrounded;
        if(wasGrounded)vertical=jump&&!low?6:-2;
        var origin=transform.position;
        vertical-=18*dt;motor.Move((v+Vector3.up*vertical)*dt);
        Footstep(transform.position-origin,dt,wasGrounded&&motor.isGrounded);
        step+=v.magnitude*dt*2.3f;
        float a=Mathf.Sin(step)*Mathf.Min(31,v.magnitude*7);
        left.localEulerAngles=new(a,0,0);right.localEulerAngles=new(-a,0,0);
        arm.localScale=new(.155f,.19f,slot==1?.42f:slot==0?.83f:.68f);
    }
}
// A shared two-metre grid, sampled once from the same colliders used for bullets.
public class Streets {
    const int N=83;
    readonly bool[] free=new bool[N*N];
    readonly int[] queue=new int[N*N],parent=new int[N*N],visit=new int[N*N];
    int run;
    readonly int[] dirs={1,-1,N,-N};
    public Streets(){
        for(int i=N;i<N*(N-1);i++)if(i%N>0&&i%N<N-1)
            free[i]=!Physics.CheckBox(Point(i)+Vector3.up,new(.69f,.91f,.69f),Quaternion.identity,Morro.Mask);
    }
    Vector3 Point(int i)=>new((i%N-41)*2,0,(i/N-41)*2);
    int Cell(Vector3 p)=>Mathf.Clamp(Mathf.RoundToInt(p.x/2)+41,1,81)+N*Mathf.Clamp(Mathf.RoundToInt(p.z/2)+41,1,81);
    public Vector3 Next(Vector3 from,Vector3 to){
        var start=Cell(from);var end=Cell(to);int n=1,best=start;float min=float.MaxValue;
        queue[0]=start;visit[start]=++run;
        for(int h=0;h<n;h++){
            int i=queue[h];float d=(Point(i)-to).sqrMagnitude;
            if(d<min){min=d;best=i;}
            if(i==end||d<3.8f)break;
            foreach(int off in dirs){
                int j=i+off;if(!free[j]||visit[j]==run)continue;
                visit[j]=run;parent[j]=i;queue[n++]=j;
            }
        }
        if(best==start)return to;
        while(parent[best]!=start)best=parent[best];
        return Point(best);
    }
}
}