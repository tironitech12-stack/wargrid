using UnityEngine;
using System;
using System.IO;
using System.Collections;
namespace Wargrid {
public partial class Match {
    // Render explicitly because a hidden Windows player can have a black back buffer.
    void CaptureCamera(string file){
        var previous=RenderTexture.active;
        var target=cam.targetTexture;
        var frame=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
        var pixels=new Texture2D(frame.width,frame.height,TextureFormat.RGB24,false);
        try {
            cam.targetTexture=frame;
            cam.Render();
            RenderTexture.active=frame;
            pixels.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
            File.WriteAllBytes(file,pixels.EncodeToPNG());
        } finally {
            cam.targetTexture=target;
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(frame);
            Destroy(pixels);
        }
    }
    void CheckPaulista(){
        chooseSP=true;choice=Format.Classic;
        Begin(63,1);
        if(actors.Count!=64||aliveBlue!=32||aliveRed!=32)throw new Exception("Roster SP");
        var route=new UnityEngine.AI.NavMeshPath();
        var occupied=new System.Collections.Generic.HashSet<Vector3>();
        foreach(var actor in actors){
            if(!occupied.Add(actor.Pos)||Physics.CheckCapsule(actor.Pos+Vector3.up*.45f,actor.Pos+Vector3.up*1.45f,.37f,Morro.Mask))
                throw new Exception("Spawn SP "+actor.id);
            foreach(var site in sites){
                if(!UnityEngine.AI.NavMesh.CalculatePath(actor.Pos,site,UnityEngine.AI.NavMesh.AllAreas,route)||
                   route.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete)
                    throw new Exception("Route SP "+actor.id+" to "+site);
            }
        }
        foreach(int s in new[]{-1,1})foreach(int k in new[]{-1,1})foreach(int x in new[]{11,28,48,69}){
            float z=x==11?71:14,y=x==11?8:0;
            Vector3 foot=new(k*(x+7.05f),y,s*(z-8.4f)),roof=new(k*(x+4),y+7.2f,s*(z+5.5f));
            if(!UnityEngine.AI.NavMesh.CalculatePath(foot,roof,UnityEngine.AI.NavMesh.AllAreas,route)||
               route.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete)
                throw new Exception("Escada "+foot);
            float distance=0;var corners=route.corners;
            for(int i=1;i<corners.Length;i++)distance+=Vector3.Distance(corners[i],corners[i-1]);
            if(distance>22)throw new Exception("Desvio na escada "+foot+" "+distance);
        }
        foreach(int s in new[]{-1,1}){
            if(!UnityEngine.AI.NavMesh.CalculatePath(new Vector3(-7,15.2f,s*76),new Vector3(7,15.2f,s*76),UnityEngine.AI.NavMesh.AllAreas,route)||
                route.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete)
                throw new Exception("Passarela "+s);
            foreach(var corner in route.corners)if(corner.y<15)throw new Exception("Desvio da passarela "+s);
        }
        foreach(int s in new[]{-1,1})foreach(int k in new[]{-1,1}){
            if(!UnityEngine.AI.NavMesh.CalculatePath(new Vector3(k*32,7.2f,s*19),new Vector3(k*44,7.2f,s*19),UnityEngine.AI.NavMesh.AllAreas,route)||
                route.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete)throw new Exception("Ponte lateral "+k+" "+s);
            foreach(var corner in route.corners)if(corner.y<7)throw new Exception("Desvio lateral "+k+" "+s);
            foreach(int x in new[]{10,29,49}){
                if(!UnityEngine.AI.NavMesh.CalculatePath(new Vector3(k*(x-6),4,s*46),new Vector3(k*(x+6),4,s*46),UnityEngine.AI.NavMesh.AllAreas,route)||
                    route.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete)throw new Exception("Loja "+x);
                foreach(var corner in route.corners)if(Mathf.Abs(corner.z-s*46)>3)throw new Exception("Desvio loja "+x);
            }
        }
        foreach(int s in new[]{-1,1})foreach(int k in new[]{-1,1}){
            if(!UnityEngine.AI.NavMesh.CalculatePath(new Vector3(k*77,0,s*33),new Vector3(k*77,8,s*59),UnityEngine.AI.NavMesh.AllAreas,route)||
                route.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete)throw new Exception("Escadão "+s+" "+k);
            foreach(var corner in route.corners)if(Mathf.Abs(corner.x-k*77)>2)throw new Exception("Desvio escadão "+s+" "+k);
        }
        foreach(int s in new[]{-1,1})foreach(int k in new[]{-1,1}){
            if(!UnityEngine.AI.NavMesh.CalculatePath(new Vector3(k*59,0,s*30),new Vector3(k*59,8,s*62),UnityEngine.AI.NavMesh.AllAreas,route)||
                route.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete)throw new Exception("Travessa "+k+" "+s);
            foreach(var corner in route.corners)if(Mathf.Abs(corner.x-k*59)>5)throw new Exception("Desvio travessa "+s+" "+k);
        }
        Debug.Log("PASS 4 travessas");
        Debug.Log("PASS 16 escadas, 4 escadões, 6 passarelas e 12 lojas");
        if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null){
            var folder=Path.GetDirectoryName(Application.dataPath);
            cam.transform.position=new Vector3(58,6.4f,41);
            cam.transform.LookAt(new Vector3(59,7,53));
            CaptureCamera(Path.Combine(folder,"Travessa.png"));
            cam.transform.position=new Vector3(64,4,21);
            cam.transform.LookAt(new Vector3(71,2,28));
            CaptureCamera(Path.Combine(folder,"Garagem.png"));
            cam.transform.position=new Vector3(-42,64,-88);
            cam.transform.LookAt(new Vector3(25,1,0));
            CaptureCamera(Path.Combine(folder,"Paraisopolis.png"));
            cam.transform.position=new Vector3(40,3,-2);
            cam.transform.LookAt(new Vector3(34,4,13));
            CaptureCamera(Path.Combine(folder,"Escada.png"));
            cam.transform.position=new Vector3(-58,2,-10);
            cam.transform.LookAt(new Vector3(-58,3,0));
            CaptureCamera(Path.Combine(folder,"Pedra.png"));
            cam.transform.position=new Vector3(-2.6f,5.37f,45);
            cam.transform.LookAt(new Vector3(5,6.55f,46));
            CaptureCamera(Path.Combine(folder,"Fachada.png"));
            cam.transform.position=new Vector3(0,3.4f,40);
            cam.transform.LookAt(new Vector3(5,6.5f,46));
            CaptureCamera(Path.Combine(folder,"Lojas.png"));
            cam.transform.position=new Vector3(0,2,32);
            cam.transform.LookAt(new Vector3(0,9,58));
            CaptureCamera(Path.Combine(folder,"Ladeira.png"));
        }
        Damage(actors[63],55,actors[62]);
        if(contributions[63,62]==0)throw new Exception("Damage SP");
        Debug.Log("PASS Paraisopolis 64 actors, 192 routes, damage");
        rules.countdown=0;
    }
    IEnumerator Start(){
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-checkSky")>=0){
            int prev=bots,oldWeather=trainingWeather;
            var folder=Path.GetDirectoryName(Application.dataPath);
            try{
                foreach(bool sp in new[]{false,true}){
                    chooseSP=sp;
                    foreach(int phase in new[]{3,1}){
                        trainingWeather=phase;Begin(0,1);
                        string prefix=(sp?"SP":"Rio")+(phase==3?"Noite":"Dia");
                        cam.fieldOfView=68;
                        cam.transform.position=new Vector3(0,2,-15);
                        cam.transform.LookAt(new Vector3(0,10,27));
                        if(phase==3){
                            RefreshLamps(cam.transform.position);
                            if(streetLights.Count<10||!streetLights[0].enabled)throw new Exception("Postes ausentes");
                        }else if(streetLights.Count!=0)throw new Exception("Luzes diurnas");
                        CaptureCamera(Path.Combine(folder,prefix+".png"));
                        cam.transform.position=new Vector3(38,1.9f,-12);
                        cam.transform.LookAt(new Vector3(39,5,21));
                        if(phase==3)RefreshLamps(cam.transform.position);
                        CaptureCamera(Path.Combine(folder,prefix+"Rua.png"));
                        Debug.Log("PASS "+prefix+" lights="+streetLights.Count);
                    }
                }
                Application.Quit(0);
            }catch(Exception e){Debug.LogException(e);Application.Quit(1);}
            finally{trainingWeather=oldWeather;PlayerPrefs.SetInt("bots",prev);}
            yield break;
        }
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-checkParaisopolis")>=0){
            Application.runInBackground=true;
            int previousBots=bots,previousLevel=level;
            try{
                CheckPaulista();
            }catch(Exception e){Debug.LogException(e);Application.Quit(1);yield break;}
            finally{PlayerPrefs.SetInt("bots",previousBots);PlayerPrefs.SetInt("level",previousLevel);}
            for(int frame=0;frame<8;frame++)yield return null;
            if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null){
                yield return new WaitForEndOfFrame();
                var saved=new Pose(cam.transform.position,cam.transform.rotation);
                float oldFov=cam.fieldOfView;
                cam.fieldOfView=66;
                for(int end=-1;end<=1;end+=2){
                    var baseSpawn=Morro.PaulistaSpawn(end>0?1:0,0);
                    cam.transform.SetPositionAndRotation(baseSpawn+new Vector3(-end*.68f,2.08f,end*3.4f),Quaternion.Euler(4,end>0?180:0,0));
                    CaptureCamera(Path.Combine(Path.GetDirectoryName(Application.dataPath),end>0?"BaseRubro.png":"BaseAzul.png"));
                }
                cam.transform.SetPositionAndRotation(saved.position,saved.rotation);cam.fieldOfView=oldFov;
            }
            float start=Time.realtimeSinceStartup;
            bool sampled=false;
            int frames=0;
            while(Time.realtimeSinceStartup-start<45||frames<60){
                frames++;yield return null;
                if(!sampled&&clock>17){
                    sampled=true;
                    int north=0,south=0;
                    foreach(var p in actors)if(Mathf.Abs(p.Pos.z)<34){if(p.team==0)north++;else south++;}
                    Debug.Log($"SP vale aos 17s: azul {north}, rubro {south}");
                }
            }
            int shots=0,kills=0;
            foreach(var p in actors){shots+=p.shots;kills+=p.kills;}
            Debug.Log($"SP combate: {shots} disparos, {kills} eliminações");
            int moved=0;
            foreach(var bot in actors)if(Mathf.Abs(bot.Pos.z)<85)moved++;
            Debug.Log($"SP benchmark {frames/(Time.realtimeSinceStartup-start):F1} FPS {Screen.width}x{Screen.height}, {moved} fora das bases, tempo de jogo {clock:F1}");
            Menu();
            Application.Quit(inSP||map!=rio?1:0);
            yield break;
        }
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-wargridCheck")<0)yield break;
        var path=Environment.GetEnvironmentVariable("WARGRID_BUILD")??Application.persistentDataPath;
        Directory.CreateDirectory(path);
        Application.runInBackground=true;
        int oldBots=bots,oldLevel=level;
        yield return new WaitForSeconds(2f);
        yield return new WaitForEndOfFrame();
        CaptureCamera(Path.Combine(path,"menu.png"));
        OpenCareer();yield return new WaitForSeconds(.6f);yield return new WaitForEndOfFrame();
        if(!portrait||!portrait.IsCreated()||!modelView||Experience(5,true,true)!=300)throw new Exception("career preview");
        var previousFrame=RenderTexture.active;
        var portraitPixels=new Texture2D(portrait.width,portrait.height,TextureFormat.RGB24,false);
        try{
            RenderTexture.active=portrait;
            portraitPixels.ReadPixels(new Rect(0,0,portrait.width,portrait.height),0,0,false);
            File.WriteAllBytes(Path.Combine(path,"career.png"),portraitPixels.EncodeToPNG());
        }finally{RenderTexture.active=previousFrame;Destroy(portraitPixels);}
        yield return new WaitForSeconds(.3f);
        CloseCareer();Debug.Log("PASS career preview and XP");
        yield return new WaitForSeconds(.3f);
        Begin(3,1);
        if(hero.cash!=800||hero.primary||hero.slot!=1)throw new Exception("starter kit");
        Buy(hero,10);
        if(hero.cash!=800||hero.primary)throw new Exception("purchase without funds");
        Buy(hero,Gear);Buy(hero,Gear);
        if(hero.cash!=150||hero.vest!=100)throw new Exception("duplicate vest");
        rules.countdown=0;
        var victim=actors[1];victim.cash=3400;Buy(victim,10);
        Damage(victim,55,actors[2]);Damage(victim,140,hero);
        if(hero.cash!=450||actors[2].assists!=1||victim.deaths!=1)throw new Exception("kill bonus");
        hero.motor.enabled=false;hero.transform.position=victim.Pos+Vector3.right*.8f;
        Buy(hero,Pickup);
        if(!hero.primary||drops.Count!=0)throw new Exception("pickup");
        Debug.Log("PASS market, armor, assist, pickup");
        Begin(31,2);
        yield return new WaitForSeconds(.5f);
        if(!rules.Frozen||clock!=0)throw new Exception("countdown");
        yield return new WaitUntil(()=>!rules.Frozen);
        if(actors.Count!=32)throw new Exception("Roster");
        yield return new WaitForSeconds(1);
        if(aliveBlue!=16||aliveRed!=16)throw new Exception("team balance");
        int moving=0;
        for(int i=1;i<actors.Count;i++)if(Vector3.Distance(actors[i].Pos,Morro.Spawn(actors[i].team,i/2))>1) moving++;
        if(moving<20)throw new Exception("bot movement "+moving);
        Debug.Log("PASS 16x16 "+aliveBlue+"/"+aliveRed+" moving="+moving);
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-wargridPerf")>=0){
            var timings=new float[180];
            for(int i=0;i<timings.Length;i++){
                yield return null;
                timings[i]=Time.unscaledDeltaTime*1000;
            }
            Array.Sort(timings);
            float sum=0;
            foreach(float ms in timings)sum+=ms;
            Debug.Log($"PERF {Screen.width}x{Screen.height} {actors.Count} actors alive={aliveBlue+aliveRed} frames={timings.Length} fps={180000f/sum:F1} median={timings[90]:F2}ms p95={timings[170]:F2}ms");
        }
        CaptureCamera(Path.Combine(path,"squad.png"));
        yield return new WaitForSeconds(.25f);
        Begin(0,1);
        yield return new WaitUntil(()=>!rules.Frozen);
        hero.motor.enabled=false;hero.transform.position=new Vector3(0,.1f,-18);hero.motor.enabled=true;
        yield return new WaitForSeconds(.3f);
        CaptureCamera(Path.Combine(path,"campo.png"));
        yield return null;
        for(int i=0;i<4;i++){
            selected=i;nextThrow=0;Throw();
            if(effects.Count==0)throw new Exception("throw");
            var g=effects[effects.Count-1];g.p=new Vector3(i*3,.3f,-5);g.fuse=0;
            yield return new WaitForSeconds(.16f);
            if(g.wisps==null)throw new Exception("burst");
            if(i==0){
                yield return new WaitForSeconds(1);
                if(!Smoky(hero.Eye,Vector3.zero))throw new Exception("smoke");
                CaptureCamera(Path.Combine(path,"smoke.png"));
            }
        }
        Debug.Log("PASS grenades");
        Begin(3,1);
        rules.countdown=0;
        Damage(hero,Operator.MaxHealth,actors[1]);
        yield return null;
        if(rules.ended||watched!=actors[2])throw new Exception("spectator");
        CaptureCamera(Path.Combine(path,"spectator.png"));
        Damage(actors[1],Operator.MaxHealth,actors[2]);
        Damage(actors[3],Operator.MaxHealth,actors[2]);
        yield return null;
        if(!rules.Frozen||rules.score[hero.team]!=1||rules.ended||rules.winner!=hero.team)throw new Exception("elimination");
        Debug.Log("PASS spectator + elimination");
        yield return new WaitUntil(()=>rules.number==2);
        if(!hero.Alive||!rules.Frozen||rules.score[hero.team]!=1)throw new Exception("respawn");
        for(int n=2;n<=10;n++){
            rules.countdown=0;
            foreach(var q in actors)if(q.team!=hero.team)Damage(q,Operator.MaxHealth,hero);
            yield return null;
            if(rules.score[hero.team]!=n||rules.ended!=(n==10))throw new Exception("score "+n);
            if(!rules.ended){rules.intermission=.001f;yield return null;}
        }
        if(Side(hero.team)==hero.team)throw new Exception("side switch");
        Debug.Log("PASS first to 10");
        choice=Format.Short;Begin(7,1);
        rules.countdown=0;clock=1;
        var partner=actors[2];var attacker=actors[1];
        partner.motor.enabled=false;partner.transform.position=hero.Pos+Vector3.right*1.35f;partner.motor.enabled=true;
        Damage(partner,Operator.MaxHealth,attacker);
        if(!downBy[partner.id]||attacker.kills!=0)throw new Exception("downed");
        interact=true;TickSupport(1);interact=false;TickSupport(.2f);
        if(rescueTime[partner.id]!=0)throw new Exception("interrupted revive");
        interact=true;TickSupport(2.5f);interact=false;
        if(partner.hp!=55||downBy[partner.id])throw new Exception("revive");
        clock+=1;Damage(partner,Operator.MaxHealth,attacker);
        if(attacker.kills!=1||partner.Alive||downBy[partner.id])throw new Exception("second knock");
        hero.motor.enabled=false;hero.transform.position=new Vector3(0,0,-8);hero.motor.enabled=true;
        yaw=0;Physics.SyncTransforms();DeployPanel();Physics.SyncTransforms();
        if(!barricade||!Physics.Linecast(hero.Pos+Vector3.up,hero.Pos+Vector3.up+Vector3.forward*4,Morro.Mask))throw new Exception("cover");
        clock+=11;TickSupport(.1f);
        if(barricade)throw new Exception("cover expiration");
        Debug.Log("PASS revive and temporary cover");
        Begin(7,1);
        for(int n=1;n<=4;n++){
            if(rules.goal!=4||rules.remaining!=75||ChangedEnds!=(n==4)||actors.Count!=8)throw new Exception("casual setup "+n);
            rules.countdown=0;rules.Step(75,4,3);
            if(n==1){
                var losing=actors.Find(a=>a.team==1);
                losing.cash=0;FinishRound();
                if(losing.cash!=1800)throw new Exception("casual loss bonus");
            }
            if(rules.ended!=(n==4))throw new Exception("casual score "+n);
            if(n<4){rules.Next();InitFormat();}
        }
        choice=Format.Classic;
        Debug.Log("PASS casual 4x4 75s");
        editingHud=true;
        for(int layout=2;layout<=4;layout++){
            SetHudPreset(layout);
            for(int hand=0;hand<2;hand++){
                leftHanded=hand==1;
                for(int i=0;i<actions.Length;i++)if(i!=11&&HudConflict(i))
                    throw new Exception($"HUD overlap {layout}/{hand}: {actions[i]}");
            }
        }
        editingHud=false;LoadPreferences();
        Debug.Log("PASS HUD 2/3/4 both hands");
        Begin(0,1);rules.countdown=0;
        hero.motor.enabled=false;hero.transform.position=new Vector3(0,0,-1);hero.motor.enabled=true;
        // The fixture places either team south of the ball, facing north.
        yaw=0;hero.angle=0;hero.transform.rotation=Quaternion.identity;
        interact=true;UpdateBall(.05f);interact=false;
        if(ballVelocity.z<10)throw new Exception("kick");
        for(int side=-1;side<=1;side+=2){
            ball.transform.position=new Vector3(0,1,27.5f*side);
            ballVelocity=Vector3.forward*(30*side);UpdateBall(.06f);
            if(ballVelocity.z*side>=0||Mathf.Abs(ball.transform.position.z)>28.6f)throw new Exception("net");
        }
        Fire(hero,(ball.transform.position-hero.Eye).normalized,0);
        if(ball.activeSelf)throw new Exception("pop");
        Debug.Log("PASS kick nets pop");
        hero.guns[0]=new Magazine(WeaponCatalog.Groups[(int)WeaponGroup.Shotguns][0]);hero.slot=0;
        var shotgun=hero.Gun;
        if(shotgun.DamageAt(HitRegion.Chest,4)*shotgun.Spec.Pellets<Operator.MaxHealth||
           shotgun.DamageAt(HitRegion.Chest,30)*shotgun.Spec.Pellets>50)throw new Exception("falloff");
        hero.transform.position=new Vector3(0,0,23);
        ball.transform.position=new Vector3(1.1f,.2f,25);ball.SetActive(true);
        ballVelocity=Vector3.zero;
        ApplyAimCamera(false,Quaternion.identity,.1f);
        Fire(hero,Vector3.forward,shotgun.spread);
        if(marks.Count!=shotgun.Spec.Pellets)throw new Exception("pellets "+marks.Count);
        Debug.Log("PASS shotgun impacts "+marks.Count);
        yield return new WaitForEndOfFrame();
        CaptureCamera(Path.Combine(path,"goal.png"));
        PlayerPrefs.SetInt("bots",oldBots);PlayerPrefs.SetInt("level",oldLevel);
        Debug.Log("PASS WARGRID RUNTIME");Application.Quit();
    }
}
}