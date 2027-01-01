using UnityEngine;
namespace Wargrid {
public partial class Match {
    // Circular GPU buffer. No readback and no frame data transmitted over the network.
    const int ReelSize=16;
    readonly RenderTexture[] reel=new RenderTexture[ReelSize];
    readonly float[] recorded=new float[ReelSize];
    readonly int[] eliminatedBy=new int[64];
    RenderTexture finalView;
    int frameCursor,frameCount;
    float recordAt,deathAt=-10;
    bool wasLiving,hasFinalView;
    string attackerName,attackGun;
    bool replayEnabled=true,chatting;
    bool Replaying=>playing&&hero&&!hero.Alive&&Time.unscaledTime-deathAt<(rules.Frozen?1.25f:2.55f);
    static RenderTexture Frame(int width,int height){
        var rt=new RenderTexture(width,height,16,RenderTextureFormat.ARGB32){useMipMap=false,filterMode=FilterMode.Bilinear};
        rt.Create();return rt;
    }
    void RenderFrame(ref RenderTexture rt,int width){
        int h=Mathf.RoundToInt(width/Mathf.Clamp((float)Screen.width/Mathf.Max(1,Screen.height),1.25f,2.6f));
        if(rt&&(rt.width!=width||rt.height!=h)){rt.Release();Destroy(rt);rt=null;}
        if(!rt)rt=Frame(width,h);
        var target=cam.targetTexture;
        var last=RenderTexture.active;
        try{cam.targetTexture=rt;cam.Render();}
        finally{cam.targetTexture=target;RenderTexture.active=last;}
    }
    void ResetReel(){
        frameCount=frameCursor=0;wasLiving=false;deathAt=-10;recordAt=0;
        System.Array.Fill(eliminatedBy,-1);
    }
    void Film(){
        if(SquadLocal&&hero&&downBy[hero.id])return;
        if(!playing||Application.isBatchMode||worker||!hero||!cam||!replayEnabled||paused||WebGuest&&!stateReady||LanGuest&&!stateReady)return;
        float now=Time.unscaledTime;
        bool light=Application.isMobilePlatform||scenery==0;
        if(hero.Alive){
            if(!wasLiving){frameCount=frameCursor=0;deathAt=-10;wasLiving=true;}
            if(now<recordAt||rules.Frozen||shopping)return;
            recordAt=now+(light?.20f:.135f);
            RenderFrame(ref reel[frameCursor],light?352:576);
            recorded[frameCursor]=now;
            frameCursor=(frameCursor+1)%ReelSize;frameCount=Mathf.Min(frameCount+1,ReelSize);
            return;
        }
        if(!wasLiving){
            if(Replaying&&(Input.GetKeyDown(KeyCode.Space)||Input.GetMouseButtonDown(0)||Input.touchCount>0))deathAt=-10;
            return;
        }
        wasLiving=false;
        int id=eliminatedBy[hero.id];
        if(id<0||id>=actors.Count||id==hero.id)return;
        var killer=actors[id];
        deathAt=now;attackerName=killer.name;attackGun=killer.Gun.name;
        hasFinalView=killer.Alive;
        if(!hasFinalView)return;
        // Freeze the attacker once. Never follow their movements after the elimination.
        var before=cam.transform.position;var facing=cam.transform.rotation;float lens=cam.fieldOfView;
        try{
            var focus=killer.Eye-Vector3.up*.28f;
            Vector3 direction=(hero.Eye-focus).normalized;
            if(direction.sqrMagnitude<.1f)direction=killer.transform.forward;
            var offset=direction*2.7f+Vector3.up*.24f;
            if(Physics.SphereCast(focus,.14f,offset.normalized,out var wall,offset.magnitude,Morro.Mask))
                offset=offset.normalized*Mathf.Max(.32f,wall.distance-.09f);
            cam.transform.position=focus+offset;cam.transform.LookAt(focus);cam.fieldOfView=42;
            RenderFrame(ref finalView,light?448:768);
        }finally{cam.transform.SetPositionAndRotation(before,facing);cam.fieldOfView=lens;}
    }
    void DeathView(float mid){
        float elapsed=Time.unscaledTime-deathAt;
        float duration=rules.Frozen?1.25f:2.55f;
        int start=(frameCursor+ReelSize-frameCount)%ReelSize;
        float from=Mathf.Max(deathAt-2.1f,recorded[start]);
        bool last=hasFinalView&&(frameCount==0||elapsed>=duration*.66f||from>=deathAt);
        RenderTexture picture=last?finalView:null;
        if(!last&&frameCount>0){
            float t=Mathf.Lerp(from,deathAt,elapsed/(duration*(hasFinalView?.66f:1)));
            int index=start;
            for(int i=1;i<frameCount;i++){
                int next=(start+i)%ReelSize;
                if(recorded[next]>t)break;
                index=next;
            }
            picture=reel[index];
        }
        if(picture)GUI.DrawTexture(new Rect(0,0,W,H),picture,ScaleMode.ScaleAndCrop);
        Panel(new(0,0,W,61),ink);Panel(new(0,H-76,W,76),ink);
        Text(new(36,10,W-72,40),last?"CÂMERA DA ELIMINAÇÃO":"REPLAY   /   SUA VISÃO",20,amber,true);
        Text(new(24,H-67,W-48,32),"ELIMINADO POR   "+attackerName+"     /     "+attackGun,21,Color.white);
        Text(new(mid-260,H-37,520,27),Application.isMobilePlatform?"TOQUE PARA PULAR":"ESPAÇO OU CLIQUE PARA PULAR",14,cyan);
        Panel(new(0,H-80,W*Mathf.Clamp01(elapsed/duration),4),amber);
    }
    void ReleaseShow(){
        foreach(var rt in reel)if(rt){rt.Release();Destroy(rt);}
        if(finalView){finalView.Release();Destroy(finalView);}
    }
    string lanLine="",lanDraft="";
    float lanUntil,receiveAgain;
    int openChatFrame;
    void LanChat(){
        if(lanUntil>Time.unscaledTime){
            Panel(new(28,H-265,590,51),ink);
            Text(new(38,H-265,570,51),lanLine,15,Color.white,true);
        }
        if(!chatting){
            if(Button(new(32,H-205,136,34),"CHAT",false,14)){chatting=true;Unlock(true);}
            return;
        }
        Panel(new(26,H-212,598,58),ink);
        GUI.SetNextControlName("lanChat");
        lanDraft=GUI.TextField(new Rect(36,H-202,468,38),lanDraft,120,new GUIStyle(GUI.skin.textField){fontSize=17});
        GUI.FocusControl("lanChat");
        bool enter=Input.GetKeyDown(KeyCode.Return)&&Time.frameCount>openChatFrame;
        bool cancel=Input.GetKeyDown(KeyCode.Escape);
        if(Button(new(510,H-202,104,38),"ENVIAR",true,15)||enter||cancel){
            var text=lanDraft.Trim().Replace("<","‹");
            if(!cancel&&text.Length>0){
                Packet(19).Write(System.Text.Encoding.UTF8.GetBytes(text));SendLan();
                lanLine="Você   "+text;lanUntil=Time.unscaledTime+6;
            }
            lanDraft="";chatting=false;GUI.FocusControl(null);Unlock(false);
        }
    }
    bool careerOpen;
    int weaponFinish;
    static readonly string[] finishes={"ORIGINAL","MATA","GELO","COBRE","OURO","MAR","VIOLETA"};
    Operator mannequin;
    OperatorPresentation modelView;
    Camera portraitCamera;
    RenderTexture portrait;
    int matchXp;
    const int LevelXp=500;
    int CareerXp=>PlayerPrefs.GetInt("career.xp");
    int Today=>int.Parse(System.DateTime.Now.ToString("yyyyMMdd",System.Globalization.CultureInfo.InvariantCulture));
    int DailyKills=>PlayerPrefs.GetInt("career.day")==Today?PlayerPrefs.GetInt("career.kills"):0;
    static int Experience(int kills,bool win,bool bonus)=>40+Mathf.Min(20,kills)*10+(win?60:0)+(bonus?150:0);
    void AwardCareer(bool win){
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-wargridCheck")>=0)return;
        int old=DailyKills,now=old+hero.kills;
        matchXp=Experience(hero.kills,win,old<5&&now>=5);
        PlayerPrefs.SetInt("career.day",Today);PlayerPrefs.SetInt("career.kills",now);
        PlayerPrefs.SetInt("career.xp",CareerXp+matchXp);
        for(int i=4;i>0;i--)PlayerPrefs.SetString("career.log"+i,PlayerPrefs.GetString("career.log"+(i-1)));
        PlayerPrefs.SetString("career.log0",formats[(int)mode]+"    "+(win?"V":"D")+"  "+rules.score[hero.team]+" × "+rules.score[1-hero.team]+
            "    "+hero.kills+" ABATES    "+hero.damageDealt+" DANO    +"+matchXp+" XP");
    }
    void OpenCareer(){
        careerOpen=true;
        mannequin=new GameObject("Operador da carreira").AddComponent<Operator>();
        var basePoint=Vector3.up*450;
        mannequin.Setup(map,0,avatarTeam,basePoint);
        mannequin.guns=CreateTrainingLoadout();mannequin.primary=true;mannequin.slot=0;
        var prefab=avatarTeam==1&&rubroVisualPrefab?rubroVisualPrefab:heroVisualPrefab;
        if(prefab){
            var visual=Instantiate(prefab,mannequin.transform);
            modelView=visual.AddComponent<OperatorPresentation>();
            if(modelView.Setup(mannequin,map,null,ImportedWeaponPrefab))modelView.Outfit(outfit);
            else{Destroy(visual);modelView=null;}
        }
        portraitCamera=new GameObject("Retrato").AddComponent<Camera>();
        var keyLight=portraitCamera.gameObject.AddComponent<Light>();
        keyLight.type=LightType.Point;keyLight.range=6;keyLight.intensity=1.8f;keyLight.color=new Color(.94f,.97f,1);
        portraitCamera.enabled=false;portraitCamera.clearFlags=CameraClearFlags.SolidColor;
        portraitCamera.backgroundColor=new Color(.08f,.13f,.17f);
        portraitCamera.transform.position=basePoint+new Vector3(0,1.1f,3.4f);
        portraitCamera.transform.LookAt(basePoint+Vector3.up*.96f);
        portraitCamera.fieldOfView=37;portraitCamera.farClipPlane=6;
        portrait=new RenderTexture(420,560,16);portraitCamera.targetTexture=portrait;
    }
    void UpdateCareer(){
        if(!careerOpen||!mannequin)return;
        mannequin.transform.rotation=Quaternion.Euler(0,-23+Mathf.Sin(Time.unscaledTime*.55f)*17,0);
        if(modelView)modelView.Pose(6,false,0,Time.unscaledDeltaTime);
        portraitCamera.Render();
    }
    void CloseCareer(){
        careerOpen=false;
        if(mannequin)Destroy(mannequin.gameObject);
        if(portraitCamera){portraitCamera.targetTexture=null;Destroy(portraitCamera.gameObject);}
        if(portrait){portrait.Release();Destroy(portrait);}
        modelView=null;portrait=null;mannequin=null;portraitCamera=null;
    }
    void DrawCareer(){
        DrawMenuBackdrop();Panel(new(0,0,W,H),ink);
        float x=W/2-550,y=H/2-306;
        int xp=CareerXp,lv=1+xp/LevelXp;
        string rank=lv>=20?"ELITE":lv>=10?"VETERANO":lv>=5?"ESPECIALISTA":"RECRUTA";
        GUI.DrawTexture(new(x,y,405,540),portrait);
        if(Button(new(x,y+551,405,52),"UNIFORME    /    "+Fabrics[outfit],false,18)){
            outfit=(outfit+1)%3;PlayerPrefs.SetInt("outfit",outfit);PlayerPrefs.Save();
            if(modelView)modelView.Outfit(outfit);
        }
        x+=450;
        Text(new(x,y,635,38),"CARREIRA   /   NESTE DISPOSITIVO",18,cyan,true);
        Text(new(x,y+44,635,61),rank+"    /    NV. "+lv,36,Color.white,true);
        Panel(new(x,y+115,630,8),steel);Panel(new(x,y+115,630*(xp%LevelXp)/LevelXp,8),amber);
        Text(new(x,y+129,635,35),(xp%LevelXp)+" / 500 XP    •    PRÓXIMO NÍVEL",15,amber,true);
        Panel(new(x,y+178,630,90),steel);
        Text(new(x+18,y+187,590,33),"MISSÃO DIÁRIA    /    5 ABATES    +150 XP",18,Color.white,true);
        Text(new(x+18,y+223,590,30),DailyKills>=5?"CONCLUÍDA":DailyKills+" / 5    •    Conclua a partida para receber o bônus",16,green,true);
        Text(new(x,y+285,630,40),"ÚLTIMAS PARTIDAS",18,cyan,true);
        for(int i=0;i<5;i++){
            string line=PlayerPrefs.GetString("career.log"+i,i==0?"Conclua uma partida para começar.":"");
            Text(new(x,y+332+39*i,640,36),line,16,Color.white,true);
        }
        if(Button(new(x,y+551,365,52),"ARMA    /    "+finishes[weaponFinish],false,18)){
            weaponFinish=(weaponFinish+1)%finishes.Length;PlayerPrefs.SetInt("career.finish",weaponFinish);PlayerPrefs.Save();
            if(modelView)modelView.RepaintWeapons();
        }
        if(Button(new(x+390,y+551,240,52),"VOLTAR",true,18))CloseCareer();
    }
    void Landing(){
        DrawMenuBackdrop();
        Panel(new(0,0,W,H),new Color(.014f,.045f,.085f,.53f));
        Panel(new(0,0,W*.48f,H),new Color(.014f,.04f,.066f,.75f));
        Panel(new(0,0,W,78),ink);
        Text(new(52,15,590,47),"WARGRID    ///    OPERAÇÕES URBANAS",19,amber,true);
        if(Button(new(W-463,17,205,44),"CARREIRA   NV. "+(1+CareerXp/LevelXp),false,17))OpenCareer();
        if(Button(new(W-242,17,205,44),"AJUSTES",false,18))graphicsOpen=true;
        Panel(new(66,H*.263f,94,5),amber);
        Text(new(66,H*.29f,580,40),"RIO DE JANEIRO     /     SÃO PAULO",18,cyan,true);
        Text(new(60,H*.34f,610,104),"WARGRID",76,Color.white,true);
        Text(new(68,H*.49f,540,45),"7 MODOS    •    TREINO, LAN E ONLINE",18,Color.white,true);
        if(Button(new(68,H*.63f,410,77),"JOGAR AGORA    »",true,30))menuPage=MenuPage.Modes;
        Panel(new(0,H-76,W,76),ink);
        if(Button(new(54,H-59,304,42),"REPLAY   /   "+(replayEnabled?"LIGADO":"DESLIGADO"),false,15)){
            replayEnabled=!replayEnabled;PlayerPrefs.SetInt("deathReel",replayEnabled?1:0);
        }
        if(Button(new(W/2-165,H-59,330,42),"TREINO   /   "+(trainingWeather switch{1=>"DIA",2=>"CHUVA",3=>"NOITE",4=>"MANHÃ",5=>"TARDE",_=>"CICLO"}),false,15))
            trainingWeather=(trainingWeather+1)%6;
    }
    void Spotlight(float mid,float y){
        if(mvp<0||mvp>=actors.Count)return;
        Panel(new(mid-260,y,520,62),ink);
        Panel(new(mid-260,y,5,62),amber);
        Text(new(mid-248,y+3,496,28),"MVP    /    "+actors[mvp].name,20,amber);
        Text(new(mid-248,y+31,496,24),roundKills[mvp]+" ABATES     •     "+roundDamage[mvp]+" DE DANO",15,cyan);
    }
}
}
