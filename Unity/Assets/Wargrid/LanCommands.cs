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
    float nextState,lastControl;
    bool peerReady;
    int grenadeSerial;
    readonly int[] peerStock=new int[4];
    Operator peerMotorOwner;
    Vector3 peerVelocity;
    Vector2 peerStick,peerAxis;
    float peerYaw,peerPitch,peerRecoil,peerThrowAt,peerCooldown;
    bool peerPending,remoteUse;
    int peerType,peerSelected;
    [Flags] enum Keys:ushort {Run=1,Low=2,Aim=4,Fire=8,Use=16,Jump=32,Shot=64,Swap=128,Reload=256,Drop=512,Throw=1024,Heal=2048,Left=4096,Scope=8192}
    const Keys Edges=Keys.Jump|Keys.Shot|Keys.Swap|Keys.Reload|Keys.Drop|Keys.Throw|Keys.Heal;
    Keys keys;
    bool Held(Keys key)=>(keys&key)!=0;

    void StartLanRound(int count,int difficulty){
        wantsReplay=peerWantsReplay=false;
        deadline=Time.realtimeSinceStartup+45;
        peerReady=stateReady=false;remoteDamage=0;remoteHeadshot=false;
        keys=0;remoteUse=peerPending=false;peerThrowAt=-1;peerCooldown=0;peerYaw=180;peerPitch=4;
        peerRecoil=nextState=0;grenadeSerial=0;peerVelocity=Vector3.zero;peerAxis=Vector2.zero;
        peerMotorOwner=null;interact=ads=false;lastControl=Time.unscaledTime;
        Array.Clear(replicas,0,replicas.Length);
        lanRound++;
        Begin(count+1,difficulty);
        Array.Copy(stock,peerStock,4);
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
            if(kind==6&&n==1){
                if(playing&&rules.ended)peerWantsReplay=true;
                return;
            }
            if(LanHost){
                if(kind==5&&n==1&&playing){peerReady=true;return;}
                if(kind!=2||n!=20||!playing||rules.ended)return;
                peerAxis=Vector2.ClampMagnitude(new Vector2(Number(reader),Number(reader)),1);
                peerYaw=Mathf.Repeat(Number(reader),360);
                peerPitch=Mathf.Clamp(Number(reader),-68,68);
                keys=(keys&Edges)|(Keys)reader.ReadUInt16();
                peerSelected=reader.ReadByte();
                if(peerSelected>3)throw new InvalidDataException();
                lastControl=Time.unscaledTime;
            }else if(kind==1&&(!playing||rules.ended&&wantsReplay&&peerWantsReplay)){
                int count=reader.ReadByte(),difficulty=reader.ReadByte();
                if(count>30||difficulty>2||count%2!=0)throw new InvalidDataException();
                StartLanRound(count,difficulty);
            }else if(kind==3&&playing)ReadState(reader);
            else if(kind==4&&playing)ShowShotImpact(new ShotHit{point=Get(reader),normal=Get(reader)});
            else throw new InvalidDataException();
            if(reader.BaseStream.Position!=n)lost=true;
        }catch(Exception ex)when(ex is IOException||ex is InvalidDataException||ex is ArgumentException){lost=true;}
    }
    void SendImpact(ShotHit hit){
        var w=Packet(4);Put(w,hit.point);Put(w,hit.normal);SendLan();
    }
    void SendControls(Vector2 axis,bool run,bool low,bool jump,bool fire,bool pressed,bool swap,bool reload,bool drop,bool launch,bool heal,bool scoped=false){
        Keys k=(run?Keys.Run:0)|(low?Keys.Low:0)|(jump?Keys.Jump:0)|(fire?Keys.Fire:0)|(pressed?Keys.Shot:0)|
            (swap?Keys.Swap:0)|(reload?Keys.Reload:0)|(drop?Keys.Drop:0)|(launch?Keys.Throw:0)|(heal?Keys.Heal:0)|
            (ads?Keys.Aim:0)|(interact?Keys.Use:0)|(shoulder<0?Keys.Left:0)|(scoped?Keys.Scope:0);
        if(paused){axis=Vector2.zero;k=0;}
        stick=Vector2.ClampMagnitude(axis,1);
        var w=Packet(2);
        w.Write(axis.x);w.Write(axis.y);w.Write(Mathf.Repeat(yaw,360));w.Write(pitch);w.Write((ushort)k);w.Write((byte)selected);
        SendLan();
    }
    void RemoteFrame(Operator p,float dt){
        if(Time.unscaledTime-lastControl>.45f){keys=0;peerAxis=Vector2.zero;}
        var visual=operatorVisuals[1];
        var rotation=Quaternion.Euler(0,peerYaw,0);
        bool aim=Held(Keys.Aim)&&!p.Gun.IsMelee;
        peerRecoil=Mathf.MoveTowards(peerRecoil,0,dt*7);
        int fall=MoveControlled(p,ref peerVelocity,ref peerMotorOwner,ref peerStick,peerYaw,peerAxis,
            Held(Keys.Run),Held(Keys.Low),aim,Held(Keys.Jump),rotation,dt,clock-peerThrowAt>=.56f,out bool climbing,out float speed);
        if(!ResolveFall(p,fall))return;
        remoteUse=Held(Keys.Use)&&!climbing;
        bool busy=climbing||visual&&(visual.IsSwapping||visual.HandsOccupied);
        if(!climbing){
            if(Held(Keys.Swap)&&rules.carrier!=1&&!busy){p.Gun.finish=0;p.slot=(p.slot+1)%3;busy=true;}
            if(Held(Keys.Drop)&&rules.carrier==1){rules.Drop(1,Flat(p.Pos));p.dropLock=clock+1.25f;}
            if(Held(Keys.Reload)&&!busy)p.Gun.Reload(clock);
            if(Held(Keys.Heal))p.UseMedicalKit();
            if(Held(Keys.Throw)&&!busy&&clock>=peerCooldown&&peerStock[peerSelected]>0){
                peerType=peerSelected;peerPending=true;peerThrowAt=clock;peerCooldown=clock+.9f;
                if(visual)visual.PrepareThrowVisual(peerType);
            }
        }
        float elapsed=clock-peerThrowAt;
        if(peerPending&&elapsed>=OperatorPresentation.ReleaseTime){
            peerPending=false;peerStock[peerType]--;
            var g=new Grenade{sender=p,serial=++grenadeSerial,type=peerType,p=p.Eye,
                v=Quaternion.Euler(peerPitch-12,peerYaw,0)*Vector3.forward*19,fuse=1.65f};
            g.model=OperatorPresentation.BuildThrowable(map,round,peerType);
            g.model.position=g.p;effects.Add(g);
        }
        if(visual){visual.ThrowPose(elapsed);visual.Pose(peerPitch-peerRecoil,aim,speed,dt);}
        if(!busy&&elapsed>=.56f&&p.Gun.WantsTrigger(Held(Keys.Fire),Held(Keys.Shot))){
            var look=Quaternion.Euler(peerPitch-peerRecoil,peerYaw,0);
            var off=aim&&Held(Keys.Scope)?rotation*new Vector3(0,0,.48f):look*new Vector3(Held(Keys.Left)?-.68f:.68f,.26f,aim?-1.6f:-3.4f);
            float radius=aim&&Held(Keys.Scope)?.075f:.16f;
            var eye=p.Eye+off.normalized*(Physics.SphereCast(p.Eye,radius,off.normalized,out var wall,off.magnitude,Morro.Mask)?Mathf.Max(.05f,wall.distance-.04f):off.magnitude);
            var point=TraceShot(p,eye,look*Vector3.forward).point;
            float spread=(p.Airborne?1.8f:p.low?.82f:1f)*(1+.38f*Mathf.Clamp01(peerVelocity.magnitude/MoveSpeed)+.055f*peerRecoil);
            int before=p.shots;
            Fire(p,(point-p.Eye).normalized,p.Gun.spread*(aim?.38f:1)*spread,Held(Keys.Shot)?0:dt);
            if(p.shots>before&&!p.Gun.IsMelee)peerRecoil=Mathf.Min(6,peerRecoil+(p.Gun.Spec?.Kick??1.05f)*(aim?.55f:1));
        }
        keys&=~Edges;
    }
}
}
