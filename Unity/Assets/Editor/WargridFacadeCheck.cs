using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

internal static class WargridFacadeCheck {
    public const string Image="Assets/WargridFacadeVerification.png";
    static int frames;
    public static void Schedule(){
        frames=0;
        EditorApplication.delayCall+=()=>{
            EditorApplication.playModeStateChanged+=OnChange;
            EditorApplication.isPlaying=true;
        };
    }
    static void OnChange(PlayModeStateChange change){
        if(change!=PlayModeStateChange.EnteredPlayMode)return;
        EditorApplication.playModeStateChanged-=OnChange;
        EditorApplication.update+=Check;
    }
    static void Check(){
        if(++frames<8)return;
        EditorApplication.update-=Check;
        try{SessionState.SetString("WargridFacade.Result",Verify());}
        catch(Exception e){SessionState.SetString("WargridFacade.Result",e.ToString());}
        float exit=(float)EditorApplication.timeSinceStartup+20f;
        void End(){
            if(EditorApplication.isPlaying&&EditorApplication.timeSinceStartup<exit)return;
            EditorApplication.update-=End;
            if(EditorApplication.isPlaying)EditorApplication.isPlaying=false;
        }
        EditorApplication.update+=End;
    }
    static string Verify(){
        var root=GameObject.Find("Alto da Bola").transform;
        var houses=root.Cast<Transform>().Where(t=>t.name=="Casa de tijolo").ToArray();
        var surfaces=root.GetComponentsInChildren<MeshRenderer>();
        int brick=surfaces.Count(t=>t.name.StartsWith("brick:")&&t.sharedMaterial.mainTexture);
        int plaster=surfaces.Count(t=>t.name.StartsWith("plaster:")&&t.sharedMaterial.mainTexture);
        int open=0,closed=0,doors=0;
        foreach(var house in houses){
            var boxes=house.GetComponentsInChildren<BoxCollider>();
            var parapet=boxes.First(c=>Mathf.Abs(c.size.y-.8f)<.001f&&c.size.x>7);
            float w=parapet.size.x,d=boxes.Where(c=>c.size.x<.25f&&c.size.y>=3.59f).Max(c=>c.size.z);
            var normal=house.position.z>0?Vector3.back:Vector3.forward;
            int floors=Mathf.RoundToInt((parapet.transform.position.y-.4f)/3.6f);
            for(int f=0;f<floors;f++)for(int k=-1;k<=1;k++){
                var p=house.position+Vector3.up*(f*3.6f+1.59f)+Vector3.right*(k*w*.31f)+normal*(d/2+.35f);
                bool blocked=Physics.Raycast(p,-normal,.71f,1<<8,QueryTriggerInteraction.Ignore);
                if(f==0&&k==0){if(!blocked)doors++;}else if(blocked)closed++;else open++;
            }
        }
        string message=$"Casas={houses.Length}; acabamentos de tijolo={brick}; reboco e pintura={plaster}; portas livres={doors}; janelas abertas={open}; fechadas={closed}";
        bool pass=houses.Length==52&&brick>1&&plaster>5&&doors==52&&open==168&&closed==110;
        var match=root.parent.GetComponent("Match");
        var source=(Camera)match.GetType().GetField("cam",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(match);
        Capture(source);
        return (pass?"PASS: ":"FAIL: ")+message;
    }
    static void Capture(Camera source){
        const int w=768,h=432;
        var cam=new GameObject("Verificação visual temporária").AddComponent<Camera>();
        cam.enabled=false;cam.CopyFrom(source);cam.enabled=false;cam.fieldOfView=59;
        var render=RenderTexture.GetTemporary(w,h,24);
        var old=RenderTexture.active;
        var texture=new Texture2D(w,h*2,TextureFormat.RGB24,false);
        cam.targetTexture=render;
        void Take(Vector3 p,Vector3 look,int row){
            cam.transform.position=p;cam.transform.LookAt(look);cam.Render();RenderTexture.active=render;
            texture.ReadPixels(new Rect(0,0,w,h),0,row*h,false);
        }
        try{
            Take(new(10,8,9),new(39,4,-13),1);
            Take(new(-12,9,-15),new(-43,4,8),0);
            texture.Apply();System.IO.File.WriteAllBytes(Image,texture.EncodeToPNG());
        }finally{cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(render);UnityEngine.Object.Destroy(texture);}
    }
}
