using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace Wargrid {
public partial class Match {
    int webId=-1,previousBots,previousLevel;
    string[] webNames;
    bool webReady,oldBackground;
    bool WebActive=>webId>=0;
    bool WebGuest=>webId>0;
    bool WebHost=>webId==0;
    bool IsRemote(Operator p)=>WebHost?p.id!=0:LanHost&&p.id==1;
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void WebAction(int command);
    [DllImport("__Internal")] static extern int WebReceive(byte[] data,int size);
    [DllImport("__Internal")] static extern void SendWeb(byte[] data,int size);
#else
    static void WebAction(int command){}
    static void SendWeb(byte[] data,int size){}
#endif
    void OpenWeb(){
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLInput.captureAllKeyboardInput=false;
        WebAction(1);
#endif
    }
    void EndWeb(bool lobby){
        if(!WebActive)return;
        webId=-1;webReady=false;stateReady=false;
        Application.runInBackground=oldBackground;
        bots=previousBots;level=previousLevel;menuPage=MenuPage.Modes;
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLInput.captureAllKeyboardInput=!lobby;
#endif
        WebAction(lobby?2:3);
    }
#if UNITY_WEBGL && !UNITY_EDITOR
    readonly byte[] webBuffer=new byte[16384];
    void ConfigureWeb(byte id,string[] names){
        if(playing||names.Length<2||names.Length>32||id>=names.Length)throw new InvalidDataException();
        WebGLInput.captureAllKeyboardInput=true;
        webId=id;webNames=names;
        oldBackground=Application.runInBackground;Application.runInBackground=true;
        previousBots=bots;previousLevel=level;
        webReady=stateReady=ads=interact=false;
        grenadeSerial=0;nextState=0;
        Array.Clear(replicas,0,replicas.Length);
        for(int i=1;i<names.Length;i++)inputs[i]=new RemoteInput{peerYaw=i%2==0?0:180};
        Begin(names.Length-1,1);
        if(WebGuest)foreach(var p in actors)p.motor.enabled=false;
        WebAction(5);
    }
    void ReceiveWeb(int n){
        if(n<1||n>webBuffer.Length)throw new InvalidDataException();
        // Growing a reused MemoryStream would zero the tail of a newly received packet.
        using var r=new BinaryReader(new MemoryStream(webBuffer,0,n,false));
        switch(r.ReadByte()){
            case 10:
                ConfigureWeb(r.ReadByte(),Encoding.UTF8.GetString(webBuffer,2,n-2).Split('\n'));
                break;
            case 11:
                webReady=true;
                Toast("ONLINE  /  "+hero.name+"  /  "+(hero.team==0?"AZUL":"RUBRO"));
                break;
            case 12 when WebHost:
                var p=actors[r.ReadByte()];
                absent.Add(p.id);
                if(p.Alive)Damage(p,p.hp,p);
                break;
            case 13:
            case 14:
                if(WebActive){EndWeb(true);Menu();}
                WebGLInput.captureAllKeyboardInput=webBuffer[0]==14;
                break;
            case 2 when WebHost&&webReady&&!rules.Frozen:
                if(n!=21)throw new InvalidDataException();
                ReadControls(r,inputs[r.ReadByte()]);
                break;
            case 3 when WebGuest&&webReady:
                ReadState(r);
                if(r.BaseStream.Position!=n)throw new InvalidDataException();
                break;
        }
    }
#endif
    void PollWeb(){
#if UNITY_WEBGL && !UNITY_EDITOR
        try{
            for(int i=0;i<256;i++){
                int size=WebReceive(webBuffer,webBuffer.Length);
                if(size==0)break;
                ReceiveWeb(size);
            }
        }catch(Exception ex){
            Debug.LogException(ex);
            if(WebActive){EndWeb(false);Menu();}
            WebAction(4);
            WebGLInput.captureAllKeyboardInput=false;
        }
#endif
    }
}
}
