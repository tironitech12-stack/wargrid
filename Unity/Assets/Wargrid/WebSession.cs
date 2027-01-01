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
    readonly System.Collections.Generic.HashSet<int> substitutes=new();
    bool dedicated,worker;
    bool WebGuest=>WebActive&&!worker&&(dedicated||webId>0);
    bool WebHost=>webId==0&&!WebGuest;
    bool IsRemote(Operator p)=>WebHost?dedicated||p.id!=0:LanHost&&p.id==1;
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void WebAction(int command);
    [DllImport("__Internal")] static extern int WebReceive(byte[] data,int size);
    [DllImport("__Internal")] static extern void SendWeb(byte[] data,int size);
#else
    readonly System.Collections.Concurrent.ConcurrentQueue<byte[]> frames=new();
    readonly System.Collections.Concurrent.ConcurrentQueue<byte[]> snapshots=new();
    volatile bool workerClosed;
    async System.Threading.Tasks.Task Serve(){
        try{
            using var socket=new System.Net.WebSockets.ClientWebSocket();
            var ct=System.Threading.CancellationToken.None;
            await socket.ConnectAsync(new Uri("ws://127.0.0.1:"+Environment.GetEnvironmentVariable("WARGRID_PORT")+"/play"),ct);
            var hello=Encoding.UTF8.GetBytes("{\"type\":\"worker\",\"secret\":\""+Environment.GetEnvironmentVariable("WARGRID_ROOM_KEY")+"\"}");
            await socket.SendAsync(new ArraySegment<byte>(hello),System.Net.WebSockets.WebSocketMessageType.Text,true,ct);
            byte[] bytes=new byte[32768];
            var receive=socket.ReceiveAsync(new ArraySegment<byte>(bytes),ct);
            while(!workerClosed){
                if(receive.IsCompleted){
                    var reply=await receive;
                    if(reply.MessageType!=System.Net.WebSockets.WebSocketMessageType.Binary||!reply.EndOfMessage)break;
                    frames.Enqueue(new ArraySegment<byte>(bytes,0,reply.Count).ToArray());
                    receive=socket.ReceiveAsync(new ArraySegment<byte>(bytes),ct);
                }
                while(snapshots.TryDequeue(out var packet))
                    await socket.SendAsync(new ArraySegment<byte>(packet),System.Net.WebSockets.WebSocketMessageType.Binary,true,ct);
                if(!receive.IsCompleted)await System.Threading.Tasks.Task.Delay(2);
            }
        }catch(Exception ex){Debug.LogException(ex);}
        finally{workerClosed=true;}
    }
    void WebAction(int command){if(worker&&command==5)snapshots.Enqueue(new byte[]{5});}
    void SendWeb(byte[] data,int size){
        if(worker)snapshots.Enqueue(new ArraySegment<byte>(data,0,size).ToArray());
    }
    int WebReceive(byte[] data,int size){
        if(!frames.TryDequeue(out var packet))return 0;
        Array.Copy(packet,data,packet.Length);return packet.Length;
    }
#endif
    void OpenWeb(){
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLInput.captureAllKeyboardInput=false;
        WebAction(1);
#endif
    }
    void EndWeb(bool lobby){
        if(!WebActive)return;
        webId=-1;dedicated=false;webReady=false;stateReady=false;
        Application.runInBackground=oldBackground;
        bots=previousBots;level=previousLevel;menuPage=MenuPage.Modes;
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLInput.captureAllKeyboardInput=!lobby;
#endif
        WebAction(lobby?2:3);
    }
    readonly byte[] webBuffer=new byte[32768];
    void ConfigureWeb(byte id,string[] names){
        substitutes.Clear();dedicated=(id&128)!=0;id&=127;
        if(playing||names.Length<2||names.Length>64||id>=names.Length)throw new InvalidDataException();
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLInput.captureAllKeyboardInput=true;
#endif
        webId=id;webNames=names;
        oldBackground=Application.runInBackground;Application.runInBackground=true;
        previousBots=bots;previousLevel=level;
        webReady=stateReady=ads=interact=false;
        grenadeSerial=0;nextState=0;
        Array.Clear(replicas,0,replicas.Length);
        for(int i=dedicated?0:1;i<names.Length;i++)inputs[i]=new RemoteInput{peerYaw=i%2==0?0:180};
        Begin(names.Length-1,1);
        if(WebGuest)foreach(var p in actors)p.motor.enabled=false;
        WebAction(5);
    }
    void ReceiveWeb(int n){
        if(n<1||n>webBuffer.Length)throw new InvalidDataException();
        // Growing a reused MemoryStream would zero the tail of a newly received packet.
        using var r=new BinaryReader(new MemoryStream(webBuffer,0,n,false));
        switch(r.ReadByte()){
            case 18 when WebActive&&n==2:
                chatting=r.ReadBoolean();
#if UNITY_WEBGL && !UNITY_EDITOR
                WebGLInput.captureAllKeyboardInput=!chatting;
#endif
                Unlock(chatting||paused||shopping||rules.ended);
                break;
            case 17 when !WebActive:
                Array.Clear(looks,0,looks.Length);
                if(n<=65)Array.Copy(webBuffer,1,looks,0,n-1);
                break;
            case 10:
                byte assigned=r.ReadByte();
                networkMode=(Format)r.ReadByte();
                if((int)networkMode>=formats.Length)throw new InvalidDataException();
                ConfigureWeb(assigned,Encoding.UTF8.GetString(webBuffer,3,n-3).Split('\n'));
                break;
            case 11:
                webReady=true;
                Toast("ONLINE  /  "+hero.name+"  /  "+(hero.team==0?"AZUL":"RUBRO"));
                break;
            case 15 when WebHost&&webReady&&n==5:
                ReadOrder(r,r.ReadByte());break;
            case 16 when WebHost:
                int slot=r.ReadByte();
                if(r.ReadBoolean()){
                    if(streets==null){map.OpenRoutes();streets=new Streets(inSP);}
                    substitutes.Add(slot);
                }else{
                    substitutes.Remove(slot);
                    inputs[slot].lastControl=Time.unscaledTime;
                    actors[slot].target=-1;
                }
                break;
            case 12 when WebHost:
                var p=actors[r.ReadByte()];
                substitutes.Remove(p.id);absent.Add(p.id);
                if(p.Alive)Damage(p,p.hp,p);
                break;
            case 13:
            case 14:
                if(WebActive){EndWeb(true);Menu();}
#if UNITY_WEBGL && !UNITY_EDITOR
                WebGLInput.captureAllKeyboardInput=webBuffer[0]==14;
#endif
                break;
            case 2 when WebHost&&webReady&&!rules.Frozen:
                if(n!=25)throw new InvalidDataException();
                ReadControls(r,inputs[r.ReadByte()]);
                break;
            case 3 when WebGuest&&webReady:
                ReadState(r);
                if(r.BaseStream.Position!=n)throw new InvalidDataException();
                break;
        }
    }
    void PollWeb(){
#if !UNITY_WEBGL || UNITY_EDITOR
        if(!worker)return;
        if(workerClosed){Application.Quit();return;}
#endif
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
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.captureAllKeyboardInput=false;
#else
            Application.Quit(1);
#endif
        }
    }
}
}
