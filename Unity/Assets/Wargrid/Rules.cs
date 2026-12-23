using UnityEngine;
using System.Collections.Generic;

namespace Wargrid {
public sealed class Magazine {
    public readonly int capacity, damage;
    public readonly float interval, duration, spread;
    public readonly string name,ammunition;
    public int loaded, reserve;
    public float ready, finish;
    public Magazine(string n,int size,int stock,int power,float gap,float time,float dispersion,string ammo="PADRÃO"){
        name=n;ammunition=ammo;capacity=loaded=size;reserve=stock;damage=power;interval=gap;duration=time;spread=dispersion;
    }
    public int DamageFor(bool headshot)=>headshot?Mathf.RoundToInt(damage*1.75f):damage;
    public bool Reload(float t){
        if(finish>0 || loaded==capacity || reserve<=0)return false;
        finish=t+duration; return true;
    }
    public void Tick(float t){
        if(finish==0 || t<finish)return;
        int transfer=Mathf.Min(capacity-loaded,reserve);
        loaded+=transfer; reserve-=transfer; finish=0;
    }
    public bool Fire(float t){
        Tick(t);
        if(finish>0 || t<ready || loaded==0)return false;
        loaded--; ready=t+interval; return true;
    }
    public static Magazine[] Loadout()=>new[]{
        new Magazine("TRGL-7",30,90,28,.112f,1.9f,.009f,"PULSO MÉDIO"),
        new Magazine("VPR-9",12,36,37,.24f,1.25f,.012f,"IMPACTO PESADO"),
        new Magazine("VLT-9",36,108,18,.078f,1.65f,.022f,"PULSO LEVE")};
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