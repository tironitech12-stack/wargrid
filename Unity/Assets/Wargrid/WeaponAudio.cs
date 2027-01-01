using UnityEngine;

namespace Wargrid {
public partial class Match {
    AudioClip flyby;
    float nextFlyby;
    void NearMiss(Vector3 origin,Vector3 end){
        if(!hero||!hero.Alive||Time.unscaledTime<nextFlyby)return;
        Vector3 path=end-origin;
        float length=path.magnitude;
        if(length<4)return;
        Vector3 direction=path/length;
        float along=Vector3.Dot(hero.Eye-origin,direction);
        if(along<3||along>length-.35f)return;
        var closest=origin+direction*along;
        float gap=(hero.Eye-closest).magnitude;
        if(gap<.27f||gap>1.55f||Physics.Linecast(hero.Eye,closest,Morro.Mask))return;
        nextFlyby=Time.unscaledTime+.24f;
        if(!flyby){
            var rng=new System.Random(375);
            var samples=new float[3000];
            float smooth=0;
            for(int i=0;i<samples.Length;i++){
                float t=i/(float)samples.Length;
                float noise=(float)rng.NextDouble()*2-1;
                smooth+=.45f*(noise-smooth);
                samples[i]=(smooth+.13f*Mathf.Sin(t*(1710-610*t)))*Mathf.Sin(t*Mathf.PI)*Mathf.Exp(-3*t);
            }
            flyby=AudioClip.Create("Rasante",samples.Length,1,24000,false);
            flyby.SetData(samples,0);
        }
        var ear=cam.transform.position;
        var offset=closest-ear;
        PlayReport(ear+offset.normalized*Mathf.Max(1.6f,offset.magnitude),flyby,.49f-.21f*gap,1.08f-.1f*gap);
    }
    internal bool IsListener(Operator p)=>p==hero;
}
internal static class WeaponAudio {
    const int SampleRate=24000;
    public static AudioClip Impact(bool metal){
        var noise=new System.Random(57);
        var data=new float[metal?4800:2500];
        float last=0;
        for(int i=0;i<data.Length;i++){
            float t=i/(float)SampleRate;
            float sample=(float)noise.NextDouble()*2-1;
            float snap=(sample-last*.58f)*.46f*Mathf.Exp(-t/.011f);
            float ring=metal?.25f*Mathf.Sin(t*14632)*Mathf.Exp(-t/.041f):
                .29f*(sample+last)*Mathf.Exp(-t/.019f);
            data[i]=snap+ring;last=sample;
        }
        var clip=AudioClip.Create(metal?"Impacto em aço":"Impacto seco",data.Length,1,SampleRate,false);
        clip.SetData(data,0);return clip;
    }
    public static AudioClip Create(Magazine weapon,int slot){
        var group=weapon.Spec?.Group??(slot==1?WeaponGroup.Pistols:slot==2?WeaponGroup.Smgs:WeaponGroup.Rifles);
        var profile=group switch {
            // Duration, body tone, bass, crack, tail. These are stylized sound-design parameters.
            WeaponGroup.Pistols=>new Vector5(.21f,166f,.35f,.74f,.14f),
            WeaponGroup.Smgs=>new Vector5(.16f,202f,.23f,.60f,.11f),
            WeaponGroup.Snipers=>new Vector5(.39f,91f,.81f,.87f,.31f),
            WeaponGroup.Shotguns=>new Vector5(.32f,75f,.88f,.62f,.29f),
            WeaponGroup.MachineGuns=>new Vector5(.28f,112f,.58f,.82f,.24f),
            WeaponGroup.Melee=>new Vector5(.17f,315f,.06f,.22f,.04f),
            _=>new Vector5(.25f,126f,.53f,.77f,.20f)
        };
        profile=weapon.name switch {
            "Nova"=>new(.56f,74f,.98f,.92f,.35f),
            "XM1014"=>new(.34f,98f,.82f,.93f,.24f),
            "MAG-7"=>new(.46f,87f,.95f,1f,.32f),
            "Sawed-Off"=>new(.49f,65f,1f,.98f,.42f),
            "USP-S"=>new(.14f,242f,.15f,.30f,.07f),
            "M4A1-S"=>new(.20f,176f,.34f,.43f,.12f),
            "MP5-SD"=>new(.13f,276f,.14f,.32f,.06f),
            "Desert Eagle"=>new(.30f,101f,.72f,.90f,.23f),
            "R8 Revolver"=>new(.32f,85f,.82f,.75f,.28f),
            "AK-47"=>new(.29f,109f,.70f,.89f,.24f),
            "AWP"=>new(.42f,72f,.95f,.94f,.36f),
            _=>profile
        };
        uint seed=2166136261;
        foreach(char c in weapon.name)seed=unchecked((seed^c)*16777619u);
        var random=new System.Random(unchecked((int)seed));
        float Variation(float min,float max)=>Mathf.Lerp(min,max,(float)random.NextDouble());
        float length=profile.Duration*Variation(.91f,1.09f);
        float frequency=profile.Frequency*Variation(.84f,1.18f);
        float crack=profile.Crack*Variation(.86f,1.12f);
        float tail=profile.Tail*Variation(.72f,1.26f);
        float tickAt=length*Variation(.19f,.34f), tickTone=Variation(610f,2100f);
        var data=new float[Mathf.RoundToInt(length*SampleRate)];
        float slowNoise=0f,previous=0f,peak=0f;
        for(int i=0;i<data.Length;i++){
            float t=(float)i/SampleRate;
            float noise=Variation(-1f,1f);
            slowNoise=Mathf.Lerp(slowNoise,noise,.105f);
            float bright=noise-previous*.66f;previous=noise;
            float fade=Mathf.Min(1f,(length-t)/.027f);
            float tone=Mathf.Sin(2f*Mathf.PI*frequency*t*(1f-.68f*t));
            float body=(tone*.56f+slowNoise*1.55f)*profile.Bass*Mathf.Exp(-t/Mathf.Lerp(.018f,.062f,profile.Bass));
            float attack=bright*crack*Mathf.Exp(-t/.008f);
            float tailLayer=(slowNoise*.86f+bright*.23f)*tail*Mathf.Exp(-t/(length*.38f));
            float tickTime=t-tickAt;
            float tick=tickTime<0f?0f:(bright*.55f+Mathf.Sin(2f*Mathf.PI*tickTone*tickTime)*.45f)*.12f*Mathf.Exp(-tickTime/.017f);
            float echoTime=t-.041f;
            float reflection=echoTime<0?0:(slowNoise+.16f*bright)*tail*.74f*Mathf.Exp(-echoTime/.055f);
            if(group==WeaponGroup.Shotguns){
                body+=.52f*slowNoise*Mathf.Exp(-t/.085f);
                attack+=.38f*bright*Mathf.Exp(-t/.019f);
                float slide=t-length*.56f;
                if(slide>0)tick+=.25f*(bright+slowNoise)*Mathf.Exp(-slide/.024f);
                if(slide>.075f)tick+=.21f*bright*Mathf.Exp(-(slide-.075f)/.011f);
            }
            data[i]=weapon.IsMelee?(bright*.42f+slowNoise*.58f)*Mathf.Sin(Mathf.PI*t/length)*Mathf.Exp(-t/.08f):
                (attack+body+tailLayer+tick+reflection)*Mathf.Min(1f,t/.00045f)*fade;
            peak=Mathf.Max(peak,Mathf.Abs(data[i]));
        }
        float level=weapon.IsMelee?.48f:Mathf.Lerp(.43f,.91f,profile.Bass);
        float gain=level/Mathf.Max(.001f,peak);
        for(int i=0;i<data.Length;i++)data[i]*=gain;
        var clip=AudioClip.Create("Wargrid • "+weapon.name,data.Length,1,SampleRate,false);
        clip.SetData(data,0);
        return clip;
    }

    readonly struct Vector5 {
        public readonly float Duration,Frequency,Bass,Crack,Tail;
        public Vector5(float duration,float frequency,float bass,float crack,float tail){
            Duration=duration;Frequency=frequency;Bass=bass;Crack=crack;Tail=tail;
        }
    }
}
}
