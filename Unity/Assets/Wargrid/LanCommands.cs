using System;
using System.IO;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Wargrid {
public partial class Match {
    // One ordered channel: start, controls, world state and point effects.
    readonly MemoryStream outgoing=new(8192);
    BinaryWriter writer;
    readonly byte[] incoming=new byte[8192];
    BinaryReader reader;
    float nextState;
    bool peerReady;
    int grenadeSerial;
    sealed class RemoteInput {
        public float observedTime,lastControl,peerYaw,peerPitch=4,peerRecoil,peerThrowAt=-1,peerCooldown;
        public int[] peerStock={2,1,2,1};
        public Operator peerMotorOwner;
        public Vector3 peerVelocity,attacker;
        public Vector2 peerStick,peerAxis;
        public bool peerPending,remoteUse,headshot;
        public int peerType,peerSelected,damage,leanInput;
        public Keys keys;
        public bool Held(Keys key)=>(keys&key)!=0;
    }
    readonly RemoteInput[] inputs=new RemoteInput[64];
    [Flags] enum Keys:ushort {Run=1,Low=2,Aim=4,Fire=8,Use=16,Jump=32,Shot=64,Swap=128,Reload=256,Drop=512,Throw=1024,Heal=2048,Left=4096,Scope=8192,Slot=49152}
    const Keys Edges=Keys.Jump|Keys.Shot|Keys.Swap|Keys.Reload|Keys.Drop|Keys.Throw|Keys.Heal|Keys.Slot;
    void StartLanRound(int count,int difficulty){
        wantsReplay=peerWantsReplay=false;
        deadline=Time.realtimeSinceStartup+45;
        peerReady=stateReady=false;
        inputs[1]=new RemoteInput{peerYaw=180};
        nextState=0;grenadeSerial=0;interact=ads=false;
        Array.Clear(replicas,0,replicas.Length);
        lanRound++;
        Begin(count+1,difficulty);
        if(LanGuest){
            foreach(var p in actors)p.motor.enabled=false;
            Packet(5);SendLan();
        }
        Toast($"LAN  /  RODADA {lanRound}  /  {(LanHost?"AZUL":"RUBRO")}");
    }
    BinaryWriter Packet(byte kind){
        outgoing.Position=0;
        writer??=new BinaryWriter(outgoing);
        writer.Write(kind);return writer;
    }
    void SendLan(){
        if(WebActive){SendWeb(outgoing.GetBuffer(),(int)outgoing.Position);return;}
        if(!connected||!net||!net.IsListening)return;
        int length=(int)outgoing.Position;
        using var buffer=new FastBufferWriter(length,Allocator.Temp);
        buffer.WriteBytesSafe(outgoing.GetBuffer(),length);
        net.CustomMessagingManager.SendUnnamedMessage(otherId,buffer,NetworkDelivery.ReliableFragmentedSequenced);
    }
    static void Put(BinaryWriter w,Vector3 v){w.Write(v.x);w.Write(v.y);w.Write(v.z);}
    static float Number(BinaryReader r){
        float f=r.ReadSingle();
        if(float.IsNaN(f)||float.IsInfinity(f)||Mathf.Abs(f)>100000)throw new InvalidDataException();
        return f;
    }
    static Vector3 Get(BinaryReader r)=>new(Number(r),Number(r),Number(r));
    void LanMessage(ulong sender,FastBufferReader buffer){
        if(!LanActive||lost||!connected||sender!=otherId)return;
        int n=buffer.Length-buffer.Position;
        if(n<1||n>incoming.Length){lost=true;return;}
        try{
            var data=incoming;
            reader??=new BinaryReader(new MemoryStream(incoming));
            reader.BaseStream.Position=0;reader.BaseStream.SetLength(n);
            buffer.ReadBytesSafe(ref data,n);
            byte kind=reader.ReadByte();
            // The final snapshot, both votes and the restart use the same ordered channel.
            if(kind==19&&playing&&n>1&&n<=481){
                string message=System.Text.Encoding.UTF8.GetString(reader.ReadBytes(n-1)).Replace("\n"," ").Replace("\r"," ").Replace("<","‹");
                if(message.Length<=120&&Time.unscaledTime>=receiveAgain){
                    receiveAgain=Time.unscaledTime+.5f;lanLine=(LanHost?"Convidado":"Anfitrião")+"   "+message;lanUntil=Time.unscaledTime+6;
                }
                return;
            }
            if(kind==6&&n==1){
                if(playing&&rules.ended)peerWantsReplay=true;
                return;
            }
            if(LanHost){
                if(kind==15&&n==4&&playing){ReadOrder(reader,1);return;}
                if(kind==5&&n==1&&playing){peerReady=true;return;}
                if(kind!=2||n!=20||!playing||rules.Frozen)return;
                ReadControls(reader,inputs[1]);
            }else if(kind==1&&(!playing||rules.ended&&wantsReplay&&peerWantsReplay)){
                int count=reader.ReadByte(),difficulty=reader.ReadByte();
                networkMode=(Format)reader.ReadByte();
                if((int)networkMode>=formats.Length||networkMode==Format.Duel&&count>2||count>30||difficulty>2||count%2!=0)throw new InvalidDataException();
                StartLanRound(count,difficulty);
            }else if(kind==3&&playing)ReadState(reader);
            else throw new InvalidDataException();
            if(reader.BaseStream.Position!=n)lost=true;
        }catch(Exception ex)when(ex is IOException||ex is InvalidDataException||ex is ArgumentException){lost=true;}
    }
    void SendControls(Vector2 axis,bool run,bool low,bool jump,bool fire,bool pressed,bool swap,bool reload,bool drop,bool launch,bool heal,bool scoped=false,int leanInput=0){
        Keys k=(run?Keys.Run:0)|(low?Keys.Low:0)|(jump?Keys.Jump:0)|(fire?Keys.Fire:0)|(pressed?Keys.Shot:0)|
            (swap?Keys.Swap:0)|(reload?Keys.Reload:0)|(drop?Keys.Drop:0)|(launch?Keys.Throw:0)|(heal?Keys.Heal:0)|
            (ads?Keys.Aim:0)|(interact?Keys.Use:0)|(shoulder<0?Keys.Left:0)|(scoped?Keys.Scope:0);
        if(swap&&requestedSlot>=0)k|=(Keys)((requestedSlot+1)<<14);
        if(paused){axis=Vector2.zero;k=0;}
        stick=Vector2.ClampMagnitude(axis,1);
        var w=Packet(2);
        w.Write(axis.x);w.Write(axis.y);w.Write(Mathf.Repeat(yaw,360));w.Write(pitch);w.Write((ushort)k);w.Write((byte)(selected|(paused?0:leanInput<0?4:leanInput>0?8:0)));
        if(WebActive)w.Write(clock);
        SendLan();
    }
    void ReadControls(BinaryReader reader,RemoteInput input){
        input.peerAxis=Vector2.ClampMagnitude(new Vector2(Number(reader),Number(reader)),1);
        input.peerYaw=Mathf.Repeat(Number(reader),360);
        input.peerPitch=Mathf.Clamp(Number(reader),-68,68);
        var incomingKeys=(Keys)reader.ReadUInt16();
        if((incomingKeys&Keys.Swap)!=0)input.keys&=~Keys.Slot;
        if((incomingKeys&Keys.Swap)==0)incomingKeys&=~Keys.Slot;
        input.keys=(input.keys&Edges)|incomingKeys;
        int control=reader.ReadByte();
        if(control>=12)throw new InvalidDataException();
        input.peerSelected=control&3;
        input.leanInput=control>=8?1:control>=4?-1:0;
        input.observedTime=WebActive?Number(reader):clock;
        input.lastControl=Time.unscaledTime;
    }
    void RemoteFrame(Operator p,float dt){
        var input=inputs[p.id];
        if(Time.unscaledTime-input.lastControl>.45f){input.keys=0;input.leanInput=0;input.peerAxis=Vector2.zero;}
        var visual=operatorVisuals[p.id];
        var rotation=Quaternion.Euler(0,input.peerYaw,0);
        bool aim=input.Held(Keys.Aim)&&!p.Gun.IsMelee;
        input.peerRecoil=Mathf.MoveTowards(input.peerRecoil,0,dt*(aim?8.3f:7.4f));
        int fall=MoveControlled(p,ref input.peerVelocity,ref input.peerMotorOwner,ref input.peerStick,input.peerYaw,input.peerAxis,
            input.Held(Keys.Run),input.Held(Keys.Low),aim,input.Held(Keys.Jump),rotation,dt,clock-input.peerThrowAt>=.56f,out bool climbing,out float speed);
        if(!ResolveFall(p,fall))return;
        p.Lean(input.Held(Keys.Run)&&!aim&&!p.low?0:input.leanInput,dt);
        input.remoteUse=input.Held(Keys.Use)&&!climbing;
        bool busy=climbing||p.Healing||visual&&(visual.IsSwapping||visual.HandsOccupied);
        if(!climbing){
            if(input.Held(Keys.Swap)&&!busy){int requested=((int)input.keys>>14)-1;busy=SwitchSlot(p,requested);}
            if(input.Held(Keys.Reload)&&!busy)p.Gun.Reload(clock);
            if(!busy&&input.Held(Keys.Heal))busy=p.StartHealing(clock);
            if(input.Held(Keys.Throw)&&!busy&&clock>=input.peerCooldown&&input.peerStock[input.peerSelected]>0){
                input.peerType=input.peerSelected;input.peerPending=true;input.peerThrowAt=clock;input.peerCooldown=clock+.9f;
                if(visual)visual.PrepareThrowVisual(input.peerType);
            }
        }
        float elapsed=clock-input.peerThrowAt;
        if(input.peerPending&&elapsed>=OperatorPresentation.ReleaseTime){
            input.peerPending=false;input.peerStock[input.peerType]--;
            var g=new Grenade{sender=p,serial=++grenadeSerial,type=input.peerType,p=p.Eye,
                v=Quaternion.Euler(input.peerPitch-12,input.peerYaw,0)*Vector3.forward*19,fuse=1.65f};
            g.model=OperatorPresentation.BuildThrowable(map,round,input.peerType);
            g.model.position=g.p;effects.Add(g);
        }
        if(visual){visual.ThrowPose(elapsed);visual.Pose(input.peerPitch-input.peerRecoil,aim,speed,dt);}
        if(!busy&&elapsed>=.56f&&p.Gun.WantsTrigger(input.Held(Keys.Fire),input.Held(Keys.Shot))){
            var look=Quaternion.Euler(input.peerPitch-input.peerRecoil,input.peerYaw,0);
            var off=aim&&input.Held(Keys.Scope)?look*new Vector3(0,0,.12f):look*new Vector3(input.Held(Keys.Left)?-.68f:.68f,.26f,aim?-1.6f:-3.4f);
            float radius=aim&&input.Held(Keys.Scope)?.075f:.16f;
            var eye=p.Eye+off.normalized*(Physics.SphereCast(p.Eye,radius,off.normalized,out var wall,off.magnitude,Morro.Mask)?Mathf.Max(.05f,wall.distance-.04f):off.magnitude);
            var point=TraceShot(p,eye,look*Vector3.forward).point;
            float spread=(p.Airborne?1.8f:p.low?.82f:1f)*(1+.38f*Mathf.Clamp01(input.peerVelocity.magnitude/MoveSpeed)+.055f*input.peerRecoil);
            int before=p.shots;
            Fire(p,(point-p.Eye).normalized,p.Gun.spread*(aim?.38f:1)*spread,input.Held(Keys.Shot)?0:dt);
            if(p.shots>before&&!p.Gun.IsMelee)input.peerRecoil=Mathf.Min(6,input.peerRecoil+(p.Gun.Spec?.Kick??1.05f)*(aim?.55f:1));
        }
        input.keys&=~Edges;
    }
}
}
