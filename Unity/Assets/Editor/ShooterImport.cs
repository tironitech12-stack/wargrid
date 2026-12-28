using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Linq;

public static class ShooterImport {
    public static void Generate(){
        const string path="Assets/Wargrid/Resources/Shooter.controller";
        var controller=AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Mirror",AnimatorControllerParameterType.Bool);
        controller.AddLayer("Actions");
        var mask=new AvatarMask();
        for(int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++)
            mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i,i==1||i==2||i>=5&&i<=8);
        AssetDatabase.AddObjectToAsset(mask,controller);
        var layers=controller.layers;
        layers[0].iKPass=true;
        layers[1].avatarMask=mask;
        layers[1].stateMachine.AddState("Empty");
        controller.AddParameter("ActionRate",AnimatorControllerParameterType.Float);
        controller.layers=layers;
        var machine=layers[0].stateMachine;
        controller.AddParameter("Rate",AnimatorControllerParameterType.Float);
        int count=0;
        foreach(var guid in AssetDatabase.FindAssets("t:Model",new[]{"Assets/Characters/Shooter"})){
            var file=AssetDatabase.GUIDToAssetPath(guid);
            var name=System.IO.Path.GetFileNameWithoutExtension(file);
            if(file.Contains("/Pack/"))name="Pack "+name;
            var model=(ModelImporter)AssetImporter.GetAtPath(file);
            model.animationType=ModelImporterAnimationType.Human;
            model.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
            model.materialImportMode=ModelImporterMaterialImportMode.None;
            var clips=model.defaultClipAnimations;
            foreach(var c in clips){
                c.name=name;
                c.loopTime=name is "Pack walking" or "Pack walking backwards" or "Pack rifle aiming idle" or "Pack rifle run" or "Pack run backwards" or "Run Forward" or "Pistol Kneeling Idle" || name.ToLowerInvariant().Contains("straf") || name.StartsWith("Walk ");
                c.loopPose=c.loopTime;
                c.lockRootRotation=true;
                c.lockRootHeightY=!name.Contains("Jump")&&!name.Contains("jump");
                c.lockRootPositionXZ=false;
                c.keepOriginalPositionY=c.lockRootHeightY;
                c.keepOriginalOrientation=true;
                c.heightFromFeet=true;
            }
            model.clipAnimations=clips;
            model.SaveAndReimport();
            var clip=AssetDatabase.LoadAllAssetsAtPath(file).OfType<AnimationClip>().Single(a=>!a.name.StartsWith("__preview__"));
            Debug.Log($"ShooterClip {name} {clip.length} {clip.humanMotion} {clip.averageSpeed}");
            if(!clip.humanMotion||clip.length<=0)throw new System.Exception(file);
            bool action=name.ToLowerInvariant().Contains("firing")||name is "Pack hit reaction" or "Pack toss grenade" or "Pack reloading";
            var state=(action?layers[1].stateMachine:machine).AddState(name,new Vector3(260+240*(count%4),60*(count/4),0));
            state.motion=clip;
            if(name=="Walk Crouching Right"){
                state.mirrorParameter="Mirror";
                state.mirrorParameterActive=true;
            }
            state.speedParameter=action?"ActionRate":"Rate";
            state.speedParameterActive=true;
            if(name=="Pack rifle aiming idle")machine.defaultState=state;
            count++;
        }
        if(count!=30)throw new System.Exception("Clip count "+count);
        AssetDatabase.SaveAssets();
    }
}

