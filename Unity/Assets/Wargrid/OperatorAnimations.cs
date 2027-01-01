using UnityEngine;

namespace Wargrid {
public sealed partial class OperatorPresentation {
    float sprintBlend,sideWeight;
    float stride,aimWeight,settle,pulse,inspect,flinch,gait,LandingBlend,lastReload;
    internal void HitReaction(){flinch=1;inspect=0;}
    struct Contact {
        public Vector3 anchor;
        public float weight;
        public int frame;
    }
    Contact leftContact,rightContact;
    // Keep the imported locomotion state machine and its original forward axis.
    public void Pose(float lookPitch,bool ads,float speed,float dt){
        UpdateWeapon(dt);
        if(owner==Match.Instance.LocalActor&&Input.GetKeyDown(KeyCode.I)&&!ads&&!owner.Healing&&speed<.6f)inspect=2.3f;
        inspect=ads||speed>.65f||owner.Healing||reloadPose>0||IsSwapping||HandsOccupied||owner.Airborne?0:Mathf.Max(0,inspect-dt);
        flinch=Mathf.MoveTowards(flinch,0,dt*5.5f);
        var velocity=owner.replicaVelocity!=Vector3.zero?owner.replicaVelocity:owner.motor.velocity;
        float side=Vector3.Dot(velocity,owner.transform.right);
        float forward=Vector3.Dot(velocity,owner.transform.forward);
        sideWeight=Mathf.Lerp(sideWeight,Mathf.Clamp(side/5.25f,-1,1),1-Mathf.Exp(-13*dt));
        sprintBlend=Mathf.MoveTowards(sprintBlend,ads||owner.low||owner.Airborne?0:Mathf.InverseLerp(5.3f,7.6f,forward),dt*8);
        gait+=dt*(owner.low?7:12)*speed;
        LandingBlend=Mathf.MoveTowards(LandingBlend,owner.Airborne?1:0,dt*6);
        pitch=lookPitch;
        aimWeight=Mathf.MoveTowards(aimWeight,ads?1:0,dt*12);
        kick=Mathf.MoveTowards(kick,0f,dt*5f);
        pulse*=Mathf.Exp(-dt*19);
        settle=Mathf.Lerp(settle,pulse,1-Mathf.Exp(-dt*12));
        bool airPose=owner.Airborne||owner.LandingTime>0f;
        stride=owner.Airborne?0:Mathf.MoveTowards(stride,Mathf.Clamp01(speed),dt*(speed>stride?12:16));
        rig.SetFloat("Speed",stride);
        rig.SetBool("IsCrouching",owner.low&&!airPose);
        crouchPose?.Update(owner.low&&!airPose,!owner.Airborne,owner.replicaVelocity!=Vector3.zero?owner.replicaVelocity:owner.motor.velocity,dt);
    }
    public void Fire(){
        kick=1f;inspect=0;
        if(!owner.Gun.IsMelee)Match.Instance.Eject(owner,false);
        if(!owner.Gun.IsMelee)pulse=Mathf.Min(1.65f,pulse*.38f+(owner.Gun.Spec?.Kick??1f));
    }
    void Plant(AvatarIKGoal goal,ref Contact contact){
        var foot=rig.GetIKPosition(goal);
        if(owner.low||owner.Airborne||owner.LandingTime>0||owner.Traversal!=TraversalKind.None||
            stride<.06f||!Physics.Raycast(foot+Vector3.up*.22f,Vector3.down,out var ground,.42f,Morro.Mask,QueryTriggerInteraction.Ignore)){
            contact=default;rig.SetIKPositionWeight(goal,0);return;
        }
        float height=foot.y-ground.point.y;
        if(contact.frame!=Time.frameCount-1||contact.weight==0||(contact.anchor-foot).sqrMagnitude>.0324f){
            contact.anchor=foot;contact.weight=0;
        }
        contact.frame=Time.frameCount;
        float target=Mathf.InverseLerp(.18f,.085f,height);
        contact.weight=Mathf.MoveTowards(contact.weight,target,Time.deltaTime*18);
        var adjusted=foot+Vector3.ClampMagnitude(contact.anchor-foot,.065f);
        adjusted.y=Mathf.Max(foot.y,Mathf.Min(foot.y+.04f,ground.point.y+.08f));
        rig.SetIKPosition(goal,adjusted);
        rig.SetIKPositionWeight(goal,contact.weight*.72f);
    }
    public void Outfit(int style){
        var block=new MaterialPropertyBlock();
        foreach(var renderer in GetComponentsInChildren<SkinnedMeshRenderer>()){
            var mats=renderer.sharedMaterials;
            for(int i=0;i<mats.Length;i++){
                var mat=mats[i];if(!mat)continue;
                string name=mat.name.ToLowerInvariant();
                if(name.Contains("skin")||name.Contains("face")||name.Contains("eye")||name.Contains("pele"))continue;
                block.Clear();renderer.GetPropertyBlock(block,i);
                var tint=style==1?new Color(.79f,.87f,.77f):style==2?new Color(1.09f,.97f,.81f):Color.white;
                tint=Match.Instance.UniformLook(owner,tint);
                bool pack=name.Contains("bag")||name.Contains("pack")||name.Contains("mochila");
                if(pack)tint*=new Color(.76f,.81f,.86f);
                else if(!name.Contains("metal"))tint*=owner.team==0?new Color(.97f,1.06f,1.15f):new Color(1.15f,1.01f,.92f);
                string prop=mat.HasProperty("_BaseColor")?"_BaseColor":"_Color";
                if(mat.HasProperty(prop))block.SetColor(prop,mat.GetColor(prop)*tint);
                if(mat.HasProperty("_Glossiness"))block.SetFloat("_Glossiness",name.Contains("metal")?.48f:.19f);
                if(mat.HasProperty("_Smoothness"))block.SetFloat("_Smoothness",name.Contains("metal")?.48f:.19f);
                renderer.SetPropertyBlock(block,i);
            }
        }
    }
}
}
