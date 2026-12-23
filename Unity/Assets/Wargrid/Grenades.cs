using System.Collections.Generic;
using UnityEngine;

namespace Wargrid {
public partial class Match {
    public static readonly string[] Types={"FUMAÇA","MOLOTOV","FLASH","FRAG"};
    int selected;
    int[] stock;
    float nextThrow;
    sealed class Grenade {
        public int type;
        public Transform model;
        public Vector3 v,p;
        public float fuse,age,life,damageAt;
        public Renderer[] wisps;
        public Light burstLight;
    }
    readonly List<Grenade> effects=new();
    Material mist,flame;
    Material Cloud(bool hot){
        var m=new Material(Shader.Find("Sprites/Default"));
        var tex=new Texture2D(96,96,TextureFormat.RGBA32,false);
        for(int y=0;y<96;y++)for(int x=0;x<96;x++){
            float r=new Vector2(x-48,y-48).magnitude/48;
            float noise=Mathf.PerlinNoise(x*.09f,y*.09f)*.7f+Mathf.PerlinNoise(x*.24f,y*.24f)*.3f;
            var c=hot?Color.Lerp(new Color(1,.2f,.01f),new Color(1,1,.3f),noise):Color.Lerp(new Color(.23f,.26f,.29f),new Color(.84f,.85f,.81f),noise);
            c.a=Mathf.SmoothStep(0,1,Mathf.Clamp01((1-r)*2.5f+noise*.65f-.6f))*.84f;
            tex.SetPixel(x,y,c);
        }
        tex.Apply(false,true);m.mainTexture=tex;return m;
    }
    float smokePoseAt=-1f;
    bool pendingSmoke;
    int queuedThrowable;
    void RequestThrow(){
        if(pendingSmoke||stock[selected]<=0||clock<nextThrow||!hero.Alive)return;
        if(!heroVisual){ThrowType(selected);return;}
        queuedThrowable=selected;
        heroVisual.PrepareThrowVisual(queuedThrowable);
        smokePoseAt=clock;pendingSmoke=true;
    }
    void UpdateThrowPose(){
        if(!heroVisual)return;
        float elapsed=smokePoseAt<0f?-1f:clock-smokePoseAt;
        heroVisual.ThrowPose(elapsed);
        if(!pendingSmoke||elapsed<OperatorPresentation.ReleaseTime)return;
        pendingSmoke=false;
        ThrowType(queuedThrowable);
    }
    void Throw()=>ThrowType(selected);
    void ThrowType(int type){
        if(stock[type]<=0||clock<nextThrow||!hero.Alive)return;
        stock[type]--;nextThrow=clock+.9f;
        var g=new Grenade{p=hero.Eye,v=Quaternion.Euler(pitch-12,yaw,0)*Vector3.forward*19,type=type,fuse=1.65f};
        g.model=OperatorPresentation.BuildThrowable(map,round,type);
        g.model.position=g.p;
        effects.Add(g);
    }
    public static bool Crosses(Vector3 a,Vector3 b,Vector3 center,float radius){
        var ab=b-a;
        return (a+ab*Mathf.Clamp01(Vector3.Dot(center-a,ab)/Mathf.Max(.0001f,ab.sqrMagnitude))-center).sqrMagnitude<radius*radius;
    }
    bool Smoky(Vector3 a,Vector3 b){
        foreach(var g in effects)if(g.type==0&&g.wisps!=null&&Crosses(a,b,g.p+Vector3.up*1.6f,Mathf.Min(5,g.age*8,g.life*4)))return true;
        return false;
    }
    void Burst(Grenade g){
        Destroy(g.model.gameObject);
        g.life=g.type==0?13f:g.type==1?7f:g.type==2?.34f:.95f;
        g.wisps=new Renderer[g.type==0?34:g.type==1?22:g.type==2?3:26];
        for(int i=0;i<g.wisps.Length;i++){
            var t=map.Part(round,g.p,Vector3.one,"FFFFFF",PrimitiveType.Quad);
            var renderer=t.GetComponent<Renderer>();
            renderer.sharedMaterial=g.type==0||g.type==2||(g.type==3&&i>=17)?mist:flame;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            g.wisps[i]=renderer;
        }
        if(g.type>=2){
            var light=new GameObject("Clarão da detonação").AddComponent<Light>();
            g.burstLight=light;
            light.transform.SetParent(round,false);
            light.transform.position=g.p+Vector3.up*.35f;
            light.type=LightType.Point;
            light.color=g.type==2?new Color(.79f,.91f,1f):new Color(1f,.62f,.26f);
            light.range=g.type==2?8f:7f;
            light.intensity=3f;
        }
        PaintBurst(g);
        Sound(g.p,.55f);
        if(g.type<2)return;
        foreach(var p in actors){
            if(!p.Alive||Physics.Linecast(g.p,p.Eye,Morro.Mask))continue;
            float dist=Vector3.Distance(g.p,p.Eye);
            if(g.type==3&&dist<9)Damage(p,Mathf.RoundToInt(145*(1-dist/9)),hero);
            if(g.type==2&&dist<19&&!Smoky(g.p,p.Eye)){
                float facing=Vector3.Dot((p==hero?cam.transform.forward:p.transform.forward),(g.p-p.Eye).normalized);
                p.blind=Mathf.Max(p.blind,clock+(facing>.25f?4:.85f)*(1-dist/19));
            }
        }
    }
    MaterialPropertyBlock burstTint;
    static readonly int BurstColor=Shader.PropertyToID("_Color");
    static readonly int BurstRendererColor=Shader.PropertyToID("_RendererColor");

    void PaintBurst(Grenade g){
        burstTint ??= new MaterialPropertyBlock();
        for(int i=0;i<g.wisps.Length;i++){
            var renderer=g.wisps[i];
            var t=renderer.transform;
            float angle=i*2.39996f;
            var radial=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
            var position=g.p;
            float life=g.age, roll=i*67f, width=1, height=1;
            Color color=Color.white;
            if(g.type==0){
                float spread=Mathf.Min(1,life*1.55f);
                float radius=Mathf.Sqrt((float)i/g.wisps.Length)*3.7f;
                position+=Quaternion.Euler(0,life*7.5f,0)*radial*(spread*radius);
                position.y+=(1.6f+1.05f*Mathf.Sin(i*13+life))*spread;
                width=height=spread*(5.2f+.5f*Mathf.Sin(angle));
                color.a=Mathf.SmoothStep(0,1,Mathf.Clamp01(g.life*.7f));
                roll+=life*8;
            }else if(g.type==1){
                float pulse=Mathf.Repeat(i*.37f+life*1.6f,1);
                position+=radial*(3.7f*Mathf.Sqrt((float)i/g.wisps.Length));
                position.y+=.24f+pulse*.8f;
                width=.85f*(1.2f-pulse*.55f);
                height=width*(1.15f+pulse);
                color.a=Mathf.Clamp01(life*8)*Mathf.Clamp01(g.life*2)*Mathf.Sin(pulse*Mathf.PI);
                roll=Mathf.Sin(angle)*13;
            }else if(g.type==2){
                position.y+=.38f;
                width=height=(1.5f+i*1.2f)*(1+life*3f);
                color=new Color(.82f,.94f,1f,Mathf.Pow(Mathf.Clamp01(1-life/(.16f+i*.08f)),2));
            }else if(i==0){
                position.y+=.38f;
                width=height=1.9f+life*6;
                color=new Color(1f,.84f,.54f,Mathf.Clamp01(1-life*6f));
            }else if(i<17){
                float distance=life*(5f+i%5*.9f);
                position+=radial*distance;
                position.y+=Mathf.Max(.1f,.25f+life*(2f+i%4*.65f)-life*life*6f);
                width=.12f;height=.46f;
                color=new Color(1f,.79f,.45f,Mathf.Clamp01(1-life*2.25f));
                var screen=cam.transform.InverseTransformDirection(radial+Vector3.up*.35f);
                roll=-Mathf.Atan2(screen.x,screen.y)*Mathf.Rad2Deg;
            }else{
                position+=radial*(.2f+life*(1.7f+i%4*.47f));
                position.y+=.2f+life*(.35f+i%3*.2f);
                width=(.7f+life*2.7f)*(1f+(i%3)*.23f);
                height=width*.64f;
                color=new Color(.74f,.65f,.51f,Mathf.Clamp01(life*7f)*Mathf.Clamp01(g.life*1.7f));
            }
            t.SetPositionAndRotation(position,cam.transform.rotation*Quaternion.Euler(0,0,roll));
            t.localScale=new Vector3(width,height,1);
            burstTint.SetColor(BurstColor,color);
            burstTint.SetColor(BurstRendererColor,Color.white);
            renderer.SetPropertyBlock(burstTint);
        }
        if(g.burstLight)g.burstLight.intensity=3f*Mathf.Clamp01(1-g.age*8f);
    }
    void Effects(float dt){
        for(int j=effects.Count-1;j>=0;j--){
            var g=effects[j];
            if(g.wisps==null){
                g.v+=Vector3.down*14*dt;
                if(Physics.SphereCast(g.p,.1f,g.v.normalized,out var hit,g.v.magnitude*dt,Morro.Mask)){
                    g.p=hit.point+hit.normal*.12f;g.v=Vector3.Reflect(g.v,hit.normal)*.48f;
                    if(g.type==1)g.fuse=0;
                }else g.p+=g.v*dt;
                g.model.position=g.p;g.fuse-=dt;
                if(g.fuse<=0)Burst(g);
                continue;
            }
            g.age+=dt;g.life-=dt;
            if(g.life<=0){
                foreach(var renderer in g.wisps)Destroy(renderer.gameObject);
                if(g.burstLight)Destroy(g.burstLight.gameObject);
                effects.RemoveAt(j);continue;
            }
            if(g.type==1&&clock>=g.damageAt){
                g.damageAt=clock+.25f;
                foreach(var p in actors)if(p.Alive&&(p.Pos-g.p).sqrMagnitude<18&&!Physics.Linecast(g.p,p.Eye,Morro.Mask))Damage(p,9,hero);
            }
            PaintBurst(g);
        }
    }
}
}