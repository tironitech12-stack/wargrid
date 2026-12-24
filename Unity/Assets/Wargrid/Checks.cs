using UnityEngine;
using System;
using System.IO;
using System.Collections;
namespace Wargrid {
public partial class Match {
    IEnumerator Start(){
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-wargridCheck")<0)yield break;
        var path=Environment.GetEnvironmentVariable("WARGRID_BUILD")??Application.persistentDataPath;
        Directory.CreateDirectory(path);
        Application.runInBackground=true;
        int oldBots=bots,oldLevel=level;
        yield return new WaitForSeconds(2f);
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(path,"menu.png"));
        yield return new WaitForSeconds(.3f);
        Begin(31,2);
        if(actors.Count!=32)throw new Exception("Roster");
        yield return new WaitForSeconds(1);
        if(aliveBlue!=16||aliveRed!=16)throw new Exception("team balance");
        int moving=0;
        for(int i=1;i<actors.Count;i++)if(Vector3.Distance(actors[i].Pos,Morro.Spawn(i%2,i/2))>1) moving++;
        if(moving<20)throw new Exception("bot movement "+moving);
        Debug.Log("PASS 16x16 "+aliveBlue+"/"+aliveRed+" moving="+moving);
        ScreenCapture.CaptureScreenshot(Path.Combine(path,"squad.png"));
        yield return new WaitForSeconds(.25f);
        Begin(0,1);
        hero.motor.enabled=false;hero.transform.position=new Vector3(0,.1f,-18);hero.motor.enabled=true;
        yield return new WaitForSeconds(.3f);
        ScreenCapture.CaptureScreenshot(Path.Combine(path,"campo.png"));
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
                ScreenCapture.CaptureScreenshot(Path.Combine(path,"smoke.png"));
            }
        }
        Debug.Log("PASS grenades");
        PlayerPrefs.SetInt("bots",oldBots);PlayerPrefs.SetInt("level",oldLevel);
        Debug.Log("PASS WARGRID RUNTIME");Application.Quit();
    }
}
}