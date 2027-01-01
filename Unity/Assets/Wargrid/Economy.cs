using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace Wargrid {
public partial class Match {
    const byte Pickup=250,DropPrimary=249;
    readonly int[] losses=new int[2];
    int lastOrder=-1,favorite=-1;
    bool gifting;
    int payout;
    int GiftTarget(Operator p){
        int id=-1;float best=144;
        foreach(var other in actors){
            if(other==p||!other.Alive||other.team!=p.team||other.primary||!CanShop(other))continue;
            float distance=(other.Pos-p.Pos).sqrMagnitude;
            if(distance<best){best=distance;id=other.id;}
        }
        return id;
    }
    const int Gear=64;
    static readonly WeaponSpec[] products=FlattenCatalog();
    static WeaponSpec[] FlattenCatalog(){
        var list=new List<WeaponSpec>();
        foreach(var group in WeaponCatalog.Groups)list.AddRange(group);
        return list.ToArray();
    }
    static readonly int[] prices={
        200,250,250,300,400,500,500,500,700,750,
        2700,3100,2900,2050,1800,3300,3000,
        1050,1250,1500,1500,1200,2350,1400,
        1700,4750,5000,5000,1050,2000,1300,1100,5200,1700};
    static readonly int[] gearPrices={650,350,200,400,200,300};
    static readonly string[] gearLabels={"Colete","Capacete","Fumaça","Molotov","Flash","Fragmentação"};
    readonly int[,] contributions=new int[64,64];
    readonly int[] roundKills=new int[64],roundDamage=new int[64];
    int mvp=-1,shopTab=1;
    bool shopping;
    int pickupFrame=-1;
    int SwitchRound=>mode==Format.Short?4:10;
    bool ChangedEnds=>rules.number>=SwitchRound;
    int Side(int team)=>ChangedEnds?1-team:team;
    static void Credit(Operator p,int amount)=>p.cash=Mathf.Min(16000,p.cash+amount);
    bool CanShop(Operator p)=>bots>0&&p.Alive&&!rules.ended&&rules.intermission<=0&&clock<15&&
        (p.Pos-StartPoint(p)).sqrMagnitude<=144;
    void PrepareEconomy(Operator p,Operator previous){
        if(bots==0)return;
        p.cash=previous?previous.cash:800;
        p.assists=previous?previous.assists:0;p.deaths=previous?previous.deaths:0;
        bool keep=previous&&previous.Alive;
        p.primary=Respawns||keep&&previous.primary;
        p.slot=p.primary?0:1;
        p.guns[0]=new Magazine(keep&&previous.primary?previous.guns[0].Spec:Magazine.DefaultSpec(0));
        p.guns[1]=new Magazine(keep?previous.guns[1].Spec:Magazine.DefaultSpec(1));
        p.guns[2]=new Magazine(WeaponCatalog.Knife);
        if(keep){p.vest=previous.vest;p.helmet=previous.helmet;}
    }
    void StartEconomy(){
        if(rules.number==1){losses[0]=losses[1]=0;lastOrder=-1;payout=0;}
        favorite=PlayerPrefs.GetInt("arsenal.star",-1);
        shopping=gifting=false;mvp=-1;shopTab=rules.number==1?0:1;
        Array.Clear(contributions,0,contributions.Length);
        Array.Clear(roundKills,0,roundKills.Length);Array.Clear(roundDamage,0,roundDamage.Length);
        drops.Clear();
        if(bots==0)return;
        foreach(var p in actors){
            if(!p.Alive)continue;
            if(p==hero)stock=p.inventory;
            if(IsRemote(p))inputs[p.id].peerStock=p.inventory;
            if(!WebGuest&&!LanGuest&&p!=hero&&!IsRemote(p)){
                if(!p.primary){
                    int n=(p.id+rules.number)%3;
                    if(p.cash>=2700)Buy(p,10+n);
                    if(!p.primary)Buy(p,17+n);
                }
                Buy(p,Gear);Buy(p,Gear+1);
                int role=(p.id/2)%4;
                Buy(p,Gear+2+(role==1?2:role==2?3:0));
            }
        }
    }
    void FinishRound(){
        int best=0;
        for(int i=0;i<2;i++)losses[i]=rules.winner==i?0:rules.winner<0?losses[i]:Mathf.Min(5,losses[i]+1);
        foreach(var p in actors){
            if(absent.Contains(p.id))continue;
            // Keep the entry rifle affordable after losing the opening Casual round.
            int lossPay=mode==Format.Short?1800:1400;
            int award=p.team==rules.winner?3250:rules.winner<0?1400:Mathf.Min(3400,lossPay+500*(losses[p.team]-1));
            Credit(p,award);
            if(p==hero)payout=award;
            int value=roundKills[p.id]*10000+roundDamage[p.id];
            if(p.team==rules.winner&&value>best){best=value;mvp=p.id;}
        }
        if(shopping)SetShopping(false);
    }
    void RewardDeath(Operator victim,Operator killer){
        if(bots==0)return;
        victim.deaths++;
        if(killer.team!=victim.team){Credit(killer,300);roundKills[killer.id]++;}
        foreach(var p in actors)if(p!=killer&&p.team!=victim.team&&contributions[victim.id,p.id]>0){
            p.assists++;Credit(p,150);
        }
        var gun=victim.guns[victim.primary?0:1];
        var point=victim.Pos+Vector3.up*.6f;
        if(Physics.Raycast(point,Vector3.down,out var h,6,Morro.Mask))point=h.point;
        AddDrop(victim.id,gun,point+Vector3.up*.19f);
    }
    sealed class GroundGun {
        public int id;
        public Magazine gun;
        public Transform model;
    }
    readonly Dictionary<int,GroundGun> drops=new();
    void AddDrop(int id,Magazine gun,Vector3 point){
        if(drops.Remove(id,out var old))Destroy(old.model.gameObject);
        var mount=new GameObject("Arma caída").transform;
        mount.SetParent(round,false);
        mount.SetPositionAndRotation(point,Quaternion.Euler(0,id*47,87));
        WeaponVisuals.Build(map,mount,gun.Spec.Group==WeaponGroup.Pistols?1:0,gun.Spec,ImportedWeaponPrefab(gun.name));
        drops[id]=new GroundGun{id=id,model=mount,gun=gun};
    }
    GroundGun Nearby(Operator p){
        GroundGun found=null;float best=4;
        foreach(var drop in drops.Values){
            var delta=drop.model.position-p.Pos;
            if(delta.sqrMagnitude>=best||Physics.Linecast(p.Eye,drop.model.position,Morro.Mask))continue;
            found=drop;best=delta.sqrMagnitude;
        }
        return found;
    }
    void Buy(Operator p,int id){
        if(absent.Contains(p.id)||!p.Alive||bots==0)return;
        if(id==DropPrimary){
            if(!p.primary||rules.Frozen||p.Traversal!=TraversalKind.None||drops.ContainsKey(p.id))return;
            var start=p.Pos+Vector3.up*.7f;
            var landing=start+p.transform.forward*.85f;
            if(Physics.Linecast(start,landing,Morro.Mask))landing=start;
            if(!Physics.Raycast(landing,Vector3.down,out var floor,3,Morro.Mask))return;
            AddDrop(p.id,p.guns[0],floor.point+Vector3.up*.19f);
            p.primary=false;p.slot=1;return;
        }
        if(id==Pickup){
            if(rules.Frozen||p.Traversal!=TraversalKind.None)return;
            var drop=Nearby(p);if(drop==null)return;
            var gun=drop.gun;gun.finish=gun.ready=0;
            int slot=gun.Spec.Group==WeaponGroup.Pistols?1:0;
            p.guns[slot]=gun;p.slot=slot;if(slot==0)p.primary=true;
            drops.Remove(drop.id);Destroy(drop.model.gameObject);
            return;
        }
        if(!CanShop(p))return;
        if(id>=100&&id<100+products.Length){
            int gun=id-100,recipient=GiftTarget(p);
            if(recipient<0||products[gun].Group==WeaponGroup.Pistols||p.cash<prices[gun])return;
            var mate=actors[recipient];
            mate.guns[0]=new Magazine(products[gun]);mate.primary=true;mate.slot=0;p.cash-=prices[gun];
            return;
        }
        if(id>=Gear){
            int n=id-Gear;
            if(n>=gearPrices.Length||p.cash<gearPrices[n])return;
            if(n==0){if(p.vest>=100)return;p.vest=100;}
            else if(n==1){if(p.helmet)return;p.helmet=true;}
            else{
                if(p.inventory[n-2]>=(n%2==0?2:1))return;
                p.inventory[n-2]++;
            }
            p.cash-=gearPrices[n];return;
        }
        if(id<0||id>=products.Length||prices[id]>p.cash)return;
        var spec=products[id];int at=spec.Group==WeaponGroup.Pistols?1:0;
        if((at==1||p.primary)&&p.guns[at].Spec==spec)return;
        p.guns[at]=new Magazine(spec);if(at==0)p.primary=true;
        p.slot=at;p.cash-=prices[id];
    }
    void Order(int id){
        if(id>=0&&id<products.Length)lastOrder=id;
        if(WebGuest||LanGuest){
            var w=Packet(15);w.Write((byte)id);w.Write((ushort)rules.number);SendLan();
        }else Buy(hero,id);
    }
    void ReadOrder(BinaryReader reader,int slot){
        int id=reader.ReadByte();
        if(reader.ReadUInt16()==rules.number&&slot>0&&slot<actors.Count)Buy(actors[slot],id);
    }
    void WriteMarket(BinaryWriter w){
        w.Write((sbyte)mvp);
        foreach(var p in actors){
            w.Write((ushort)p.cash);w.Write((byte)p.vest);w.Write(p.helmet);
            w.Write((ushort)p.assists);w.Write((ushort)p.deaths);
            w.Write((byte)(p.primary?Array.IndexOf(products,p.guns[0].Spec):255));
            w.Write((byte)Array.IndexOf(products,p.guns[1].Spec));
        }
        w.Write((byte)drops.Count);
        foreach(var item in drops.Values){
            w.Write((byte)item.id);w.Write((byte)Array.IndexOf(products,item.gun.Spec));Put(w,item.model.position);
        }
    }
    void ReadMarket(BinaryReader r){
        mvp=r.ReadSByte();
        if(mvp< -1||mvp>=actors.Count)throw new InvalidDataException();
        foreach(var p in actors){
            p.cash=r.ReadUInt16();p.vest=r.ReadByte();p.helmet=r.ReadBoolean();
            p.assists=r.ReadUInt16();p.deaths=r.ReadUInt16();
            for(int j=0;j<2;j++){
                int id=r.ReadByte();if(j==0){p.primary=id!=255;if(!p.primary)continue;}
                if(id>=products.Length)throw new InvalidDataException();
                if(p.guns[j].Spec!=products[id])p.guns[j]=new Magazine(products[id]);
            }
        }
        uint seen=0;int count=r.ReadByte();
        if(count>actors.Count)throw new InvalidDataException();
        for(int j=0;j<count;j++){
            int id=r.ReadByte(),spec=r.ReadByte();var pos=Get(r);
            if(id>=actors.Count||spec>=products.Length)throw new InvalidDataException();
            seen|=1u<<id;
            if(!drops.TryGetValue(id,out var current)||current.gun.Spec!=products[spec]||(pos-current.model.position).sqrMagnitude>.001f)
                AddDrop(id,new Magazine(products[spec]),pos);
        }
        for(int i=0;i<actors.Count;i++)if((seen&(1u<<i))==0&&drops.Remove(i,out var drop))Destroy(drop.model.gameObject);
    }
    void SetShopping(bool open){
        shopping=open;ads=redDotActive=interact=false;heldAutomaticWeapon=null;Unlock(open||paused||rules.ended);
    }
    void MarketInput(){
        if(shopping&&!CanShop(hero))SetShopping(false);
        if(paused||bots==0||!hero.Alive)return;
        if(!shopping&&Input.GetKeyDown(KeyCode.J))Order(DropPrimary);
        if(Input.GetKeyDown(KeyCode.B)&&CanShop(hero))SetShopping(!shopping);
        if(!shopping&&!rules.Frozen&&Input.GetKeyDown(KeyCode.F)&&Nearby(hero)!=null){
            pickupFrame=Time.frameCount;Order(Pickup);
        }
    }
    void MarketHud(float mid){
        if(!hero.Alive||bots==0||rules.ended||rules.intermission>0||Input.GetKey(KeyCode.Tab)&&!shopping)return;
        if(!shopping){
            if(CanShop(hero)){
                if(lastOrder>=0&&hero.cash>=prices[lastOrder]){
                    var spec=products[lastOrder];
                    bool owned=spec.Group==WeaponGroup.Pistols?hero.guns[1].Spec==spec:hero.primary&&hero.guns[0].Spec==spec;
                    if(!owned&&Button(new(215,217,244,44),"REPETIR "+spec.Name+"  $"+prices[lastOrder],false,15))Order(lastOrder);
                }
                if(Button(new(25,217,182,44),"B   LOJA   $"+hero.cash,true,17))SetShopping(true);
            }else Text(new(24,214,185,34),"$"+hero.cash+"  /  "+hero.vest+" COLETE"+(hero.helmet?" +":"") ,14,cyan);
            var near=Nearby(hero);
            if(near!=null&&!rules.Frozen&&Button(new(mid-155,H*.67f,310,43),"F   PEGAR   "+near.gun.name,true,16))Order(Pickup);
            return;
        }
        float x=mid-495,y=H*.5f-282;
        Panel(new(0,0,W,H),new Color(.015f,.024f,.038f,.86f));
        Panel(new(x,y,990,564),ink);Panel(new(x,y,990,4),amber);
        Text(new(x+28,y+14,435,46),"ARSENAL    /    ROUND "+rules.number,26,Color.white,true);
        Text(new(x+450,y+14,240,46),"$"+hero.cash+"    •    "+Mathf.CeilToInt(15-clock+rules.countdown)+" s",22,amber);
        if(Button(new(x+755,y+13,211,43),"B   FECHAR",true,17)){SetShopping(false);return;}
        for(int i=0;i<7;i++)if(Button(new(x+20+i*136,y+75,131,39),i==6?"EQUIPAR":WeaponCatalog.Labels[i],shopTab==i,13))shopTab=i;
        var group=shopTab==6?null:WeaponCatalog.Groups[shopTab];
        int length=group==null?gearPrices.Length:group.Length;
        WeaponSpec focus=null;
        int recipient=GiftTarget(hero);
        if(recipient<0||shopTab==0||shopTab==6)gifting=false;
        if(shopTab>0&&shopTab<6&&recipient>=0&&Button(new(x+309,y+17,139,39),gifting?"PARA ALIADO":"PRESENTEAR",gifting,13))gifting=!gifting;
        for(int j=0;j<length;j++){
            int id=group==null?Gear+j:Array.IndexOf(products,group[j]);
            int price=group==null?gearPrices[j]:prices[id];
            bool owned=group==null?(j==0?hero.vest==100:j==1?hero.helmet:hero.inventory[j-2]>=(j%2==0?2:1)):
                (hero.primary&&hero.guns[0].Spec==group[j]||hero.guns[1].Spec==group[j]);
            if(gifting)owned=false;
            string label=group==null?gearLabels[j]:group[j].Name;
            bool available=!owned&&price<=hero.cash;
            var rect=new Rect(x+23+j%2*477,y+135+j/2*64,466,55);
            bool hovered=rect.Contains(Event.current.mousePosition);
            if(hovered&&group!=null)focus=group[j];
            if(group!=null&&GUI.Button(new Rect(rect.x+286,rect.y,38,55),GUIContent.none,GUIStyle.none)){
                favorite=favorite==id?-1:id;PlayerPrefs.SetInt("arsenal.star",favorite);
            }
            if(GUI.Button(rect,GUIContent.none,GUIStyle.none)&&available)Order(gifting?100+id:id);
            Panel(rect,available&&hovered?new Color(.18f,.29f,.36f):new Color(.10f,.155f,.21f));
            Color accent=owned?cyan:available?amber:new Color(.54f,.59f,.65f);
            Panel(new(rect.x,rect.y,4,55),accent);
            Text(new(rect.x+18,rect.y,220,55),label,19,available||owned?Color.white:accent,true);
            if(group!=null)Text(new(rect.x+286,rect.y,38,55),id==favorite?"★":"☆",17,id==favorite?amber:Color.white);
            Text(new(rect.x+318,rect.y,145,55),owned?"EQUIPADO":"$"+price,16,accent);
            if(group!=null)Text(new(rect.x+185,rect.y,105,55),group[j].Capacity+" / "+group[j].Reserve,14,new Color(.67f,.74f,.79f));
            else if(j>=2)Text(new(rect.x+204,rect.y,112,55),"× "+hero.inventory[j-2],14,Color.white);
        }
        if(focus!=null){
            if(Event.current.type==EventType.Repaint){
                arsenalPreview??=new ArsenalPreview(map.Paint,ImportedWeaponPrefab);
                var art=arsenalPreview.Show(focus);
                if(art)GUI.DrawTexture(new Rect(x+24,y+457,270,94),art,ScaleMode.ScaleToFit);
            }
            string damage=focus.Pellets>1?focus.Pellets+" x "+focus.Damage:focus.Damage.ToString();
            Text(new(x+318,y+465,630,37),focus.Name+"     /     DANO "+damage+"     /     "+focus.Capacity+" + "+focus.Reserve,20,cyan,true);
            Text(new(x+318,y+505,630,32),$"CADÊNCIA   {60f/focus.Interval:0}/min      RECARGA   {focus.Reload:0.00} s",16,Color.white,true);
            return;
        }
        Text(new(x+25,y+469,940,30),(hero.primary?hero.guns[0].name:"SEM PRIMÁRIA")+"   /   "+hero.guns[1].name+"    •    COLETE "+hero.vest+"    •    "+(hero.helmet?"COM CAPACETE":"SEM CAPACETE"),17,cyan);
        if(gifting)Text(new(x+25,y+510,940,31),"Entregar arma a "+actors[recipient].name,16,amber);
        else{
            if(lastOrder>=0&&Button(new(x+24,y+505,302,40),"REPETIR   "+products[lastOrder].Name,false,15))Order(lastOrder);
            if(favorite>=0&&favorite<products.Length&&Button(new(x+339,y+505,304,40),"FAVORITA   "+products[favorite].Name,false,15))Order(favorite);
            Text(new(x+652,y+510,316,31),"J   /   SOLTAR PRIMÁRIA",14,Color.white);
        }
    }
}
}
