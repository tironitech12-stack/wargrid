using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace Wargrid {
// Only visual panes are registered. The closed shutters still stop shots.
internal sealed class WindowPanes {
    readonly List<Bounds> panes=new();
    readonly List<Quaternion> inverse=new();
    Mesh glass;
    int[] original,indices;
    int stride;
    byte[] broken;
    bool dirty;
    public int Count=>panes.Count;
    public void Setup(Mesh mesh,List<CombineInstance> instances){
        glass=mesh;original=mesh.triangles;indices=(int[])original.Clone();
        stride=original.Length/instances.Count;
        foreach(var entry in instances){
            var m=entry.transform;
            inverse.Add(Quaternion.Inverse(m.rotation));
            panes.Add(new Bounds(m.MultiplyPoint3x4(Vector3.zero),m.lossyScale));
        }
        broken=new byte[(Count+7)/8];
    }
    public void Reset(){
        if(!glass)return;
        System.Array.Clear(broken,0,broken.Length);
        original.CopyTo(indices,0);dirty=true;Flush();
    }
    public void Flush(){
        if(!dirty)return;
        glass.SetTriangles(indices,0,false);dirty=false;
    }
    bool Intact(int i)=>(broken[i>>3]&(1<<(i&7)))==0;
    void Break(int i,Match match){
        broken[i>>3]|=(byte)(1<<(i&7));
        System.Array.Clear(indices,i*stride,stride);
        dirty=true;match.Shards(panes[i].center);
    }
    public void Trace(Vector3 from,Vector3 to,Match match){
        Vector3 delta=to-from;
        var ray=new Ray(from,delta);
        float length=delta.magnitude;
        for(int i=0;i<Count;i++){
            if(!Intact(i))continue;
            var center=panes[i].center;
            var v=center-from;
            if((v-ray.direction*Mathf.Clamp(Vector3.Dot(v,ray.direction),0,length)).sqrMagnitude>2)continue;
            var localRay=new Ray(center-inverse[i]*v,inverse[i]*delta);
            if(panes[i].IntersectRay(localRay,out float distance)&&distance<=length)Break(i,match);
        }
    }
    public void Write(BinaryWriter w){w.Write((ushort)Count);if(Count>0)w.Write(broken);}
    public void Read(BinaryReader r,Match match){
        if(r.ReadUInt16()!=Count)throw new InvalidDataException();
        for(int j=0;j<(Count+7)/8;j++){
            int bits=r.ReadByte()&~broken[j];
            for(int bit=0;bits!=0&&bit<8;bit++)
                if((bits&(1<<bit))!=0&&j*8+bit<Count)Break(j*8+bit,match);
        }
    }
}
public partial class Match {
    readonly ShotHit[] pendingMarks=new ShotHit[32];
    int markCount;
    ParticleSystem shards;
    readonly Queue<Transform> marks=new();
    internal void Shards(Vector3 pos,bool blast=false){
        if(!round||!cam||(cam.transform.position-pos).sqrMagnitude>2500)return;
        if(!shards||shards.transform.parent!=round){
            shards=CreateImpactParticles();shards.name="Estilhaços";
            var main=shards.main;main.gravityModifier=1;main.maxParticles=96;
            var render=shards.GetComponent<ParticleSystemRenderer>();
            render.renderMode=ParticleSystemRenderMode.Stretch;render.velocityScale=.027f;render.lengthScale=1.5f;
        }
        for(int i=0;i<8+scenery*4;i++){
            Vector3 dir=new(Mathf.Cos(i*2.4f),i%6*.32f,Mathf.Sin(i*2.4f));
            shards.Emit(new ParticleSystem.EmitParams{
                position=pos+dir*.26f,velocity=dir*(.65f+i%4*.36f)*(blast?2.8f:1f),startLifetime=.42f+.04f*(i%6),
                startSize=.035f+.014f*(i%4),startColor=blast?new Color(1,.55f,.2f,.98f):new Color(.73f,.94f,1,.9f)
            },1);
        }
    }
    ParticleSystem muzzle,brass;
    void GunEffects(Operator actor){
        if((actor.Pos-cam.transform.position).sqrMagnitude>2500||actor==hero&&redDotActive)return;
        var view=operatorVisuals[actor.id];
        if(!view||!view.WeaponOrigin)return;
        var anchor=view.WeaponOrigin;
        var gun=actor.Gun;
        var group=gun.Spec?.Group;
        float length=group switch{
            WeaponGroup.Pistols=>.17f,WeaponGroup.Smgs=>.31f,WeaponGroup.Snipers=>.64f,
            WeaponGroup.Shotguns=>gun.name=="Sawed-Off"||gun.name=="MAG-7"?.37f:.56f,
            _=>.5f
        };
        var pos=anchor.TransformPoint(0,.063f,length);
        if(!muzzle||muzzle.transform.parent!=round){
            muzzle=CreateImpactParticles();muzzle.name="Clarão";
            var main=muzzle.main;main.gravityModifier=0;main.maxParticles=72;
            brass=CreateImpactParticles();brass.name="Estojos";
            main=brass.main;main.gravityModifier=1;main.maxParticles=100;
            var spin=brass.rotationOverLifetime;spin.enabled=true;spin.z=16;
        }
        bool quiet=gun.name=="USP-S"||gun.name=="MP5-SD"||gun.name=="M4A1-S";
        float size=quiet?.053f:group==WeaponGroup.Shotguns?.25f:.16f;
        for(int i=0;i<3;i++)muzzle.Emit(new ParticleSystem.EmitParams{
            position=pos+anchor.forward*(size*i*.37f),velocity=anchor.forward*(1+i),
            startSize=size*(1-i*.19f),startLifetime=.057f-i*.006f,
            startColor=i==0?new Color(1,1,.74f):new Color(1,.56f,.12f,.83f)
        },1);
        if(scenery==0||gun.name=="R8 Revolver")return;
        brass.Emit(new ParticleSystem.EmitParams{
            position=anchor.TransformPoint(.045f,.069f,.05f),
            velocity=anchor.right*2.15f+Vector3.up*(1.5f+.37f*Mathf.Sin(actor.shots))-anchor.forward*.62f,
            startLifetime=.63f,startSize3D=new Vector3(.086f,.031f,.03f),
            startColor=group==WeaponGroup.Shotguns?new Color(.9f,.18f,.06f):new Color(1,.76f,.28f)
        },1);
    }

    void RegisterImpact(ShotHit hit){
        hit.timber=hit.surface&&hit.surface.name=="Madeira fina";
        hit.pole=hit.surface&&hit.surface.name==AltoDaBolaCover.PoleSurfaceName;
        hit.metal=hit.surface&&hit.surface.GetComponentInParent<MetalSurface>();
        if((WebHost||LanHost)&&markCount<pendingMarks.Length)pendingMarks[markCount++]=hit;
        if((hit.point-cam.transform.position).sqrMagnitude<3600)ShowShotImpact(hit);
    }
    void WriteVisuals(BinaryWriter w){
        map.panes.Write(w);
        w.Write((byte)markCount);
        for(int i=0;i<markCount;i++){
            var hit=pendingMarks[i];Put(w,hit.point);Put(w,hit.normal);w.Write((byte)(hit.trajectory?5:hit.timber?4:hit.blood?3:hit.metal?1:hit.pole?2:0));
        }
        markCount=0;
    }
    void ReadVisuals(BinaryReader r){
        map.panes.Read(r,this);
        int n=r.ReadByte();
        if(n>pendingMarks.Length)throw new InvalidDataException();
        for(int i=0;i<n;i++){
            var hit=new ShotHit{point=Get(r),normal=Get(r)};
            byte kind=r.ReadByte();hit.metal=kind==1;hit.pole=kind==2;hit.timber=kind==4;
            if(kind==5){NearMiss(hit.point,hit.normal);continue;}
            if((hit.point-cam.transform.position).sqrMagnitude<3600&&hit.normal.sqrMagnitude>.5f){
                if(kind==3)ShowBloodSpray(hit,-hit.normal);
                else ShowShotImpact(hit);
            }
        }
    }
    // The reticle replaces the local third-person model only while looking through the optic.
    readonly List<Renderer> sightParts=new();
    readonly Dictionary<Renderer,UnityEngine.Rendering.ShadowCastingMode> sightModes=new();
    void UpdateSightVisibility(){
        if(playing&&redDotActive&&hero&&hero.Alive&&!rules.ended){
            hero.GetComponentsInChildren(false,sightParts);
            foreach(var part in sightParts){
                if(part is not MeshRenderer&&part is not SkinnedMeshRenderer)continue;
                if(!sightModes.ContainsKey(part))sightModes.Add(part,part.shadowCastingMode);
                part.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }
        }else if(sightModes.Count>0){
            foreach(var pair in sightModes)if(pair.Key)pair.Key.shadowCastingMode=pair.Value;
            sightModes.Clear();sightParts.Clear();
        }
    }
    void LateUpdate(){UpdateSightVisibility();map?.panes.Flush();WeatherFrame();Film();DrawContacts();UpdateCareer();}
    readonly Queue<Transform> chips=new();
    Transform Chip(ShotHit hit){
        var chip=chips.Count>=12?chips.Dequeue():map.Part(round,Vector3.zero,new Vector3(.078f,.105f,.025f),"B7AC94",PrimitiveType.Sphere);
        chip.position=hit.point+hit.normal*.008f;chips.Enqueue(chip);return chip;
    }
    void BulletMark(ShotHit hit,bool pole){
        int limit=24+scenery*24;
        while(marks.Count>limit)Destroy(marks.Dequeue().gameObject);
        Transform mark;
        if(marks.Count==limit)mark=marks.Dequeue();
        else {
            mark=map.Part(round,Vector3.zero,Vector3.one,"282622",PrimitiveType.Sphere);
            mark.name="Impacto de disparo";
            mark.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        mark.localScale=hit.timber?new(.037f,.085f,.016f):pole?new(.048f,.063f,.02f):new(.077f,.077f,.016f);
        mark.SetPositionAndRotation(hit.point+hit.normal*(pole?.021f:.009f),Quaternion.LookRotation(hit.normal));
        marks.Enqueue(mark);
    }
}
}
