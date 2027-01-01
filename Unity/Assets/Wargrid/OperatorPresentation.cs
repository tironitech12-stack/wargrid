using UnityEngine;

namespace Wargrid {
public sealed partial class OperatorPresentation : MonoBehaviour {
    Animator rig;
    Operator owner;
    Transform prop,smoke,pistolMount,primaryBackMount,secondaryBackMount;
    GameObject[] weapons;
    Quaternion rightRest, leftRest;
    Quaternion heldRightRotation,heldLeftRotation;
    Transform rightShoulder,leftShoulder,rightHand,leftHand;
    SkinnedMeshRenderer gripSkin;
    int gripShape=-1;
    bool holding;
    float rightReach,leftReach;
    // Os trÃªs clipes Humanoid tÃªm aproximadamente -35 graus de yaw no quadril.
    const float ClipYawCorrection=35f;
    float pitch, kick, throwTime=-1f;
    int shownSlot=-1,ikFrame=-1;
    public const float ReleaseTime=.24f;
    System.Func<string,GameObject> importedWeaponPrefab;

    public bool Setup(Operator actor,Morro map,OperatorPresentation fitted=null,System.Func<string,GameObject> importedWeaponPrefab=null){
        this.importedWeaponPrefab=importedWeaponPrefab;
        rig=GetComponent<Animator>();
        var skin=GetComponentInChildren<SkinnedMeshRenderer>();
        if(!rig||!skin||!rig.isHuman||!rig.runtimeAnimatorController)return false;
        owner=actor;
        rig.applyRootMotion=false;
        rig.cullingMode=(actor.id==0||actor.humanPlayer)?AnimatorCullingMode.AlwaysAnimate:AnimatorCullingMode.CullUpdateTransforms;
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
        prop.SetPositionAndRotation(rightHand.position,actor.transform.rotation);
        weapons=new GameObject[3];
        palette=map;
        if((actor.id==0||actor.humanPlayer)){heldThrowables[0]=BuildSmoke(map,actor.transform);heldThrowables[0].gameObject.SetActive(false);}
        crouchPose=new CrouchPose(rig,actor);
        AddTeamPatches(actor,map);
        Outfit(0);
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

    internal void RepaintWeapons(){
        foreach(var weapon in weapons)if(weapon)Match.Instance.WeaponLook(owner,weapon);
    }
    readonly Transform[] teamBands=new Transform[2],bandElbows=new Transform[2];
    void UpdateBands(){
        for(int i=0;i<2;i++){
            var band=teamBands[i];if(!band)continue;
            var arm=i==0?leftShoulder:rightShoulder;
            var delta=bandElbows[i].position-arm.position;
            if(delta.sqrMagnitude>.0001f)band.SetPositionAndRotation(arm.position+delta*.43f,Quaternion.FromToRotation(Vector3.up,delta.normalized));
        }
    }
    void AddTeamPatches(Operator actor,Morro map){
        string color=actor.team==0?"55B9EF":"F36849";
        var chest=rig.GetBoneTransform(HumanBodyBones.Chest);
        if(!chest)return;
        var patch=map.Part(actor.transform,new Vector3(0,1.36f,-.28f),new Vector3(.135f,.035f,.025f),color);
        patch.name="Faixa da equipe";
        for(int i=-1;i<=1;i+=2){
            var arm=rig.GetBoneTransform(i<0?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
            var elbow=rig.GetBoneTransform(i<0?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
            if(!arm||!elbow)continue;
            var band=map.Part(actor.transform,Vector3.zero,new Vector3(.132f,.023f,.132f),color,PrimitiveType.Cylinder);
            int index=i<0?0:1;
            teamBands[index]=band;bandElbows[index]=elbow;band.name="Braçadeira";
        }
        patch.SetParent(chest,true);
        var front=map.Part(actor.transform,new Vector3(0,1.37f,.205f),new Vector3(.115f,.03f,.027f),color);
        front.name="Faixa frontal da equipe";
        front.SetParent(chest,true);
    }

    bool Throwing=>throwTime>=0f&&throwTime<.56f;
    public bool HandsOccupied=>Throwing||owner&&owner.Traversal!=TraversalKind.None;

    void SetupWeaponMounts(){
        var hips=rig.GetBoneTransform(HumanBodyBones.Hips);
        var chest=rig.GetBoneTransform(HumanBodyBones.Chest);
        if(!chest)chest=rig.GetBoneTransform(HumanBodyBones.Spine);
        if(!chest)chest=owner.transform;
        var thigh=rig.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        var knee=rig.GetBoneTransform(HumanBodyBones.RightLowerLeg);
        var up=hips&&chest!=owner.transform?(chest.position-hips.position).normalized:owner.transform.up;
        var right=Vector3.ProjectOnPlane(rightShoulder.position-leftShoulder.position,up).normalized;
        if(up.sqrMagnitude<.5f||right.sqrMagnitude<.5f){up=owner.transform.up;right=owner.transform.right;}
        var forward=Vector3.Cross(right,up).normalized;

        Transform Socket(string label,Transform bone,Vector3 position,Quaternion rotation){
            var socket=new GameObject(label).transform;
            socket.SetPositionAndRotation(position,rotation);
            socket.SetParent(bone,true);
            return socket;
        }
        var backRotation=Quaternion.LookRotation(-up+right*.44f,-forward);
        primaryBackMount=Socket("Arma longa â€¢ costas",chest,chest.position+up*.085f-right*.12f-forward*.295f,backRotation);
        // Legacy bot kits have a second long gun; offset it instead of stacking both models.
        secondaryBackMount=Socket("Arma longa extra â€¢ costas",chest,chest.position+up*.015f+right*.145f-forward*.32f,backRotation);
        if(!thigh)thigh=hips?hips:owner.transform;
        var down=knee?(knee.position-thigh.position).normalized:-up;
        if(down.sqrMagnitude<.5f)down=-up;
        var holsterOrigin=thigh.position+right*.165f+down*.105f+forward*.032f;
        // The pistol grip extends along local -Y. Point that axis away from the leg.
        pistolMount=Socket("Coldre â€¢ coxa direita",thigh,holsterOrigin,Quaternion.LookRotation(down,-right));
        BuildHolsterArt(pistolMount);
        var hanger=Socket("Presilha â€¢ cintura",hips?hips:thigh,thigh.position+right*.150f-up*.035f+forward*.020f,Quaternion.LookRotation(forward,up));
        HolsterPiece(hanger,"Fita de nylon",new(0,-.006f,0),new(.032f,.131f,.014f),"303339");
        HolsterPiece(hanger,"Costura central",new(0,-.014f,.008f),new(.009f,.093f,.003f),"434950");
        HolsterPiece(hanger,"Fivela da cintura",new(0,.043f,.010f),new(.042f,.027f,.015f),"565D63");
        HolsterPiece(hanger,"Trava da fivela",new(0,.043f,.018f),new(.026f,.013f,.003f),"272B30");
    }

    void HolsterPiece(Transform parent,string label,Vector3 center,Vector3 size,string color,float yaw=0f){
        var piece=palette.Part(parent,center,size,color);
        piece.name=label;
        piece.localRotation=Quaternion.Euler(0f,yaw,0f);
    }

    void BuildHolsterArt(Transform mount){
        const string shell="272D34",rim="464E55",nylon="34393E",hardware="777F83";
        // The slide occupies +Y; keep the outer face on -Y and the mouth below the grip.
        HolsterPiece(mount,"Placa de coxa",new(0,.132f,.129f),new(.109f,.016f,.178f),"24292E");
        HolsterPiece(mount,"Painel moldado",new(0,.018f,.129f),new(.088f,.014f,.141f),shell);
        for(int side=-1;side<=1;side+=2){
            HolsterPiece(mount,"Parede lateral",new(side*.051f,.073f,.128f),new(.014f,.111f,.137f),shell,side*-2f);
            HolsterPiece(mount,"Borda da boca",new(side*.051f,.055f,.060f),new(.019f,.079f,.014f),rim);
            HolsterPiece(mount,"Friso do casco",new(side*.035f,.010f,.139f),new(.005f,.004f,.099f),rim);
            HolsterPiece(mount,"Rebite",new(side*.032f,.009f,.175f),new(.009f,.004f,.009f),hardware);
        }
        HolsterPiece(mount,"Acabamento da boca",new(0,.014f,.061f),new(.093f,.012f,.014f),rim);
        HolsterPiece(mount,"Ponteira chanfrada",new(0,.023f,.199f),new(.075f,.017f,.020f),shell);
        for(int i=0;i<2;i++){
            float z=.086f+i*.082f;
            HolsterPiece(mount,"Cinta de nylon",new(0,.147f,z),new(.167f,.010f,.023f),nylon);
            HolsterPiece(mount,"Passante lateral",new(.077f,.137f,z),new(.027f,.017f,.028f),rim);
            HolsterPiece(mount,"Costura da cinta",new(-.059f,.141f,z-.007f),new(.029f,.003f,.003f),"61676A");
        }
    }

    const float StowTime=.16f, ReachTime=.09f, DrawTime=.20f;
    int swapFrom=-1;
    float swapTime;
    Vector3 swapStartPosition;
    Quaternion swapStartRotation;
    public bool IsSwapping=>owner&&(owner.id==0||owner.humanPlayer)&&(swapFrom>=0||shownSlot>=0&&shownSlot!=owner.slot);

    Transform StowedMount(int slot){
        var weapon=owner.guns[slot];
        if(weapon.IsMelee)return null;
        bool sidearm=weapon.Spec!=null?weapon.Spec.Group==WeaponGroup.Pistols:slot==1;
        return sidearm?pistolMount:slot==0?primaryBackMount:secondaryBackMount;
    }

    void UpdateWeapon(float dt=0f){
        if(!primaryBackMount)SetupWeaponMounts();
        if(HandsOccupied)swapFrom=-1;
        else if(shownSlot>=0&&shownSlot!=owner.slot&&(owner.id==0||owner.humanPlayer)){
            swapFrom=shownSlot;swapTime=0f;kick=pulse=settle=0f;
            swapStartPosition=owner.transform.InverseTransformPoint(prop.position);
            swapStartRotation=Quaternion.Inverse(owner.transform.rotation)*prop.rotation;
        }else if(swapFrom>=0){
            swapTime+=dt;
            if(swapTime>=StowTime+ReachTime+DrawTime)swapFrom=-1;
        }
        shownSlot=owner.slot;
        int inHand=HandsOccupied?-1:swapFrom<0?shownSlot:swapTime<StowTime?swapFrom:swapTime<StowTime+ReachTime?-1:shownSlot;
        if(prop.gameObject.activeSelf!=(inHand>=0))prop.gameObject.SetActive(inHand>=0);
        for(int i=0;i<weapons.Length;i++){
            var weapon=owner.guns[i];
            if(weapons[i]&&shownSpecs[i]!=weapon.Spec){
                weapons[i].SetActive(false);Destroy(weapons[i]);weapons[i]=null;magazines[i]=null;
            }
            Transform destination=i==0&&!owner.primary?null:i==inHand?prop:StowedMount(i);
            if(!destination){
                if(weapons[i]&&weapons[i].activeSelf)weapons[i].SetActive(false);
                continue;
            }
            if(!weapons[i]){
                shownSpecs[i]=weapon.Spec;
                var prefab=importedWeaponPrefab?.Invoke(weapon.name);
                importedSlots[i]=WeaponVisuals.UsesImport(weapon.name,prefab);
                weapons[i]=WeaponVisuals.Build(palette,destination,i,weapon.Spec,prefab).gameObject;
                if(!importedSlots[i]&&!weapon.IsMelee)
                    weapons[i].transform.localScale*=weapon.Spec?.Group==WeaponGroup.Pistols?.89f:.88f;
                Match.Instance.WeaponLook(owner,weapons[i]);
                magazines[i]=WeaponVisuals.ReloadMagazine(weapons[i].transform);
                if(magazines[i])seated[i]=magazines[i].localPosition;
            }
            var model=weapons[i].transform;
            if(model.parent!=destination){
                model.SetParent(destination,false);
                model.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            }
            if(!weapons[i].activeSelf)weapons[i].SetActive(true);
        }
        ReloadPose();
    }

    CrouchPose crouchPose;
    readonly WeaponSpec[] shownSpecs=new WeaponSpec[3];
    readonly bool[] importedSlots=new bool[3];
    readonly Transform[] magazines=new Transform[3];
    readonly Vector3[] seated=new Vector3[3];
    internal Transform WeaponOrigin=>prop;
    float reloadPose,withdraw,insert;
    void ReloadPose(){
        var gun=owner.Gun;
        float t=gun.finish>0&&!HandsOccupied&&!IsSwapping&&Match.Instance?
            Mathf.Clamp01(1f-(gun.finish-Match.Instance.MatchTime)/Mathf.Max(.01f,gun.duration)):0;
        float Curve(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        reloadPose=Curve(0,.22f)*(1-Curve(.76f,1));
        bool tube=gun.Spec?.Group==WeaponGroup.Shotguns&&gun.name!="MAG-7";
        int cycles=Mathf.Clamp(Mathf.Min(gun.capacity-gun.loaded,gun.reserve),1,8);
        var path=gun.name switch{
            "P90"=>new Vector3(-.065f,.118f,-.115f),
            "AK-47"=>new Vector3(-.045f,-.163f,.062f),
            "AUG" or "FAMAS" or "SG 553"=>new Vector3(-.059f,-.169f,-.077f),
            "M249" or "Negev"=>new Vector3(-.127f,-.156f,.024f),
            _=>Pistol?new Vector3(-.024f,-.128f,-.032f):new Vector3(-.045f,-.183f,-.043f)
        };
        insert=tube?Mathf.Sin(Mathf.PI*Mathf.Repeat(t*cycles,1))*reloadPose:0;
        if(t>0&&lastReload<.18f&&t>=.18f){
            Match.Instance.Mechanism(owner,false);
            if(!tube&&gun.name!="R8 Revolver")Match.Instance.Eject(owner,true);
        }
        if(tube&&Mathf.FloorToInt(t*cycles)>Mathf.FloorToInt(lastReload*cycles)||!tube&&lastReload<.72f&&t>=.72f)Match.Instance.Mechanism(owner,true);
        lastReload=t;
        withdraw=tube?0:gun.Spec?.Group switch{
            WeaponGroup.Pistols=>Curve(.17f,.35f)*(1-Curve(.42f,.66f)),
            WeaponGroup.MachineGuns=>Curve(.22f,.39f)*(1-Curve(.58f,.78f)),
            _=>Curve(.25f,.46f)*(1-Curve(.53f,.74f))
        };
        for(int i=0;i<magazines.Length;i++){
            var magazine=magazines[i];
            if(!magazine)continue;
            var pull=i==owner.slot?withdraw:0;
            magazine.localPosition=seated[i]+path*pull;
        }
    }
    bool Pistol=>owner.Gun.Spec!=null?owner.Gun.Spec.Group==WeaponGroup.Pistols:shownSlot==1;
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

    Pose SwapDock(int slot){
        var mount=StowedMount(slot);
        if(mount)return new Pose(mount.position,mount.rotation);
        var axes=owner.transform;
        return new Pose(pistolMount.position+axes.up*.16f+axes.forward*.11f,pistolMount.rotation);
    }

    void SwapIK(Vector3 readyPosition,Quaternion readyRotation){
        var axes=owner.transform;
        var oldDock=SwapDock(swapFrom);
        var newDock=SwapDock(shownSlot);
        bool puttingAway=swapTime<StowTime;
        bool reaching=!puttingAway&&swapTime<StowTime+ReachTime;
        float phase=puttingAway?swapTime/StowTime:reaching?(swapTime-StowTime)/ReachTime:(swapTime-StowTime-ReachTime)/DrawTime;
        float blend=Mathf.SmoothStep(0f,1f,phase);
        int movingSlot=puttingAway?swapFrom:shownSlot;
        bool knife=owner.guns[movingSlot].IsMelee;
        if(knife&&!puttingAway){
            readyPosition=rightShoulder.position+axes.rotation*new Vector3(.10f,-.25f,.22f);
            readyRotation=axes.rotation*Quaternion.Euler(-12f,26f,-32f);
        }
        var start=puttingAway?new Pose(axes.TransformPoint(swapStartPosition),axes.rotation*swapStartRotation):reaching?oldDock:newDock;
        var end=puttingAway?oldDock:reaching?newDock:new Pose(readyPosition,readyRotation);
        var mount=StowedMount(movingSlot);
        bool longGun=mount==primaryBackMount||mount==secondaryBackMount;
        float arc=Mathf.Sin(blend*Mathf.PI);
        var position=Vector3.Lerp(start.position,end.position,blend)+arc*(axes.right*(longGun?.23f:.12f)+axes.up*(longGun?.18f:.045f));
        var rotation=Quaternion.Slerp(start.rotation,end.rotation,blend);
        prop.SetPositionAndRotation(position,rotation);
        holding=false;
        var shoulder=rightShoulder.position;
        var other=leftShoulder.position;
        var wrist=knife?Vector3.zero:rotation*new Vector3(.053f,-.040f,-.070f);
        var hand=shoulder+Vector3.ClampMagnitude(position+wrist-shoulder,rightReach);
        var free=other+axes.rotation*new Vector3(-.08f,-.24f,.18f);
        SetHand(AvatarIKGoal.RightHand,AvatarIKHint.RightElbow,hand,rotation*rightRest,shoulder+axes.rotation*new Vector3(.24f,-.17f,-.04f),.85f);
        SetHand(AvatarIKGoal.LeftHand,AvatarIKHint.LeftElbow,other+Vector3.ClampMagnitude(free-other,leftReach),axes.rotation*leftRest,other-axes.right*.22f,0f);
    }

    void OnAnimatorIK(int layer){
        if(!owner||!owner.Alive)return;
        ikFrame=Time.frameCount;
        if(owner.humanPlayer||owner.id==0){
            Plant(AvatarIKGoal.LeftFoot,ref leftContact);
            Plant(AvatarIKGoal.RightFoot,ref rightContact);
        }
        if(owner.Traversal!=TraversalKind.None){
            holding=false;
            if(smoke)smoke.gameObject.SetActive(false);
            TraversalIK();return;
        }
        bool throwing=Throwing;
        if(smoke)smoke.gameObject.SetActive(throwing&&throwTime<ReleaseTime);
        var shoulder=rightShoulder.position;
        var other=leftShoulder.position;
        var axes=owner.transform;
        float angle=Mathf.Clamp(pitch,-48f,48f);
        float recoilPose=(pulse-settle*.44f)*(1-.64f*aimWeight);
        var rotation=axes.rotation*Quaternion.Euler(angle-5f*recoilPose+7*(1-aimWeight),-10*(1-aimWeight),0);
        float motionWeight=(1-aimWeight)*(1-reloadPose);
        float view=Mathf.Sin(inspect*Mathf.PI/2.3f);
        rotation*=Quaternion.Euler(motionWeight*(LandingBlend*10+stride*2.5f*Mathf.Sin(gait)+view*14)-flinch*3,
            motionWeight*view*(-36+12*Mathf.Cos(inspect*4)),motionWeight*(stride*3*Mathf.Cos(gait)+view*32+flinch*8));
        if(!throwing&&swapFrom<0){
            float run=sprintBlend*motionWeight;
            rotation*=Quaternion.Euler(15*run+LandingBlend*3*motionWeight,-13*run,7*run-4*sideWeight*motionWeight);
        }
        bool compact=Pistol||owner.Gun.Spec?.Group==WeaponGroup.Smgs;
        var pocket=shoulder-axes.up*(.022f*aimWeight)-axes.right*(Pistol?.16f:.084f)-axes.up*(.128f-.089f*aimWeight);
        float reach=Pistol?.505f:compact?.34f:.462f;
        var grip=pocket+rotation*new Vector3(0,-.042f,reach-.022f*recoilPose);
        if(!throwing&&swapFrom>=0){SwapIK(grip,rotation);return;}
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

        if(owner.Gun.IsMelee){
            holding=false;
            float swipe=Mathf.Sin(kick*Mathf.PI);
            var knifeRotation=axes.rotation*Quaternion.Euler(-12f-17f*swipe,26f-105f*swipe,-32f);
            var knifeGrip=shoulder+axes.rotation*new Vector3(.10f-.24f*swipe,-.25f,.22f+.23f*swipe);
            knifeGrip=shoulder+Vector3.ClampMagnitude(knifeGrip-shoulder,rightReach);
            prop.SetPositionAndRotation(knifeGrip,knifeRotation);
            SetHand(AvatarIKGoal.RightHand,AvatarIKHint.RightElbow,knifeGrip,knifeRotation*rightRest,shoulder+axes.rotation*new Vector3(.22f,-.30f,-.06f),1f);
            var free=other+axes.rotation*new Vector3(-.08f,-.26f,.19f);
            SetHand(AvatarIKGoal.LeftHand,AvatarIKHint.LeftElbow,other+Vector3.ClampMagnitude(free-other,leftReach),axes.rotation*leftRest,other-axes.right*.23f,0f);
            return;
        }
        // A mÃ£o direita segue a linha do antebraÃ§o; o arco dos dedos fecha para dentro.
        var rightPose=Quaternion.LookRotation(new Vector3(-.34f,-.16f,.93f),new Vector3(.96f,.23f,0f));
        var leftPose=Pistol?Quaternion.LookRotation(new Vector3(.86f,.10f,.50f),new Vector3(.2f,-.58f,-.8f)):
            Quaternion.LookRotation(new Vector3(.87f,.24f,.43f),Vector3.down);
        var scale=transform.lossyScale.x;
        var rightPalm=new Vector3(.039f,-.047f,-.045f);
        var leftPalm=Pistol?new Vector3(-.049f,-.062f,-.047f):new Vector3(-.036f,.003f,.196f);
        if(importedSlots[owner.slot])leftPalm=owner.Gun.name switch {
            "MAC-10"=>new Vector3(-.043f,.007f,.051f),
            "MP9"=>new Vector3(-.030f,-.056f,.073f),
            "MP7"=>new Vector3(-.037f,-.058f,.145f),
            "MP5-SD"=>new Vector3(-.032f,.018f,.214f),
            "UMP-45"=>new Vector3(-.027f,-.023f,.193f),
            "P90"=>new Vector3(-.035f,-.046f,.051f),
            "PP-Bizon"=>new Vector3(-.031f,-.017f,.194f),
            _=>leftPalm
        };
        if(owner.Gun.name=="AK-47"&&importedSlots[owner.slot]){
            rightPalm+=new Vector3(.021f,-.018f,-.038f);
            leftPalm=new Vector3(-.060f,-.013f,.313f);
        }
        if(!importedSlots[owner.slot]&&!Pistol&&owner.Gun.Spec?.Group==WeaponGroup.Smgs)
            leftPalm.z=.123f;
        if(!importedSlots[owner.slot]&&!Pistol){
            leftPalm=owner.Gun.Spec?.Group switch{
                WeaponGroup.Shotguns=>new Vector3(-.043f,-.012f,owner.Gun.name=="Sawed-Off"?.18f:.229f),
                WeaponGroup.Snipers=>new Vector3(-.039f,.01f,.25f),
                WeaponGroup.MachineGuns=>new Vector3(-.048f,.004f,.258f),
                _=>leftPalm
            };
        }
        if(!importedSlots[owner.slot]){
            // Distances from the grip to the support hand on each procedural fore-end.
            leftPalm.z=owner.Gun.name switch{
                "M4A4"=>.207f,"M4A1-S"=>.204f,"Galil AR"=>.216f,"SG 553"=>.191f,
                "FAMAS"=>.155f,"AUG"=>.167f,"Nova"=>.242f,"MAG-7"=>.166f,
                "XM1014"=>.221f,"SSG 08"=>.237f,"SCAR-20"=>.219f,"G3SG1"=>.232f,
                "AWP"=>.261f,"Negev"=>.243f,"M249"=>.263f,_=>leftPalm.z
            };
            if(Pistol)leftPalm.z+=owner.Gun.name switch{
                "R8 Revolver"=>.015f,"Desert Eagle"=>.011f,"Tec-9"=>.026f,
                "P250"=>-.004f,"Five-SeveN"=>.006f,"CZ75-Auto"=>.009f,_=>0
            };
        }
        if(!importedSlots[owner.slot]&&!Pistol)leftPalm.z+=owner.Gun.name switch{
            "AK-47"=>.025f,"MAC-10"=>-.07f,"MP7"=>-.047f,"Sawed-Off"=>.012f,"MP9"=>-.052f,_=>0
        };
        if(owner.Healing){
            float remaining=owner.healingUntil-Match.Instance.MatchTime;
            float blend=Mathf.Clamp01(Mathf.Min(remaining,Operator.HealSeconds-remaining)*5);
            rotation*=Quaternion.Euler(42*blend,0,32*blend);
            grip-=axes.up*.19f*blend;
            leftPalm=Vector3.Lerp(leftPalm,new Vector3(-.14f,.14f+.026f*Mathf.Sin(remaining*15),-.18f),blend);
        }else if(reloadPose>0){
            var tilt=owner.Gun.Spec?.Group switch{
                WeaponGroup.Pistols=>new Vector3(-29,-17,12),
                WeaponGroup.Shotguns=>new Vector3(-8,-7,54),
                WeaponGroup.MachineGuns=>new Vector3(4,-22,36),
                WeaponGroup.Snipers=>new Vector3(-12,-19,22),
                _=>new Vector3(-17,-14,29)
            };
            if(owner.Gun.name=="P90")tilt=new Vector3(-12,-10,-28);
            if(owner.Gun.name=="AK-47")tilt.x+=withdraw*13;
            rotation*=Quaternion.Euler(tilt*reloadPose);
            grip+=axes.rotation*new Vector3(-.05f,-.056f,-.076f)*reloadPose;
            var mag=magazines[owner.slot];
            var support=mag?Vector3.Scale(mag.localPosition,mag.parent.localScale)+new Vector3(-.04f,-.018f,0):
                new Vector3(-.036f,-.09f-.12f*withdraw,Pistol?-.055f:.07f);
            if(owner.Gun.Spec?.Group==WeaponGroup.Shotguns&&owner.Gun.name!="MAG-7")
                support=new Vector3(-.05f,-.04f-insert*.115f,.105f-insert*.086f);
            leftPalm=Vector3.Lerp(leftPalm,support,reloadPose);
        }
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
        SetHand(AvatarIKGoal.LeftHand,AvatarIKHint.LeftElbow,grip+leftWrist,heldLeftRotation,other+axes.rotation*new Vector3(-.14f,-.31f,.06f),0f);
    }

    void LateUpdate(){
        if(!owner)return;
        UpdateBands();
        if(ikFrame!=Time.frameCount)return;
        // O Animator resolve o alcance; aplicar a orientaÃ§Ã£o aos ossos finais evita a
        // diferenÃ§a de eixos entre seus alvos humanoides e as palmas desta malha.
        if(holding){
            rightHand.rotation=heldRightRotation;
            leftHand.rotation=heldLeftRotation;
        }
        if(gripShape>=0)gripSkin.SetBlendShapeWeight(gripShape,holding?100f:0f);
        if(crouchPose!=null&&rig.isInitialized){
            if(owner.Traversal!=TraversalKind.None)crouchPose.ApplyTraversal(owner);
            else prop.position+=owner.Airborne||owner.LandingTime>0f?crouchPose.ApplyAir(owner):crouchPose.Apply();
        }
        if(Mathf.Abs(owner.lean)>.001f&&owner.Traversal==TraversalKind.None){
            var spine=rig.GetBoneTransform(HumanBodyBones.Spine);
            if(spine){
                var roll=Quaternion.AngleAxis(-owner.lean*(owner.low?21:26),owner.transform.forward);
                spine.rotation=roll*spine.rotation;
                prop.SetPositionAndRotation(spine.position+roll*(prop.position-spine.position),roll*prop.rotation);
            }
        }
        if(!smoke||!smoke.gameObject.activeSelf)return;
        smoke.SetPositionAndRotation(Vector3.Lerp(rightHand.position,prop.position,.4f)+owner.transform.forward*.045f,owner.transform.rotation);
    }

    void SetHand(AvatarIKGoal hand,AvatarIKHint elbow,Vector3 position,Quaternion rotation,Vector3 hint,float rotationWeight){
        rig.SetIKPositionWeight(hand,1);rig.SetIKRotationWeight(hand,rotationWeight);
        rig.SetIKPosition(hand,position);rig.SetIKRotation(hand,rotation);
        rig.SetIKHintPositionWeight(elbow,.75f);rig.SetIKHintPosition(elbow,hint);
    }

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
                Part("Garrafa Ã¢mbar",PrimitiveType.Cylinder,new(0,-.027f,0),new(.094f,.081f,.094f),"955126");
                Part("Ombro da garrafa",PrimitiveType.Sphere,new(0,.045f,0),new(.092f,.074f,.092f),"955126");
                Part("Gargalo",PrimitiveType.Cylinder,new(0,.090f,0),new(.045f,.038f,.045f),"A66434");
                Part("RÃ³tulo laranja",PrimitiveType.Cylinder,new(0,-.029f,0),new(.096f,.034f,.096f),"E8A350");
                Part("Pano",PrimitiveType.Cube,new(.014f,.133f,0),new(.044f,.069f,.043f),"D8C4A3").localEulerAngles=new(11,18,-28);
                break;
            case 2:
                Part("CÃ¡psula clara",PrimitiveType.Cylinder,Vector3.zero,new(.091f,.090f,.091f),"C9D6DE");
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
        var root=new GameObject("Granada de fumaÃ§a").transform;root.SetParent(parent,false);
        map.Part(root,Vector3.zero,new(.103f,.066f,.103f),"59625D",PrimitiveType.Cylinder);
        map.Part(root,new(0,.041f,0),new(.112f,.014f,.112f),"2C3538",PrimitiveType.Cylinder);
        map.Part(root,new(0,-.051f,0),new(.111f,.014f,.111f),"2C3538",PrimitiveType.Cylinder);
        map.Part(root,new(0,.012f,0),new(.107f,.009f,.107f),"BDBCAE",PrimitiveType.Cylinder);
        map.Part(root,new(0,.077f,0),new(.057f,.026f,.057f),"D39B39",PrimitiveType.Cylinder);
        return root;
    }
}
}
