using UnityEngine;
using UnityEngine.Rendering;

namespace Wargrid {
[DisallowMultipleComponent]
public sealed class CaixaDagua : MonoBehaviour {
    static Material water;
    ParticleSystem leak;

    public static void Build(Morro map,Transform parent,Vector3 p,float diameter){
        var tank=new GameObject("Caixa d’água").AddComponent<CaixaDagua>();
        tank.transform.SetParent(parent,false);
        tank.transform.position=p;
        var shell=map.Part(tank.transform,new(0,.65f,0),new(diameter,.59f,diameter),"2F5680",PrimitiveType.Cylinder);
        shell.name="Casco da caixa d’água";
        shell.gameObject.layer=Morro.Wall;
        shell.gameObject.AddComponent<MeshCollider>().sharedMesh=shell.GetComponent<MeshFilter>().sharedMesh;
        var lid=map.Part(tank.transform,new(0,1.25f,0),new(diameter*1.045f,.074f,diameter*1.045f),"284766",PrimitiveType.Cylinder);
        lid.gameObject.layer=Morro.Wall;
        lid.gameObject.AddComponent<MeshCollider>().sharedMesh=lid.GetComponent<MeshFilter>().sharedMesh;
        for(int i=0;i<3;i++)map.Part(tank.transform,new(0,.27f+.32f*i,0),new(diameter*1.015f,.023f,diameter*1.015f),"3A6590",PrimitiveType.Cylinder);
    }

    public void Puncture(Vector3 point,Vector3 normal,Transform round){
        if(leak&&leak.gameObject.activeInHierarchy)return;
        if(!water){
            const int size=32;
            var mask=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Gota d’água",wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                var uv=new Vector2((x+.5f)/size-.5f,(y+.5f)/size-.5f)*2;
                pixels[y*size+x]=new Color32(255,255,255,(byte)(255*Mathf.Pow(Mathf.Clamp01(1-uv.sqrMagnitude),1.6f)));
            }
            mask.SetPixels32(pixels);mask.Apply(false,true);
            water=new Material(Shader.Find("Sprites/Default")){name="Partículas de água",mainTexture=mask};
        }
        var outlet=new GameObject("Vazamento de água");
        outlet.transform.SetParent(round,false);
        outlet.transform.SetPositionAndRotation(point+normal*.05f,Quaternion.LookRotation(normal));
        leak=outlet.AddComponent<ParticleSystem>();
        leak.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=leak.main;
        main.duration=7f;main.loop=false;main.playOnAwake=false;main.maxParticles=240;
        main.startLifetime=new ParticleSystem.MinMaxCurve(.48f,.92f);
        main.startSpeed=new ParticleSystem.MinMaxCurve(2.7f,4.6f);
        main.startSize=new ParticleSystem.MinMaxCurve(.045f,.104f);
        main.startColor=new ParticleSystem.MinMaxGradient(new Color(.54f,.82f,1,.68f),new Color(.91f,.98f,1,.92f));
        main.gravityModifier=.85f;main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.stopAction=ParticleSystemStopAction.Destroy;
        var shape=leak.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=9;shape.radius=.025f;
        var emission=leak.emission;
        emission.rateOverTime=new ParticleSystem.MinMaxCurve(175,AnimationCurve.EaseInOut(0,1,1,.15f));
        var renderer=outlet.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=water;renderer.renderMode=ParticleSystemRenderMode.Stretch;
        renderer.lengthScale=1.7f;renderer.velocityScale=.12f;
        renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        leak.Play();
    }
}
}
