using System.Collections.Generic;
using UnityEngine;

namespace Wargrid {
public partial class Match {
    public static readonly string[] Types={"FUMAÇA","MOLOTOV","FLASH","FRAG"};
    int selected;
    int[] stock;
    float nextThrow;
    sealed class Grenade {
        public int type,serial;
        public Operator sender;
        public Transform model;
        public Vector3 v,p;
        public float fuse,age,life;
        public Renderer[] wisps;
        public Light burstLight;
        public FireCell[] fireCells;
        public Dictionary<Operator,float> fireDamageAt;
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
        var g=new Grenade{sender=hero,serial=++grenadeSerial,p=hero.Eye,v=Quaternion.Euler(pitch-12,yaw,0)*Vector3.forward*19,type=type,fuse=1.65f};
        g.model=OperatorPresentation.BuildThrowable(map,round,type);
        g.model.position=g.p;
        effects.Add(g);
    }
    public static bool Crosses(Vector3 a,Vector3 b,Vector3 center,float radius){
        var ab=b-a;
        return (a+ab*Mathf.Clamp01(Vector3.Dot(center-a,ab)/Mathf.Max(.0001f,ab.sqrMagnitude))-center).sqrMagnitude<radius*radius;
    }
    const float SmokeDuration=20f, SmokeRadiusScale=1.3f, SmokeOffsetY=1.6f;
    static float SmokeRadius(Grenade g)=>SmokeRadiusScale*Mathf.Min(5f,Mathf.Min(g.age*8f,g.life*4f));
    bool Smoky(Vector3 a,Vector3 b){
        foreach(var g in effects)if(g.type==0&&g.wisps!=null&&Crosses(a,b,g.p+Vector3.up*SmokeOffsetY,SmokeRadius(g)))return true;
        return false;
    }
    const float FireDuration=20f, FireDamageInterval=.25f, FireRadiusScale=1.2f;
    const float FireDamageCheckRange=5f*FireRadiusScale;
    const int FireDamage=9, FireCells=19, FireEmbers=12, FireSmoke=10;
    const int FireTongueStart=1+FireCells, FireEmberStart=FireTongueStart+FireCells*2, FireSmokeStart=FireEmberStart+FireEmbers;
    sealed class FireCell {
        public Vector3 point,normal;
        public float radius,delay,angle;
    }
    Material[] fireTongues;
    Material firePool;
    static readonly int FireAge=Shader.PropertyToID("_FireAge");
    static readonly int FireSeed=Shader.PropertyToID("_FireSeed");
    static readonly int FirePoolLayer=Shader.PropertyToID("_Pool");

    Material FireSurface(bool pool,int variant=0){
        // This shader is loaded explicitly so runtime-created materials also work in standalone builds.
        var shader=Resources.Load<Shader>("WargridMolotovFire");
        if(shader&&shader.isSupported){
            var material=new Material(shader){name=pool?"Base incandescente":"Chamas turbulentas",renderQueue=pool?2990:3000};
            material.SetFloat(FirePoolLayer,pool?1f:0f);
            material.SetFloat(FireSeed,variant*7.13f);
            return material;
        }
        var m=new Material(flame){name=pool?"Poça em chamas":"Língua de fogo"};
        const int size=96;
        var tex=new Texture2D(size,size,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color[size*size];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            float u=(x+.5f)/size*2f-1f,v=(y+.5f)/size;
            float noise=Mathf.PerlinNoise(u*3.8f+8f+variant*3f,v*6.7f+2f);
            float detail=Mathf.PerlinNoise(u*11f+variant*2f+15f,v*16f+3f);
            Color c;
            if(pool){
                float w=v*2f-1f;
                float r=Mathf.Sqrt(u*u+w*w);
                float shape=r+(noise-.5f)*.23f+(detail-.5f)*.075f;
                float strands=Mathf.PerlinNoise(u*11f+v*8f+6f,v*3f)*.76f+detail*.24f;
                float hot=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.41f,.76f,strands+Mathf.Clamp01(1f-r)*.15f));
                c=Color.Lerp(new Color(.14f,.022f,.009f),new Color(1f,.43f,.045f),hot);
                c.a=(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.68f,.97f,shape)))*.91f;
            }else{
                float bend=Mathf.Sin(v*(5.5f+variant*.8f)+variant*1.7f)*v*.44f;
                float width=Mathf.Lerp(.79f,.065f,Mathf.Pow(v,.78f));
                float edge=width-Mathf.Abs(u-bend)+(noise-.48f)*(.24f+v*.32f);
                float core=Mathf.Clamp01(edge*1.45f+(1f-v)*.36f+(detail-.5f)*.28f);
                c=Color.Lerp(new Color(.93f,.16f,.014f),new Color(1f,.95f,.66f),core);
                c.a=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(edge*5f))*Mathf.Clamp01(v*17f)*Mathf.Clamp01((1f-v)*4.5f);
            }
            pixels[y*size+x]=c;
        }
        tex.SetPixels(pixels);tex.Apply(true,true);m.mainTexture=tex;return m;
    }

    FireCell[] BuildFireCells(Grenade g){
        var cells=new FireCell[FireCells];
        if(!Physics.Raycast(g.p+Vector3.up*.24f,Vector3.down,out var origin,6f,Morro.Mask,QueryTriggerInteraction.Ignore)||origin.normal.y<.5f)return cells;
        g.p=origin.point+Vector3.up*.035f;
        for(int i=0;i<cells.Length;i++){
            float angle=i*2.39996f;
            float distance=Mathf.Sqrt((float)i/(cells.Length-1))*(2.92f+.27f*Mathf.Sin(angle*3f));
            var offset=new Vector3(Mathf.Sin(angle),0f,Mathf.Cos(angle))*(distance*FireRadiusScale);
            if(!Physics.Raycast(origin.point+offset+Vector3.up*.8f,Vector3.down,out var surface,1.7f,Morro.Mask,QueryTriggerInteraction.Ignore)||surface.normal.y<.5f)continue;
            if(Physics.Linecast(g.p+Vector3.up*.3f,surface.point+Vector3.up*.3f,Morro.Mask,QueryTriggerInteraction.Ignore))continue;
            cells[i]=new FireCell{point=surface.point,normal=surface.normal,radius=(1.02f+.17f*Mathf.Sin(i*1.73f))*FireRadiusScale,delay=distance*.25f,angle=angle};
        }
        return cells;
    }

    static float PoolGrowth(FireCell cell,float age)=>Mathf.SmoothStep(0f,1f,Mathf.Clamp01((age-cell.delay)*2.7f));

    bool TouchesFire(Grenade g,Vector3 feet){
        foreach(var cell in g.fireCells){
            if(cell==null)continue;
            float growth=PoolGrowth(cell,g.age);
            if(growth<=0f)continue;
            var delta=feet-cell.point;
            float above=Vector3.Dot(delta,cell.normal);
            if(above<-.26f||above>.83f)continue;
            float radius=cell.radius*growth+.21f;
            if((delta-cell.normal*above).sqrMagnitude>radius*radius)continue;
            if(!Physics.Linecast(cell.point+Vector3.up*.23f,feet+Vector3.up*.23f,Morro.Mask,QueryTriggerInteraction.Ignore))return true;
        }
        return false;
    }

    void BurnActors(Grenade g){
        foreach(var p in actors){
            if(!p.Alive||(p.Pos-g.p).sqrMagnitude>FireDamageCheckRange*FireDamageCheckRange)continue;
            if(g.fireDamageAt.TryGetValue(p,out float next)&&clock<next)continue;
            if(!TouchesFire(g,p.Pos))continue;
            g.fireDamageAt[p]=clock+FireDamageInterval;
            Damage(p,FireDamage,g.sender??hero,environmental:true,source:8);
        }
    }

    void Burst(Grenade g){
        if(g.type==3){
            Dust(g.p,true);
            if(scenery>0)Shards(g.p+Vector3.up*.2f,true);
        }
        Destroy(g.model.gameObject);
        g.life=g.type==0?SmokeDuration:g.type==1?FireDuration:g.type==2?.34f:.95f;
        g.wisps=new Renderer[g.type==0?(scenery==0?22:34):g.type==1?FireSmokeStart+FireSmoke:g.type==2?3:26];
        if(g.type==1){
            if(!firePool)firePool=FireSurface(true);
            if(fireTongues==null){
                fireTongues=new Material[4];
                for(int i=0;i<fireTongues.Length;i++)fireTongues[i]=FireSurface(false,i);
            }
            g.fireCells=BuildFireCells(g);
            g.fireDamageAt=new Dictionary<Operator,float>();
        }
        for(int i=0;i<g.wisps.Length;i++){
            var t=map.Part(round,g.p,Vector3.one,"FFFFFF",PrimitiveType.Quad);
            var renderer=t.GetComponent<Renderer>();
            if(g.type==1){
                renderer.sharedMaterial=i==0?flame:i<FireTongueStart?firePool:i<FireEmberStart?fireTongues[i%fireTongues.Length]:i<FireSmokeStart?flame:mist;
            }else renderer.sharedMaterial=g.type==0||g.type==2||(g.type==3&&i>=17)?mist:flame;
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
        if(WebGuest||LanGuest||g.type<2)return;
        foreach(var p in actors){
            if(!p.Alive||Physics.Linecast(g.p,p.Eye,Morro.Mask))continue;
            float dist=Vector3.Distance(g.p,p.Eye);
            if(g.type==3&&dist<9)Damage(p,Mathf.RoundToInt(145*(1-dist/9)),g.sender??hero,source:9);
            if(g.type==2&&dist<19&&!Smoky(g.p,p.Eye)){
                float facing=Vector3.Dot((p==hero?cam.transform.forward:p.transform.forward),(g.p-p.Eye).normalized);
                p.blind=Mathf.Max(p.blind,clock+(facing>.25f?4:.85f)*(1-dist/19));
            }
        }
    }
    MaterialPropertyBlock burstTint;
    static readonly int BurstColor=Shader.PropertyToID("_Color");
    static readonly int BurstRendererColor=Shader.PropertyToID("_RendererColor");

    void PaintFire(Grenade g){
        float fuel=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(g.life/2.2f));
        float ignition=Mathf.Clamp01(1f-g.age*3.8f);
        var cameraForward=cam.transform.forward;
        cameraForward.y=0f;
        var upright=cameraForward.sqrMagnitude>.001f?Quaternion.LookRotation(cameraForward):Quaternion.Euler(0f,cam.transform.eulerAngles.y,0f);
        var wind=new Vector3(.83f,0f,.41f);
        for(int i=0;i<g.wisps.Length;i++){
            var renderer=g.wisps[i];
            if(i==0){
                if(ignition<=0f){renderer.enabled=false;continue;}
                float size=1.15f+g.age*9f;
                SetFireVisual(renderer,g.p+Vector3.up*.32f,upright,size,size*.67f,new Color(1f,.91f,.53f,ignition*ignition));
                continue;
            }

            bool pool=i<FireTongueStart;
            bool tongue=i>=FireTongueStart&&i<FireEmberStart;
            bool ember=i>=FireEmberStart&&i<FireSmokeStart;
            int index=pool?i-1:tongue?(i-FireTongueStart)/2:((i-FireEmberStart)*7)%FireCells;
            var cell=g.fireCells[index];
            float growth=cell==null?0f:PoolGrowth(cell,g.age);
            renderer.enabled=growth>.01f;
            if(!renderer.enabled)continue;
            float t=g.age-cell.delay;
            float noise=Mathf.PerlinNoise(i*.72f+3f,t*(2.2f+(i%5)*.61f));
            if(pool){
                var axis=Quaternion.AngleAxis(cell.angle*Mathf.Rad2Deg,cell.normal)*Vector3.ProjectOnPlane(Vector3.forward,cell.normal);
                var rotation=Quaternion.LookRotation(-cell.normal,axis);
                float size=2.33f*cell.radius*growth;
                var tint=new Color(1f,1f,.93f,Mathf.Lerp(.04f,.99f,fuel)*Mathf.Sqrt(growth));
                SetFireVisual(renderer,cell.point+cell.normal*(.021f+index*.0013f),rotation,size,size,tint,g.age);
            }else if(tongue){
                bool tall=(i-FireTongueStart)%2==0;
                float phase=Mathf.Repeat(t*(.94f+i%7*.132f)+i*.61803f,1f);
                float pulse=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(phase*6f))*(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.56f,1f,phase)));
                float vigor=(.59f+noise*.76f)*Mathf.Lerp(.29f,1f,fuel)*growth;
                float crest=index%4==1?1.44f:.92f;
                float height=(tall?crest:.64f)*vigor*Mathf.Lerp(.69f,1.21f,phase);
                float width=(tall?1.46f:2.07f)*Mathf.Lerp(1.08f,.76f,phase)*growth;
                var side=new Vector3(Mathf.Sin(cell.angle),0f,Mathf.Cos(cell.angle));
                var pos=cell.point+side*(tall?-.18f:.21f)*growth+wind*(phase*phase*.19f);
                pos.y+=height*.48f+phase*phase*.09f;
                float roll=(noise-.5f)*24f-4f-phase*7f;
                float alpha=(tall?pulse*.94f:(.37f+pulse*.57f))*fuel*Mathf.Sqrt(growth);
                var tint=new Color(1f,Mathf.Lerp(1f,.88f,phase),Mathf.Lerp(1f,.69f,phase),alpha);
                SetFireVisual(renderer,pos,upright*Quaternion.Euler(0f,tall?-22f:24f,roll),width,height,tint,t+i*.137f);
            }else if(ember){
                float phase=Mathf.Repeat(t*(.61f+i%4*.13f)+i*.38197f,1f);
                var pos=cell.point+wind*(phase*.57f)+Vector3.up*(.34f+phase*(1.7f+i%3*.34f));
                pos+=Vector3.right*(noise-.5f)*phase*.65f;
                float size=(.056f+i%4*.019f)*Mathf.Lerp(1f,.48f,phase);
                float alpha=Mathf.Sin(phase*Mathf.PI)*fuel*growth;
                SetFireVisual(renderer,pos,upright*Quaternion.Euler(0f,0f,-22f),size,size*2.5f,new Color(1f,1f-phase*.43f,.34f,alpha));
            }else{
                float phase=Mathf.Repeat(t*(.31f+i%4*.055f)+i*.61803f,1f);
                var pos=cell.point+wind*(phase*(1.1f+phase*.9f))+Vector3.up*(.48f+phase*2.12f);
                float size=.72f+phase*1.54f;
                float alpha=Mathf.Sin(phase*Mathf.PI)*Mathf.Clamp01(t*1.4f)*Mathf.Clamp01(g.life*.68f);
                SetFireVisual(renderer,pos,cam.transform.rotation*Quaternion.Euler(0f,0f,i*53f+t*11f),size,size*.91f,new Color(.48f,.37f,.29f,alpha*.21f));
            }
        }
    }

    void SetFireVisual(Renderer renderer,Vector3 position,Quaternion rotation,float width,float height,Color tint,float age=0f){
        var t=renderer.transform;
        t.SetPositionAndRotation(position,rotation);
        t.localScale=new Vector3(width,height,1f);
        burstTint.SetColor(BurstColor,tint);
        burstTint.SetColor(BurstRendererColor,Color.white);
        burstTint.SetFloat(FireAge,age);
        renderer.SetPropertyBlock(burstTint);
    }

    void PaintBurst(Grenade g){
        burstTint ??= new MaterialPropertyBlock();
        if(g.type==1){PaintFire(g);return;}
        for(int i=0;i<g.wisps.Length;i++){
            var renderer=g.wisps[i];
            var t=renderer.transform;
            float angle=i*2.39996f;
            var radial=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
            var position=g.p;
            float life=g.age, roll=i*67f, width=1, height=1;
            Color color=Color.white;
            if(g.type==0){
                float spread=Mathf.Clamp01(SmokeRadius(g)/(5f*SmokeRadiusScale));
                float radius=Mathf.Sqrt((float)i/g.wisps.Length)*3.7f*SmokeRadiusScale;
                position+=Quaternion.Euler(0,life*7.5f,0)*radial*(spread*radius);
                float swell=Mathf.Sin(i*13f+life*(.48f+.11f*(i%5)));
                position.y+=Mathf.Max(.35f,SmokeOffsetY+.84f*SmokeRadiusScale*swell)*Mathf.Min(1,life*2f);
                width=spread*(4.9f+.5f*Mathf.Sin(angle)+.23f*swell)*SmokeRadiusScale;
                height=width*(.86f+.1f*Mathf.Sin(angle+life*.6f));
                color=Color.Lerp(new Color(.60f,.65f,.69f),new Color(.98f,.95f,.87f),Mathf.Clamp01((position.y-g.p.y)/3f));
                color.a=Mathf.SmoothStep(0,1,Mathf.Clamp01(g.life*.7f));
                float swirl=life*.72f+angle;
                position+=new Vector3(Mathf.Sin(swirl),Mathf.Sin(swirl*.74f),Mathf.Cos(swirl))*(spread*.24f);
                color*=new Color(.95f+.045f*swell,.95f+.04f*swell,.96f+.035f*swell,1);
                roll+=life*(i%2==0?4f:-5f);
            }else if(g.type==2){
                position.y+=.38f;
                width=height=(1.5f+i*1.2f)*(1+life*3f);
                color=new Color(.82f,.94f,1f,Mathf.Pow(Mathf.Clamp01(1-life/(.16f+i*.08f)),2));
            }else if(i==0){
                position.y+=.38f;
                width=height=1.9f+life*6;
                color=new Color(1f,.84f,.54f,Mathf.Clamp01(1-life*6f));
            }else if(i<17){
                float distance=(1f-Mathf.Exp(-life*3.5f))*(2.1f+i%5*.46f);
                position+=radial*distance;
                position.y+=Mathf.Max(.1f,.25f+life*(2f+i%4*.65f)-life*life*6f);
                width=.058f;height=Mathf.Lerp(.52f,.07f,Mathf.Clamp01(life*2.4f));
                color=new Color(1f,.79f,.45f,Mathf.Clamp01(1-life*2.25f));
                var screen=cam.transform.InverseTransformDirection(radial+Vector3.up*.35f);
                roll=-Mathf.Atan2(screen.x,screen.y)*Mathf.Rad2Deg;
            }else{
                position+=radial*(.2f+life*(1.7f+i%4*.47f));
                position.y+=.2f+life*(.75f+i%3*.32f);
                width=(.7f+life*2.7f)*(1f+(i%3)*.23f);
                height=width*.64f;
                color=Color.Lerp(new Color(1f,.72f,.37f),new Color(.56f,.52f,.46f),Mathf.Clamp01(life*3.4f));
                color.a=Mathf.Clamp01(life*9f)*Mathf.Clamp01(g.life*1.7f);
            }
            t.SetPositionAndRotation(position,cam.transform.rotation*Quaternion.Euler(0,0,roll));
            t.localScale=new Vector3(width,height,1);
            burstTint.SetColor(BurstColor,color);
            burstTint.SetColor(BurstRendererColor,Color.white);
            renderer.SetPropertyBlock(burstTint);
        }
        if(g.burstLight)g.burstLight.intensity=(g.type==3?4.5f:3f)*Mathf.Clamp01(1-g.age*8f);
    }
    void ClearBurst(int index){
        var g=effects[index];
        foreach(var renderer in g.wisps)Destroy(renderer.gameObject);
        if(g.burstLight)Destroy(g.burstLight.gameObject);
        effects.RemoveAt(index);
    }

    bool SmokeReachesFire(Grenade fire){
        foreach(var smoke in effects){
            if(smoke.type!=0||smoke.wisps==null)continue;
            float radius=SmokeRadius(smoke);
            if(radius<=0f){
                if(TouchesFire(fire,smoke.p))return true;
                continue;
            }
            var center=smoke.p+Vector3.up*(SmokeOffsetY*Mathf.Min(1f,smoke.age*1.55f));
            foreach(var cell in fire.fireCells){
                if(cell==null)continue;
                float growth=PoolGrowth(cell,fire.age);
                if(growth<=0f)continue;
                var delta=center-cell.point;
                float height=Vector3.Dot(delta,cell.normal);
                float edge=Mathf.Max(0f,(delta-cell.normal*height).magnitude-cell.radius*growth);
                if(height*height+edge*edge>radius*radius)continue;
                var offset=Vector3.up*.23f;
                if(!Physics.Linecast(smoke.p+offset,cell.point+offset,Morro.Mask,QueryTriggerInteraction.Ignore))return true;
            }
        }
        return false;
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
            if(g.life<=0)ClearBurst(j);
        }
        // Resolve smoke after all bursts have advanced so throw order cannot affect fire damage.
        for(int j=effects.Count-1;j>=0;j--){
            var g=effects[j];
            if(g.wisps==null)continue;
            if(g.type==1&&SmokeReachesFire(g)){ClearBurst(j);continue;}
            if(g.age<=0f)continue; // Burst already painted this frame.
            if(g.type==1)BurnActors(g);
            PaintBurst(g);
        }
    }
}
}