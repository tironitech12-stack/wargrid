using System.Collections.Generic;
using UnityEngine;
namespace Wargrid {
public partial class Match {
    readonly Queue<GameObject> fallen=new();
    void Fall(Operator actor,Vector3 push){
        push.y=0;
        if(push.sqrMagnitude<.001f)push=-actor.transform.forward;
        actor.fallYaw=Mathf.Atan2(push.x,push.z)*Mathf.Rad2Deg;
        var view=operatorVisuals[actor.id];
        if(!view||!round)return;
        while(fallen.Count>0&&!fallen.Peek())fallen.Dequeue();
        while(fallen.Count>=2+scenery*2){
            var oldest=fallen.Dequeue();
            if(oldest)Destroy(oldest);
        }
        if(view.Collapse(round,push)){
            fallen.Enqueue(view.gameObject);
            Destroy(view.gameObject,scenery==0?2.5f:5f);
        }
    }
}
public sealed partial class OperatorPresentation {
    // Detach just the skin. Gameplay and network state remain on the inactive operator.
    internal bool Collapse(Transform parent,Vector3 push){
        if(!rig||!rig.isInitialized)return false;
        Transform Bone(HumanBodyBones id)=>rig.GetBoneTransform(id);
        var hips=Bone(HumanBodyBones.Hips);
        var chest=Bone(HumanBodyBones.Chest);
        var head=Bone(HumanBodyBones.Head);
        if(!hips||!chest||!head)return false;
        enabled=false;rig.enabled=false;
        transform.SetParent(parent,true);
        transform.name="Operador caído";
        foreach(var skin in GetComponentsInChildren<SkinnedMeshRenderer>())skin.updateWhenOffscreen=true;
        Vector3 velocity=Vector3.ClampMagnitude(owner.replicaVelocity!=Vector3.zero?owner.replicaVelocity:owner.motor.enabled?owner.motor.velocity:Vector3.zero,4)*.55f;

        Rigidbody Link(Transform bone,Vector3 end,float radius,float mass,Rigidbody previous,float limit){
            var body=bone.gameObject.AddComponent<Rigidbody>();
            body.mass=mass;body.linearVelocity=velocity;body.angularDamping=2;
            body.maxDepenetrationVelocity=2.5f;body.solverIterations=9;
            body.maxAngularVelocity=9;
            body.sleepThreshold=.025f;
            body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            body.interpolation=RigidbodyInterpolation.Interpolate;
            // Only scenery can collide with the visual skeleton.
            var axis=end-bone.position;
            var shape=new GameObject("Contato").transform;
            shape.SetParent(parent,false);
            shape.position=bone.position+axis*.5f;
            shape.rotation=Quaternion.FromToRotation(Vector3.up,axis.normalized);
            shape.SetParent(bone,true);
            shape.gameObject.layer=2;
            var cap=shape.gameObject.AddComponent<CapsuleCollider>();
            cap.radius=radius;cap.height=Mathf.Max(radius*2,axis.magnitude+radius*.45f);
            cap.excludeLayers=~Morro.Mask;
            if(previous){
                var joint=bone.gameObject.AddComponent<CharacterJoint>();
                joint.connectedBody=previous;joint.enableProjection=true;
                joint.lowTwistLimit=new SoftJointLimit{limit=-limit*.55f};
                joint.highTwistLimit=new SoftJointLimit{limit=limit*.55f};
                joint.swing1Limit=new SoftJointLimit{limit=limit};
                joint.swing2Limit=new SoftJointLimit{limit=limit*.75f};
            }
            return body;
        }
        var pelvis=Link(hips,Vector3.Lerp(hips.position,chest.position,.55f),.145f,12,null,0);
        var torso=Link(chest,head.position,.155f,18,pelvis,28);
        Link(head,head.position+Vector3.up*.14f,.115f,5,torso,32);
        void Limb(HumanBodyBones start,HumanBodyBones middle,HumanBodyBones end,bool leg){
            var a=Bone(start);var b=Bone(middle);var c=Bone(end);
            if(!a||!b||!c)return;
            var upper=Link(a,b.position,leg?.093f:.069f,leg?7:3,leg?pelvis:torso,leg?48:70);
            Link(b,c.position,leg?.073f:.058f,leg?4:2,upper,55);
        }
        Limb(HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot,true);
        Limb(HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot,true);
        Limb(HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand,false);
        Limb(HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,false);
        float impulse=owner.low?1.45f:owner.Airborne?1.85f:2.35f;
        torso.AddForceAtPosition(push.normalized*impulse,Vector3.Lerp(chest.position,head.position,.42f),ForceMode.VelocityChange);
        return true;
    }
}
}
