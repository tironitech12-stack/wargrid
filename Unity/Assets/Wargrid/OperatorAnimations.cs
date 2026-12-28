using UnityEngine;

namespace Wargrid {
public sealed partial class OperatorPresentation {
    string locomotion,action;
    float lastYaw,stopTime,hitTime,shotTime,turnTime;
    string turn;
    bool running, movingJump, shooter, fired;
    readonly System.Collections.Generic.Dictionary<string,float> lengths=new();

    void SetupAnimations(){
        var controller=Resources.Load<RuntimeAnimatorController>("Shooter");
        if(!controller)return;
        shooter=true;
        rig.runtimeAnimatorController=controller;
        foreach(var clip in controller.animationClips)lengths[clip.name]=clip.length;
        lastYaw=owner.transform.eulerAngles.y;
    }

    void MoveClip(string name,float duration=0){
        rig.SetFloat("Rate",duration>0?lengths[name]/duration:1f);
        if(locomotion==name)return;
        if(locomotion==null)rig.Play(name,0,0f);
        else rig.CrossFadeInFixedTime(name,.09f,0,0f);
        locomotion=name;
    }

    void Animate(float dt){
        var axes=owner.transform;
        float yaw=axes.eulerAngles.y;
        float delta=Mathf.DeltaAngle(lastYaw,yaw);
        lastYaw=yaw;
        var v=axes.InverseTransformDirection(owner.motor.velocity);
        v.y=0;
        float speed=v.magnitude;
        bool moving=speed>.25f;
        bool sprint=speed>5.55f;
        bool lateral=Mathf.Abs(v.x)>Mathf.Abs(v.z)*1.2f;
        stopTime-=dt;turnTime-=dt;
        if(running&&speed<4f)stopTime=.34f;
        running=speed>=4f&&(running||sprint);
        if(moving&&speed>=4f||owner.Airborne||owner.low)stopTime=0;
        if(owner.Traversal!=TraversalKind.None)MoveClip("Pack rifle aiming idle");
        else if(owner.Airborne){
            if(owner.vertical>4f)movingJump=moving;
            if(movingJump)MoveClip("Pack rifle jump",.68f);
            else if(owner.vertical>0)MoveClip("Jump Up",.33f);
            else MoveClip("Jump Down");
        }else{
            movingJump=false;
            if(owner.LandingTime>0){
                if(locomotion!="Jumping Down"){
                    locomotion="Jumping Down";
                    rig.CrossFadeInFixedTime(locomotion,.06f,0,lengths[locomotion]-.4f);
                }
                rig.SetFloat("Rate",.4f/Operator.LandingDuration);
            }
            else if(owner.low){
                rig.SetBool("Mirror",v.x<0);
                MoveClip(moving?"Walk Crouching Right":"Pistol Kneeling Idle");
            }
            else if(stopTime>0)MoveClip("Rifle Run To Stop",.34f);
            else if(!moving){
                if(dt>0&&Mathf.Abs(delta)>dt*55f&&turnTime<=0){
                    turn=Mathf.Abs(delta)>dt*220f?"Turning":delta<0?"Pack turn left":"Pack turning right 45 degrees";
                    turnTime=.32f;
                }
                MoveClip(turnTime>0?turn:"Pack rifle aiming idle",turnTime>0?.32f:0);
            }else if(lateral){
                if(aiming)MoveClip(v.x<0?"Pack strafe left":"Pack strafe right");
                else if(sprint)MoveClip(v.x<0?"Strafing (1)":"Strafing");
                else MoveClip(v.x<0?"Pack strafe (2)":"Pack strafe");
            }else if(v.z<0)MoveClip(speed>4?"Pack run backwards":"Pack walking backwards");
            else if(v.x< -speed*.35f&&!sprint)MoveClip("Walk Forward Left");
            else MoveClip(sprint?"Run Forward":speed>4?"Pack rifle run":"Pack walking");
        }

        string next=null;
        float duration=0;
        if(owner.Traversal==TraversalKind.None){
            if(Throwing){next="Pack toss grenade";duration=.56f;}
            else if(owner.Gun.finish>0){next="Pack reloading";duration=owner.Gun.duration;}
            else if(hitTime>0){next="Pack hit reaction";duration=.28f;}
            else if(shotTime>0){next=owner.low?"Firing Rifle (1)":aiming?"Pack firing rifle":"Firing Rifle";duration=.22f;}
        }
        hitTime-=dt;shotTime-=dt;
        if(next!=null&&(next!=action||fired&&next.Contains("iring"))){
            rig.SetFloat("ActionRate",lengths[next]/duration);
            rig.CrossFadeInFixedTime(next,.045f,1,0);
        }
        fired=false;
        action=next;
        rig.SetLayerWeight(1,Mathf.MoveTowards(rig.GetLayerWeight(1),next==null?0:1,dt*15));
    }

    public void Hit(){hitTime=.28f;}
    public void Die(){
        if(locomotion==null){owner.gameObject.SetActive(false);return;}
        owner.motor.enabled=false;
        prop.gameObject.SetActive(false);
        if(smoke)smoke.gameObject.SetActive(false);
        rig.SetLayerWeight(1,0);
        rig.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        MoveClip("Dying");
        Invoke(nameof(HideBody),lengths["Dying"]+.35f);
    }
    void HideBody()=>owner.gameObject.SetActive(false);
}
}
