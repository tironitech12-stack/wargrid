using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random=UnityEngine.Random;

namespace Wargrid {
public partial class Match:MonoBehaviour {
    public static Match Instance;
    public List<Operator> actors=new();
    public CoreRules rules;
    Morro map; Streets streets; Transform round,core;
    Camera cam; Operator hero;
    [SerializeField] GameObject heroVisualPrefab,rubroVisualPrefab;
    [SerializeField] AudioClip walkFootstep,runFootstep;
    OperatorPresentation heroVisual;
    readonly List<OperatorPresentation> operatorVisuals=new();
    AudioClip report; AudioSource[] voices=new AudioSource[10];int voice;
    float clock,yaw,pitch,recoil,marker,toastUntil,shoulder=1;
    string notice="";
    bool playing,paused,ads;
    int bots=7,level=1,avatarTeam;
    const string AvatarTeamKey="wargrid.avatarTeam";
    Vector3 focus;
    int aliveBlue,aliveRed;
    static readonly string[] Difficulty={"RECRUTA","TÁTICO","VETERANO"};
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){if(!Instance)new GameObject("WARGRID").AddComponent<Match>();}
    void Awake(){
        Instance=this;Application.targetFrameRate=Application.isMobilePlatform?30:60;
        Screen.orientation=ScreenOrientation.LandscapeLeft;
        QualitySettings.vSyncCount=0;QualitySettings.shadowDistance=Application.isMobilePlatform?28:65;
        cam=Camera.main;
        if(!cam){cam=new GameObject("Camera").AddComponent<Camera>();cam.gameObject.AddComponent<AudioListener>();}
        cam.nearClipPlane=.055f;cam.farClipPlane=340;cam.backgroundColor=new Color(.44f,.74f,.93f);
        cam.clearFlags=CameraClearFlags.Skybox;
        var sun=new GameObject("Sol").AddComponent<Light>();sun.type=LightType.Directional;
        sun.transform.rotation=Quaternion.Euler(44,-38,0);sun.color=new Color(1,.89f,.73f);sun.intensity=.92f;
        sun.shadows=LightShadows.Hard;sun.shadowStrength=.72f;RenderSettings.sun=sun;
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.39f,.43f,.49f);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=52;RenderSettings.fogEndDistance=205;
        RenderSettings.fogColor=new Color(.76f,.83f,.87f);
        map=new Morro(transform);streets=new Streets();
        if(TryGetComponent<AltoDaBolaBackdrop>(out var backdrop))backdrop.Build(cam,RenderSettings.fogColor);
        mist=Cloud(false);flame=Cloud(true);
report=AudioClip.Create("Estalo",5500,1,22050,false);
        float[] samples=new float[5500];for(int i=0;i<samples.Length;i++)samples[i]=(Random.value-.5f)*Mathf.Exp(-i/900f);
        report.SetData(samples,0);
        for(int i=0;i<voices.Length;i++){voices[i]=new GameObject("Audio").AddComponent<AudioSource>();voices[i].spatialBlend=.8f;voices[i].minDistance=4;}
        bots=PlayerPrefs.GetInt("bots",7);level=PlayerPrefs.GetInt("level",1);
        avatarTeam=rubroVisualPrefab?Mathf.Clamp(PlayerPrefs.GetInt(AvatarTeamKey),0,1):0;
        Menu();
    }
    void Sound(Vector3 p,float speed){
        var a=voices[voice++%voices.Length];a.transform.position=p;a.pitch=speed;a.PlayOneShot(report,.52f);
    }
    void Unlock(bool free){
        Cursor.lockState=free||Application.isMobilePlatform?CursorLockMode.None:CursorLockMode.Locked;
        Cursor.visible=free;
    }
    void Menu(){
        playing=paused=false;Unlock(true);
        if(round)round.gameObject.SetActive(false);
        bool rioPanorama=TryGetComponent<AltoDaBolaBackdrop>(out _);
        cam.transform.position=new Vector3(29,24,-44);
        cam.transform.LookAt(new Vector3(-11,rioPanorama?10:1,4));cam.fieldOfView=rioPanorama?68:58;
    }
public void Begin(int total,int difficulty){
        bots=Mathf.Clamp(total,0,31);level=Mathf.Clamp(difficulty,0,2);
        PlayerPrefs.SetInt("bots",bots);PlayerPrefs.SetInt("level",level);
        if(round){round.gameObject.SetActive(false);Destroy(round.gameObject);}
        round=new GameObject("Treino").transform;
        effects.Clear();actors.Clear();fingers.Clear();rules=new CoreRules();
        clock=yaw=marker=nextThrow=recoil=toastUntil=0;pitch=4;selected=0;stock=new[]{2,1,2,1};
        int playerTeam=rubroVisualPrefab?avatarTeam:0;
        if(playerTeam==1)yaw=180f;
        heroVisual=null;smokePoseAt=-1f;pendingSmoke=false;
        operatorVisuals.Clear();shotHeads.Clear();lastShotDamage=0;lastHeadshot=false;
        OperatorPresentation azulFit=null,rubroFit=null;
        for(int i=0;i<=bots;i++){
            int team=playerTeam^(i%2);
            var p=new GameObject(i==0?"Você":"BOT "+i).AddComponent<Operator>();
            p.transform.SetParent(round);p.Setup(map,i,team,Morro.Spawn(team,i/2));actors.Add(p);
            p.SetFootstepClips(walkFootstep,runFootstep);
            OperatorPresentation presentation=null;
            bool useRubro=p.team!=0&&rubroVisualPrefab;
            var prefab=useRubro?rubroVisualPrefab:heroVisualPrefab;
            if(prefab){
                var visual=Instantiate(prefab,p.transform);
                presentation=visual.AddComponent<OperatorPresentation>();
                if(!presentation.Setup(p,map,useRubro?rubroFit:azulFit)){visual.SetActive(false);Destroy(visual);presentation=null;}
                else if(useRubro&&!rubroFit)rubroFit=presentation;
                else if(!useRubro&&!azulFit)azulFit=presentation;
            }
            operatorVisuals.Add(presentation);
            shotHeads.Add(presentation?presentation.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head):null);
            if(i==0)heroVisual=presentation;
        }
        hero=actors[0];
        core=map.Part(round,new(0,1,0),Vector3.one*.72f,"FFA314");
        map.Part(core,Vector3.zero,Vector3.one*1.18f,"332D25").localRotation=Quaternion.Euler(0,45,0);
        playing=true;paused=false;Unlock(false);Physics.SyncTransforms();
        Toast("CAPTURE O CORE NO CAMPO");
    }
    void Toast(string s){notice=s;toastUntil=clock+2.4f;}
    void Update(){
        if(!playing||rules.ended)return;
        if(Input.GetKeyDown(KeyCode.Escape)){paused=!paused;Unlock(paused);}
        if(paused)return;
        float dt=Mathf.Min(Time.deltaTime,.065f);clock+=dt;
        Controls(dt);aliveBlue=aliveRed=0;
        foreach(var p in actors){
            if(!p.Alive)continue;
            if(p.team==0)aliveBlue++;else aliveRed++;
            p.Gun.Tick(clock);
            if(p.id!=0)Brain(p,dt);
        }
        Effects(dt);Objective(dt);
        if(!hero.Alive){rules.ended=true;Toast("ELIMINADO");}
        if(rules.ended)Unlock(true);
    }
    int lastShotDamage;
    bool lastHeadshot;
    const float ShotRange=110f;

    void Damage(Operator p,int amount,Operator by,bool environmental=false){
        if(!p.Alive||(!environmental&&p.team==by.team&&p!=by))return;
        p.hp=Mathf.Max(0,p.hp-amount);p.hurt=clock+.28f;
        if(by==hero&&p!=hero&&p.team!=by.team){marker=clock+.14f;lastShotDamage=0;lastHeadshot=false;}
        if(p.Alive){if(operatorVisuals[p.id])operatorVisuals[p.id].Hit();return;}
        if(p.team!=by.team)by.kills++;
        rules.Drop(p.id,Flat(p.Pos));
        if(operatorVisuals[p.id])operatorVisuals[p.id].Die();
        else p.gameObject.SetActive(false);
        if(by==hero&&p!=hero&&p.team!=by.team)Toast("BOT "+p.id+" ELIMINADO");
    }

    bool ResolveFall(Operator p,int amount){
        if(amount<=0)return p.Alive;
        int lost=Mathf.Min(p.hp,amount);
        Damage(p,amount,p);
        if(p==hero&&p.Alive)Toast("QUEDA   -"+lost+" PV");
        return p.Alive;
    }

    readonly List<Transform> shotHeads=new();
    readonly RaycastHit[] shotBodies=new RaycastHit[32];
    struct ShotHit {
        public Operator actor;
        public Collider surface;
        public Vector3 point,normal;
        public bool hit,head;
    }

    ShotHit TraceShot(Operator shooter,Vector3 origin,Vector3 dir){
        var result=new ShotHit{point=origin+dir*ShotRange};
        float wall=ShotRange,nearest=ShotRange;
        if(Physics.Raycast(origin,dir,out var obstacle,ShotRange,Morro.Mask,QueryTriggerInteraction.Ignore)){
            wall=nearest=obstacle.distance;
            result=new ShotHit{surface=obstacle.collider,point=obstacle.point,normal=obstacle.normal,hit=true};
        }
        int count=Physics.RaycastNonAlloc(origin,dir,shotBodies,wall,1<<Morro.Body,QueryTriggerInteraction.Ignore);
        for(int i=0;i<count;i++){
            var body=shotBodies[i];
            if(body.distance>=nearest)continue;
            var victim=body.collider.GetComponent<Operator>();
            if(victim&&victim!=shooter&&victim.Alive){
                nearest=body.distance;
                result=new ShotHit{actor=victim,point=body.point,normal=body.normal,hit=true};
            }
        }
        var bodyActor=result.actor;
        foreach(var target in actors){
            if(target==shooter||!target.Alive)continue;
            var bone=target.id<shotHeads.Count?shotHeads[target.id]:null;
            var center=bone?bone.position+Vector3.up*.085f:target.Eye;
            float radius=.145f;
            var toHead=center-origin;
            float mid=Vector3.Dot(toHead,dir);
            float discriminant=radius*radius-(toHead-dir*mid).sqrMagnitude;
            if(discriminant<=0f)continue;
            float distance=mid-Mathf.Sqrt(discriminant);
            if(distance<0f||distance>=wall)continue;
            if(distance>=nearest&&(result.head||target!=bodyActor||distance-nearest>.42f))continue;
            var point=origin+dir*distance;
            nearest=distance;
            result=new ShotHit{actor=target,point=point,normal=(point-center).normalized,hit=true,head=true};
        }
        return result;
    }

    ParticleSystem bloodSpray;
    Material bloodMaterial;
    Texture2D bloodTexture;
    readonly System.Random bloodRandom=new();

    ParticleSystem CreateBloodSpray(){
        if(!bloodMaterial){
            const int size=64;
            bloodTexture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Máscara do spray",wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                var uv=new Vector2((x+.5f)/size,(y+.5f)/size);
                float radius=((uv-new Vector2(.5f,.5f))*2).magnitude;
                float noise=Mathf.PerlinNoise(x*.17f+19,y*.17f+7);
                float edge=Mathf.Clamp01((1-radius)*2.1f);
                float alpha=Mathf.SmoothStep(0,1,edge)*Mathf.Lerp(.34f,1f,noise);
                pixels[y*size+x]=new Color32(255,255,255,(byte)(alpha*255));
            }
            bloodTexture.SetPixels32(pixels);bloodTexture.Apply(false,true);
            bloodMaterial=new Material(Shader.Find("Sprites/Default")){name="Spray vermelho",mainTexture=bloodTexture};
        }
        var spray=new GameObject("Spray vermelho de impacto").AddComponent<ParticleSystem>();
        spray.transform.SetParent(round,false);
        spray.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=spray.main;
        main.playOnAwake=false;main.loop=true;main.startSpeed=0;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
        main.maxParticles=1024;main.gravityModifier=.34f;
        var emission=spray.emission;emission.enabled=false;
        var shape=spray.shape;shape.enabled=false;
        var fade=spray.colorOverLifetime;fade.enabled=true;
        var gradient=new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.74f,.24f),new GradientAlphaKey(0,1)});
        fade.color=new ParticleSystem.MinMaxGradient(gradient);
        var growth=spray.sizeOverLifetime;growth.enabled=true;
        growth.size=new ParticleSystem.MinMaxCurve(1.65f,AnimationCurve.Linear(0,.6f,1,1));
        var renderer=spray.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=bloodMaterial;renderer.renderMode=ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        spray.Play();
        return spray;
    }

    void ShowBloodSpray(ShotHit hit,Vector3 shotDirection){
        if(!bloodSpray||bloodSpray.transform.parent!=round)bloodSpray=CreateBloodSpray();
        var outward=hit.normal.sqrMagnitude>.01f?hit.normal:-shotDirection;
        var basis=Quaternion.LookRotation(outward);
        float Sample(float min,float max)=>Mathf.Lerp(min,max,(float)bloodRandom.NextDouble());
        int mistCount=hit.head?13:10;
        for(int i=0;i<mistCount+10;i++){
            bool mist=i<mistCount;
            float angle=Sample(0,2*Mathf.PI),spread=Sample(.06f,.88f);
            var direction=basis*new Vector3(Mathf.Cos(angle)*spread,Mathf.Sin(angle)*spread,1).normalized;
            var particle=new ParticleSystem.EmitParams{
                position=hit.point+outward*.045f,
                velocity=direction*(mist?Sample(.5f,1.6f):Sample(1.8f,4.3f))+Vector3.up*.24f,
                startLifetime=mist?Sample(.23f,.42f):Sample(.12f,.26f),
                startSize=mist?Sample(.19f,.41f):Sample(.035f,.095f),
                rotation=angle*Mathf.Rad2Deg,
                startColor=Color.Lerp(new Color(.42f,.018f,.028f,mist?.68f:.95f),new Color(.84f,.047f,.055f,mist?.49f:.9f),Sample(0,1))
            };
            bloodSpray.Emit(particle,1);
        }
    }

    void ShowShotImpact(ShotHit hit){
        bool concretePole=hit.surface&&hit.surface.name==AltoDaBolaCover.PoleSurfaceName;
        if(concretePole){
            var chip=map.Part(round,hit.point+hit.normal*.008f,new Vector3(.078f,.105f,.025f),"B7AC94",PrimitiveType.Sphere);
            chip.name="Concreto lascado no poste";
            chip.rotation=Quaternion.LookRotation(hit.normal)*Quaternion.Euler(0,0,19);
            chip.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            Destroy(chip.gameObject,9f);
        }
        var size=concretePole?new Vector3(.048f,.063f,.02f):new Vector3(.077f,.077f,.016f);
        var mark=map.Part(round,hit.point+hit.normal*(concretePole?.021f:.009f),size,"282622",PrimitiveType.Sphere);
        mark.name="Impacto de disparo";
        mark.rotation=Quaternion.LookRotation(hit.normal);
        mark.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        Destroy(mark.gameObject,concretePole?9f:3f);
    }

    void Fire(Operator p,Vector3 dir,float error){
        var g=p.Gun;
        if(g.loaded==0){g.Reload(clock);return;}
        if(!g.Fire(clock))return;
        Sound(p.Eye,1+p.slot*.1f);
        if(p==hero)recoil=Mathf.Min(6,recoil+(ads?.58f:1.05f));if(p.id>=0&&p.id<operatorVisuals.Count&&operatorVisuals[p.id])operatorVisuals[p.id].Fire();
        dir=(dir+Random.insideUnitSphere*error).normalized;
        var hit=TraceShot(p,p.Eye,dir);
        if(!hit.hit)return;
        if(!hit.actor){
            var tank=hit.surface?hit.surface.GetComponentInParent<CaixaDagua>():null;
            if(tank)tank.Puncture(hit.point,hit.normal,round);
            if(p==hero)ShowShotImpact(hit);
            return;
        }
        if(hit.actor.team==p.team)return;
        ShowBloodSpray(hit,dir);
        int damage=g.DamageFor(hit.head);
        int dealt=Mathf.Min(hit.actor.hp,damage);
        Damage(hit.actor,damage,p);
        if(p==hero){lastShotDamage=dealt;lastHeadshot=hit.head;marker=clock+.36f;}
    }
    static Vector3 Flat(Vector3 v)=>new(v.x,0,v.z);
    Vector3 CorePos=>rules.carrier>=0?actors[rules.carrier].Pos:rules.ground;
    bool Near(Operator p,Vector3 point)=>Flat(p.Pos-point).sqrMagnitude<8 && !Physics.Linecast(p.Eye,point+Vector3.up*1.6f,Morro.Mask);
    void Objective(float dt){
        bool blue=false,red=false;int removal=-1;
        foreach(var p in actors){
            if(!p.Alive)continue;
            bool use=p!=hero||interact;
            if(rules.site>=0){
                if(Flat(p.Pos-rules.ground).sqrMagnitude>49)continue;
                if(p.team==0)blue=true;else red=true;
                if(use&&p.team!=rules.owner&&Near(p,rules.ground)&&removal<0)removal=p.id;
            }else if(use&&rules.carrier==p.id){
                for(int i=0;i<6;i++)if(Near(p,Morro.Sites[i])&&rules.Dock(p.id,p.team,i,Morro.Sites[i])){
                    Toast("DEFENDA  /  "+Morro.Names[i]);break;
                }
            }else if(use&&rules.carrier<0&&clock>=p.dropLock&&Near(p,rules.ground)&&rules.Take(p.id)){
                p.slot=1;Toast(p==hero?"CORE COM VOCÊ  /  PISTOLA": "CORE CAPTURADO");
            }
        }
        int previous=rules.site;
        rules.Step(dt,rules.owner==0?blue:red,rules.owner==0?red:blue,removal);
        if(previous>=0&&rules.site<0)Toast(rules.carrier>=0?"CORE ROUBADO":"CONEXÃO COMPLETA");
        if(rules.carrier>=0)actors[rules.carrier].slot=1;
        core.position=CorePos+Vector3.up*(rules.carrier>=0?2.25f:rules.site>=0?1.95f:1.04f);
        core.rotation=Quaternion.Euler(35,clock*64,45);
    }
    Vector3 Destination(Operator p){
        if(rules.carrier!=p.id)return CorePos;
        float best=float.MaxValue;Vector3 point=CorePos;
        for(int i=0;i<6;i++)if(rules.Allowed(p.team,i)){
            float d=(p.Pos-Morro.Sites[i]).sqrMagnitude;
            if(d<best){best=d;point=Morro.Sites[i];}
        }
        return point;
    }
    void Brain(Operator p,float dt){
        if(clock<p.blind){
            p.target=-1;
            if(p.Airborne||p.LandingTime>0f)MoveBot(p,Vector3.zero,false,0f,dt);
            return;
        }
        if(p.Gun.loaded==0&&!p.Gun.Reload(clock)&&p.Gun.reserve==0&&rules.carrier!=p.id)
            for(int i=0;i<3;i++)if(p.guns[i].loaded+p.guns[i].reserve>0){p.slot=i;break;}
        if(clock>=p.think){
            p.think=clock+.19f+Random.value*.09f;
            int enemy=-1;float best=Mathf.Pow(32+level*13,2);
            foreach(var q in actors){
                if(!q.Alive||q.team==p.team)continue;
                var delta=q.Eye-p.Eye;float dist=delta.sqrMagnitude;
                if(dist>best||dist>100&&Vector3.Dot(p.transform.forward,delta.normalized)<-.15f)continue;
                if(Smoky(p.Eye,q.Eye)||Physics.Linecast(p.Eye,q.Eye,Morro.Mask))continue;
                best=dist;enemy=q.id;
            }
            if(enemy!=p.target)p.shootAt=clock+(level==0?.92f:level==1?.49f:.21f);
            p.target=enemy;
            if(enemy<0&&clock>=p.hurt+1.25f&&p.hp<=Operator.MaxHealth-Operator.KitHealing)p.UseMedicalKit();
            Vector3 dest=Destination(p);
            if(enemy>=0){p.seen=actors[enemy].Pos;p.lastSeen=clock;}
            if(enemy<0&&p.lastSeen>0&&clock-p.lastSeen<2.5f&&rules.carrier!=p.id)dest=p.seen;
            if(rules.carrier!=p.id&&(rules.carrier>=0||rules.site>=0)&&p.id%3!=1)
                dest+=Quaternion.Euler(0,p.id*137,0)*Vector3.forward*4.3f;
            if(p.hp<38||p.Gun.finish>clock){
                if(enemy>=0){
                    var away=Flat(p.Pos-p.seen).normalized;
                    for(int k=0;k<7;k++){
                        var cover=p.Pos+Quaternion.Euler(0,(k%2==0?1:-1)*k*28,0)*away*6;
                        if(!Physics.CheckSphere(cover+Vector3.up,.6f,Morro.Mask)&&Physics.Linecast(p.seen+Vector3.up*1.5f,cover+Vector3.up,Morro.Mask)){dest=cover;break;}
                    }
                }
            }
            p.goal=dest;
            var deltaGoal=Flat(dest-p.Pos);
            bool blocked=Physics.SphereCast(p.Pos+Vector3.up,.42f,deltaGoal.normalized,out _,deltaGoal.magnitude,Morro.Mask);
            p.heading=Flat((blocked?streets.Next(p.Pos,dest):dest)-p.Pos).normalized;
            if(deltaGoal.sqrMagnitude<3)p.heading=Vector3.zero;
            if((p.old-p.Pos).sqrMagnitude<.02f&&deltaGoal.sqrMagnitude>6)p.stuck=clock+.36f;
            p.old=p.Pos;
        }
        Vector3 move=p.heading*(p.target<0?5.9f:3.3f),face=p.heading;
        float lookPitch=0;
        if(p.target>=0){
            var q=actors[p.target];var aim=q.Eye-Vector3.up*.28f-p.Eye;face=Flat(aim);
            lookPitch=-Mathf.Atan2(aim.y,face.magnitude)*Mathf.Rad2Deg;
            if(q.Alive&&clock>=p.shootAt&&!Smoky(p.Eye,q.Eye)&&!Physics.Linecast(p.Eye,q.Eye,Morro.Mask)){
                Fire(p,aim.normalized,(level==0?.13f:level==1?.065f:.032f)+p.Gun.spread);
                if(p.Gun.loaded%5==0)p.shootAt=clock+.52f;
            }
            if(rules.carrier!=p.id&&aim.sqrMagnitude<350)move=Vector3.Cross(Vector3.up,face.normalized)*Mathf.Sin(clock*2+p.id)*3;
        }
        if(face.sqrMagnitude>.01f)p.angle=Mathf.Atan2(face.x,face.z)*Mathf.Rad2Deg;
        MoveBot(p,move,clock<p.stuck,lookPitch,dt);
    }
    void MoveBot(Operator p,Vector3 move,bool jump,float lookPitch,float dt){
        if(!ResolveFall(p,p.Move(move,false,jump,p.angle,dt)))return;
        if(operatorVisuals[p.id])operatorVisuals[p.id].Pose(lookPitch,p.target>=0,move.magnitude/5.9f,dt);
    }
}
}