using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
internal static class WargridLocomotionTestRunner {
    const string State="Wargrid.LocomotionTest.State", Result="Wargrid.LocomotionTest.Result", Path="Assets/Editor/WargridLocomotionTestRunner.cs";
    const float Dt=1f/60f;
    static MonoBehaviour match;
    static Transform player;
    static MethodInfo move;
    static int frame, stage, samples;
    static float first, sprint, brakeTime, reverse, aim, lateral, diagonal, deadzone, blocked;
    static WargridLocomotionTestRunner(){
        switch(SessionState.GetString(State,"")){
            case "Ready": EditorApplication.delayCall+=()=>{SessionState.SetString(State,"Entering");EditorApplication.isPlaying=true;}; break;
            case "Entering": EditorApplication.playModeStateChanged+=OnPlay;break;
            case "Done": EditorApplication.delayCall+=()=>AssetDatabase.DeleteAsset(Path);break;
        }
    }
    static void OnPlay(PlayModeStateChange state){
        if(state!=PlayModeStateChange.EnteredPlayMode)return;
        EditorApplication.playModeStateChanged-=OnPlay;
        SessionState.SetString(State,"Running");
        EditorApplication.update+=Tick;
    }
    static void Setup(){
        Type type=null;
        foreach(var assembly in AppDomain.CurrentDomain.GetAssemblies()){
            type=assembly.GetType("Wargrid.Match"); if(type!=null)break;
        }
        match=(MonoBehaviour)type.GetField("Instance").GetValue(null);
        bool hasBots=PlayerPrefs.HasKey("bots"),hasLevel=PlayerPrefs.HasKey("level");
        int bots=PlayerPrefs.GetInt("bots"),level=PlayerPrefs.GetInt("level");
        try{type.GetMethod("Begin").Invoke(match,new object[]{0,1});}
        finally{
            if(hasBots)PlayerPrefs.SetInt("bots",bots);else PlayerPrefs.DeleteKey("bots");
            if(hasLevel)PlayerPrefs.SetInt("level",level);else PlayerPrefs.DeleteKey("level");
        }
        match.enabled=false;
        Cursor.lockState=CursorLockMode.None;
        player=((Component)type.GetField("hero",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(match)).transform;
        move=type.GetMethod("MovePlayer",BindingFlags.Instance|BindingFlags.NonPublic);
        var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.position=new Vector3(300,-.5f,300);
        floor.transform.localScale=new Vector3(40,1,40);
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position=new Vector3(300,1.5f,305);
        wall.transform.localScale=new Vector3(20,3,.3f);
        player.position=new Vector3(300,.04f,300);
        Physics.SyncTransforms();
    }
    static Vector3 Step(Vector2 input,bool run,bool ads,out float animation){
        var start=player.position;
        object[] args={input,run,false,ads,false,Quaternion.identity,Dt,false,false,0f};
        move.Invoke(match,args);
        animation=(float)args[9];
        var delta=(player.position-start)/Dt;delta.y=0;
        return delta;
    }
    static void Tick(){
        try{
            if(++frame<4)return;
            if(frame==4){Setup();return;}
            samples++;
            switch(stage){
                case 0:
                    sprint=Step(Vector2.up,true,false,out _).z;
                    if(samples==1)first=sprint;
                    if(samples==12)Next();break;
                case 1:
                    if(Step(Vector2.zero,false,false,out _).magnitude<.03f){brakeTime=samples*Dt;Next();}break;
                case 2:
                    Step(Vector2.up,true,false,out _);if(samples==12)Next();break;
                case 3:
                    reverse=Step(Vector2.down,true,false,out _).z;Next();break;
                case 4:
                    Step(Vector2.up,true,false,out _);if(samples==12)Next();break;
                case 5:
                    aim=Step(Vector2.up,true,true,out _).z;if(samples==5)Next();break;
                case 6:
                    lateral=Step(Vector2.right,true,false,out _).magnitude;if(samples==15)Next();break;
                case 7:
                    diagonal=Step(new Vector2(-1,1),true,false,out _).magnitude;if(samples==16)Next();break;
                case 8:
                    deadzone=Step(new Vector2(0,.08f),false,false,out _).magnitude;if(samples==8)Next();break;
                case 9:
                    Step(Vector2.up,true,false,out blocked);
                    if(samples==45){
                        bool ok=first>.3f&&first<1.2f&&Mathf.Abs(sprint-7.7f)<.03f&&brakeTime<=.12f&&reverse<-.3f&&Mathf.Abs(aim-3.3f)<.03f&&Mathf.Abs(lateral-5.25f)<.03f&&Mathf.Abs(diagonal-7.7f)<.03f&&deadzone<.03f&&blocked<.01f;
                        Finish($"{(ok?"PASS":"FAIL")}: first={first:F2}m/s sprint={sprint:F2}m/s brake={brakeTime:F3}s reverse={reverse:F2}m/s aim={aim:F2}m/s lateral={lateral:F2}m/s diagonal={diagonal:F2}m/s deadzone={deadzone:F2}m/s wall animation={blocked:F3}");
                    }break;
            }
            if(frame>=180)Finish($"FAIL: test timed out at stage {stage}, samples {samples}");
        }catch(Exception e){Finish(e.ToString());}
    }
    static void Next(){stage++;samples=0;}
    static void Finish(string result){
        EditorApplication.update-=Tick;
        SessionState.SetString(Result,result);
        SessionState.SetString(State,"Done");
        EditorApplication.isPlaying=false;
    }
}
