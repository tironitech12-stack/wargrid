using System.Collections.Generic;
using UnityEngine;
namespace Wargrid {
internal sealed class MetalSurface:MonoBehaviour {}
public partial class Match {
    internal SurfaceRelief relief;
    int scenery,outfit;
    static readonly string[] Fabrics={"ORIGINAL","OLIVA","AREIA"};
    internal int SceneQuality=>scenery;
    bool graphicsOpen,leftHanded,aimBrake;
    int MobileFps=>PlayerPrefs.GetInt("fps60",0)==1?60:30;
    float touchSize=1;
    float PadCenter=>leftHanded?W-147:147;
    float TouchSensitivity(){
        if(!Application.isMobilePlatform||!aimBrake||WebActive||LanActive)return 1;
        float strength=0;
        var center=cam.transform.forward;
        foreach(var p in actors){
            if(!p.Alive||p.team==hero.team)continue;
            var point=p.Eye-Vector3.up*.22f;
            var ray=point-cam.transform.position;
            if(ray.sqrMagnitude<1600&&Vector3.Dot(center,ray.normalized)>.996f&&
                !Smoky(hero.Eye,point)&&!Physics.Linecast(hero.Eye,point,Morro.Mask)&&!Physics.Linecast(cam.transform.position,point,Morro.Mask))
                strength=Mathf.Max(strength,Mathf.InverseLerp(.996f,.9997f,Vector3.Dot(center,ray.normalized)));
        }
        return 1-.32f*Mathf.SmoothStep(0,1,strength);
    }
    static readonly string[] Levels={"BAIXO","MÉDIO","ALTO","ULTRA"};
    static readonly int[] Ranges={0,32,54,80};
    void ApplyScenery(int value){
        scenery=Mathf.Clamp(value,0,3);
        if(cam)cam.farClipPlane=scenery==0?183:scenery==1?236:340;
        if(Application.isMobilePlatform)QualitySettings.globalTextureMipmapLimit=scenery==0?1:0;
        QualitySettings.shadows=scenery==0?ShadowQuality.Disable:scenery==1?ShadowQuality.HardOnly:ShadowQuality.All;
        QualitySettings.shadowDistance=Ranges[scenery];
        QualitySettings.shadowResolution=(ShadowResolution)scenery;
        QualitySettings.shadowCascades=scenery<2?0:scenery==2?2:4;
        RenderSettings.sun.shadows=scenery==0?LightShadows.None:scenery==1?LightShadows.Hard:LightShadows.Soft;
        if(relief)relief.SetLevel(scenery);
        map?.bairro.Quality(scenery);
    }
    bool automatic;
    float nextPerformanceSample,frameSeconds;
    int sampleFrames,goodSamples,ceiling;
    void LoadPreferences(){
        ReadHud();
        touchSize=Mathf.Clamp(PlayerPrefs.GetFloat("touchSize",1),.8f,1.05f);
        leftHanded=PlayerPrefs.GetInt("leftHanded",0)==1;
        aimBrake=PlayerPrefs.GetInt("aimBrake",0)==1;
        lookSensitivity=Mathf.Clamp(PlayerPrefs.GetFloat("lookSpeed",1),.25f,2);
        aimSensitivity=Mathf.Clamp(PlayerPrefs.GetFloat("aimSpeed",1),.25f,2);
        bool light=Application.isMobilePlatform||Application.platform==RuntimePlatform.WebGLPlayer;
        automatic=PlayerPrefs.GetInt("autoQuality",light?1:0)==1;
        ceiling=Mathf.Clamp(PlayerPrefs.GetInt("scenery",light?1:2),0,3);
    }
    void AdaptQuality(){
        if(!automatic||paused||!playing||rules.ended||!Application.isFocused){
            nextPerformanceSample=0;return;
        }
        float now=Time.unscaledTime;
        if(nextPerformanceSample==0){
            nextPerformanceSample=now+5;frameSeconds=0;sampleFrames=goodSamples=0;return;
        }
        frameSeconds+=Mathf.Min(.2f,Time.unscaledDeltaTime);sampleFrames++;
        if(now<nextPerformanceSample)return;
        float fps=sampleFrames/Mathf.Max(.01f,frameSeconds);
        bool mobile=Application.isMobilePlatform;
        float target=mobile?MobileFps:60;
        if(fps<target*(mobile?.8f:.7f)&&scenery>0)ApplyScenery(scenery-1);
        goodSamples=fps>target*(14f/15f)?goodSamples+1:0;
        if(goodSamples>=3&&scenery<ceiling){ApplyScenery(scenery+1);goodSamples=0;}
        frameSeconds=0;sampleFrames=0;nextPerformanceSample=now+5;
    }
    void CloseGraphics(){
        PlayerPrefs.SetFloat("touchSize",touchSize);
        PlayerPrefs.SetInt("leftHanded",leftHanded?1:0);
        PlayerPrefs.SetInt("aimBrake",aimBrake?1:0);
        PlayerPrefs.SetFloat("aimSpeed",aimSensitivity);
        PlayerPrefs.SetFloat("lookSpeed",lookSensitivity);
        WriteHud();editingHud=false;dragKey=-1;PlayerPrefs.Save();graphicsOpen=false;
    }
    void DrawScenery(float mid){
        if(editingHud){DrawHudEditor(mid);return;}
        float y=H*.5f-303;
        Panel(new(0,0,W,H),ink);
        Panel(new(mid-360,y,720,606),steel);
        Text(new(mid-350,y+21,700,42),"GRÁFICOS E CONTROLES",26,Color.white);
        for(int i=0;i<4;i++){
            if(Button(new(mid-326+i*166,y+85,154,52),Levels[i],i==ceiling,19)){
                ceiling=i;nextPerformanceSample=0;ApplyScenery(i);
                PlayerPrefs.SetInt("scenery",i);PlayerPrefs.Save();
            }
        }
        Text(new(mid-350,y+150,700,44),scenery==0?"Sem sombras dinâmicas • Efeitos reduzidos":
            (scenery==1?"Sombras simples":"Sombras suaves")+" até "+Ranges[scenery]+" m • Relevo nas superfícies",18,Color.white);
        Text(new(mid-350,y+205,700,34),"UNIFORME  /  VISUAL LOCAL",17,cyan);
        for(int i=0;i<3;i++){
            if(Button(new(mid-296+i*200,y+247,192,47),Fabrics[i],outfit==i,18)){
                outfit=i;PlayerPrefs.SetInt("outfit",i);PlayerPrefs.Save();
                if(playing&&heroVisual&&hero.Alive)heroVisual.Outfit(i);
            }
        }
        if(Button(new(mid-296,y+312,592,43),automatic?"ADAPTAR FPS   •   ATIVO    /    "+Levels[scenery]:"ADAPTAR FPS   •   DESLIGADO",false,17)){
            automatic=!automatic;nextPerformanceSample=0;
            if(!automatic)ApplyScenery(ceiling);
            PlayerPrefs.SetInt("autoQuality",automatic?1:0);PlayerPrefs.Save();
        }
        void Slider(string label,float top,ref float value){
            Text(new(mid-296,top,175,36),label,17,Color.white,true);
            value=GUI.HorizontalSlider(new(mid-110,top+11,307,24),value,.25f,2f);
            Text(new(mid+204,top,90,36),Mathf.RoundToInt(value*100)+"%",17,amber);
        }
        Slider("CÂMERA",y+373,ref lookSensitivity);
        Slider("MIRA",y+424,ref aimSensitivity);
        if(Application.isMobilePlatform){
            if(Button(new(mid-306,y+472,182,39),leftHanded?"CANHOTO":"DESTRO",leftHanded,16))leftHanded=!leftHanded;
            if(Button(new(mid-117,y+472,221,39),aimBrake?"AJUDA LOCAL  ON":"AJUDA LOCAL  OFF",aimBrake,15))aimBrake=!aimBrake;
            if(Button(new(mid+110,y+472,196,39),"BOTÕES  "+Mathf.RoundToInt(touchSize*100)+"%",false,15)){
                touchSize=touchSize>.99f?touchSize>1.01f?.8f:1.05f:touchSize<.85f?.9f:1;
                for(int i=0;i<actions.Length;i++)if(i!=11&&HudConflict(i)){touchSize=.8f;break;}
            }
        }else Text(new(mid-330,y+475,660,32),"Q ou roda do mouse   /   Trocar arma       V   /   Arma anterior",16,Color.white);
        if(Application.isMobilePlatform){
            if(Button(new(mid-305,y+525,180,55),MobileFps+" FPS",false,18)){
                PlayerPrefs.SetInt("fps60",MobileFps==30?1:0);
                Application.targetFrameRate=MobileFps;nextPerformanceSample=0;
            }
            if(Button(new(mid+125,y+525,180,55),"EDITAR HUD",false,18))editingHud=true;
        }
        if(Button(new(mid-108,y+525,216,55),"VOLTAR"))CloseGraphics();
    }
    Mesh contactMesh;
    Material contactMaterial;
    void DrawContacts(){
        if(!playing||worker||scenery!=0||!cam)return;
        if(!contactMesh){
            contactMaterial=new Material(Shader.Find("Sprites/Default"));
            const int segments=16;
            var points=new Vector3[segments+1];
            var colors=new Color[segments+1];
            var faces=new int[segments*3];
            colors[0]=new Color(0,0,0,.48f);
            for(int i=0;i<segments;i++){
                float angle=i*Mathf.PI*2/segments;
                points[i+1]=new Vector3(.49f*Mathf.Cos(angle),0,.36f*Mathf.Sin(angle));
                faces[3*i+1]=1+(i+1)%segments;faces[3*i+2]=i+1;
            }
            contactMesh=new Mesh{name="Contato",vertices=points,colors=colors,triangles=faces};
        }
        foreach(var actor in actors){
            if(!actor.Alive||actor.Airborne||(cam.transform.position-actor.Pos).sqrMagnitude>324)continue;
            if(!Physics.Raycast(actor.Pos+Vector3.up*.25f,Vector3.down,out var hit,.55f,Morro.Mask,QueryTriggerInteraction.Ignore)||hit.normal.y<.8f)continue;
            var matrix=Matrix4x4.TRS(hit.point+hit.normal*.018f,Quaternion.FromToRotation(Vector3.up,hit.normal)*actor.transform.rotation,Vector3.one);
            Graphics.DrawMesh(contactMesh,matrix,contactMaterial,0,cam,0,null,UnityEngine.Rendering.ShadowCastingMode.Off,false);
        }
    }
    ParticleSystem dust;
    internal void Dust(Vector3 point,bool burst=false){
        if(scenery==0||!round||!cam||(!burst&&(cam.transform.position-point).sqrMagnitude>625))return;
        if(!dust||dust.transform.parent!=round){
            dust=CreateImpactParticles();dust.name="Poeira da rua";
            var main=dust.main;main.gravityModifier=0;main.maxParticles=96;
        }
        int count=burst?scenery*9:scenery;
        for(int i=0;i<count;i++){
            float angle=i*2.4f;
            dust.Emit(new ParticleSystem.EmitParams{
                position=point+Vector3.up*.09f,
                velocity=new Vector3(Mathf.Cos(angle),.42f,Mathf.Sin(angle))*(burst?3+i%4:.36f),
                startLifetime=burst?.48f:.28f,startSize=burst?.76f:.27f,
                startColor=new Color(.81f,.68f,.52f,burst?.45f:.23f)
            },1);
        }
    }
}
internal sealed class SurfaceRelief:MonoBehaviour {
    readonly Dictionary<Texture2D,Texture2D> normals=new();
    readonly List<Material> materials=new();
    int level;
    public void Register(Texture2D tile,Color32[] pixels){
        int w=tile.width,h=tile.height;
        var data=new Color32[pixels.Length];
        float Sample(int x,int y)=>pixels[((y+h)%h)*w+(x+w)%w].g/255f;
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            float a=Sample(x-1,y)-Sample(x+1,y),b=Sample(x,y-1)-Sample(x,y+1);
            Vector3 n=new Vector3(a,b,.52f).normalized;
            data[y*w+x]=new Color(.5f+n.x*.5f,.5f+n.y*.5f,.5f+n.z*.5f,1);
        }
        var map=new Texture2D(w,h,TextureFormat.RGBA32,true,true){name=tile.name+" • relevo"};
        map.SetPixels32(data);map.Apply(true,true);normals.Add(tile,map);
    }
    public void Bind(Material m){
        if(m.mainTexture is Texture2D t&&normals.TryGetValue(t,out var map)&&m.HasProperty("_BumpMap")){
            m.SetTexture("_BumpMap",map);materials.Add(m);Configure(m);
        }
    }
    void Configure(Material m){
        if(level>0)m.EnableKeyword("_NORMALMAP");else m.DisableKeyword("_NORMALMAP");
        m.mainTexture.anisoLevel=1<<level;
        m.GetTexture("_BumpMap").anisoLevel=1<<level;
    }
    public void SetLevel(int value){level=value;foreach(var m in materials)if(m)Configure(m);}
    void OnDestroy(){foreach(var t in normals.Values)Destroy(t);}
}
}
