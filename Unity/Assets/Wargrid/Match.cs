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
        weaponFinish=Mathf.Clamp(PlayerPrefs.GetInt("career.finish"),0,finishes.Length-1);
        outfit=Mathf.Clamp(PlayerPrefs.GetInt("outfit",0),0,2);
#if !UNITY_WEBGL || UNITY_EDITOR
        worker=Application.isBatchMode&&Array.IndexOf(Environment.GetCommandLineArgs(),"-wargridServer")>=0;
        if(worker){Application.runInBackground=true;_ = System.Threading.Tasks.Task.Run(Serve);}
#endif
        Instance=this;Application.targetFrameRate=Application.isMobilePlatform?MobileFps:60;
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
        RenderSettings.ambientGroundColor=new Color(.38f,.31f,.28f);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=39;RenderSettings.fogEndDistance=173;
        RenderSettings.fogColor=new Color(.92f,.76f,.64f);
        relief=gameObject.AddComponent<SurfaceRelief>();relief.SetLevel(scenery);
        normalSky=RenderSettings.ambientSkyColor;normalGround=RenderSettings.ambientGroundColor;normalHorizon=RenderSettings.ambientEquatorColor;
        replayEnabled=PlayerPrefs.GetInt("deathReel",1)!=0;
        map=new Morro(transform);BuildRadar();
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
    void PlayWeaponReport(Operator shooter){
        var clip=WeaponReport(shooter.Gun,shooter.slot);
        float gain=shooter==hero?.72f:.54f;
        bool quiet=shooter.Gun.name is "USP-S" or "MP5-SD" or "M4A1-S";
        if(quiet)gain*=.62f;
        if(shooter!=hero&&Physics.Linecast(shooter.Eye,cam.transform.position,Morro.Mask))gain*=.52f;
        PlayReport(shooter.Eye,clip,gain,.94f+.012f*(shooter.Gun.capacity%11)+.035f*Mathf.Sin(7.3f*shooter.shots+shooter.id));
        if(!quiet&&!shooter.Gun.IsMelee&&scenery>0&&(shooter.Eye-cam.transform.position).sqrMagnitude<225&&
           Physics.Raycast(shooter.Eye,Vector3.up,3.6f,Morro.Mask)){
            PlayReport(shooter.Eye+Vector3.up,clip,gain*.18f,.81f,.064f);
        }
        if(!shooter.Gun.IsMelee)GunEffects(shooter);
    }
    void PlayReport(Vector3 position,AudioClip clip,float volume,float pitch,float delay=0){
        var a=voices[voice];voice=(voice+1)%voices.Length;
        for(int i=0;i<voices.Length&&a.isPlaying;i++){
            var candidate=voices[(voice+i)%voices.Length];
            if(!candidate.isPlaying)a=candidate;
        }
        if(a.isPlaying)a.Stop();
        a.transform.position=position;
        a.clip=clip;a.volume=volume;a.pitch=pitch;
        if(delay>0)a.PlayDelayed(delay);else a.Play();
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
        SwitchDistrict(false);
        playing=paused=false;chatting=false;ResetSky();ResetReel();Unlock(true);
        if(round)round.gameObject.SetActive(false);
        map?.panes.Reset();
        bool rioPanorama=TryGetComponent<AltoDaBolaBackdrop>(out _);
        cam.transform.position=new Vector3(29,24,-44);
        cam.transform.LookAt(new Vector3(-11,rioPanorama?10:1,4));cam.fieldOfView=rioPanorama?68:58;
    }
    Magazine[] CreateTrainingLoadout()=>new[]{new Magazine(trainingPrimary),new Magazine(trainingPistol),new Magazine(WeaponCatalog.Knife)};

    public void Begin(int total,int difficulty){
        if(careerOpen)CloseCareer();
        SwitchDistrict(WebActive?total==63:chooseSP&&!LanActive&&!worker);
        mode=WebActive||LanActive?networkMode:total==0?Format.Classic:choice;
        if(mode==Format.Duel)total=total<3?1:3;
        savedResult=false;matchXp=0;absent.Clear();lanLine="";lanDraft="";chatting=false;
        rules=new RoundRules();
        SpawnRound(total,difficulty);
    }
    readonly HashSet<int> absent=new();
    void SpawnRound(int total,int difficulty){
        ResetReel();ResetSupport();
        if(total>0&&!WebActive&&!LanGuest&&streets==null){map.OpenRoutes();streets=new Streets(inSP);}
        bots=Mathf.Clamp(total,0,inSP?63:31);level=Mathf.Clamp(difficulty,0,2);
        if(!LanActive&&!WebActive){PlayerPrefs.SetInt("bots",Mathf.Min(31,bots));PlayerPrefs.SetInt("level",level);}
        var previous=rules.number>1?actors.ToArray():null;
        if(round){round.gameObject.SetActive(false);Destroy(round.gameObject);}
        round=new GameObject(WebActive?"Online":lanRound>0?"LAN "+lanRound:"Treino").transform;
        InitFormat();SetScene();
        fallen.Clear();chips.Clear();marks.Clear();markCount=0;map.panes.Reset();
        effects.Clear();actors.Clear();fingers.Clear();cameraFinger=-1;
        nextState=0;grenadeSerial=0;interact=ads=false;playerPlanarVelocity=Vector3.zero;
        aliveBlue=aliveRed=0;
        System.Array.Clear(replicas,0,replicas.Length);
        heldAutomaticWeapon=null;
        nextPerformanceSample=0;previousSlot=1;killUntil=0;
        watched=null;feed.Clear();redDotActive=false;damageUntil=0;
        clock=yaw=marker=nextThrow=recoil=toastUntil=0;pitch=4;selected=0;stock=new[]{2,1,2,1};
        int playerTeam=LanActive||WebActive?0:rubroVisualPrefab?avatarTeam:0;
        if(Side(WebActive?webId%2:LanGuest?1:playerTeam)==1)yaw=180f;
        heroVisual=null;smokePoseAt=-1f;pendingSmoke=false;
        operatorVisuals.Clear();shotHitboxes.Clear();lastShotDamage=0;lastHeadshot=false;
        OperatorPresentation azulFit=null,rubroFit=null;
        for(int i=0;i<=bots;i++){
            int team=playerTeam^(i%2);
            var p=new GameObject(i==0?"Você":"BOT "+i).AddComponent<Operator>();
            p.transform.SetParent(round);p.id=i;p.team=team;p.Setup(map,i,team,StartPoint(p));actors.Add(p);
            if(previous!=null&&i<previous.Length){
                var old=previous[i];
                p.kills=old.kills;p.damageDealt=old.damageDealt;p.shots=old.shots;p.hits=old.hits;
            }
            p.angle=Side(team)*180;
            p.transform.rotation=Quaternion.Euler(0,p.angle,0);
            if(WebActive||LanActive&&i<2){
                p.name=WebActive?webNames[i]:i==0?"Anfitrião":"Convidado";
                p.humanPlayer=true;
                p.guns=new[]{new Magazine(Magazine.DefaultSpec(0)),new Magazine(Magazine.DefaultSpec(1)),new Magazine(WeaponCatalog.Knife)};
            }else if(i==0)p.guns=CreateTrainingLoadout();
            PrepareEconomy(p,previous?[i]);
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
            if(IsRemote(p))inputs[p.id]=new RemoteInput{peerYaw=p.angle};
            if(absent.Contains(p.id)){p.hp=0;p.gameObject.SetActive(false);continue;}
            if(p.team==0)aliveBlue++;else aliveRed++;
        }
        StartEconomy();CreateBall();CreateCritters();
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
        if(playing&&rules.ended&&!savedResult&&!worker&&bots>0)SaveResult();
        if(!playing||rules.ended)return;
        if(LanHost&&!peerReady)return;
        if(shopping&&Input.GetKeyDown(KeyCode.Escape)){SetShopping(false);return;}
        if(LanActive&&!paused&&!shopping&&!chatting&&Input.GetKeyDown(KeyCode.Return)){openChatFrame=Time.frameCount;chatting=true;Unlock(true);}
        if(!chatting)MarketInput();
        if(!chatting&&Input.GetKeyDown(KeyCode.Escape)){paused=!paused;Unlock(paused);}
        if(paused&&!LanActive&&!WebActive)return;
        float dt=Mathf.Min(Time.deltaTime,.065f);
        map.Doors(actors,dt);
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
        foreach(var p in actors){p.HealTick(clock);if(WebHost)p.Track(clock);}
        if(!worker&&hero.Alive&&!paused&&!shopping&&!chatting)Controls(dt);
        else if(!worker&&(shopping||WebActive||LanActive)&&hero.Alive){
            interact=false;ads=false;hero.Lean(0,dt);UpdateThrowPose();
            ResolveFall(hero,hero.Move(Vector3.zero,hero.low,false,yaw,dt));
            if(heroVisual)heroVisual.Pose(pitch,false,0,dt);
        }
        foreach(var p in actors){
            if(!p.Alive)continue;

            p.Gun.Tick(clock);
            if(WebHost&&substitutes.Contains(p.id))Brain(p,dt);
            else if(IsRemote(p))RemoteFrame(p,dt);
            else if(p.id!=0)Brain(p,dt);
        }
        Effects(dt);
        if(SquadLocal)TickSupport(dt);
        aliveBlue=aliveRed=0;
        foreach(var p in actors)if(p.Alive){
            if(p.team==0)aliveBlue++;else aliveRed++;
        }
        UpdateBall(dt);UpdateCritters(dt,false);
        if(bots>0){
            AdvanceFormat(dt);
            if(rules.Frozen){if(SquadLocal)ResolveDowned();FinishRound();}
        }
        if(!worker&&!hero.Alive){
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
        if(!environmental&&clock<p.spawnShield&&by!=p)return;
        if(!p.Alive||(!environmental&&p.team==by.team&&p!=by))return;
        if(by.team!=p.team){
            int dealt=Mathf.Min(amount,p.hp);
            by.damageDealt+=dealt;
            roundDamage[by.id]+=dealt;contributions[p.id,by.id]+=dealt;
            if(IsRemote(p))inputs[p.id].attacker=by.Pos;
            if(p==hero){damageOrigin=by.Pos;damageUntil=clock+.85f;}
        }
        if(amount>0&&operatorVisuals[p.id])operatorVisuals[p.id].HitReaction();
        if(amount>0)p.healingUntil=0;
        p.hp=Mathf.Max(0,p.hp-amount);p.hurt=clock+.28f;
        if(by==hero&&p!=hero&&p.team!=by.team){marker=clock+.14f;lastShotDamage=0;lastHeadshot=false;}
        if(p.Alive)return;
        if(SquadLocal&&!environmental&&by.team!=p.team&&TryDown(p,by,source))return;
        Eliminate(p,by,source);
    }
    void Eliminate(Operator p,Operator by,byte source){
        eliminatedBy[p.id]=by.id;
        RewardDeath(p,by);
        if(p.team!=by.team)by.kills++;
        if(feed.Count==4)feed.RemoveAt(0);
        if(by==hero&&p!=hero&&p.team!=by.team)killUntil=clock+.65f;
        feed.Add((clock+4f,by.name,p.name,source));

        if(Respawns){
            returns[p.id]=clock+3;
            if(mode==Format.Deathmatch&&by.team!=p.team)ScoreObjective(by.team);
        }else Fall(p,by==p?Vector3.zero:p.Pos-by.Pos);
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
        public bool metal,pole,football,blood,timber,trajectory;
        public Critter animal;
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
            var shift=Vector3.zero;
            if(WebHost&&IsRemote(shooter)&&!substitutes.Contains(shooter.id)&&!shooter.Gun.IsMelee)
                shift=target.PastOffset(Mathf.Clamp(inputs[shooter.id].observedTime,clock-.16f,clock));
            if(!shotHitboxes[target.id].Trace(origin-shift,dir,nearest,out var impact))continue;
            nearest=impact.distance;
            result=new ShotHit{actor=target,point=origin+dir*nearest,hit=true,region=impact.region};
        }
        if(ball&&ball.activeSelf){
            var to=ball.transform.position-origin;
            float along=Vector3.Dot(to,dir);
            float chord=Radius*Radius-(to-dir*along).sqrMagnitude;
            if(along>0&&chord>=0){
                float distance=along-Mathf.Sqrt(chord);
                if(distance>=0&&distance<nearest){
                    nearest=distance;result=new ShotHit{hit=true,football=true,point=origin+dir*distance};
                }
            }
        }
        foreach(var a in critters){
            if(!a.alive)continue;
            var to=a.Center-origin;
            float along=Vector3.Dot(to,dir);
            if(along<=0||along>nearest+.38f)continue;
            float r=a.rat?.125f:.245f;
            float chord=r*r-(to-dir*along).sqrMagnitude;
            if(chord<0)continue;
            float distance=along-Mathf.Sqrt(chord);
            if(distance<0||distance>=nearest)continue;
            nearest=distance;result=new ShotHit{hit=true,animal=a,point=origin+dir*distance};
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
            PlayReport(hit.point,metal?steelHit:stoneHit,hit.timber?.16f:.24f,hit.timber?.64f:.96f+.06f*Mathf.Sin(clock*23));
        }
        for(int i=0;i<(scenery==0?3:7);i++){
            float angle=i*2.4f;
            var drift=tangent*Mathf.Cos(angle)+bitangent*Mathf.Sin(angle);
            debris.Emit(new ParticleSystem.EmitParams{
                position=hit.point+hit.normal*.025f,
                velocity=(hit.normal*(.65f+.21f*i)+drift*(.5f+i*.19f))*(metal?2.6f:1),
                startSize=.025f+.012f*(i%4),startLifetime=.14f+.026f*i,
                startColor=hit.timber?new Color(.73f,.43f,.21f):metal?new Color(1,.72f,.24f,1):new Color(.74f,.68f,.57f,.82f)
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

    readonly int[] volleyDamage=new int[64];
    void Fire(Operator p,Vector3 dir,float error,float continuousFrame=0f){
        if(p.Healing)return;
        var g=p.Gun;
        g.Tick(clock);
        if(!g.IsMelee&&g.loaded==0){g.Reload(clock);return;}
        if(!g.Fire(clock,continuousFrame))return;
        PlayWeaponReport(p);
        if(!g.IsMelee)ScareCritters(p.Pos);
        p.spawnShield=0;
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
            bool pierced=false;
            if(!g.IsMelee&&pellets==1&&hit.surface&&hit.surface.name=="Madeira fina"){
                // A reverse ray on the same box finds the exit. Only cross one thin board.
                const float limit=.19f;
                var probe=hit.point+shotDir*limit;
                if(hit.surface.Raycast(new Ray(probe,-shotDir),out var exit,limit)){
                    var resume=exit.point+shotDir*.001f;
                    float remaining=ShotRange-Vector3.Distance(p.Eye,resume);
                    if(remaining>0){
                        RegisterImpact(hit);
                        hit=TraceShot(p,resume,shotDir,remaining);
                        pierced=true;
                    }
                }
            }
            if(!g.IsMelee&&i==0){
                NearMiss(p.Eye,hit.point);
                if((WebHost||LanHost)&&markCount<pendingMarks.Length-4)
                    pendingMarks[markCount++]=new ShotHit{trajectory=true,point=p.Eye,normal=hit.point};
            }
            if(BreakOnPath(p.Eye,hit.point))continue;
            map.panes.Trace(p.Eye,hit.point,this);
            if(!hit.hit)continue;
            if(!hit.actor){
                if(g.IsMelee)continue;
                if(hit.animal!=null){RemoveCritter(hit.animal);continue;}
                if(hit.football){PopBall(hit.point);continue;}
                var tank=hit.surface?hit.surface.GetComponentInParent<CaixaDagua>():null;
                if(tank)tank.Puncture(hit.point,hit.normal,round);
                RegisterImpact(hit);
                continue;
            }
            if(hit.actor.team==p.team||clock<hit.actor.spawnShield)continue;
            ShowBloodSpray(hit,shotDir);
            hit.blood=true;hit.normal=-shotDir;
            if((WebHost||LanHost)&&markCount<pendingMarks.Length)pendingMarks[markCount++]=hit;
            bool critical=hit.head&&!g.IsMelee;
            int damage=g.DamageAt(hit.region,Vector3.Distance(p.Eye,hit.point));
            if(pierced)damage=Mathf.CeilToInt(damage*.55f);
            if(!g.IsMelee&&critical&&hit.actor.helmet){
                damage=Mathf.CeilToInt(damage*.52f);hit.actor.helmet=false;
            }else if(!g.IsMelee&&hit.region==HitRegion.Chest&&hit.actor.vest>0){
                int absorbed=Mathf.Min(hit.actor.vest,Mathf.RoundToInt(damage*.32f));
                hit.actor.vest-=absorbed;damage-=absorbed;
            }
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
        if(p==hero&&totalDealt>0){hitFlashAt=clock;lastShotDamage=totalDealt;lastHeadshot=headshot;marker=clock+.36f;}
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
    void SupportSquad(Operator p,Operator enemy){
        foreach(var mate in actors){
            if(mate==p||mate.team!=p.team||!mate.Alive||mate.target>=0||mate.humanPlayer||
                (mate.Pos-p.Pos).sqrMagnitude>144)continue;
            mate.seen=enemy.Pos+Vector3.right*((mate.id%3-1)*2);
            mate.lastSeen=clock;
        }
        if(p.Healing||clock<p.plan||clock<7||p.Gun.finish>clock)return;
        int type=p.inventory[3]>0?3:p.inventory[2]>0?2:0;
        if(p.inventory[type]==0)return;
        var delta=enemy.Pos-p.Eye;
        if(delta.sqrMagnitude<13*13||delta.sqrMagnitude>24*24)return;
        if(type==0&&p.hp>90)return;
        if(type!=0)foreach(var mate in actors)
            if(mate.Alive&&mate.team==p.team&&(mate.Pos-enemy.Pos).sqrMagnitude<81)return;
        foreach(var active in effects)if(active.sender&&active.sender.team==p.team&&active.wisps==null)return;
        if(type==0)delta=delta*.4f;
        const float flight=1.48f;
        var velocity=delta/flight+Vector3.up*(7*flight);
        if(Physics.SphereCast(p.Eye,.12f,velocity.normalized,out _,3,Morro.Mask))return;
        var g=new Grenade{serial=++grenadeSerial,sender=p,p=p.Eye,v=velocity,type=type,fuse=1.65f};
        g.model=OperatorPresentation.BuildThrowable(map,round,type);
        g.model.position=g.p;effects.Add(g);
        p.inventory[type]--;p.plan=clock+12;p.shootAt=clock+.6f;
    }
    void Brain(Operator p,float dt){
        if(SquadLocal&&HelpSquad(p,dt))return;
        if(p.Healing){MoveBot(p,Vector3.zero,false,0,dt);return;}
        if(clock<p.blind){
            p.target=-1;
            if(p.Airborne||p.LandingTime>0f)MoveBot(p,Vector3.zero,false,0f,dt);
            return;
        }
        if(p.Gun.loaded==0&&!p.Gun.Reload(clock)&&p.Gun.reserve==0)
            for(int i=p.primary?0:1;i<3;i++)if(p.guns[i].loaded+p.guns[i].reserve>0||p.guns[i].IsMelee){p.slot=i;break;}
        if(clock>=p.think){
            p.think=clock+(inSP&&bots>31&&p.target<0?.26f:.19f)+Random.value*.09f;
            var eye=p.Eye;
            var facing=p.transform.forward;
            int enemy=-1;float best=Mathf.Pow(32+level*13,2);
            foreach(var q in actors){
                if(!q.Alive||q.team==p.team)continue;
                var targetEye=q.Eye;var delta=targetEye-eye;float dist=delta.sqrMagnitude;
                if(dist>best||dist>100&&Vector3.Dot(facing,delta)<-.15f*Mathf.Sqrt(dist))continue;
                if(Smoky(eye,targetEye)||Physics.Linecast(eye,targetEye,Morro.Mask))continue;
                best=dist;enemy=q.id;
            }
            if(enemy!=p.target)p.burstLeft=4+level;
            if(enemy!=p.target)p.shootAt=clock+(level==0?.92f:level==1?.49f:.21f);
            p.target=enemy;
            if(enemy<0&&clock>=p.hurt+1.25f&&p.hp<=Operator.MaxHealth-Operator.KitHealing)p.StartHealing(clock);
            Vector3 dest=Vector3.zero;
            if(enemy>=0){p.seen=actors[enemy].Pos;p.lastSeen=clock;SupportSquad(p,actors[enemy]);}
            int role=(p.id/2)%3;
            if(enemy<0){
                if(p.lastSeen>0&&clock-p.lastSeen<5f&&Flat(p.seen-p.Pos).sqrMagnitude>3)dest=p.seen;
                else if(clock<17){
                    bool flank=p.id/2%4==3;
                    dest=new Vector3(flank?(p.id/2%8==3?22:-22):(role-1)*10,0,Side(p.team)==0?8:-8);
                }
                else{
                    // Search by sector. No access to an unseen target's coordinates.
                    if(clock>=p.patrolUntil||Flat(p.patrol-p.Pos).sqrMagnitude<6){
                        int wave=(int)(clock/8);
                        int sector=(wave+p.id/2)%5;
                        float x=sector switch{0=>-21,1=>21,2=>-9,3=>9,_=>0};
                        float z=clock>55?0:((wave+p.id/4)%3-1)*19;
                        p.patrol=new Vector3(clock>55?x*.5f:x,0,z);
                        p.patrolUntil=clock+7+Random.value*2;
                    }
                    dest=p.patrol;
                    if(inSP&&p.id/2%8==4&&clock<52&&clock>16&&mode==Format.Classic)
                        dest=new Vector3(p.id<32?-32:32,7.2f,Side(p.team)==0?-19:19);
                    if(!inSP&&p.id/2%5==4&&clock<55&&clock>28)
                        dest=Morro.RoofExit(p.id<16?-1:1,Side(p.team)==0?1:-1);
                }
                if(p.Gun.loaded<p.Gun.capacity/3&&clock-p.lastSeen>2)p.Gun.Reload(clock);
            }else dest=p.seen;
            if(enemy>=0&&role!=0&&p.hp>=55&&p.Gun.finish<=clock&&mode!=Format.Football&&mode!=Format.Control){
                var line=Flat(p.seen-p.Pos);
                if(line.sqrMagnitude>64&&line.sqrMagnitude<625){
                    var flankPoint=p.Pos+Vector3.Cross(Vector3.up,line.normalized)*(role==1?4:-4);
                    if(!Physics.Linecast(p.Eye,flankPoint+Vector3.up,Morro.Mask)&&!Physics.Linecast(flankPoint+Vector3.up,p.seen+Vector3.up,Morro.Mask))dest=flankPoint;
                }
            }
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
            if(!inSP&&clock<10f&&enemy<0&&Mathf.Abs(p.Pos.z)>42f){
                float startX=Morro.Spawn(Side(p.team),p.id/2).x;
                bool wing=Mathf.Abs(startX)>6;
                bool exiting=Mathf.Abs(p.Pos.z)>59f;
                float lane=wing?21f:exiting?9.6f:Mathf.Abs(startX)*.70f;
                dest=new Vector3(Mathf.Sign(startX)*lane,0,(Side(p.team)==0?-1:1)*(exiting?56.5f:39f));
            }
            if(enemy<0||mode==Format.Football&&p.id/2%2==0)dest=Objective(p,dest);
            if(inSP&&enemy<0&&Mathf.Abs(p.Pos.z)>34&&mode==Format.Classic) {
                int lane=(p.id/2+rules.number*3)%7-3;
                dest=new Vector3(lane*19.5f,0,Mathf.Sign(p.Pos.z)*30);
            }
            if(inSP&&enemy<0&&mode==Format.Classic&&Mathf.Abs(p.Pos.z)<34&&clock<40&&p.id/2%8==6)
                dest=new Vector3(p.id<32?-44:44,7.2f,Side(p.team)==0?-19:19);
            if(SquadLocal&&p.team==hero.team&&clock<rallyUntil&&enemy<0)
                dest=rallyPoint+new Vector3((p.id%3-1)*1.6f,0,0);
            p.goal=dest;
            var deltaGoal=Flat(dest-p.Pos);
            bool blocked=Physics.SphereCast(p.Pos+Vector3.up,.42f,deltaGoal.normalized,out _,deltaGoal.magnitude,Morro.Mask);
            p.heading=Flat(((blocked||Mathf.Abs(dest.y-p.Pos.y)>.65f)&&streets!=null?streets.Next(p.Pos,dest):dest)-p.Pos).normalized;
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
            if(Flat(p.old-p.Pos).sqrMagnitude<.035f&&deltaGoal.sqrMagnitude>6){
                if(p.blockedSince==0)p.blockedSince=clock;
                if(clock-p.blockedSince>.45f){
                    p.stuck=clock+.32f;
                    p.heading=Quaternion.Euler(0,(p.id%2==0?1:-1)*105,0)*p.heading;
                    p.patrolUntil=0;
                }
            }else p.blockedSince=0;
            p.old=p.Pos;
        }
        Vector3 move=p.heading*(p.target<0?5.9f:3.3f),face=p.heading;
        float lookPitch=0;
        if(p.target>=0){
            var q=actors[p.target];var aim=q.Eye-Vector3.up*.28f-p.Eye;face=Flat(aim);
            lookPitch=-Mathf.Atan2(aim.y,face.magnitude)*Mathf.Rad2Deg;
            if(q.Alive&&clock>=p.shootAt&&Vector3.Dot(p.transform.forward,face.normalized)>.975f&&!Smoky(p.Eye,q.Eye)&&!Physics.Linecast(p.Eye,q.Eye,Morro.Mask)){
                int beforeShot=p.Gun.loaded;
                Fire(p,aim.normalized,(level==0?.13f:level==1?.065f:.032f)+p.Gun.spread);
                if(p.Gun.loaded<beforeShot&&--p.burstLeft<=0){
                    p.burstLeft=Mathf.RoundToInt(Random.Range(3f,7f)+level);
                    p.shootAt=clock+Random.Range(.32f,.63f)-level*.05f;
                }
            }
            if(!p.Gun.IsMelee&&aim.sqrMagnitude<350&&p.hp>=38&&p.Gun.finish<=clock){
                Vector3 side=Vector3.Cross(Vector3.up,face.normalized);
                if(clock>=p.dodgeUntil){
                    p.dodgeUntil=clock+Random.Range(.36f,.88f);
                    float sign=Random.value<.5f?-1:1;
                    Vector3 origin=p.Pos+Vector3.up;
                    bool Clear(float s)=>!Physics.SphereCast(origin,.35f,side*s,out _,2.2f,Morro.Mask)
                        &&Physics.Raycast(origin+side*s*2,Vector3.down,2.3f,Morro.Mask);
                    p.dodgeSpeed=Clear(sign)?sign*3:Clear(-sign)?-sign*3:0;
                }
                move=Vector3.ClampMagnitude(move*.35f+side*p.dodgeSpeed,3.3f);
            }
        }
        if(face.sqrMagnitude>.01f)p.angle=Mathf.MoveTowardsAngle(p.angle,Mathf.Atan2(face.x,face.z)*Mathf.Rad2Deg,(p.target<0?280f:490f)*dt);
        if(mode==Format.Football&&p.id/2%2==0)move=Flat(ball.transform.position-p.Pos).normalized*5.9f;
        MoveBot(p,move,clock<p.stuck,lookPitch,dt);
    }
    void MoveBot(Operator p,Vector3 move,bool jump,float lookPitch,float dt){
        if(!ResolveFall(p,p.Move(move,false,jump,p.angle,dt)))return;
        p.lanPitch=lookPitch;
        if(operatorVisuals[p.id]){
            int interval=1;
            if(inSP&&bots>31&&p!=watched&&p.target<0){
                float distance=(cam.transform.position-p.Pos).sqrMagnitude;
                interval=distance>6400?4:distance>2500?2:1;
            }
            if((Time.frameCount+p.id)%interval==0)operatorVisuals[p.id].Pose(lookPitch,p.target>=0,move.magnitude/5.9f,dt*interval);
        }
    }
}
}
