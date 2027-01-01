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
    internal int DamageAt(HitRegion region,float distance){
        int raw=DamageFor(region);
        if(Spec==null||IsMelee)return raw;
        if(Spec.Pellets<=1){
            float start=Spec.Group==WeaponGroup.Snipers?65:Spec.Group==WeaponGroup.Rifles?26:12;
            float loss=Spec.Group switch{
                WeaponGroup.Pistols=>.37f, WeaponGroup.Smgs=>.43f, WeaponGroup.Snipers=>.08f,
                WeaponGroup.MachineGuns=>.22f,_=>.19f
            };
            float range=Mathf.Min(1,Mathf.Max(0,(distance-start)/38));
            return Mathf.Max(1,Mathf.RoundToInt(raw*(1-loss*range)));
        }
        float t=Mathf.Min(1,Mathf.Max(0,(distance-5)/25));
        float factor=1f-.88f*t*t*(3-2*t);
        return Mathf.Max(1,Mathf.RoundToInt(raw*factor));
    }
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
public sealed class RoundRules {
    public const int Target=10;
    public readonly int[] score={0,0};
    public int number=1,winner=-1,goal=Target;
    public float remaining=120,countdown=3,intermission;
    public bool ended;
    public bool Frozen=>countdown>0||intermission>0||ended;
    public void Step(float dt,int blue,int red){
        if(Frozen)return;
        remaining=Mathf.Max(0,remaining-dt);
        if(remaining>0&&blue>0&&red>0)return;
        winner=blue==red?-1:blue>red?0:1;
        if(winner>=0&&++score[winner]>=goal)ended=true;
        else intermission=2.2f;
    }
    public void Next(){
        if(ended)return;
        number++;winner=-1;remaining=120;countdown=3;intermission=0;
    }
}
}
