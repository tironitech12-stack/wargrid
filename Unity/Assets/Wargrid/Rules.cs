using UnityEngine;
using System.Collections.Generic;

namespace Wargrid {
internal enum HitRegion { Chest, Head, Arms, Legs }

public sealed class Magazine {
public readonly int capacity, damage;
    public readonly float interval, duration, spread;
    public readonly string name,ammunition;
    internal WeaponSpec Spec{get;}
    public bool IsMelee=>Spec!=null&&Spec.IsMelee;
    public int loaded, reserve;
    public float ready, finish;
    public Magazine(string n,int size,int stock,int power,float gap,float time,float dispersion,string ammo="PADRÃO"){
        name=n;ammunition=ammo;capacity=loaded=size;reserve=stock;damage=power;interval=gap;duration=time;spread=dispersion;
    }
    internal Magazine(WeaponSpec spec):this(spec.Name,spec.Capacity,spec.Reserve,spec.Damage,spec.Interval,spec.Reload,spec.Spread,
        spec.IsMelee?"CORPO A CORPO":WeaponCatalog.Labels[(int)spec.Group]){Spec=spec;}
    public int DamageFor(bool headshot)=>DamageFor(headshot?HitRegion.Head:HitRegion.Chest);
    internal int DamageFor(HitRegion region)=>IsMelee?damage:Mathf.RoundToInt(damage*(region switch {
        HitRegion.Head=>1.75f,
        HitRegion.Arms=>.60f,
        HitRegion.Legs=>.50f,
        _=>1f
    }));
    public bool Reload(float t){
if(IsMelee || finish>0 || loaded==capacity || reserve<=0)return false;
        finish=t+duration; return true;
    }
    public void Tick(float t){
        if(finish==0 || t<finish)return;
        int transfer=Mathf.Min(capacity-loaded,reserve);
        loaded+=transfer; reserve-=transfer; finish=0;
    }
    internal bool WantsTrigger(bool held,bool pressed)=>Spec?.Automatic==true?held||pressed:pressed;
    public bool Fire(float t,float continuousFrame=0f){
        Tick(t);
        if(finish>0 || t+0.00001f<ready || (!IsMelee&&loaded==0))return false;
        if(!IsMelee)loaded--;
        // Keep the due time for a sustained stream instead of rounding each delay up to a frame.
        ready=Mathf.Max(ready,t-continuousFrame)+interval; return true;
    }
    internal static WeaponSpec DefaultSpec(int slot)=>slot switch {
        0=>WeaponCatalog.Groups[(int)WeaponGroup.Rifles][0],
        1=>WeaponCatalog.Groups[(int)WeaponGroup.Pistols][0],
        2=>WeaponCatalog.Groups[(int)WeaponGroup.Smgs][2],
        _=>throw new System.ArgumentOutOfRangeException(nameof(slot))
    };
    public static Magazine[] Loadout()=>new[]{
        new Magazine(DefaultSpec(0)),new Magazine(DefaultSpec(1)),new Magazine(DefaultSpec(2))};
}
public sealed class CoreRules {
    public readonly int[] links={0,0};
    public int owner=-1, carrier=-1, site=-1, winner=-1, thief=-1;
    public float progress, removing, remaining=420;
    public bool ended, contested;
    public Vector3 ground=Vector3.zero;
    public int Count(int team){
        int n=0; for(int i=0;i<4;i++)n+=(links[team]>>i)&1; return n;
    }
    public bool Allowed(int team,int s)=>s>=0 && s<6 && (s>=4 ? Count(team)>=2 : Count(team)<2 && (links[team]&(1<<s))==0);
    public bool Take(int id){
        if(ended||carrier>=0||site>=0||id<0)return false;
        carrier=id;return true;
    }
    public void Drop(int id,Vector3 point){
        if(id!=carrier||id<0||ended)return;
        carrier=-1;ground=point;
    }
    public bool Dock(int id,int team,int s,Vector3 point){
        if(ended||carrier!=id||id<0||!Allowed(team,s))return false;
        ground=point;owner=team;carrier=-1;site=s;progress=0;return true;
    }
    public bool elimination;
    public void CheckTeams(int blue,int red,bool solo){
        if(ended||solo||(blue>0&&red>0))return;
        ended=elimination=true;
        winner=blue>0?0:red>0?1:-1;
    }
    public void Step(float dt,bool ally,bool enemy,int remover){
        if(ended)return;
        remaining-=dt;
        if(remaining<=0){ended=true;return;}
        if(site<0)return;
        contested=enemy;
        if(ally||!enemy||remover<0){removing=0;thief=-1;}
        else {
            if(thief!=remover){thief=remover;removing=0;}
            removing+=dt;
            if(removing>=2){carrier=remover;Clear();return;}
        }
        if(!ally||enemy)return;
        progress+=dt;
        if(progress<(site<4?20:30))return;
        if(site>=4){winner=owner;ended=true;return;}
        links[owner]|=1<<site;Clear();
    }
    void Clear(){site=owner=thief=-1;removing=progress=0;contested=false;}
}
}