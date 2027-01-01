using UnityEngine;
namespace Wargrid {
public partial class Match {
    enum Format { Classic,Short,Duel,Deathmatch,Control,Football,Demolition }
    Format mode,choice,networkMode;
    bool savedResult;
    string RecordKey=>"record."+(WebActive?"web":LanActive?"lan":mode.ToString());
    void SaveResult(){
        savedResult=true;
        var key=RecordKey;
        bool win=rules.winner==hero.team;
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
