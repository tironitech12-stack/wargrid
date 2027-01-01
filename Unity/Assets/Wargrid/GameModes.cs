using UnityEngine;
namespace Wargrid {
public partial class Match {
    bool SquadLocal=>mode==Format.Short&&!WebActive&&!LanActive&&!worker;
    readonly Operator[] downBy=new Operator[64],medic=new Operator[64];
    readonly byte[] downSource=new byte[64];
    readonly bool[] rescued=new bool[64];
    readonly float[] expires=new float[64],rescueTime=new float[64];
    float rallyUntil,panelUntil,hitFlashAt;
    Vector3 rallyPoint;
    Transform barricade;
    bool panelUsed;
    void ResetSupport(){
        System.Array.Clear(downBy,0,64);System.Array.Clear(medic,0,64);
        System.Array.Clear(rescued,0,64);System.Array.Clear(rescueTime,0,64);
        rallyUntil=panelUntil=0;panelUsed=false;barricade=null;
    }
    bool TryDown(Operator p,Operator attacker,byte source){
        if(rescued[p.id]||p.Airborne||p.Traversal!=TraversalKind.None)return false;
        foreach(var mate in actors)if(mate.team==p.team&&mate.Alive){
            downBy[p.id]=attacker;downSource[p.id]=source;expires[p.id]=clock+12;
            p.low=true;p.target=-1;p.lean=0;
            if(p==hero){if(shopping)SetShopping(false);interact=false;}
            if(attacker==hero)Toast(p.name+" DERRUBADO");
            return true;
        }
        return false;
    }
    void BleedOut(Operator p){
        int id=p.id;var attacker=downBy[id];downBy[id]=null;
        Eliminate(p,attacker,downSource[id]);
    }
    void ResolveDowned(){foreach(var p in actors)if(downBy[p.id])BleedOut(p);}
    Operator NearbyDown(Operator m,float range){
        Operator best=null;float limit=range*range;
        foreach(var p in actors){
            if(!downBy[p.id]||m.team!=p.team||p==m)continue;
            float distance=(m.Pos-p.Pos).sqrMagnitude;
            if(distance>=limit||Physics.Linecast(m.Eye,p.Pos+Vector3.up*.65f,Morro.Mask))continue;
            best=p;limit=distance;
        }
        return best;
    }
    bool HelpSquad(Operator bot,float dt){
        if(bot.Healing||clock<bot.blind||clock<bot.hurt)return false;
        var ally=NearbyDown(bot,12);
        if(!ally||medic[ally.id]&&medic[ally.id]!=bot)return false;
        var delta=Flat(ally.Pos-bot.Pos);
        bot.angle=Mathf.MoveTowardsAngle(bot.angle,Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg,420*dt);
        MoveBot(bot,delta.sqrMagnitude<3?Vector3.zero:delta.normalized*5,false,25,dt);
        return true;
    }
    void TickSupport(float dt){
        if(barricade&&clock>=panelUntil){barricade.gameObject.SetActive(false);Destroy(barricade.gameObject);barricade=null;}
        foreach(var p in actors){
            int id=p.id;if(!downBy[id])continue;
            if(clock>=expires[id]){BleedOut(p);continue;}
            if(operatorVisuals[id])operatorVisuals[id].Pose(40,false,0,dt);
            Operator helper=null;
            foreach(var m in actors){
                if(!m.Alive||m.team!=p.team||m.Healing||clock<m.hurt||clock<m.blind||m.Airborne||m.Traversal!=TraversalKind.None)continue;
                if(m==hero&&(!interact||shopping))continue;
                if((m.Pos-p.Pos).sqrMagnitude>6.76f||NearbyDown(m,2.6f)!=p)continue;
                helper=m;if(m==hero||m==medic[id])break;
            }
            if(!helper||medic[id]!=helper)rescueTime[id]=0;
            medic[id]=helper;
            if(!helper)continue;
            rescueTime[id]+=dt;
            if(rescueTime[id]<2.4f)continue;
            downBy[id]=null;medic[id]=null;rescued[id]=true;
            p.hp=55;p.spawnShield=clock+.7f;p.think=0;p.low=false;
            if(p==hero){watched=null;recoil=0;playerPlanarVelocity=Vector3.zero;deathAt=-10;Toast("DE VOLTA  •  55 PV");}
            if(helper==hero)Toast(p.name+" REANIMADO");
        }
    }
    void Rally(){
        var ray=cam.ViewportPointToRay(new Vector3(.5f,.5f,0));
        var point=Physics.Raycast(ray,out var hit,65,Morro.Mask)?hit.point-ray.direction*.5f:hero.Pos+Flat(ray.direction).normalized*22;
        if(!Physics.Raycast(point+Vector3.up*2,Vector3.down,out var floor,15,Morro.Mask)||floor.normal.y<.7f){Toast("MARQUE O CHÃO");return;}
        rallyPoint=floor.point;rallyUntil=clock+7;
    }
    void DeployPanel(){
        if(panelUsed||hero.Airborne||hero.Healing)return;
        var rotation=Quaternion.Euler(0,yaw,0);
        var front=rotation*Vector3.forward;
        var at=hero.Pos+front*2.6f;
        if(Physics.Linecast(hero.Eye,at+Vector3.up,Morro.Mask)||
           !Physics.Raycast(at+Vector3.up,Vector3.down,out var ground,2,Morro.Mask)||ground.normal.y<.94f||
           Physics.CheckBox(ground.point+Vector3.up*.85f,new Vector3(1.55f,.76f,.25f),rotation,Morro.Mask|(1<<Morro.Body))){
            Toast("SEM ESPAÇO PARA COBERTURA");return;
        }
        foreach(var p in actors)if((p.Pos-ground.point).sqrMagnitude<3.3f){Toast("ÁREA OCUPADA");return;}
        barricade=new GameObject("Escudo urbano"){layer=Morro.Wall}.transform;
        barricade.SetParent(round,false);barricade.SetPositionAndRotation(ground.point,rotation);
        var box=barricade.gameObject.AddComponent<BoxCollider>();box.center=Vector3.up*.8f;box.size=new Vector3(3,1.6f,.18f);
        for(int i=-1;i<=1;i++){
            map.Part(barricade,new Vector3(i,.8f,0),new Vector3(.99f,1.6f,.16f),"354956");
            map.Part(barricade,new Vector3(i,1.44f,0),new Vector3(.98f,.075f,.18f),"E7A441");
            map.Part(barricade,new Vector3(i,.75f,0),new Vector3(.1f,1.48f,.19f),"25333F");
        }
        panelUsed=true;panelUntil=clock+10;
    }
    void SupportHud(float mid){
        if(downBy[hero.id])Text(new(mid-210,112,420,35),"AGUARDE SOCORRO   "+Mathf.CeilToInt(expires[hero.id]-clock)+" s",21,amber);
        if(!hero.Alive||shopping)return;
        if(Application.isMobilePlatform){
            if(!panelUsed&&Button(new(mid-157,106,150,43),"COBERTURA",false,15))DeployPanel();
            if(Button(new(mid+7,106,150,43),"REAGRUPAR",false,15))Rally();
        }else Text(new(mid-230,104,460,28),(panelUsed?"":"Y  COBERTURA     ")+"M  REAGRUPAR",14,cyan);
        void Tag(Vector3 point,string label,Color color){
            var screen=cam.WorldToScreenPoint(point+Vector3.up*1.55f);
            if(screen.z<=0)return;
            float x=Mathf.Clamp((screen.x-Screen.safeArea.xMin)/scale,82,W-82);
            float y=Mathf.Clamp((Screen.safeArea.yMax-screen.y)/scale,155,H-145);
            Panel(new(x-81,y,162,26),ink);Text(new(x-81,y,162,26),label,14,color);
        }
        if(clock<rallyUntil)Tag(rallyPoint,"REAGRUPAR  "+Mathf.RoundToInt(Vector3.Distance(hero.Pos,rallyPoint))+" m",cyan);
        foreach(var p in actors)if(p.team==hero.team&&downBy[p.id]){
            Tag(p.Pos,"SOCORRO   "+Mathf.CeilToInt(expires[p.id]-clock)+" s",amber);
            if(NearbyDown(hero,2.6f)!=p)continue;
            Text(new(mid-175,H*.61f,350,30),Application.isMobilePlatform?"SEGURE AJUDAR":"SEGURE E PARA REANIMAR",18,green);
            Panel(new(mid-110,H*.61f+32,220*rescueTime[p.id]/2.4f,5),green);
        }
    }
    enum Format { Classic,Short,Duel,Deathmatch,Control,Football,Demolition }
    Format mode,choice,networkMode;
    bool savedResult;
    string RecordKey=>"record."+(WebActive?"web":LanActive?"lan":mode.ToString());
    void SaveResult(){
        savedResult=true;
        var key=RecordKey;
        bool win=rules.winner==hero.team;
        AwardCareer(win);
        PlayerPrefs.SetInt(key+".games",PlayerPrefs.GetInt(key+".games")+1);
        if(win)PlayerPrefs.SetInt(key+".wins",PlayerPrefs.GetInt(key+".wins")+1);
        for(int i=4;i>0;i--)PlayerPrefs.SetString(key+i,PlayerPrefs.GetString(key+(i-1)));
        PlayerPrefs.SetString(key+"0",(win?"V":"D")+" "+rules.score[hero.team]+"×"+rules.score[1-hero.team]);
        PlayerPrefs.Save();
    }
    string Record(){
        string key=RecordKey;
        int games=PlayerPrefs.GetInt(key+".games"),wins=PlayerPrefs.GetInt(key+".wins");
        return $"NESTE DISPOSITIVO    {wins}/{games} vitórias    "+PlayerPrefs.GetString(key+"0")+"   "+PlayerPrefs.GetString(key+"1")+"   "+PlayerPrefs.GetString(key+"2");
    }
    static readonly string[] formats={"COMPETITIVO","CASUAL","DUELO","MATA-MATA","DOMINAÇÃO","FUTEBOL ARMADO","DEMOLIÇÃO"};
    static readonly string[] briefing={
        "Elimine os rivais. Primeiro a 10 rounds.",
        "75 s por rodada. Primeiro a 4 vitórias.",
        "1×1 ou 2×2 no campo. Primeiro a 5.",
        "Renasça em 3 s. Vença com 30 abates.",
        "Ocupe A, B e C. Vença com 100 pontos.",
        "Chute com E. Primeiro a fazer 5 gols.",
        "Azul arma em A ou B. Rubro desarma. Segure E."
    };
    bool Respawns=>mode is Format.Deathmatch or Format.Control or Format.Football;
    readonly float[] returns=new float[64];
    readonly float[] capture=new float[64];
    readonly int[] held={-1,-1,-1};
    readonly Vector3[] sites={new(-38.5f,0,0),Vector3.zero,new(38.5f,0,0)};
    float tickPoint,detonate;
    int planted=-1;
    Vector3 StartPoint(Operator p){
        int side=Side(p.team);
        if(inSP&&mode==Format.Football&&bots>=32)return new Vector3((p.id/2%8-3.5f)*3.45f,0,(side==0?-1:1)*(14+p.id/16*3.2f));
        if(mode==Format.Duel||mode==Format.Football)
            return new Vector3((p.id/2%8-(Mathf.Min(8,(bots+2)/2)-1)*.5f)*3.5f,0,(side==0?-1:1)*(17+p.id/16*4));
        return inSP?Morro.PaulistaSpawn(side,p.id/2):Morro.Spawn(side,p.id/2);
    }
    void InitFormat(){
        rules.goal=mode switch{Format.Classic=>10,Format.Short=>4,Format.Deathmatch=>30,Format.Control=>100,_=>5};
        if(mode==Format.Short)rules.remaining=75;
        if(Respawns)rules.remaining=300;
        planted=-1;tickPoint=1;
        System.Array.Clear(capture,0,capture.Length);
        System.Array.Clear(returns,0,returns.Length);
        for(int i=0;i<3;i++){
            held[i]=-1;
            if(mode!=Format.Control&&(mode!=Format.Demolition||i==1))continue;
            for(int j=0;j<20;j++){
                var rot=Quaternion.Euler(0,j*18,0);
                var strip=map.Part(round,sites[i]+rot*Vector3.forward*3+Vector3.up*.014f,new(.81f,.016f,.14f),"FFB944");
                strip.rotation=rot;
            }
        }
    }
    Vector3 Objective(Operator p,Vector3 fallback){
        if(mode==Format.Football)return ball.transform.position;
        if(mode==Format.Control)return sites[(p.id/2+rules.number)%3];
        if(mode==Format.Demolition)return sites[planted>=0?planted:(p.id/2)%2*2];
        if(mode==Format.Duel)return new Vector3((p.id/2)*6-3,0,0);
        return fallback;
    }
    void ReturnPlayer(Operator p){
        p.hp=Operator.MaxHealth;p.ResetVitals();p.slot=0;p.primary=true;
        p.guns[0]=new Magazine(p.guns[0].Spec);p.guns[1]=new Magazine(p.guns[1].Spec);
        p.target=-1;p.lastSeen=p.blind=p.hurt=p.vertical=p.lean=0;
        p.transform.position=StartPoint(p);p.angle=Side(p.team)*180;p.transform.rotation=Quaternion.Euler(0,p.angle,0);
        p.gameObject.SetActive(true);returns[p.id]=0;
        if(inSP&&mode!=Format.Football)p.spawnShield=clock+2.5f;
        if(IsRemote(p))inputs[p.id]=new RemoteInput{peerYaw=p.angle};
        for(int j=0;j<contributions.GetLength(1);j++)contributions[p.id,j]=0;
        if(p==hero&&!worker){watched=null;yaw=p.angle;pitch=4;recoil=0;playerPlanarVelocity=Vector3.zero;}
    }
    void ScoreObjective(int team){
        if(++rules.score[team]>=rules.goal){rules.winner=team;rules.ended=true;}
    }
    void AdvanceFormat(float dt){
        if(Respawns){
            foreach(var p in actors)if(!p.Alive&&!absent.Contains(p.id)&&clock>=returns[p.id])ReturnPlayer(p);
            if(mode==Format.Control&&clock>=tickPoint){
                tickPoint+=1;
                for(int i=0;i<3;i++){
                    int balance=0;
                    foreach(var p in actors)if(p.Alive&&(p.Pos-sites[i]).sqrMagnitude<=9)balance+=p.team==0?1:-1;
                    held[i]=balance==0?-1:balance>0?0:1;
                    if(held[i]>=0)rules.score[held[i]]++;
                }
            }
            rules.remaining=Mathf.Max(0,rules.remaining-dt);
            int blue=rules.score[0],red=rules.score[1];
            if((rules.remaining<=0||Mathf.Max(blue,red)>=rules.goal)&&blue!=red){
                rules.winner=blue>red?0:1;rules.ended=true;
            }
            return;
        }
        if(mode==Format.Demolition){
            foreach(var p in actors){
                int site=planted>=0?planted:p.Pos.x<0?0:2;
                if(!p.Alive||p.team!=(planted<0?0:1)||(IsRemote(p)?!substitutes.Contains(p.id)&&!inputs[p.id].remoteUse:p==hero&&!interact)||(p.Pos-sites[site]).sqrMagnitude>9){
                    capture[p.id]=0;continue;
                }
                capture[p.id]+=dt;
                if(capture[p.id]<2.5f)continue;
                if(planted>=0){rules.Step(0,0,1);return;}
                planted=site;detonate=clock+30;Toast("DISPOSITIVO ARMADO");break;
            }
            if(planted>=0){
                rules.remaining=Mathf.Max(0,detonate-clock);
                if(clock>=detonate||aliveRed==0)rules.Step(0,1,0);
            }else if(rules.remaining<=dt)rules.Step(0,0,1);
            else rules.Step(dt,aliveBlue,aliveRed);
            return;
        }
        rules.Step(dt,aliveBlue,aliveRed);
    }
    void ObjectiveHud(float mid){
        if(mode==Format.Classic)return;
        if(!hero.Alive&&Respawns)Text(new(mid-170,H*.65f,340,36),"RETORNO EM "+Mathf.Max(0,Mathf.CeilToInt(returns[hero.id]-clock))+" s",19,amber);
        if(mode!=Format.Demolition&&mode!=Format.Control)return;
        for(int i=0;i<3;i++){
            if(mode==Format.Demolition&&i==1)continue;
            var color=planted==i?amber:held[i]<0?Color.white:held[i]==0?cyan:new Color(1,.4f,.28f);
            string symbol=mode==Format.Demolition&&i==2?"B":"ABC"[i].ToString();
            Text(new(105+sites[i].x,104,20,22),symbol,14,color);
            var pt=cam.WorldToScreenPoint(sites[i]+Vector3.up*2);
            if(pt.z<=0)continue;
            float x=(pt.x-Screen.safeArea.xMin)/scale,y=(Screen.safeArea.yMax-pt.y)/scale;
            Panel(new(x-34,y,68,25),ink);
            Text(new(x-34,y,68,25),symbol+" "+Mathf.RoundToInt((hero.Pos-sites[i]).magnitude)+" m",14,color);
        }
        if(mode==Format.Demolition){
            string task=planted>=0?"ARMADO  /  RUBRO DESARMA":"AZUL ARMA EM A OU B";
            Text(new(mid-235,104,470,25),task+"    •    SEGURE E",15,amber);
            if(capture[hero.id]>0)Panel(new(mid-96,H*.6f,192*capture[hero.id]/2.5f,7),amber);
        }
    }
}
}
