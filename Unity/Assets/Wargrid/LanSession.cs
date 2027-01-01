using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Wargrid {
public partial class Match {
    const ushort LanPort=47777,BeaconPort=47778,Protocol=114;
    const string Beacon="WARGRID-LAN-114";
    enum LanRole { None,Host,Guest }
    LanRole lanRole;
    bool LanHost=>lanRole==LanRole.Host;
    bool LanGuest=>lanRole==LanRole.Guest;
    bool LanActive=>lanRole!=LanRole.None;
    NetworkManager net;
    UdpClient discovery;
    readonly Dictionary<string,float> rooms=new();
    readonly List<string> staleRooms=new();
    readonly byte[] beacon=System.Text.Encoding.ASCII.GetBytes(Beacon);
    string lanAddress="",lanStatus="",localIPs="";
    int lanBots,lanLevel=1,savedBots,savedLevel;
    bool connected,lost,beginPending,wasBackground;
    bool wantsReplay,peerWantsReplay;

    void RequestReplay(){
        if(!LanActive||!connected||lost||!playing||!rules.ended||wantsReplay)return;
        wantsReplay=true;
        Packet(6);SendLan();
    }
    ulong otherId;
    float deadline,advertiseAt;
    static bool LocalIP(IPAddress ip){
        if(ip.AddressFamily!=AddressFamily.InterNetwork)return false;
        var a=ip.GetAddressBytes();
        return a[0]==10||a[0]==127||a[0]==192&&a[1]==168||a[0]==172&&a[1]>=16&&a[1]<=31||a[0]==169&&a[1]==254;
    }
    void StopDiscovery(){
        discovery?.Close();discovery=null;rooms.Clear();
    }
    void BrowseLan(){
        StopDiscovery();
        lanStatus="Escolha uma sala ou digite o IPv4 do anfitrião.";
        try{
            discovery=new UdpClient(AddressFamily.InterNetwork);
            discovery.Client.SetSocketOption(SocketOptionLevel.Socket,SocketOptionName.ReuseAddress,true);
            discovery.Client.Bind(new IPEndPoint(IPAddress.Any,BeaconPort));
        }catch(SocketException){StopDiscovery();lanStatus="Busca indisponível. Use o IP do anfitrião.";}
    }
    void DrawLan(){
        DrawMenuBackdrop();
        Panel(new(0,0,W,H),new Color(.015f,.025f,.035f,.76f));
        Panel(new(0,0,W,78),ink);
        Text(new(52,0,760,78),"WARGRID  ///  REDE LOCAL",30,Color.white,true);
        if(Button(new(W-200,20,160,40),LanActive?"CANCELAR":"VOLTAR",false,16)){
            CloseLan();menuPage=MenuPage.Modes;return;
        }
        float y=Mathf.Max(85,(H-440)*.5f);
        Panel(new(72,y,550,420),ink);Panel(new(648,y,560,420),ink);
        Panel(new(72,y,550,4),amber);Panel(new(648,y,560,4),cyan);
        Text(new(98,y+18,490,42),"CRIAR PARTIDA",25,amber,true);
        Text(new(675,y+18,510,42),"ENTRAR NA PARTIDA",25,cyan,true);
        if(!LanActive){
            Text(new(98,y+72,490,38),"2 jogadores em equipes opostas + bots opcionais",18,Color.white,true);
            Text(new(98,y+126,200,42),"BOTS NO TOTAL",16,cyan,true);
            if(Button(new(298,y+120,58,48),"−",false,25))lanBots=Math.Max(0,lanBots-2);
            Text(new(360,y+120,94,48),lanBots.ToString(),24,Color.white);
            if(Button(new(460,y+120,58,48),"+",false,25))lanBots=Math.Min(networkMode==Format.Duel?2:30,lanBots+2);
            for(int i=0;i<3;i++)if(Button(new(98+i*167,y+195,158,48),Difficulty[i],lanLevel==i,16))lanLevel=i;
            if(Button(new(98,y+262,495,46),"MODO   /   "+formats[(int)networkMode]+"   »",false,17)){
                networkMode=(Format)(((int)networkMode+1)%formats.Length);
                if(networkMode==Format.Duel)lanBots=Math.Min(2,lanBots);
            }
            if(Button(new(98,y+330,495,60),"CRIAR SALA LAN",true,22)){OpenLan(true);return;}
            Text(new(675,y+68,480,35),"IP DO ANFITRIÃO",16,Color.white,true);
            var style=new GUIStyle(GUI.skin.textField){fontSize=22,alignment=TextAnchor.MiddleLeft};
            lanAddress=GUI.TextField(new Rect(675,y+108,295,48),lanAddress,15,style);
            if(Button(new(980,y+108,199,48),"ENTRAR",true,18)){OpenLan(false);return;}
            Text(new(675,y+180,490,35),rooms.Count==0?"PROCURANDO SALAS NA REDE…":"SALAS ENCONTRADAS",16,cyan,true);
            int row=0;
            foreach(var ip in rooms.Keys){
                if(Button(new(675,y+220+row*55,504,48),ip+"     •     ENTRAR",false,18)){
                    lanAddress=ip;OpenLan(false);return;
                }
                if(++row==3)break;
            }
        }else{
            Text(new(98,y+108,490,110),LanHost?"SALA ABERTA\n"+localIPs:"CONECTANDO A\n"+lanAddress,21,Color.white,true);
            Text(new(675,y+105,500,140),LanHost?"No outro computador, abra Rede local\ne selecione esta sala.":"Aguardando o anfitrião iniciar a partida…",19,Color.white,true);
        }
        Text(new(72,y+425,W-144,44),lanStatus,17,Color.white,true);
    }
    void OpenLan(bool host){
        if(LanActive)return;
        if(!host&&(!IPAddress.TryParse(lanAddress.Trim(),out var ip)||!LocalIP(ip))){
            lanStatus="Use um endereço IPv4 da rede local.";return;
        }
        EnsureNetworkManager();
        var manager=NetworkManager.Singleton;
        if(manager.IsListening||manager.ShutdownInProgress||lobbySession!=null||lobbyBusy){
            lanStatus="Aguarde o encerramento da outra sala.";return;
        }
        StopDiscovery();
        net=manager;lanRole=host?LanRole.Host:LanRole.Guest;
        savedBots=bots;savedLevel=level;
        wasBackground=Application.runInBackground;Application.runInBackground=true;
        connected=lost=beginPending=false;
        deadline=Time.realtimeSinceStartup+15;
        try{
            var transport=net.GetComponent<UnityTransport>();
            transport.SetConnectionData(host?"127.0.0.1":lanAddress.Trim(),LanPort,host?"0.0.0.0":null);
            net.NetworkConfig.ProtocolVersion=Protocol;
            net.NetworkConfig.ConnectionApproval=true;
            net.ConnectionApprovalCallback=ApproveLan;
            net.OnClientConnectedCallback+=LanConnected;
            net.OnClientDisconnectCallback+=LanDisconnected;
            if(!(host?net.StartHost():net.StartClient()))throw new InvalidOperationException();
            net.CustomMessagingManager.OnUnnamedMessage+=LanMessage;
            lanStatus=host?"Aguardando o segundo jogador…":"Conectando…";
        }catch(Exception ex){
            Debug.LogWarning(ex.Message);
            LanExit("Falha na conexão. Confira a rede e a porta UDP 47777.");return;
        }
        if(!host)return;
        localIPs="";
        try{
            foreach(var a in Dns.GetHostAddresses(Dns.GetHostName()))
                if(LocalIP(a)&&!IPAddress.IsLoopback(a))localIPs+=a+"  ";
            discovery=new UdpClient(AddressFamily.InterNetwork){EnableBroadcast=true};
            advertiseAt=0;
        }catch(SocketException){lanStatus="Sala aberta. Entre por IP.";}
    }
    void ApproveLan(NetworkManager.ConnectionApprovalRequest request,NetworkManager.ConnectionApprovalResponse response){
        response.CreatePlayerObject=false;
        response.Approved=request.ClientNetworkId==NetworkManager.ServerClientId||(!playing&&!connected&&net.ConnectedClientsIds.Count<2);
        response.Pending=false;
    }
    void LanConnected(ulong id){
        if(LanHost&&id==NetworkManager.ServerClientId)return;
        if(LanHost&&connected){net.DisconnectClient(id);return;}
        otherId=LanHost?id:NetworkManager.ServerClientId;
        connected=true;beginPending=LanHost;
        deadline=Time.realtimeSinceStartup+45;
        StopDiscovery();
    }
    void LanDisconnected(ulong id){
        if(LanGuest||LanHost&&connected&&id==otherId)lost=true;
    }
    void CloseLan(){
        StopDiscovery();
        if(!LanActive)return;
        lanRole=LanRole.None;connected=lost=beginPending=false;
        Application.runInBackground=wasBackground;
        bots=savedBots;level=savedLevel;
        if(net){
            net.OnClientConnectedCallback-=LanConnected;
            net.OnClientDisconnectCallback-=LanDisconnected;
            if(net.CustomMessagingManager!=null)net.CustomMessagingManager.OnUnnamedMessage-=LanMessage;
            net.Shutdown();
            net.ConnectionApprovalCallback=null;
            net.NetworkConfig.ConnectionApproval=false;
            net.NetworkConfig.ProtocolVersion=0;
        }
        net=null;
    }
    void LanExit(string reason){
        Menu();menuPage=MenuPage.Lan;BrowseLan();lanStatus=reason;
    }
    void PollLan(){
        if(lanRound>0&&!LanActive){LanExit("Sala encerrada. Crie ou escolha outra sala.");return;}
        float now=Time.realtimeSinceStartup;
        if(LanActive&&(lost||!net||!net.IsListening||(LanGuest&&!playing||LanHost&&playing&&!peerReady)&&now>deadline)){
            if(playing&&rules.ended){LanExit("O outro jogador saiu. Crie ou escolha outra sala.");return;}
            LanExit("Conexão encerrada. Confira o IP e a versão do jogo.");return;
        }
        if(beginPending||LanHost&&playing&&rules.ended&&wantsReplay&&peerWantsReplay){
            beginPending=false;
            if(networkMode==Format.Duel)lanBots=Math.Min(2,lanBots);
            StartLanRound(lanBots,lanLevel);
            var msg=Packet(1);msg.Write((byte)lanBots);msg.Write((byte)lanLevel);msg.Write((byte)networkMode);SendLan();
        }
        if(discovery==null)return;
        try{
            if(LanHost){
                if(now>=advertiseAt){
                    advertiseAt=now+1;
                    discovery.Send(beacon,beacon.Length,new IPEndPoint(IPAddress.Broadcast,BeaconPort));
                }
                return;
            }
            for(int n=0;n<8&&discovery.Available>0;n++){
                var from=new IPEndPoint(IPAddress.Any,0);
                var data=discovery.Receive(ref from);
                if(data.Length==beacon.Length&&LocalIP(from.Address)&&System.Text.Encoding.ASCII.GetString(data)==Beacon)
                    rooms[from.Address.ToString()]=now;
            }
            staleRooms.Clear();
            foreach(var room in rooms)if(now-room.Value>3.5f)staleRooms.Add(room.Key);
            foreach(var ip in staleRooms)rooms.Remove(ip);
        }catch(SocketException){StopDiscovery();lanStatus="Busca indisponível. Use o IP do anfitrião.";}
    }
}
}

