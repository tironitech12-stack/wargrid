using System;
using System.IO;
using UnityEngine;

namespace Wargrid {
public partial class Match {
    struct ReplicaState {
        public Vector3 velocity;
        public float received,interval;
        public Vector3 position;
        public float facing,look,dy,land,strength,throwTime;
        public bool low,air,aim;
        public float lean;
        public int kits,throwType;
    }
    readonly ReplicaState[] replicas=new ReplicaState[64];
    readonly bool[] liveGrenades=new bool[193];
    bool stateReady;

    void PublishLan(){
        if(clock<nextState&&!rules.ended)return;
        nextState=clock+1f/(WebActive?15:30);
        var w=Packet(3);
        w.Write(clock);w.Write(rules.remaining);w.Write(rules.ended);w.Write(rules.number);
        w.Write(rules.winner);w.Write(rules.countdown);w.Write(rules.intermission);
        w.Write(rules.score[0]);w.Write(rules.score[1]);
        w.Write(ball.activeSelf);Put(w,ball.transform.position);Put(w,ballVelocity);WriteCritters(w);WriteMarket(w);
        for(int i=dedicated?0:1;i<(WebActive?actors.Count:2);i++){
            var input=inputs[i];
            w.Write(input.peerRecoil);w.Write(input.peerCooldown);w.Write(input.damage);w.Write(input.headshot);Put(w,input.attacker);
            foreach(int count in input.peerStock)w.Write((byte)count);
        }
        foreach(var p in actors){
            Put(w,p.Pos);w.Write(p.transform.eulerAngles.y);
            w.Write((byte)p.hp);w.Write((byte)p.slot);int heal=p.Healing?Mathf.Clamp(Mathf.CeilToInt((p.healingUntil-clock)*50),1,120):0;
            w.Write((byte)(p.MedicalKits|(heal<<1)));
            w.Write((ushort)p.kills);w.Write(p.damageDealt);w.Write(p.shots);w.Write(p.hits);
            if(!IsRemote(p))w.Write(p.Gun.finish);
            w.Write((byte)p.Traversal);
            if(p.Traversal!=TraversalKind.None){
                w.Write(p.TraversalProgress);Put(w,p.TraversalContact);Put(w,p.TraversalForward);
            }
            // Living actors send signed lean. Fallen actors send the direction of impact.
            if(p.Alive)w.Write((sbyte)Mathf.RoundToInt(127*p.lean));
            else w.Write((byte)Mathf.FloorToInt(Mathf.Repeat(p.fallYaw,360)*256/360));
            w.Write(p.low);w.Write(p.Airborne);w.Write(p.vertical);w.Write(p.LandingTime);w.Write(p.LandingStrength);
            var input=inputs[p.id];
            w.Write(p.id==0&&!dedicated?ads:IsRemote(p)?input.Held(Keys.Aim):p.target>=0);
            w.Write(p.id==0&&!dedicated?pitch-recoil:IsRemote(p)?input.peerPitch-input.peerRecoil:p.lanPitch);
            if(WebActive||p.id<2){
                float start=p.id==0&&!dedicated?smokePoseAt:input.peerThrowAt;
                w.Write(start<0?-1:clock-start);w.Write((byte)(p.id==0&&!dedicated?queuedThrowable:input.peerType));
            }
            if(IsRemote(p)){
                w.Write(p.blind);w.Write(p.hurt);
                foreach(var g in p.guns){w.Write(g.loaded);w.Write(g.reserve);w.Write(g.finish);}
            }
        }
        w.Write((byte)effects.Count);
        foreach(var g in effects){
            w.Write((byte)g.serial);w.Write((byte)g.type);Put(w,g.p);
            w.Write(g.wisps!=null);w.Write(g.age);w.Write(g.life);
        }
        w.Write((byte)feed.Count);
        foreach(var f in feed){w.Write(f.until);w.Write(f.attacker);w.Write(f.victim);w.Write(f.source);}
        WriteVisuals(w);
        if(Respawns)foreach(var p in actors)w.Write(returns[p.id]);
        if(mode==Format.Control)foreach(int team in held)w.Write((sbyte)team);
        if(mode==Format.Demolition){
            w.Write((sbyte)planted);
            foreach(var p in actors)w.Write(capture[p.id]);
        }
        w.Write(brokenBits);
        foreach(var p in actors)w.Write((sbyte)eliminatedBy[p.id]);
        if(mvp>=0){w.Write(roundKills[mvp]);w.Write(roundDamage[mvp]);}
        w.Write((sbyte)mvp);
        SendLan();
    }
    static int Index(BinaryReader r,int max){
        int i=r.ReadInt32();
        if(i< -1||i>=max)throw new InvalidDataException();
        return i;
    }
    void ReadState(BinaryReader r){
        float time=Number(r),remaining=Number(r);
        bool ended=r.ReadBoolean();int number=r.ReadInt32();
        if(number<rules.number){r.BaseStream.Position=r.BaseStream.Length;return;}
        if(number!=rules.number){
            rules.number=number;SpawnRound(bots,level);
        }
        clock=time;rules.remaining=remaining;rules.ended=ended;
        rules.winner=Index(r,2);rules.countdown=Number(r);rules.intermission=Number(r);
        rules.score[0]=r.ReadInt32();rules.score[1]=r.ReadInt32();
        bool visible=r.ReadBoolean();ballTarget=Get(r);ballVelocity=Get(r);ReadCritters(r);ReadMarket(r);
        if(!visible&&ball.activeSelf)PopBall(ballTarget);
        if(visible&&!ball.activeSelf){ball.transform.position=ballTarget;ball.SetActive(true);}
        for(int id=dedicated?0:1;id<(WebActive?actors.Count:2);id++){
            if(id!=hero.id){r.BaseStream.Position+=29;continue;}
            recoil=Number(r);nextThrow=Number(r);lastShotDamage=r.ReadInt32();lastHeadshot=r.ReadBoolean();damageOrigin=Get(r);
            for(int i=0;i<4;i++)stock[i]=r.ReadByte();
        }
        aliveBlue=aliveRed=0;
        foreach(var p in actors){
            ref var s=ref replicas[p.id];
            var origin=Get(r);
            float packetGap=Time.unscaledTime-s.received;
            if(packetGap>.01f&&packetGap<.25f)s.interval=Mathf.Lerp(s.interval>0?s.interval:.067f,packetGap,.18f);
            s.velocity=s.received>0&&packetGap>.015f&&packetGap<.2f?
                Vector3.ClampMagnitude(Flat(origin-s.position)/packetGap,7.7f):Vector3.zero;
            s.received=Time.unscaledTime;
            s.position=origin;s.facing=Number(r);
            int hp=r.ReadByte();int slot=r.ReadByte();
            if(p==hero&&slot!=p.slot)previousSlot=p.slot;
            p.slot=slot;int health=r.ReadByte();s.kits=health&1;
            p.healingUntil=health>1?clock+(health>>1)/50f:0;
            if(p.slot>=p.guns.Length||hp>Operator.MaxHealth)throw new InvalidDataException();
            if(p==hero&&hp<p.hp)damageUntil=clock+.85f;
            if(hp<p.hp&&operatorVisuals[p.id])operatorVisuals[p.id].HitReaction();
            p.hp=hp;int kills=r.ReadUInt16();
            if(p==hero&&kills>p.kills)killUntil=clock+.65f;
            p.kills=kills;p.damageDealt=r.ReadInt32();
            int shots=r.ReadInt32(),hits=r.ReadInt32();
            if(shots>p.shots){
                PlayWeaponReport(p);
                if(operatorVisuals[p.id])operatorVisuals[p.id].Fire();
            }
            if(p==hero&&hits>p.hits){marker=clock+.36f;hitFlashAt=clock;}
            p.shots=shots;p.hits=hits;
            if(!(WebActive?dedicated||p.id>0:p==hero))p.Gun.finish=Number(r);
            p.replicaTraversal=(TraversalKind)r.ReadByte();
            if(p.replicaTraversal!=TraversalKind.None){
                p.replicaProgress=Number(r);p.replicaContact=Get(r);p.replicaForward=Get(r);
            }
            if(p.Alive)s.lean=r.ReadSByte()/127f;
            else p.fallYaw=r.ReadByte()*360f/256;
            s.low=r.ReadBoolean();s.air=r.ReadBoolean();s.dy=Number(r);s.land=Number(r);s.strength=Number(r);
            s.aim=r.ReadBoolean();s.look=Number(r);
            if(WebActive||p.id<2){
                float elapsed=Number(r);s.throwType=r.ReadByte();
                if(s.throwType>3)throw new InvalidDataException();
                if(elapsed>=0&&elapsed<.56f&&(s.throwTime<=0||elapsed<s.throwTime)&&operatorVisuals[p.id])
                    operatorVisuals[p.id].PrepareThrowVisual(s.throwType);
                s.throwTime=elapsed;
            }
            if(WebActive?dedicated||p.id>0:p==hero){
                p.blind=Number(r);p.hurt=Number(r);
                foreach(var gun in p.guns){gun.loaded=r.ReadInt32();gun.reserve=r.ReadInt32();gun.finish=Number(r);}
            }
            if(!p.Alive){if(p.gameObject.activeSelf){Fall(p,Quaternion.Euler(0,p.fallYaw,0)*Vector3.forward);p.gameObject.SetActive(false);}continue;}
            if(!p.gameObject.activeSelf){
                s.velocity=Vector3.zero;
                p.transform.position=s.position;
                p.gameObject.SetActive(true);
                if(p==hero){watched=null;yaw=s.facing;pitch=4;recoil=0;}
            }
            if(p.team==0)aliveBlue++;else aliveRed++;
        }
        ReadGrenades(r);
        feed.Clear();int messages=r.ReadByte();
        if(messages>4)throw new InvalidDataException();
        for(int i=0;i<messages;i++)feed.Add((Number(r),r.ReadString(),r.ReadString(),r.ReadByte()));
        ReadVisuals(r);
        if(Respawns)foreach(var p in actors)returns[p.id]=Number(r);
        if(mode==Format.Control)for(int i=0;i<3;i++)held[i]=r.ReadSByte();
        if(mode==Format.Demolition){
            planted=r.ReadSByte();
            foreach(var p in actors)capture[p.id]=Number(r);
        }
        ushort bits=r.ReadUInt16();
        for(int i=0;i<16;i++)if((bits&(1<<i))!=0)Smash(i);
        foreach(var p in actors)eliminatedBy[p.id]=r.ReadSByte();
        if(mvp>=0){roundKills[mvp]=r.ReadInt32();roundDamage[mvp]=r.ReadInt32();}
        if(r.ReadSByte()!=mvp)throw new InvalidDataException();
        stateReady=true;
        if(rules.ended){paused=false;Unlock(true);}
    }
    void ReadGrenades(BinaryReader r){
        Array.Clear(liveGrenades,0,liveGrenades.Length);
        int count=r.ReadByte();
        if(count>(WebActive?192:12))throw new InvalidDataException();
        for(int i=0;i<count;i++){
            int id=r.ReadByte(),type=r.ReadByte();
            if(id<1||id>(WebActive?192:12)||type>3||liveGrenades[id])throw new InvalidDataException();
            liveGrenades[id]=true;
            var pos=Get(r);bool burst=r.ReadBoolean();float age=Number(r),life=Number(r);
            Grenade g=null;
            foreach(var current in effects)if(current.serial==id){g=current;break;}
            if(g==null){
                g=new Grenade{type=type,serial=id,model=OperatorPresentation.BuildThrowable(map,round,type)};
                effects.Add(g);
            }
            g.p=pos;
            if(g.wisps==null){
                g.model.position=pos;
                if(burst)Burst(g);
            }
            g.age=age;g.life=life;
        }
        for(int i=effects.Count-1;i>=0;i--){
            var g=effects[i];
            if(liveGrenades[g.serial])continue;
            if(g.wisps!=null)ClearBurst(i);
            else {Destroy(g.model.gameObject);effects.RemoveAt(i);}
        }
    }
    void GuestFrame(float dt){
        if(!stateReady||rules.Frozen)return;
        float blend=1-Mathf.Exp(-dt*32);
        foreach(var p in actors){
            if(!p.Alive)continue;
            var s=replicas[p.id];
            var target=s.position;
            if(WebActive&&!s.air&&p.Traversal==TraversalKind.None){
                var advance=s.velocity*Mathf.Clamp(Time.unscaledTime-s.received,0,Mathf.Clamp(s.interval*.93f,.035f,.095f));
                if(advance.sqrMagnitude>.0001f&&!Physics.SphereCast(target+Vector3.up,.38f,advance.normalized,out _,advance.magnitude,Morro.Mask))
                    target+=advance;
            }
            var pos=Vector3.Lerp(p.Pos,target,(p.Pos-target).sqrMagnitude>4?1:blend);
            float facing=p==hero&&p.Traversal==TraversalKind.None?yaw:Mathf.LerpAngle(p.angle,s.facing,blend);
            p.Replica(pos,facing,s.low,s.air,s.dy,s.land,s.strength,s.kits,dt);
            p.Lean(s.lean,dt);
            var view=operatorVisuals[p.id];
            if(!view)continue;
            if(WebActive||p.id<2)view.ThrowPose(s.throwTime);
            view.Pose(p==hero?pitch-recoil:s.look,s.aim,Mathf.Clamp01(Flat(p.replicaVelocity).magnitude/(WebActive||p.id<2?SprintSpeed:5.9f)),dt);
        }
        if(hero.Alive){
            if(paused||shopping||chatting)SendControls(Vector2.zero,false,false,false,false,false,false,false,false,false,false);
            else Controls(dt);
        }else Spectate(dt);
        UpdateCritters(dt,true);
        RollBall(Vector3.Lerp(ball.transform.position,ballTarget,blend));
        foreach(var g in effects)if(g.wisps!=null)PaintBurst(g);
    }
}
}
