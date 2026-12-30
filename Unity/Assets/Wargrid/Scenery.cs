using System.Collections.Generic;
using UnityEngine;
namespace Wargrid {
internal sealed class MetalSurface:MonoBehaviour {}
public partial class Match {
    internal SurfaceRelief relief;
    int scenery,outfit;
    static readonly string[] Fabrics={"ORIGINAL","OLIVA","AREIA"};
    internal int SceneQuality=>scenery;
    bool graphicsOpen;
    static readonly string[] Levels={"BAIXO","MÉDIO","ALTO","ULTRA"};
    static readonly int[] Ranges={0,32,54,80};
    void ApplyScenery(int value){
        scenery=Mathf.Clamp(value,0,3);
        QualitySettings.shadows=scenery==0?ShadowQuality.Disable:scenery==1?ShadowQuality.HardOnly:ShadowQuality.All;
        QualitySettings.shadowDistance=Ranges[scenery];
        QualitySettings.shadowResolution=(ShadowResolution)scenery;
        QualitySettings.shadowCascades=scenery<2?0:scenery==2?2:4;
        RenderSettings.sun.shadows=scenery==0?LightShadows.None:scenery==1?LightShadows.Hard:LightShadows.Soft;
        if(relief)relief.SetLevel(scenery);
        map?.bairro.Quality(scenery);
    }
    void DrawScenery(float mid){
        float y=H*.5f-210;
        Panel(new(0,0,W,H),ink);
        Panel(new(mid-360,y,720,420),steel);
        Text(new(mid-350,y+21,700,42),"QUALIDADE GRÁFICA",26,Color.white);
        for(int i=0;i<4;i++){
            if(Button(new(mid-326+i*166,y+85,154,52),Levels[i],i==scenery,19)){
                ApplyScenery(i);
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
        if(Button(new(mid-108,y+331,216,55),"VOLTAR"))graphicsOpen=false;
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
