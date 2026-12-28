using UnityEngine;

namespace Wargrid {
public sealed partial class OperatorPresentation : MonoBehaviour {
    Animator rig;
    Operator owner;
    Transform prop, smoke;
    GameObject[] weapons;
    Quaternion rightRest, leftRest;
    Quaternion heldRightRotation,heldLeftRotation;
    Transform rightShoulder,leftShoulder,rightHand,leftHand;
    SkinnedMeshRenderer gripSkin;
    int gripShape=-1;
    bool holding;
    float rightReach,leftReach;
    // Os três clipes Humanoid têm aproximadamente -35 graus de yaw no quadril.
    float ClipYawCorrection=>shooter?0f:35f;
    bool Throwing=>throwTime>=0f&&throwTime<.56f;
    float pitch, kick, throwTime=-1f;
    bool aiming;
    int shownSlot=-1,ikFrame=-1;
    public const float ReleaseTime=.24f;

    public bool Setup(Operator actor,Morro map,OperatorPresentation fitted=null){
        rig=GetComponent<Animator>();
        var skin=GetComponentInChildren<SkinnedMeshRenderer>();
        if(!rig||!skin||!rig.isHuman||!rig.runtimeAnimatorController)return false;
        owner=actor;
        SetupAnimations();
        rig.applyRootMotion=false;
        rig.cullingMode=actor.id==0?AnimatorCullingMode.AlwaysAnimate:AnimatorCullingMode.CullUpdateTransforms;
        rig.Rebind();
        rightHand=rig.GetBoneTransform(HumanBodyBones.RightHand);
        leftHand=rig.GetBoneTransform(HumanBodyBones.LeftHand);
        gripSkin=skin;
        if(rightHand&&leftHand)gripShape=GripHandMesh.Install(skin,rightHand,leftHand,transform);
        if(fitted){
            transform.localPosition=fitted.transform.localPosition;
            transform.localRotation=fitted.transform.localRotation;
            transform.localScale=fitted.transform.localScale;
        }else{
            if(!Fit(actor,skin))return false;
            transform.localRotation=Quaternion.AngleAxis(ClipYawCorrection,Vector3.up)*transform.localRotation;
        }
        rightShoulder=rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
        leftShoulder=rig.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        if(!rightShoulder||!leftShoulder||!rightHand||!leftHand)return false;
        rightReach=ArmReach(rightShoulder,rig.GetBoneTransform(HumanBodyBones.RightLowerArm),rightHand);
        leftReach=ArmReach(leftShoulder,rig.GetBoneTransform(HumanBodyBones.LeftLowerArm),leftHand);
        var bindSpace=Quaternion.Inverse(actor.transform.rotation*Quaternion.AngleAxis(ClipYawCorrection,Vector3.up));
        rightRest=Quaternion.FromToRotation(Vector3.right,Vector3.forward)*bindSpace*rightHand.rotation;
        leftRest=Quaternion.FromToRotation(Vector3.left,Vector3.forward)*bindSpace*leftHand.rotation;
        prop=new GameObject("Visual da arma").transform;prop.SetParent(actor.transform,false);
        weapons=new GameObject[3];
        palette=map;
        if(actor.id==0){heldThrowables[0]=BuildSmoke(map,actor.transform);heldThrowables[0].gameObject.SetActive(false);}
        crouchPose=new CrouchPose(rig,actor);
        AddTeamPatches(actor,map);
        UpdateWeapon();
        foreach(var renderer in actor.suit.GetComponentsInChildren<Renderer>(true))renderer.enabled=false;
        Pose(0,false,0,0);
        return true;
    }
    static float ArmReach(Transform shoulder,Transform elbow,Transform hand){
        return elbow?(Vector3.Distance(shoulder.position,elbow.position)+Vector3.Distance(elbow.position,hand.position))*.94f:
            Vector3.Distance(shoulder.position,hand.position)*.94f;
    }

    Morro palette;
    bool Fit(Operator actor,SkinnedMeshRenderer skin){
        var front=actor.transform.InverseTransformDirection(
            rig.GetBoneTransform(HumanBodyBones.LeftToes).position-rig.GetBoneTransform(HumanBodyBones.LeftFoot).position+
            rig.GetBoneTransform(HumanBodyBones.RightToes).position-rig.GetBoneTransform(HumanBodyBones.RightFoot).position);
        if(new Vector2(front.x,front.z).sqrMagnitude>.00001f)
            transform.localRotation=Quaternion.AngleAxis(-Mathf.Atan2(front.x,front.z)*Mathf.Rad2Deg,Vector3.up)*transform.localRotation;
        var baked=new Mesh();
        skin.BakeMesh(baked);
        float min=float.PositiveInfinity,max=float.NegativeInfinity;
        foreach(var v in baked.vertices){
            float y=actor.transform.InverseTransformPoint(skin.transform.TransformPoint(v)).y;
            min=Mathf.Min(min,y);max=Mathf.Max(max,y);
        }
        Destroy(baked);
        if(!(max-min>.01f))return false;
        float scale=actor.motor.height/(max-min);
        transform.localScale*=scale;
        transform.localPosition-=Vector3.up*min*scale;
        return true;
    }

    void AddTeamPatches(Operator actor,Morro map){
        string color=actor.team==0?"55B9EF":"F36849";
        var chest=rig.GetBoneTransform(HumanBodyBones.Chest);
        if(!chest)return;
        var patch=map.Part(actor.transform,new Vector3(0,1.36f,-.28f),new Vector3(.135f,.035f,.025f),color);
        patch.name="Faixa da equipe";
        patch.SetParent(chest,true);
        var front=map.Part(actor.transform,new Vector3(0,1.37f,.205f),new Vector3(.115f,.03f,.027f),color);
        front.name="Faixa frontal da equipe";
        front.SetParent(chest,true);
    }

    void UpdateWeapon(){
        if(shownSlot==owner.slot)return;
        if(shownSlot>=0)weapons[shownSlot].SetActive(false);
        shownSlot=owner.slot;
        if(!weapons[shownSlot])weapons[shownSlot]=BuildWeapon(palette,prop,shownSlot).gameObject;
        weapons[shownSlot].SetActive(true);
    }

    CrouchPose crouchPose;

    public void Pose(float lookPitch,bool ads,float speed,float dt){
        UpdateWeapon();
        pitch=lookPitch;aiming=ads;kick=Mathf.MoveTowards(kick,0f,dt*5f);
        if(shooter){Animate(dt);return;}
        bool airPose=owner.Airborne||owner.LandingTime>0f;
        rig.SetFloat("Speed",owner.Airborne?0f:speed);
        rig.SetBool("IsCrouching",owner.low&&!airPose);
        crouchPose?.Update(owner.low&&!airPose,!owner.Airborne,owner.motor.velocity,dt);
    }
    public void Fire(){kick=1f;shotTime=.22f;fired=true;}
    readonly Transform[] heldThrowables=new Transform[4];
    public void PrepareThrowVisual(int type){
        if(smoke)smoke.gameObject.SetActive(false);
        if(!heldThrowables[type])
            heldThrowables[type]=BuildThrowable(palette,owner.transform,type);
        smoke=heldThrowables[type];
        smoke.gameObject.SetActive(false);
    }
    public void ThrowPose(float elapsed){throwTime=elapsed;}

    void TraversalIK(){
        float t=owner.TraversalProgress;
        bool climb=owner.Traversal==TraversalKind.Climb, window=owner.Traversal==TraversalKind.Window;
        float tuck=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.04f,.42f,t))*(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.77f,1f,t)));
        float lean=window?59f:climb?34f:41f;
        var axes=owner.transform;
        rig.bodyPosition+=axes.forward*(tuck*.10f)-Vector3.up*(tuck*(window?.42f:climb?.24f:.32f));
        rig.bodyRotation=Quaternion.AngleAxis(lean*tuck,axes.right)*rig.bodyRotation;
        float grip=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.03f,climb?.16f:.26f,t))*(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(climb?.51f:.47f,.74f,t)));
        var edge=owner.TraversalContact+owner.TraversalForward*.045f+Vector3.up*.025f;
        var left=edge-axes.right*(window?.22f:.26f);
        var right=edge+axes.right*(window?.22f:.26f);
        rig.SetIKPositionWeight(AvatarIKGoal.LeftHand,grip);
        rig.SetIKPositionWeight(AvatarIKGoal.RightHand,grip*(climb||window?1f:.35f));
        rig.SetIKRotationWeight(AvatarIKGoal.LeftHand,grip*.75f);
        rig.SetIKRotationWeight(AvatarIKGoal.RightHand,grip*(climb||window?.75f:.25f));
        rig.SetIKPosition(AvatarIKGoal.LeftHand,left);
        rig.SetIKPosition(AvatarIKGoal.RightHand,right);
        var palm=axes.rotation*Quaternion.Euler(24f,0f,0f);
        rig.SetIKRotation(AvatarIKGoal.LeftHand,palm*leftRest);
        rig.SetIKRotation(AvatarIKGoal.RightHand,palm*rightRest);
        rig.SetIKHintPositionWeight(AvatarIKHint.LeftElbow,0f);
        rig.SetIKHintPositionWeight(AvatarIKHint.RightElbow,0f);
    }

    void OnAnimatorIK(int layer){
        if(!owner||!owner.Alive)return;
        ikFrame=Time.frameCount;
        if(owner.Traversal!=TraversalKind.None){
            holding=false;prop.gameObject.SetActive(false);
            if(smoke)smoke.gameObject.SetActive(false);
            TraversalIK();return;
        }
        bool throwing=Throwing;
        prop.gameObject.SetActive(!throwing);
        if(smoke)smoke.gameObject.SetActive(throwing&&throwTime<ReleaseTime);
        var shoulder=rightShoulder.position;
        var other=leftShoulder.position;
        var axes=owner.transform;
        float angle=Mathf.Clamp(pitch,-48f,48f);
        var rotation=axes.rotation*Quaternion.Euler(angle-5f*kick+(aiming?0:7f),aiming?0:-10f,0);
        var grip=shoulder+axes.right*.04f+axes.rotation*Quaternion.Euler(angle,0,0)*new Vector3(0,aiming?-.14f:-.19f,.24f-kick*.04f);
        if(throwing){
            var ready=shoulder+axes.rotation*new Vector3(.13f,.02f,.21f);
            var wind=shoulder+axes.rotation*new Vector3(.18f,.29f,-.15f);
            var outPose=shoulder+axes.rotation*new Vector3(.12f,.16f,.43f);
            var end=shoulder+axes.rotation*new Vector3(.10f,-.24f,.24f);
            grip=throwTime<.14f?Vector3.Lerp(ready,wind,Mathf.SmoothStep(0,1,throwTime/.14f)):
                throwTime<ReleaseTime?Vector3.Lerp(wind,outPose,Mathf.SmoothStep(0,1,(throwTime-.14f)/(ReleaseTime-.14f))):
                Vector3.Lerp(outPose,end,Mathf.SmoothStep(0,1,(throwTime-ReleaseTime)/(.56f-ReleaseTime)));
        }
        holding=!throwing;
        if(!holding){
            grip=shoulder+Vector3.ClampMagnitude(grip-shoulder,rightReach);
            prop.SetPositionAndRotation(grip,rotation);
            var freeHand=other+axes.rotation*new Vector3(-.07f,-.23f,.16f);
            freeHand=other+Vector3.ClampMagnitude(freeHand-other,leftReach);
            SetHand(AvatarIKGoal.RightHand,AvatarIKHint.RightElbow,grip,rotation*Quaternion.Euler(0,0,-48f)*rightRest,shoulder+axes.rotation*new Vector3(.21f,-.29f,-.05f),.8f);
            SetHand(AvatarIKGoal.LeftHand,AvatarIKHint.LeftElbow,freeHand,rotation*Quaternion.Euler(0,0,48f)*leftRest,other+axes.rotation*new Vector3(-.24f,-.30f,.04f),.8f);
            return;
        }

        // A mão direita segue a linha do antebraço; o arco dos dedos fecha para dentro.
        var rightPose=Quaternion.LookRotation(new Vector3(-.34f,-.16f,.93f),new Vector3(.96f,.23f,0f));
        var leftPose=shownSlot==1?Quaternion.LookRotation(new Vector3(.86f,.10f,.50f),new Vector3(.2f,-.58f,-.8f)):
            Quaternion.LookRotation(new Vector3(.87f,.24f,.43f),Vector3.down);
        var scale=transform.lossyScale.x;
        var rightPalm=new Vector3(.042f,-.046f,-.037f);
        var leftPalm=shownSlot switch {
            1=>new Vector3(-.045f,-.067f,-.010f),
            2=>new Vector3(-.041f,.002f,.193f),
            _=>new Vector3(-.041f,.002f,.236f)
        };
        var rightWrist=rotation*(rightPalm-rightPose*new Vector3(0,0,.050f)*scale);
        var leftWrist=rotation*(leftPalm-leftPose*new Vector3(-.011f,0,.049f)*scale);
        for(int i=0;i<3;i++){
            grip=shoulder+Vector3.ClampMagnitude(grip+rightWrist-shoulder,rightReach)-rightWrist;
            grip=other+Vector3.ClampMagnitude(grip+leftWrist-other,leftReach)-leftWrist;
        }
        prop.SetPositionAndRotation(grip,rotation);
        heldRightRotation=rotation*rightPose*rightRest;
        heldLeftRotation=rotation*leftPose*leftRest;
        SetHand(AvatarIKGoal.RightHand,AvatarIKHint.RightElbow,grip+rightWrist,heldRightRotation,shoulder+axes.rotation*new Vector3(.15f,-.30f,-.08f),0f);
        if(action=="Pack reloading")return;
        SetHand(AvatarIKGoal.LeftHand,AvatarIKHint.LeftElbow,grip+leftWrist,heldLeftRotation,other+axes.rotation*new Vector3(-.14f,-.31f,.06f),0f);
    }

    void LateUpdate(){
        if(!owner||!owner.Alive||ikFrame!=Time.frameCount)return;
        // O Animator resolve o alcance; aplicar a orientação aos ossos finais evita a
        // diferença de eixos entre seus alvos humanoides e as palmas desta malha.
        if(holding){rightHand.rotation=heldRightRotation;if(action!="Pack reloading")leftHand.rotation=heldLeftRotation;}
        if(gripShape>=0)gripSkin.SetBlendShapeWeight(gripShape,holding?100f:0f);
        if(crouchPose!=null&&rig.isInitialized){
            if(owner.Traversal!=TraversalKind.None)crouchPose.ApplyTraversal(owner);
            else if(locomotion==null)prop.position+=owner.Airborne||owner.LandingTime>0f?crouchPose.ApplyAir(owner):crouchPose.Apply();
        }
        if(!smoke||!smoke.gameObject.activeSelf)return;
        smoke.SetPositionAndRotation(Vector3.Lerp(rightHand.position,prop.position,.4f)+owner.transform.forward*.045f,owner.transform.rotation);
    }

    void SetHand(AvatarIKGoal hand,AvatarIKHint elbow,Vector3 position,Quaternion rotation,Vector3 hint,float rotationWeight){
        rig.SetIKPositionWeight(hand,1);rig.SetIKRotationWeight(hand,rotationWeight);
        rig.SetIKPosition(hand,position);rig.SetIKRotation(hand,rotation);
        rig.SetIKHintPositionWeight(elbow,.75f);rig.SetIKHintPosition(elbow,hint);
    }

    static Transform BuildWeapon(Morro map,Transform parent,int slot)=>WeaponVisuals.Build(map,parent,slot);

    public static Transform BuildThrowable(Morro map,Transform parent,int type){
        if(type==0)return BuildSmoke(map,parent);
        var root=new GameObject(type==1?"Molotov":type==2?"Flash":"Frag").transform;
        root.SetParent(parent,false);
        Transform Part(string name,PrimitiveType shape,Vector3 position,Vector3 size,string color){
            var part=map.Part(root,position,size,color,shape);
            part.name=name;
            return part;
        }
        switch(type){
            case 1:
                Part("Garrafa âmbar",PrimitiveType.Cylinder,new(0,-.027f,0),new(.094f,.081f,.094f),"955126");
                Part("Ombro da garrafa",PrimitiveType.Sphere,new(0,.045f,0),new(.092f,.074f,.092f),"955126");
                Part("Gargalo",PrimitiveType.Cylinder,new(0,.090f,0),new(.045f,.038f,.045f),"A66434");
                Part("Rótulo laranja",PrimitiveType.Cylinder,new(0,-.029f,0),new(.096f,.034f,.096f),"E8A350");
                Part("Pano",PrimitiveType.Cube,new(.014f,.133f,0),new(.044f,.069f,.043f),"D8C4A3").localEulerAngles=new(11,18,-28);
                break;
            case 2:
                Part("Cápsula clara",PrimitiveType.Cylinder,Vector3.zero,new(.091f,.090f,.091f),"C9D6DE");
                Part("Faixa ciano",PrimitiveType.Cylinder,new(0,.027f,0),new(.094f,.021f,.094f),"33BDD2");
                Part("Base escura",PrimitiveType.Cylinder,new(0,-.084f,0),new(.104f,.014f,.104f),"344758");
                Part("Topo escuro",PrimitiveType.Cylinder,new(0,.085f,0),new(.104f,.014f,.104f),"344758");
                Part("Marca ciano",PrimitiveType.Cube,new(0,.102f,0),new(.039f,.017f,.042f),"76D8E9");
                for(int i=0;i<4;i++){
                    var radial=Quaternion.Euler(0,90*i,0);
                    Part("Detalhe azul",PrimitiveType.Cube,radial*new Vector3(0,-.027f,.046f),new(.021f,.038f,.009f),"314D60").localRotation=radial;
                }
                break;
            default:
                Part("Corpo verde-oliva",PrimitiveType.Sphere,new(0,-.010f,0),new(.130f,.158f,.130f),"566942");
                for(int i=0;i<6;i++){
                    var radial=Quaternion.Euler(0,60*i,0);
                    Part("Relevo superior",PrimitiveType.Cube,radial*new Vector3(0,.013f,.055f),new(.047f,.038f,.024f),"657950").localRotation=radial;
                    Part("Relevo inferior",PrimitiveType.Cube,radial*new Vector3(0,-.034f,.053f),new(.044f,.033f,.024f),"485C39").localRotation=radial;
                }
                Part("Topo grafite",PrimitiveType.Cylinder,new(0,.074f,0),new(.062f,.022f,.062f),"343B38");
                Part("Marca amarela",PrimitiveType.Cube,new(.018f,.093f,.005f),new(.046f,.023f,.031f),"D5AD51").localEulerAngles=new(0,-22,0);
                break;
        }
        return root;
    }

    public static Transform BuildSmoke(Morro map,Transform parent){
        var root=new GameObject("Granada de fumaça").transform;root.SetParent(parent,false);
        map.Part(root,Vector3.zero,new(.103f,.066f,.103f),"59625D",PrimitiveType.Cylinder);
        map.Part(root,new(0,.041f,0),new(.112f,.014f,.112f),"2C3538",PrimitiveType.Cylinder);
        map.Part(root,new(0,-.051f,0),new(.111f,.014f,.111f),"2C3538",PrimitiveType.Cylinder);
        map.Part(root,new(0,.012f,0),new(.107f,.009f,.107f),"BDBCAE",PrimitiveType.Cylinder);
        map.Part(root,new(0,.077f,0),new(.057f,.026f,.057f),"D39B39",PrimitiveType.Cylinder);
        return root;
    }
}
}
