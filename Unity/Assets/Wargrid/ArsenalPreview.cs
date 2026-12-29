using UnityEngine;

namespace Wargrid {
internal sealed class ArsenalPreview {
    static readonly Color Background=new(.078f,.108f,.139f,1f);
    const int Width=720,Height=252;
    GameObject stage;
    Camera camera;
    RenderTexture texture;
    readonly System.Func<string,Material> paint;
    readonly System.Func<string,GameObject> importedPrefab;
    string renderedWeapon;

    public ArsenalPreview(System.Func<string,Material> paint,System.Func<string,GameObject> importedPrefab){
        this.paint=paint;this.importedPrefab=importedPrefab;
    }

    public RenderTexture Show(WeaponSpec weapon){
        if(!stage)CreateStage();
        if(texture.IsCreated()&&renderedWeapon==weapon.Name)return texture;
        if(!texture.IsCreated()&&!texture.Create())return null;
        stage.SetActive(true);
        Transform model=null;
        try{
            model=WeaponVisuals.BuildImported(weapon.Name,stage.transform,importedPrefab(weapon.Name),paint);
            if(!model)model=WeaponHeroArt.Build(weapon.Name,stage.transform,paint);
            if(!model)return null;
            model.localRotation=Quaternion.Euler(8f,78f,-5f);
            var renderers=model.GetComponentsInChildren<Renderer>();
            if(renderers.Length==0)return null;
            var bounds=renderers[0].bounds;
            for(int i=1;i<renderers.Length;i++)bounds.Encapsulate(renderers[i].bounds);
            float halfHeight=Mathf.Max(bounds.extents.y,bounds.extents.x/camera.aspect);
            camera.orthographicSize=Mathf.Max(.065f,halfHeight*1.23f);
            camera.transform.position=bounds.center+Vector3.back*2f;
            camera.Render();
            renderedWeapon=weapon.Name;
            return texture;
        }finally{
            stage.SetActive(false);
            if(model){model.gameObject.SetActive(false);ReleaseObject(model.gameObject);}
        }
    }

    void CreateStage(){
        // Keep the temporary subject outside the world camera and disable it between renders.
        stage=new GameObject("Prévia do arsenal"){hideFlags=HideFlags.HideAndDontSave};
        stage.transform.position=new Vector3(0f,512f,0f);
        var cameraObject=new GameObject("Câmera da prévia");
        cameraObject.transform.SetParent(stage.transform,false);
        camera=cameraObject.AddComponent<Camera>();
        camera.enabled=false;
        camera.orthographic=true;camera.aspect=(float)Width/Height;
        camera.nearClipPlane=.05f;camera.farClipPlane=4f;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Background;
        camera.allowHDR=false;camera.useOcclusionCulling=false;
        texture=new RenderTexture(Width,Height,16,RenderTextureFormat.ARGB32){name="Arte do arsenal",antiAliasing=2,hideFlags=HideFlags.HideAndDontSave};
        camera.targetTexture=texture;
        AddLight("Luz principal",new Vector3(-.4f,.8f,-.9f),new Color(1f,.95f,.86f),2.6f);
        AddLight("Luz de recorte",new Vector3(.5f,.30f,.70f),new Color(.67f,.83f,1f),1.8f);
        stage.SetActive(false);
    }

    void AddLight(string label,Vector3 localPosition,Color color,float intensity){
        var obj=new GameObject(label);obj.transform.SetParent(stage.transform,false);obj.transform.localPosition=localPosition;
        var light=obj.AddComponent<Light>();light.type=LightType.Point;light.color=color;light.intensity=intensity;light.range=3f;
        light.renderMode=LightRenderMode.ForcePixel;
    }

    static void ReleaseObject(Object obj){
        if(Application.isPlaying)Object.Destroy(obj);else Object.DestroyImmediate(obj);
    }

    public void Dispose(){
        if(camera)camera.targetTexture=null;
        if(texture){texture.Release();ReleaseObject(texture);}
        if(stage)ReleaseObject(stage);
    }
}
}
