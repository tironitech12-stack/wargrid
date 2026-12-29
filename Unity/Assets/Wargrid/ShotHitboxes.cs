using UnityEngine;

namespace Wargrid {
internal sealed class ShotHitboxes {
    readonly Operator actor;
    readonly Transform head,hips,neck;
    readonly Transform[] joints;

    internal ShotHitboxes(Operator actor,Animator rig){
        this.actor=actor;
        if(!rig)return;
        head=rig.GetBoneTransform(HumanBodyBones.Head);
        hips=rig.GetBoneTransform(HumanBodyBones.Hips);
        neck=rig.GetBoneTransform(HumanBodyBones.Neck);
        if(!neck)neck=head;
        joints=new[]{rig.GetBoneTransform(HumanBodyBones.LeftUpperArm),rig.GetBoneTransform(HumanBodyBones.LeftLowerArm),rig.GetBoneTransform(HumanBodyBones.LeftHand),
            rig.GetBoneTransform(HumanBodyBones.RightUpperArm),rig.GetBoneTransform(HumanBodyBones.RightLowerArm),rig.GetBoneTransform(HumanBodyBones.RightHand),
            rig.GetBoneTransform(HumanBodyBones.LeftUpperLeg),rig.GetBoneTransform(HumanBodyBones.LeftLowerLeg),rig.GetBoneTransform(HumanBodyBones.LeftFoot),
            rig.GetBoneTransform(HumanBodyBones.RightUpperLeg),rig.GetBoneTransform(HumanBodyBones.RightLowerLeg),rig.GetBoneTransform(HumanBodyBones.RightFoot)};
    }

    internal struct Impact {
        public float distance;
        public HitRegion region;
    }

    internal bool Trace(Vector3 origin,Vector3 direction,float limit,out Impact impact){
        var best=new Impact{distance=limit};
        var offset=actor.Pos+Vector3.up*.95f-origin;
        float projected=Mathf.Clamp(Vector3.Dot(offset,direction),0f,limit);
        if((offset-direction*projected).sqrMagnitude>=1.65f*1.65f){impact=best;return false;}

        void Box(Matrix4x4 worldToLocal,Vector3 size,HitRegion region){
            var localDirection=worldToLocal.MultiplyVector(direction);
            float scale=localDirection.magnitude;
            if(scale<.00001f)return;
            var ray=new Ray(worldToLocal.MultiplyPoint3x4(origin),localDirection/scale);
            if(new Bounds(Vector3.zero,size).IntersectRay(ray,out float distance)&&distance>=0f&&distance<best.distance*scale)
                best=new Impact{distance=distance/scale,region=region};
        }
        void LocalBox(Transform frame,Vector3 center,Vector3 size,Quaternion rotation,HitRegion region)=>
            Box(Matrix4x4.TRS(center,rotation,Vector3.one).inverse*frame.worldToLocalMatrix,size,region);
        void WorldBox(Vector3 center,Vector3 size,Quaternion rotation,HitRegion region)=>
            Box(Matrix4x4.TRS(center,rotation,Vector3.one).inverse,size,region);
        void Segment(Transform a,Transform b,float width,HitRegion region){
            if(!a||!b)return;
            var axis=b.position-a.position;
            if(axis.sqrMagnitude<.000001f)return;
            WorldBox((a.position+b.position)*.5f,new(width,axis.magnitude+width*.4f,width),Quaternion.FromToRotation(Vector3.up,axis),region);
        }

        if(head&&hips&&neck&&joints[0]&&joints[3]){
            var up=neck.position-hips.position;
            var forward=Vector3.Cross(joints[3].position-joints[0].position,up);
            var torsoRotation=forward.sqrMagnitude>.000001f?Quaternion.LookRotation(forward,up):actor.transform.rotation;
            WorldBox((hips.position+neck.position)*.5f,new(.50f,up.magnitude+.10f,.44f),torsoRotation,HitRegion.Chest);
            WorldBox(head.position+head.up*.085f,new(.30f,.32f,.30f),head.rotation,HitRegion.Head);
            for(int i=0;i<joints.Length;i+=3){
                bool arm=i<6;
                var region=arm?HitRegion.Arms:HitRegion.Legs;
                Segment(joints[i],joints[i+1],arm?.21f:.26f,region);
                Segment(joints[i+1],joints[i+2],arm?.17f:.20f,region);
                var end=joints[i+2];
                if(end)WorldBox(end.position+(arm?Vector3.zero:actor.transform.forward*.06f),arm?new(.16f,.16f,.16f):new(.23f,.15f,.30f),end.rotation,region);
            }
        }else{
            var suit=actor.suit;
            LocalBox(suit,new(0,1.21f,0),new(.59f,.60f,.47f),Quaternion.identity,HitRegion.Chest);
            LocalBox(suit,new(0,1.68f,0),new(.41f,.40f,.41f),Quaternion.identity,HitRegion.Head);
            for(int side=-1;side<=1;side+=2){
                LocalBox(suit,new(side*.347f,1.35f,.11f),new(.19f,.23f,.43f),Quaternion.Euler(22,0,0),HitRegion.Arms);
                LocalBox(suit,new(side*.30f,1.26f,.38f),new(.16f,.16f,.39f),Quaternion.Euler(-18,side<0?45:-15,0),HitRegion.Arms);
                var leg=side<0?actor.left:actor.right;
                LocalBox(leg,new(0,-.42f,0),new(.27f,.84f,.32f),Quaternion.identity,HitRegion.Legs);
                LocalBox(leg,new(0,-.82f,.045f),new(.28f,.19f,.43f),Quaternion.identity,HitRegion.Legs);
            }
        }
        impact=best;
        return best.distance<limit;
    }
}
}
