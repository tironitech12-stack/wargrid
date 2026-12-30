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
    IEnumerator Start(){
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-wargridCheck")<0)yield break;
        var path=Environment.GetEnvironmentVariable("WARGRID_BUILD")??Application.persistentDataPath;
        Directory.CreateDirectory(path);
        Application.runInBackground=true;
        int oldBots=bots,oldLevel=level;
        yield return new WaitForSeconds(2f);
        yield return new WaitForEndOfFrame();
        CaptureCamera(Path.Combine(path,"menu.png"));
        yield return new WaitForSeconds(.3f);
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
        Debug.Log("PASS first to 10");
        Begin(0,1);rules.countdown=0;
        hero.motor.enabled=false;hero.transform.position=new Vector3(0,0,-1);hero.motor.enabled=true;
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