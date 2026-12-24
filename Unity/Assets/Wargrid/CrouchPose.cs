using UnityEngine;

namespace Wargrid {
internal sealed class CrouchPose {
    const float Stride = 1.12f;
    const float Stance = .56f;
    const float KneeClearance = .105f;
    readonly Transform axes, hips;
    readonly Leg left, right;
    readonly float scale;
    Vector3 travel;
    float weight, locomotion, phase;

    sealed class Leg {
        public readonly Transform thigh, shin, foot;
        public readonly float upper, lower, sole, toeReach;
        public readonly Quaternion footRest;
        readonly System.Collections.Generic.List<Vector2> boot=new();
        public Leg(Animator rig, Transform axes, bool left, float scale,Vector3[] restVertices){
            thigh=rig.GetBoneTransform(left?HumanBodyBones.LeftUpperLeg:HumanBodyBones.RightUpperLeg);
            shin=rig.GetBoneTransform(left?HumanBodyBones.LeftLowerLeg:HumanBodyBones.RightLowerLeg);
            foot=rig.GetBoneTransform(left?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot);
            var toe=rig.GetBoneTransform(left?HumanBodyBones.LeftToes:HumanBodyBones.RightToes);
            upper=Vector3.Distance(thigh.position,shin.position);
            lower=Vector3.Distance(shin.position,foot.position);
            var footForward=Vector3.ProjectOnPlane(toe.position-foot.position,axes.up);
            toeReach=footForward.magnitude+.034f*scale;
            var flat=footForward.sqrMagnitude>.0001f?Quaternion.LookRotation(footForward,axes.up):axes.rotation;
            var inverse=Quaternion.Inverse(flat);
            footRest=inverse*foot.rotation;
            var ankle=foot.position;
            foreach(var vertex in restVertices){
                var local=inverse*(vertex-ankle);
                if(Mathf.Abs(local.x)<.125f*scale&&local.y<.085f*scale&&local.z>-.17f*scale&&local.z<.28f*scale){
                    boot.Add(new Vector2(local.y,local.z));
                    toeReach=Mathf.Max(toeReach,local.z);
                }
            }
            sole=boot.Count>0?GroundOffset(0):Mathf.Clamp(axes.InverseTransformPoint(ankle).y,.06f*scale,.145f*scale);
        }

        public float GroundOffset(float pitch){
            float c=Mathf.Cos(pitch*Mathf.Deg2Rad),s=Mathf.Sin(pitch*Mathf.Deg2Rad);
            float height=0;
            if(boot.Count==0)return sole*c+toeReach*s;
            foreach(var p in boot)height=Mathf.Max(height,p.y*s-p.x*c);
            return height;
        }

        public void Solve(Vector3 ankle,Vector3 bend,Quaternion rotation,float weight){
            var start=thigh.position;
            var axis=(ankle-start).normalized;
            var forward=Vector3.ProjectOnPlane(bend,axis).normalized;
            if(forward.sqrMagnitude<.01f)return;
            float distance=Mathf.Clamp(Vector3.Distance(ankle,start),Mathf.Abs(upper-lower)+.002f,upper+lower-.002f);
            float along=(upper*upper-lower*lower+distance*distance)/(2f*distance);
            float rise=Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
            var knee=start+axis*along+forward*rise;
            var tip=start+axis*distance;
            var oldThigh=thigh.localRotation;
            var oldShin=shin.localRotation;
            var oldFoot=foot.localRotation;
            thigh.rotation=Quaternion.FromToRotation(shin.position-start,knee-start)*thigh.rotation;
            shin.rotation=Quaternion.FromToRotation(foot.position-shin.position,tip-shin.position)*shin.rotation;
            foot.rotation=rotation*footRest;
            thigh.localRotation=Quaternion.Slerp(oldThigh,thigh.localRotation,weight);
            shin.localRotation=Quaternion.Slerp(oldShin,shin.localRotation,weight);
            foot.localRotation=Quaternion.Slerp(oldFoot,foot.localRotation,weight);
        }
    }

    public CrouchPose(Animator rig,Operator actor){
        axes=actor.transform;
        scale=actor.motor.height/1.87f;
        hips=rig.GetBoneTransform(HumanBodyBones.Hips);
        var skin=rig.GetComponentInChildren<SkinnedMeshRenderer>();
        var mesh=new Mesh();
        skin.BakeMesh(mesh);
        var vertices=mesh.vertices;
        var toWorld=skin.transform.localToWorldMatrix;
        for(int i=0;i<vertices.Length;i++)vertices[i]=toWorld.MultiplyPoint3x4(vertices[i]);
        if(Application.isPlaying)Object.Destroy(mesh);else Object.DestroyImmediate(mesh);
        left=new Leg(rig,axes,true,scale,vertices);
        right=new Leg(rig,axes,false,scale,vertices);
    }

    float StepDistance=>Mathf.Lerp(Stride,.86f,Mathf.Abs(travel.x))*scale;

    public void Update(bool crouching,bool grounded,Vector3 velocity,float dt){
        weight=Mathf.MoveTowards(weight,crouching&&grounded?1f:0f,dt*7f);
        var flat=Vector3.ProjectOnPlane(velocity,Vector3.up);
        if(crouching&&grounded&&flat.sqrMagnitude>.025f){
            var direction=axes.InverseTransformDirection(flat.normalized);
            travel=locomotion<.01f?direction:Vector3.Lerp(travel,direction,1f-Mathf.Exp(-dt*15f));
            locomotion=Mathf.MoveTowards(locomotion,1f,dt*8f);
            phase=Mathf.Repeat(phase+flat.magnitude*dt/StepDistance,1f);
        }else{
            locomotion=Mathf.MoveTowards(locomotion,0f,dt*6f);
            if(locomotion<=0f)phase=0f;
        }
    }

    public void ApplyTraversal(Operator actor){
        float t=actor.TraversalProgress;
        float tuck=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.07f,.45f,t))*(1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.76f,1f,t)));
        bool window=actor.Traversal==TraversalKind.Window,climb=actor.Traversal==TraversalKind.Climb;
        float over=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.46f,.81f,t));
        float lift=window?.39f:climb?.44f:.29f;
        float rear=climb?-.19f:-.30f;
        var a=axes.TransformPoint(new Vector3(-.16f,.13f+lift*tuck,Mathf.Lerp(.20f,.38f,over))*scale);
        var b=axes.TransformPoint(new Vector3(.16f,.12f+(lift-.12f)*tuck,Mathf.Lerp(rear,.04f,over))*scale);
        var toes=axes.rotation*Quaternion.Euler(Mathf.Lerp(0f,climb?27f:12f,tuck),0f,0f);
        left.Solve(a,axes.forward-axes.right*.20f,toes,tuck);
        right.Solve(b,axes.forward+axes.right*.20f,toes,tuck);
    }

    public Vector3 ApplyAir(Operator actor){
        var before=hips.position;
        float extension=Mathf.InverseLerp(1f,-9f,actor.vertical);
        float landing=actor.Airborne?0f:1f-actor.LandingTime/Operator.LandingDuration;
        float contact=Mathf.SmoothStep(0f,1f,landing/.18f);
        float recovery=Mathf.SmoothStep(0f,1f,(landing-.18f)/.82f);
        float compression=contact*(1f-recovery)*actor.LandingStrength;
        float blend=actor.Airborne?actor.AirBlend:1f-recovery;
        var pelvis=axes.TransformPoint(new Vector3(0,.91f-.19f*compression,.04f+.065f*compression)*scale);
        hips.position=Vector3.Lerp(before,pelvis,blend);
        AirFoot(left,-1f,Mathf.Lerp(.34f,.15f,extension),Mathf.Lerp(.37f,.08f,extension),contact,blend);
        AirFoot(right,1f,Mathf.Lerp(-.31f,-.17f,extension),Mathf.Lerp(.29f,.065f,extension),contact,blend);
        return hips.position-before;
    }

    void AirFoot(Leg leg,float side,float z,float lift,float contact,float blend){
        var foot=new Vector3(side*.15f,lift,z)*scale;
        var point=axes.TransformPoint(foot);
        if(contact>0f){
            var planted=Ground(axes.TransformPoint(new Vector3(side*.17f,0f,side<0f?.19f:-.12f)*scale));
            point=Vector3.Lerp(point,planted,contact);
        }
        float pitch=Mathf.Lerp(18f,0f,contact);
        var ankle=point+axes.up*leg.GroundOffset(pitch);
        var rotation=axes.rotation*Quaternion.Euler(pitch,side*6f,0f);
        leg.Solve(ankle,axes.forward+axes.right*side*.10f,rotation,blend);
    }

    public Vector3 Apply(){
        if(weight<=0f)return Vector3.zero;
        var before=hips.position;
        // Descansa no joelho direito. O tornozelo recua quase o comprimento da canela.
        float kneeY=Ground(axes.TransformPoint(new Vector3(.14f*scale,0,.12f*scale))).y+KneeClearance*scale;
        float kneeAhead=right.upper*.27f;
        float hipIdleY=kneeY+Mathf.Sqrt(right.upper*right.upper-kneeAhead*kneeAhead)-.078f*scale;
        float downstep=Mathf.Cos(phase*Mathf.PI*4f)*.022f*scale;
        float hipWalkY=axes.position.y+.635f*scale+downstep;
        var pelvis=axes.TransformPoint(new Vector3(0,0,Mathf.Lerp(-.035f,.025f,locomotion)*scale));
        pelvis.y=Mathf.Lerp(hipIdleY,hipWalkY,locomotion);
        hips.position=Vector3.Lerp(before,pelvis,weight);

        Place(left,-1f,.27f,0f,phase);
        var rightKnee=axes.InverseTransformPoint(right.thigh.position);
        float rearZ=rightKnee.z+kneeAhead-right.lower*.99f;
        Place(right,1f,rearZ/scale,48f,Mathf.Repeat(phase+.5f,1f));
        return hips.position-before;
    }

    void Place(Leg leg,float side,float idleZ,float idlePitch,float stepPhase){
        float sweep=StepDistance*Stance;
        float swing=Mathf.Clamp01((stepPhase-Stance)/(1f-Stance));
        float along=stepPhase<Stance?sweep*(.5f-stepPhase/Stance):sweep*(Mathf.SmoothStep(0,1,swing)-.5f);
        float lift=Mathf.Sin(swing*Mathf.PI)*.115f*locomotion*scale;
        var rest=new Vector3(side*.16f,0,idleZ)*scale;
        float stanceWidth=Mathf.Lerp(.175f,.27f,Mathf.Abs(travel.x));
        var stride=new Vector3(side*stanceWidth,0,.07f)*scale+travel*along;
        var basePoint=Ground(axes.TransformPoint(Vector3.Lerp(rest,stride,locomotion)));
        float footPitch=Mathf.Lerp(idlePitch,Mathf.Sin(swing*Mathf.PI)*-14f,locomotion);
        var facing=axes.rotation*Quaternion.Euler(0,side*8f,0);
        var tilt=facing*Quaternion.Euler(footPitch,0,0);
        var contact=new Vector3(0,-leg.sole,leg.toeReach);
        // Inclina o pé sobre a ponta em vez de girá-lo ao redor do tornozelo.
        var ankle=basePoint+facing*Vector3.forward*leg.toeReach-tilt*contact;
        ankle.y=basePoint.y+leg.GroundOffset(footPitch)+lift;
        leg.Solve(ankle,axes.forward+axes.right*side*.14f,tilt,weight);
    }

    Vector3 Ground(Vector3 point){
        if(Physics.Raycast(point+Vector3.up*.38f,Vector3.down,out var hit,.74f,Morro.Mask,QueryTriggerInteraction.Ignore)&&hit.normal.y>.55f)
            point.y=hit.point.y;
        return point;
    }
}
}
