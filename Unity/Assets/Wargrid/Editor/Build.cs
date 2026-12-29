using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using Wargrid;
public static class WargridBuild {
    static void Check(bool ok,string what){if(!ok)throw new Exception(what);Debug.Log("PASS "+what);}
    const string Scene="Assets/Wargrid/AltoDaBola.unity";
    public static void Configure(){
        PlayerSettings.companyName="Wargrid";
        PlayerSettings.productName="WARGRID";
        PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android,"com.wargrid.altodabola");
        var settings=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        var active=settings.FindProperty("activeInputHandler");if(active!=null){active.intValue=0;settings.ApplyModifiedPropertiesWithoutUndo();}
        if(!File.Exists(Scene)){
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var root=new GameObject("Treino - Alto da Bola");root.AddComponent<Match>();
            EditorSceneManager.SaveScene(scene,Scene);
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
        var shaders=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
        var list=shaders.FindProperty("m_AlwaysIncludedShaders");
        foreach(string name in new[]{"Standard","Sprites/Default"}){
            var shader=Shader.Find(name);Check(shader!=null,name);
            bool exists=false;for(int j=0;j<list.arraySize;j++)if(list.GetArrayElementAtIndex(j).objectReferenceValue==shader)exists=true;
            if(!exists){list.arraySize++;list.GetArrayElementAtIndex(list.arraySize-1).objectReferenceValue=shader;}
        }
        shaders.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.SaveAssets();
        foreach(var g in Magazine.Loadout()){
            int total=g.loaded+g.reserve;Check(g.Fire(1)&&!g.Fire(1.001f),"cadence "+g.name);
            Check(g.Reload(2)&&!g.Fire(2.1f),"reload "+g.name);
            g.Tick(6);Check(g.loaded==g.capacity&&g.loaded+g.reserve==total-1,"partial "+g.name);
            float t=8;
            for(int i=1;i<total;i++){if(g.loaded==0){g.Reload(t);t+=3;g.Tick(t);}CheckShot(g,t++);}
            Check(!g.Fire(t)&&!g.Reload(t)&&g.reserve==0,"finite "+g.name);
        }
        var r=new CoreRules();
        Check(r.Take(0)&&!r.Take(1)&&!r.Dock(0,0,4,Vector3.zero),"unique core");
        for(int i=0;i<2;i++){
            Check(r.Dock(0,0,i,Morro.Sites[i]),"terminal "+i);
            r.Step(10,true,true,-1);Check(r.progress==0,"contest");
            r.Step(20,true,false,-1);Check(r.Take(0)&&!r.Allowed(0,i),"distinct");
        }
        Check(r.Dock(0,0,4,Morro.Sites[4]),"central");r.Step(30,true,false,-1);Check(r.ended&&r.winner==0,"win");
        r=new CoreRules();r.Take(0);r.Dock(0,0,0,Vector3.zero);r.Step(2,false,true,1);Check(r.carrier==1&&r.site<0,"steal");
        Check(Match.Crosses(Vector3.left*9,Vector3.right*9,Vector3.zero,4)&&!Match.Crosses(Vector3.left,Vector3.right,Vector3.up*7,4),"smoke");
        Debug.Log("WARGRID TESTS PASSED");
    }
    static void CheckShot(Magazine g,float t){if(!g.Fire(t))throw new Exception("shot");}
    public static void Windows()=>Build(BuildTarget.StandaloneWindows64,"Windows/Wargrid.exe");
    public static void Web(){
        var previous=PlayerSettings.WebGL.compressionFormat;
        var args=PlayerSettings.WebGL.emscriptenArgs;
        // Link TextMate's C API on demand, without forcing its unused JS bindings into the player.
        const string textMatePath="Packages/com.unity.dt.app-ui/Runtime/Core/Platform/WebGL/Plugins/libAppUITextMateLib.a";
        var textMate=AssetImporter.GetAtPath(textMatePath) as PluginImporter;
        try{
            if(textMate){
                var package=UnityEditor.PackageManager.PackageInfo.FindForAssetPath(textMatePath);
                var archive=Path.Combine(package.resolvedPath,textMatePath.Substring(package.assetPath.Length+1));
                File.Copy(archive,"Library/WargridTextMate.a",true);
                File.SetAttributes("Library/WargridTextMate.a",FileAttributes.Normal);
                var ar=Path.Combine(EditorApplication.applicationContentsPath,
                    "PlaybackEngines/WebGLSupport/BuildTools/Emscripten/llvm/llvm-ar");
                if(Application.platform==RuntimePlatform.WindowsEditor)ar+=".exe";
                using(var tool=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                    ar,"d Library/WargridTextMate.a bindings.cpp.o"){UseShellExecute=false,CreateNoWindow=true})){
                    tool.WaitForExit();
                    if(tool.ExitCode!=0)throw new Exception("Could not prepare TextMate for WebGL");
                }
                textMate.SetIncludeInBuildDelegate(_=>false);
                PlayerSettings.WebGL.emscriptenArgs=(args+" Library/WargridTextMate.a").Trim();
            }
            PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
            Build(BuildTarget.WebGL,"Web");
        }finally{
            PlayerSettings.WebGL.emscriptenArgs=args;
            if(textMate)textMate.SetIncludeInBuildDelegate(null);
            PlayerSettings.WebGL.compressionFormat=previous;
        }
    }
    public static void Android(){
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        Build(BuildTarget.Android,"Wargrid-Unity.apk");
    }
    static void Build(BuildTarget target,string path){
        var result=BuildPipeline.BuildPlayer(new[]{Scene},Path.Combine(Environment.GetEnvironmentVariable("WARGRID_BUILD")??"Builds",path),target,BuildOptions.None);
        if(result.summary.result!=BuildResult.Succeeded)throw new Exception(result.summary.result.ToString());
    }
}
