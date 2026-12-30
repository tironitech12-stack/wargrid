using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random=UnityEngine.Random;

namespace Wargrid {
public partial class Match:MonoBehaviour {
    public static Match Instance;
    public List<Operator> actors=new();
    public RoundRules rules;
    Morro map; Streets streets; Transform round;
    Camera cam; Operator hero;
    internal Camera SceneCamera=>cam;
    internal float MatchTime=>clock;
    [SerializeField] GameObject heroVisualPrefab,rubroVisualPrefab;
    [SerializeField] AudioClip walkFootstep,runFootstep;
    [Header("Modelos 3D do arsenal")]
    [SerializeField] GameObject mac10VisualPrefab,mp9VisualPrefab,mp7VisualPrefab;
    [SerializeField] GameObject mp5sdVisualPrefab,ump45VisualPrefab,p90VisualPrefab,ppBizonVisualPrefab;
    [SerializeField] GameObject ak47VisualPrefab;
    OperatorPresentation heroVisual;

    GameObject ImportedWeaponPrefab(string name)=>name switch {
        "AK-47"=>ak47VisualPrefab,
        "MAC-10"=>mac10VisualPrefab,
        "MP9"=>mp9VisualPrefab,
        "MP7"=>mp7VisualPrefab,
        "MP5-SD"=>mp5sdVisualPrefab,
        "UMP-45"=>ump45VisualPrefab,
        "P90"=>p90VisualPrefab,
        "PP-Bizon"=>ppBizonVisualPrefab,
        _=>null
    };
    WeaponSpec trainingPrimary=WeaponCatalog.Groups[(int)WeaponGroup.Rifles][0];
    WeaponSpec trainingPistol=WeaponCatalog.Groups[(int)WeaponGroup.Pistols][0];
    readonly List<OperatorPresentation> operatorVisuals=new();
    readonly Dictionary<string,AudioClip> weaponReports=new();
    readonly AudioSource[] voices=new AudioSource[10];int voice;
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
        outfit=Mathf.Clamp(PlayerPrefs.GetInt("outfit",0),0,2);
        Instance=this;Application.targetFrameRate=Application.isMobilePlatform?30:60;
        Screen.orientation=ScreenOrientation.LandscapeLeft;
        QualitySettings.vSyncCount=0;
        cam=Camera.main;
        if(!cam){cam=new GameObject("Camera").AddComponent<Camera>();cam.gameObject.AddComponent<AudioListener>();}
        cam.nearClipPlane=.055f;cam.farClipPlane=340;cam.backgroundColor=new Color(.44f,.74f,.93f);
        cam.clearFlags=CameraClearFlags.Skybox;
        var sun=new GameObject("Sol").AddComponent<Light>();sun.type=LightType.Directional;
        sun.transform.rotation=Quaternion.Euler(22,-48,0);
        sun.colorTemperature=4150;
        sun.useColorTemperature=GraphicsSettings.lightsUseLinearIntensity && GraphicsSettings.lightsUseColorTemperature;
        sun.color=sun.useColorTemperature?Color.white:new Color(1,.785f,.57f);
        sun.intensity=1.1f;sun.shadowBias=.034f;sun.shadowNormalBias=.29f;
        sun.shadowStrength=.72f;RenderSettings.sun=sun;
        LoadPreferences();
        ApplyScenery(ceiling);
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.52f,.60f,.72f);
        RenderSettings.ambientEquatorColor=new Color(.42f,.45f,.52f);
        RenderSettings.ambientGroundColor=new Color(.34f,.26f,.22f);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=39;RenderSettings.fogEndDistance=173;
        RenderSettings.fogColor=new Color(.92f,.76f,.64f);
        relief=gameObject.AddComponent<SurfaceRelief>();relief.SetLevel(scenery);
        map=new Morro(transform);BuildRadar();streets=new Streets();
        if(TryGetComponent<AltoDaBolaBackdrop>(out var backdrop))backdrop.Build(cam,RenderSettings.fogColor);
        mist=Cloud(false);flame=Cloud(true);
        for(int i=0;i<voices.Length;i++){
            var sound=new GameObject("Áudio de armas");sound.transform.SetParent(transform,false);
            var source=sound.AddComponent<AudioSource>();voices[i]=source;
            source.playOnAwake=false;source.spatialBlend=.8f;source.dopplerLevel=0f;source.minDistance=4f;
        }
        bots=PlayerPrefs.GetInt("bots",7);level=PlayerPrefs.GetInt("level",1);
        avatarTeam=rubroVisualPrefab?Mathf.Clamp(PlayerPrefs.GetInt(AvatarTeamKey),0,1):0;
        Menu();
    }
    AudioClip WeaponReport(Magazine weapon,int slot){
        if(!weaponReports.TryGetValue(weapon.name,out var clip)){
            clip=WeaponAudio.Create(weapon,slot);
            weaponReports.Add(weapon.name,clip);
        }
        return clip;
    }
    AudioClip grenadeReport;
    void Sound(Vector3 position,float speed){
        if(!grenadeReport){
            grenadeReport=AudioClip.Create("Estalo",5500,1,22050,false);
            var samples=new float[5500];
            var random=new System.Random(2041);
            for(int i=0;i<samples.Length;i++)samples[i]=((float)random.NextDouble()-.5f)*Mathf.Exp(-i/900f);
            grenadeReport.SetData(samples,0);
        }
        PlayReport(position,grenadeReport,.52f,speed);
    }
    void PlayWeaponReport(Operator shooter)=>PlayReport(shooter.Eye,WeaponReport(shooter.Gun,shooter.slot),shooter==hero?.72f:.54f,1f+.035f*Mathf.Sin(7.3f*shooter.shots+shooter.id));
    void PlayReport(Vector3 position,AudioClip clip,float volume,float pitch){
        var a=voices[voice];voice=(voice+1)%voices.Length;
        for(int i=0;i<voices.Length&&a.isPlaying;i++){
            var candidate=voices[(voice+i)%voices.Length];
            if(!candidate.isPlaying)a=candidate;
        }
        if(a.isPlaying)a.Stop();
        a.transform.position=position;
        a.clip=clip;a.volume=volume;a.pitch=pitch;
        a.Play();
    }
    void Unlock(bool free){
        Cursor.lockState=free||Application.isMobilePlatform?CursorLockMode.None:CursorLockMode.Locked;
        Cursor.visible=free;
    }
    int lanRound;
    void Menu(){
        graphicsOpen=false;
        if(WebActive)EndWeb(false);
        lanRound=0;
        if(LanActive||menuPage==MenuPage.Lan){CloseLan();menuPage=MenuPage.Modes;}
        playing=paused=false;Unlock(true);
        if(round)round.gameObject.SetActive(false);
        map?.panes.Reset();
        bool rioPanorama=TryGetComponent<AltoDaBolaBackdrop>(out _);
        cam.transform.position=new Vector3(29,24,-44);
        cam.transform.LookAt(new Vector3(-11,rioPanorama?10:1,4));cam.fieldOfView=rioPanorama?68:58;
    }
    Magazine[] CreateTrainingLoadout()=>new[]{new Magazine(trainingPrimary),new Magazine(trainingPistol),new Magazine(WeaponCatalog.Knife)};

    public void Begin(int total,int difficulty){
        absent.Clear();
        rules=new RoundRules();
        SpawnRound(total,difficulty);
    }
    readonly HashSet<int> absent=new();
    void SpawnRound(int total,int difficulty){
        bots=Mathf.Clamp(total,0,31);level=Mathf.Clamp(difficulty,0,2);
        if(!LanActive&&!WebActive){PlayerPrefs.SetInt("bots",bots);PlayerPrefs.SetInt("level",level);}
        var previous=rules.number>1?actors.ToArray():null;
        if(round){round.gameObject.SetActive(false);Destroy(round.gameObject);}
        round=new GameObject(WebActive?"Online":lanRound>0?"LAN "+lanRound:"Treino").transform;
        fallen.Clear();chips.Clear();marks.Clear();markCount=0;map.panes.Reset();
        effects.Clear();actors.Clear();fingers.Clear();
        nextState=0;grenadeSerial=0;interact=ads=false;playerPlanarVelocity=Vector3.zero;
        aliveBlue=aliveRed=0;
        System.Array.Clear(replicas,0,replicas.Length);
        heldAutomaticWeapon=null;
        nextPerformanceSample=0;previousSlot=1;killUntil=0;
        watched=null;feed.Clear();redDotActive=false;damageUntil=0;
        clock=yaw=marker=nextThrow=recoil=toastUntil=0;pitch=4;selected=0;stock=new[]{2,1,2,1};
        int playerTeam=LanActive||WebActive?0:rubroVisualPrefab?avatarTeam:0;
        if(playerTeam==1||LanGuest||WebActive&&webId%2==1)yaw=180f;
        heroVisual=null;smokePoseAt=-1f;pendingSmoke=false;
        operatorVisuals.Clear();shotHitboxes.Clear();lastShotDamage=0;lastHeadshot=false;
        OperatorPresentation azulFit=null,rubroFit=null;
        for(int i=0;i<=bots;i++){
            int team=playerTeam^(i%2);
            var p=new GameObject(i==0?"Você":"BOT "+i).AddComponent<Operator>();
            p.transform.SetParent(round);p.Setup(map,i,team,Morro.Spawn(team,i/2));actors.Add(p);
            if(previous!=null&&i<previous.Length){
                var old=previous[i];
                p.kills=old.kills;p.damageDealt=old.damageDealt;p.shots=old.shots;p.hits=old.hits;
            }
            p.angle=team==0?0:180;
            p.transform.rotation=Quaternion.Euler(0,p.angle,0);
            if(WebActive||LanActive&&i<2){
                p.name=WebActive?webNames[i]:i==0?"Anfitrião":"Convidado";
                p.humanPlayer=true;
                p.guns=new[]{new Magazine(Magazine.DefaultSpec(0)),new Magazine(Magazine.DefaultSpec(1)),new Magazine(WeaponCatalog.Knife)};
            }else if(i==0)p.guns=CreateTrainingLoadout();
            if(i<=1)for(int slot=0;slot<p.guns.Length;slot++)WeaponReport(p.guns[slot],slot);
            p.SetFootstepClips(walkFootstep,runFootstep);
            OperatorPresentation presentation=null;
            bool useRubro=p.team!=0&&rubroVisualPrefab;
            var prefab=useRubro?rubroVisualPrefab:heroVisualPrefab;
            if(prefab){
                var visual=Instantiate(prefab,p.transform);
                presentation=visual.AddComponent<OperatorPresentation>();
                if(!presentation.Setup(p,map,useRubro?rubroFit:azulFit,ImportedWeaponPrefab)){visual.SetActive(false);Destroy(visual);presentation=null;}
                else if(useRubro&&!rubroFit)rubroFit=presentation;
                else if(!useRubro&&!azulFit)azulFit=presentation;
            }
            operatorVisuals.Add(presentation);
            shotHitboxes.Add(new ShotHitboxes(p,presentation?presentation.GetComponent<Animator>():null));
            if(i==(WebActive?webId:LanGuest?1:0))heroVisual=presentation;
        }
        hero=actors[WebActive?webId:LanGuest?1:0];
        if(heroVisual)heroVisual.Outfit(outfit);
        foreach(var p in actors){
            if(WebGuest||LanGuest)p.motor.enabled=false;
            if(IsRemote(p))inputs[p.id]=new RemoteInput{peerYaw=p.team*180};
            if(absent.Contains(p.id)){p.hp=0;p.gameObject.SetActive(false);continue;}
            if(p.team==0)aliveBlue++;else aliveRed++;
        }
        CreateBall();
        playing=true;paused=false;Unlock(false);Physics.SyncTransforms();
        ApplyAimCamera(false,Quaternion.Euler(0,yaw,0),.1f);
    }
    void Toast(string s){notice=s;toastUntil=clock+2.4f;}
    void Update(){
        AdaptQuality();
        PollWeb();
        PollLan();
        if(graphicsOpen&&Input.GetKeyDown(KeyCode.Escape)){CloseGraphics();return;}
        if(WebActive&&!webReady)return;
        if(!playing||rules.ended)return;
        if(LanHost&&!peerReady)return;
        if(Input.GetKeyDown(KeyCode.Escape)){paused=!paused;Unlock(paused);}
        if(paused&&!LanActive&&!WebActive)return;
        float dt=Mathf.Min(Time.deltaTime,.065f);
        if(WebGuest||LanGuest){GuestFrame(dt);return;}
        if(rules.Frozen){
            if(rules.intermission>0){
                rules.intermission-=dt;
                if(rules.intermission<=0){
                    rules.Next();SpawnRound(bots,level);
                }
            }else rules.countdown=Mathf.Max(0,rules.countdown-dt);
            if(WebHost||LanHost){
                if(Time.unscaledTime>=nextFrozenSend||!rules.Frozen){
                    nextFrozenSend=Time.unscaledTime+.06f;nextState=0;PublishLan();
                }
            }
            return;
        }
        clock+=dt;
        if(hero.Alive&&!paused)Controls(dt);
        else if((WebActive||LanActive)&&hero.Alive){
            interact=false;ads=false;UpdateThrowPose();
            ResolveFall(hero,hero.Move(Vector3.zero,hero.low,false,yaw,dt));
            if(heroVisual)heroVisual.Pose(pitch,false,0,dt);
        }
        foreach(var p in actors){
            if(!p.Alive)continue;

            p.Gun.Tick(clock);
            if(IsRemote(p))RemoteFrame(p,dt);
            else if(p.id!=0)Brain(p,dt);
        }
        Effects(dt);
        aliveBlue=aliveRed=0;
        foreach(var p in actors)if(p.Alive){
            if(p.team==0)aliveBlue++;else aliveRed++;
        }
        UpdateBall(dt);
        if(bots>0)rules.Step(dt,aliveBlue,aliveRed);
        if(!hero.Alive){
            if(bots==0)rules.ended=true;
            else if(!rules.ended)Spectate(dt);
        }
        if(WebHost||LanHost)PublishLan();
        if(rules.ended){paused=false;Unlock(true);}
    }
    float nextFrozenSend;
    int lastShotDamage;
    bool lastHeadshot;
    const float ShotRange=110f;

    void Damage(Operator p,int amount,Operator by,bool environmental=false,byte source=0){
        if(!p.Alive||(!environmental&&p.team==by.team&&p!=by))return;
        if(by.team!=p.team){
            by.damageDealt+=Mathf.Min(amount,p.hp);
            if(IsRemote(p))inputs[p.id].attacker=by.Pos;
            if(p==hero){damageOrigin=by.Pos;damageUntil=clock+.85f;}
        }
        p.hp=Mathf.Max(0,p.hp-amount);p.hurt=clock+.28f;
        if(by==hero&&p!=hero&&p.team!=by.team){marker=clock+.14f;lastShotDamage=0;lastHeadshot=false;}
        if(p.Alive)return;
        if(p.team!=by.team)by.kills++;
        if(feed.Count==4)feed.RemoveAt(0);
        if(by==hero&&p!=hero&&p.team!=by.team)killUntil=clock+.65f;
        feed.Add((clock+4f,by.name,p.name,source));

        Fall(p,by==p?Vector3.zero:p.Pos-by.Pos);
        p.gameObject.SetActive(false);
        if(by==hero&&p!=hero&&p.team!=by.team)Toast(p.name+" ELIMINADO");
    }

    bool ResolveFall(Operator p,int amount){
        if(amount<=0)return p.Alive;
        int lost=Mathf.Min(p.hp,amount);
        Damage(p,amount,p);
        if(p==hero&&p.Alive)Toast("QUEDA   -"+lost+" PV");
        return p.Alive;
    }

    readonly List<ShotHitboxes> shotHitboxes=new();
    struct ShotHit {
        public Operator actor;
        public Collider surface;
        public bool metal,pole,football,blood;
        public Vector3 point,normal;
        public bool hit;
        public HitRegion region;
        public bool head=>region==HitRegion.Head;
    }

    ShotHit TraceShot(Operator shooter,Vector3 origin,Vector3 dir,float range=ShotRange){
        var result=new ShotHit{point=origin+dir*range};
        float nearest=range;
        if(Physics.Raycast(origin,dir,out var obstacle,range,Morro.Mask,QueryTriggerInteraction.Ignore)){
            nearest=obstacle.distance;
            result=new ShotHit{surface=obstacle.collider,point=obstacle.point,normal=obstacle.normal,hit=true};
        }
        foreach(var target in actors){
            if(target==shooter||!target.Alive||target.id>=shotHitboxes.Count)continue;
            if(!shotHitboxes[target.id].Trace(origin,dir,nearest,out var impact))continue;
            nearest=impact.distance;
            result=new ShotHit{actor=target,point=origin+dir*nearest,hit=true,region=impact.region};
        }
        if(ball&&ball.activeSelf){
            var to=ball.transform.position-origin;
            float along=Vector3.Dot(to,dir);
            float chord=Radius*Radius-(to-dir*along).sqrMagnitude;
            if(along>0&&chord>=0){
                float distance=along-Mathf.Sqrt(chord);
                if(distance>=0&&distance<nearest)return new ShotHit{hit=true,football=true,point=origin+dir*distance};
            }
        }
        return result;
    }

    ParticleSystem bloodSpray;
    Material bloodMaterial;
    Texture2D bloodTexture;
    readonly System.Random bloodRandom=new();

    ParticleSystem CreateImpactParticles(){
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
        if(!bloodSpray||bloodSpray.transform.parent!=round)bloodSpray=CreateImpactParticles();
        var outward=hit.normal.sqrMagnitude>.01f?hit.normal:-shotDirection;
        var basis=Quaternion.LookRotation(outward);
        float Sample(float min,float max)=>Mathf.Lerp(min,max,(float)bloodRandom.NextDouble());
        int mistCount=scenery==0?4:hit.head?13:10;
        for(int i=0;i<mistCount+4+scenery*3;i++){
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

    float nextImpactSound;
    AudioClip stoneHit,steelHit;
    ParticleSystem debris;
    void ShowShotImpact(ShotHit hit){
        if(!debris||debris.transform.parent!=round){
            debris=CreateImpactParticles();
            debris.name="Poeira de impacto";
            var main=debris.main;
            main.gravityModifier=.85f;
            main.maxParticles=160;
        }
        var tangent=Vector3.Cross(hit.normal,Mathf.Abs(hit.normal.y)>.9f?Vector3.right:Vector3.up).normalized;
        var bitangent=Vector3.Cross(hit.normal,tangent);
        bool metal=hit.metal;
        if(Time.unscaledTime>=nextImpactSound&&(hit.point-cam.transform.position).sqrMagnitude<625){
            nextImpactSound=Time.unscaledTime+.055f;
            if(!stoneHit)stoneHit=WeaponAudio.Impact(false);
            if(!steelHit)steelHit=WeaponAudio.Impact(true);
            PlayReport(hit.point,metal?steelHit:stoneHit,.24f,.96f+.06f*Mathf.Sin(clock*23));
        }
        for(int i=0;i<(scenery==0?3:7);i++){
            float angle=i*2.4f;
            var drift=tangent*Mathf.Cos(angle)+bitangent*Mathf.Sin(angle);
            debris.Emit(new ParticleSystem.EmitParams{
                position=hit.point+hit.normal*.025f,
                velocity=(hit.normal*(.65f+.21f*i)+drift*(.5f+i*.19f))*(metal?2.6f:1),
                startSize=.025f+.012f*(i%4),startLifetime=.14f+.026f*i,
                startColor=metal?new Color(1,.72f,.24f,1):new Color(.74f,.68f,.57f,.82f)
            },1);
        }
        bool concretePole=hit.pole;
        if(concretePole){
            var chip=Chip(hit);
            chip.name="Concreto lascado no poste";
            chip.rotation=Quaternion.LookRotation(hit.normal)*Quaternion.Euler(0,0,19);
            chip.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;

        }
        BulletMark(hit,concretePole);
    }

    readonly int[] volleyDamage=new int[32];
    void Fire(Operator p,Vector3 dir,float error,float continuousFrame=0f){
        var g=p.Gun;
        g.Tick(clock);
        if(!g.IsMelee&&g.loaded==0){g.Reload(clock);return;}
        if(!g.Fire(clock,continuousFrame))return;
        PlayWeaponReport(p);
        p.shots++;
        if(!g.IsMelee)foreach(var listener in actors){
            if(listener.team==p.team||!listener.Alive||listener.target>=0)continue;
            var sound=Flat(p.Pos-listener.Pos);
            if(sound.sqrMagnitude>24*24)continue;
            listener.seen=p.Pos+new Vector3(Mathf.Sin(listener.id),0,Mathf.Cos(listener.id))*2;
            listener.lastSeen=clock;
        }
        if(p==hero&&!g.IsMelee)recoil=Mathf.Min(6,recoil+(g.Spec?.Kick??1.05f)*(ads?.55f:1f));
        if(p.id>=0&&p.id<operatorVisuals.Count&&operatorVisuals[p.id])operatorVisuals[p.id].Fire();
        int pellets=g.Spec?.Pellets??1,totalDealt=0;
        bool headshot=false;
        float rotation=pellets>1?Random.value*2*Mathf.PI:0;
        var basis=Quaternion.LookRotation(dir);
        if(pellets>1)Array.Clear(volleyDamage,0,volleyDamage.Length);
        const float meleeReach=1.65f;
        for(int i=0;i<pellets;i++){
            var shotDir=g.IsMelee?dir:(dir+Random.insideUnitSphere*error).normalized;
            if(pellets>1){
                float angle=rotation+i*2.399963f;
                float radius=Mathf.Sqrt((i+.15f)/pellets)*Mathf.Max(error,g.spread*.86f);
                shotDir=basis*new Vector3(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius,1).normalized;
            }
            var hit=TraceShot(p,p.Eye,shotDir,g.IsMelee?meleeReach:ShotRange);
            map.panes.Trace(p.Eye,hit.point,this);
            if(!hit.hit)continue;
            if(!hit.actor){
                if(g.IsMelee)continue;
                if(hit.football){PopBall(hit.point);continue;}
                var tank=hit.surface?hit.surface.GetComponentInParent<CaixaDagua>():null;
                if(tank)tank.Puncture(hit.point,hit.normal,round);
                RegisterImpact(hit);
                continue;
            }
            if(hit.actor.team==p.team)continue;
            ShowBloodSpray(hit,shotDir);
            hit.blood=true;hit.normal=-shotDir;
            if((WebHost||LanHost)&&markCount<pendingMarks.Length)pendingMarks[markCount++]=hit;
            bool critical=hit.head&&!g.IsMelee;
            int damage=g.DamageAt(hit.region,Vector3.Distance(p.Eye,hit.point));
            headshot|=critical;
            if(pellets>1)volleyDamage[hit.actor.id]+=damage;
            else ApplyHit(hit.actor,damage);
        }
        if(pellets>1)foreach(var target in actors){
            if(volleyDamage[target.id]>0)ApplyHit(target,volleyDamage[target.id]);
        }
        void ApplyHit(Operator target,int damage){
            totalDealt+=Mathf.Min(target.hp,damage);
            Damage(target,damage,p,source:(byte)(1+(int)(g.Spec?.Group??WeaponGroup.Rifles)));
        }
        if(totalDealt>0)p.hits++;
        if(IsRemote(p)&&totalDealt>0){inputs[p.id].damage=totalDealt;inputs[p.id].headshot=headshot;}
        if(p==hero&&totalDealt>0){lastShotDamage=totalDealt;lastHeadshot=headshot;marker=clock+.36f;}
    }
    static Vector3 Flat(Vector3 v)=>new(v.x,0,v.z);
    Operator watched;
    readonly List<(float until,string attacker,string victim,byte source)> feed=new();
    Vector3 damageOrigin;
    float damageUntil;
    void Spectate(float dt){
        redDotActive=ads=interact=false;
        if(!watched||!watched.Alive||Input.GetMouseButtonDown(0)||Input.GetKeyDown(KeyCode.Space)
            ||(Input.touchCount>0&&Input.GetTouch(0).phase==TouchPhase.Began)){
            int start=watched?watched.id:0;
            for(int i=1;i<=actors.Count;i++){
                var next=actors[(start+i)%actors.Count];
                if(next.Alive&&next.team==hero.team){watched=next;break;}
            }
        }
        if(!watched)return;
        var aim=Quaternion.Euler(10,watched.angle,0);
        cam.transform.rotation=Quaternion.Slerp(cam.transform.rotation,aim,1-Mathf.Exp(-10*dt));
        var back=-cam.transform.forward;
        float length=Physics.SphereCast(watched.Eye,.18f,back,out var hit,4f,Morro.Mask)?Mathf.Max(.05f,hit.distance-.04f):4f;
        cam.transform.position=watched.Eye+back*length;
        cam.fieldOfView=66;
    }
    void Brain(Operator p,float dt){
        if(clock<p.blind){
            p.target=-1;
            if(p.Airborne||p.LandingTime>0f)MoveBot(p,Vector3.zero,false,0f,dt);
            return;
        }
        if(p.Gun.loaded==0&&!p.Gun.Reload(clock)&&p.Gun.reserve==0)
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
            Vector3 dest=Vector3.zero;
            if(enemy>=0){p.seen=actors[enemy].Pos;p.lastSeen=clock;}
            int role=(p.id/2)%3;
            if(enemy<0){
                if(p.lastSeen>0&&clock-p.lastSeen<3f)dest=p.seen;
                else if(clock>24){
                    float closest=float.MaxValue;
                    foreach(var q in actors)if(q.Alive&&q.team!=p.team){
                        float d=(p.Pos-q.Pos).sqrMagnitude;
                        if(d<closest){closest=d;dest=q.Pos;}
                    }
                }else dest.x=role==1?9:role==2?-9:0;
                if(p.Gun.loaded<p.Gun.capacity/3&&clock-p.lastSeen>2)p.Gun.Reload(clock);
            }else dest=p.seen;
            if(p.hp<38||p.Gun.finish>clock){
                if(enemy>=0){
                    var away=Flat(p.Pos-p.seen).normalized;
                    for(int k=0;k<7;k++){
                        var cover=p.Pos+Quaternion.Euler(0,(k%2==0?1:-1)*k*28,0)*away*6;
                        if(!Physics.CheckSphere(cover+Vector3.up,.6f,Morro.Mask)&&Physics.Linecast(p.seen+Vector3.up*1.5f,cover+Vector3.up,Morro.Mask)){dest=cover;break;}
                    }
                }
            }
            // Keep each wing on its side of the two houses until it reaches the field.
            if(clock<10f&&enemy<0&&Mathf.Abs(p.Pos.z)>42f){
                float startX=Morro.Spawn(p.team,p.id/2).x;
                bool wing=Mathf.Abs(startX)>6;
                bool exiting=Mathf.Abs(p.Pos.z)>59f;
                float lane=wing?21f:exiting?9.6f:Mathf.Abs(startX)*.70f;
                dest=new Vector3(Mathf.Sign(startX)*lane,0,(p.team==0?-1:1)*(exiting?56.5f:39f));
            }
            p.goal=dest;
            var deltaGoal=Flat(dest-p.Pos);
            bool blocked=Physics.SphereCast(p.Pos+Vector3.up,.42f,deltaGoal.normalized,out _,deltaGoal.magnitude,Morro.Mask);
            p.heading=Flat((blocked?streets.Next(p.Pos,dest):dest)-p.Pos).normalized;
            if(deltaGoal.sqrMagnitude<3)p.heading=Vector3.zero;
            else {
                Vector3 avoid=Vector3.zero;
                foreach(var mate in actors){
                    if(mate==p||mate.team!=p.team||!mate.Alive)continue;
                    var gap=p.Pos-mate.Pos;
                    float distance=gap.magnitude;
                    if(distance>.01f&&distance<1.85f)
                        avoid+=Flat(gap)*(1.85f-distance)/distance;
                }
                p.heading=(p.heading+Vector3.ClampMagnitude(avoid,.78f)).normalized;
            }
            if((p.old-p.Pos).sqrMagnitude<.02f&&deltaGoal.sqrMagnitude>6)p.stuck=clock+.36f;
            p.old=p.Pos;
        }
        Vector3 move=p.heading*(p.target<0?5.9f:3.3f),face=p.heading;
        float lookPitch=0;
        if(p.target>=0){
            var q=actors[p.target];var aim=q.Eye-Vector3.up*.28f-p.Eye;face=Flat(aim);
            lookPitch=-Mathf.Atan2(aim.y,face.magnitude)*Mathf.Rad2Deg;
            if(q.Alive&&clock>=p.shootAt&&Vector3.Dot(p.transform.forward,face.normalized)>.975f&&!Smoky(p.Eye,q.Eye)&&!Physics.Linecast(p.Eye,q.Eye,Morro.Mask)){
                Fire(p,aim.normalized,(level==0?.13f:level==1?.065f:.032f)+p.Gun.spread);
                if(p.Gun.loaded%5==0)p.shootAt=clock+.52f;
            }
            if(aim.sqrMagnitude<350)move=Vector3.Cross(Vector3.up,face.normalized)*Mathf.Sin(clock*2+p.id)*3;
        }
        if(face.sqrMagnitude>.01f)p.angle=Mathf.MoveTowardsAngle(p.angle,Mathf.Atan2(face.x,face.z)*Mathf.Rad2Deg,(p.target<0?280f:490f)*dt);
        MoveBot(p,move,clock<p.stuck,lookPitch,dt);
    }
    void MoveBot(Operator p,Vector3 move,bool jump,float lookPitch,float dt){
        if(!ResolveFall(p,p.Move(move,false,jump,p.angle,dt)))return;
        p.lanPitch=lookPitch;
        if(operatorVisuals[p.id])operatorVisuals[p.id].Pose(lookPitch,p.target>=0,move.magnitude/5.9f,dt);
    }
}
}
