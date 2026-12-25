using System;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;

namespace Wargrid {
public partial class Match {
    ISession lobbySession;
    bool lobbyBusy,lobbyHost;
    string lobbyCodeInput="",lobbyMessage="Crie uma sala ou entre com um código.";

    int LobbyPlayers=>lobbySession?.PlayerCount ?? 0;
    string LobbyCode=>lobbySession?.Code ?? "";

    void EnsureNetworkManager(){
        if(NetworkManager.Singleton)return;
        var go=new GameObject("Wargrid Network Manager");
        var transport=go.AddComponent<UnityTransport>();
        var manager=go.AddComponent<NetworkManager>();
        manager.NetworkConfig=new NetworkConfig{
            NetworkTransport=transport,
            EnableSceneManagement=false
        };
    }
    async System.Threading.Tasks.Task SignInForLobby(){
        EnsureNetworkManager();
        await UnityServices.InitializeAsync();
        if(!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }
    async void CreateLobby(){
        if(lobbyBusy||lobbySession!=null)return;
        lobbyBusy=true;lobbyMessage="Criando sala online...";
        try{
            await SignInForLobby();
            var options=new SessionOptions{MaxPlayers=2,IsPrivate=true}.WithRelayNetwork();
            lobbySession=await MultiplayerService.Instance.CreateSessionAsync(options);
            lobbyHost=true;
            lobbyMessage="Sala criada. Compartilhe o código com o segundo jogador.";
        }catch(Exception ex){lobbyMessage="Não foi possível criar a sala: "+ex.Message;Debug.LogException(ex);}
        finally{lobbyBusy=false;}
    }
    async void JoinLobby(){
        if(lobbyBusy||lobbySession!=null)return;
        string code=lobbyCodeInput.Trim().ToUpperInvariant();
        if(code.Length==0){lobbyMessage="Digite o código da sala.";return;}
        lobbyBusy=true;lobbyMessage="Entrando na sala...";
        try{
            await SignInForLobby();
            lobbySession=await MultiplayerService.Instance.JoinSessionByCodeAsync(code);
            lobbyHost=false;
            lobbyMessage="Conectado à sala. Aguarde o anfitrião.";
        }catch(Exception ex){lobbyMessage="Não foi possível entrar: "+ex.Message;Debug.LogException(ex);}
        finally{lobbyBusy=false;}
    }
    async void LeaveLobby(){
        if(lobbyBusy)return;
        if(lobbySession==null){menuPage=MenuPage.Modes;return;}
        lobbyBusy=true;lobbyMessage="Saindo da sala...";
        try{await lobbySession.LeaveAsync();lobbySession=null;lobbyHost=false;menuPage=MenuPage.Modes;}
        catch(Exception ex){lobbyMessage="Não foi possível sair: "+ex.Message;Debug.LogException(ex);}
        finally{lobbyBusy=false;}
    }
}
}
