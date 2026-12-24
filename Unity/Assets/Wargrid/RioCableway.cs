using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wargrid {
[DisallowMultipleComponent]
internal sealed class RioCableway:MonoBehaviour {
    static readonly Vector3 Sugarloaf=new(-113,0,132);
    static readonly Vector3 Urca=new(-49,0,150);
    const float SugarloafTop=87,UrcaTop=58;
    const float CrossingSeconds=29,DwellSeconds=3;
    readonly List<Mesh> meshes=new();
    readonly List<Material> materials=new();
    readonly Transform[] cabins=new Transform[4];
    Vector3 axis,side;
    Vector3 lower,middle,upper;
    float startTime;

    internal void Build(Material terrain,Color horizon){
        axis=(Sugarloaf-Urca).normalized;
        side=Vector3.Cross(Vector3.up,axis);
        lower=Urca-axis*58+Vector3.up*14;
        middle=Urca+Vector3.up*(UrcaTop+4);
        upper=Sugarloaf+Vector3.up*(SugarloafTop+4);
        var rock=new Material(terrain){name="Granito carioca e mata atlântica"};
        rock.SetFloat("_LandmarkRock",1);
        materials.Add(rock);
        Mountain("Pão de Açúcar",Sugarloaf,SugarloafTop,34,25,.46f,rock);
        Mountain("Morro da Urca",Urca,UrcaTop,37,26,.89f,terrain);

        var frame=Paint("Estrutura escura",new Color(.20f,.24f,.27f),horizon);
var roof=Paint("Coberturas claras",new Color(.87f,.84f,.74f),horizon);
        var glass=Paint("Vidros azulados",new Color(.15f,.32f,.39f),horizon);
        var white=Paint("Carroceria marfim",new Color(.99f,.95f,.82f),horizon);
        var red=Paint("Faixa vermelha",new Color(.81f,.12f,.095f),horizon);
        Station("Estação da Urca",middle,frame,roof,glass);
        Station("Estação do Pão de Açúcar",upper,frame,roof,glass);
        Station("Estação inferior",lower,frame,roof,glass);
        for(int route=0;route<2;route++)for(int lane=0;lane<2;lane++){
            int index=route*2+lane;
            var from=route==0?lower:middle;
            var to=route==0?middle:upper;
            float offset=lane==0?-3.05f:3.05f;
            var cable=new GameObject("Cabo suspenso");cable.transform.SetParent(transform,false);
            var line=cable.AddComponent<LineRenderer>();
            line.useWorldSpace=false;line.positionCount=25;line.widthMultiplier=.19f;
            line.sharedMaterial=frame;line.shadowCastingMode=ShadowCastingMode.Off;
            for(int i=0;i<line.positionCount;i++)line.SetPosition(i,OnCable(from,to,i/(float)(line.positionCount-1),offset));
            cabins[index]=Cabin(index,white,red,glass,frame);
        }
        startTime=Time.unscaledTime;
        SetMotion(0);
    }

    static Vector3 Sag(float t)=>Vector3.down*(4.2f*t*(1-t)*4);
    Vector3 OnCable(Vector3 from,Vector3 to,float t,float offset)=>Vector3.Lerp(from,to,t)+Sag(t)+side*offset;

    void Update()=>SetMotion(Time.unscaledTime-startTime);
    internal void SetMotion(float seconds){
        for(int route=0;route<2;route++){
            float leg=CrossingSeconds+DwellSeconds;
            float cycle=Mathf.Repeat(seconds+(route==0?.70f:.34f)*leg,2*leg);
            float phase=Mathf.Min(1,(cycle%leg)/CrossingSeconds);
            float t=Mathf.SmoothStep(0,1,cycle<leg?phase:1-phase);
            var from=route==0?lower:middle;
            var to=route==0?middle:upper;
            if(cabins[route*2])cabins[route*2].localPosition=OnCable(from,to,t,-3.05f);
            if(cabins[route*2+1])cabins[route*2+1].localPosition=OnCable(from,to,1-t,3.05f);
        }
    }

    void Mountain(string label,Vector3 center,float height,float width,float depth,float shoulder,Material material){
        const int slices=72,levels=24;
        var vertices=new Vector3[slices*(levels+1)];
        var triangles=new int[slices*levels*6];
        int face=0;
        for(int j=0;j<=levels;j++){
            float t=j/(float)levels;
            float taper=Mathf.Pow(Mathf.Max(.0001f,1-Mathf.Pow(t,2.1f)),shoulder);
            float foot=1+.19f*Mathf.Pow(1-t,5);
            for(int i=0;i<slices;i++){
                float a=i*2*Mathf.PI/slices;
                float rough=1+.085f*Mathf.Sin(a*3+.2f)+.046f*Mathf.Sin(a*7+t*5)+.036f*Mathf.Cos(a*11-t*3);
                float x=Mathf.Cos(a)*width*taper*foot*rough, z=Mathf.Sin(a)*depth*taper*foot*rough;
                vertices[j*slices+i]=center+axis*(x+(t-.5f)*7)+side*z+Vector3.up*(Mathf.Lerp(-11,height,t)+Mathf.Sin(a*3)*3.3f*taper*t);
                if(j==levels)continue;
                int b=j*slices+i,c=j*slices+(i+1)%slices;
                triangles[face++]=b;triangles[face++]=b+slices;triangles[face++]=c;
                triangles[face++]=c;triangles[face++]=b+slices;triangles[face++]=c+slices;
            }
        }
        var mesh=new Mesh{name=label};mesh.vertices=vertices;mesh.triangles=triangles;
        mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);
        var hill=new GameObject(label);hill.transform.SetParent(transform,false);Render(hill,mesh,material);
    }

    Material Paint(string label,Color tint,Color horizon){
        // Cableway colors remain legible against the existing distance fog.
        var material=new Material(Shader.Find("Sprites/Default")){name=label,color=Color.Lerp(tint,horizon,.13f)};
        materials.Add(material);return material;
    }

    void Station(string name,Vector3 terminal,Material frame,Material roof,Material glass){
        var station=new GameObject(name).transform;station.SetParent(transform,false);
        station.localPosition=terminal;station.localRotation=Quaternion.LookRotation(axis);
        Box(station,"Plataforma",new(0,-5,0),new(13,1,9),frame);
        Box(station,"Pavilhão envidraçado",new(0,-1.7f,0),new(11,5.6f,7),glass);
        Box(station,"Marquise",new(0,1.25f,0),new(13.6f,.65f,8.6f),roof);
        for(int s=-1;s<=1;s+=2)Box(station,"Pilar",new(s*5.8f,-1.75f,0),new(.52f,6.2f,7.5f),frame);
    }

    Transform Cabin(int index,Material white,Material red,Material glass,Material frame){
        var cabin=new GameObject("Bondinho clássico "+(index+1)).transform;
        cabin.SetParent(transform,false);cabin.localRotation=Quaternion.LookRotation(axis);
        var body=Hull();meshes.Add(body);
        void Band(string name,float y,float height,float width,float length,Material material){
            var band=new GameObject(name);band.transform.SetParent(cabin,false);
            band.transform.localPosition=new(0,y,0);band.transform.localScale=new(width,height,length);
            Render(band,body,material);
        }
        Band("Base marfim",-4.49f,.92f,4.7f,6.0f,white);
        Band("Faixa clássica",-3.89f,.63f,4.85f,6.12f,red);
        Band("Janelas panorâmicas",-2.99f,1.59f,4.78f,6.06f,glass);
Band("Teto marfim",-2.08f,.44f,4.94f,6.19f,white);
        for(int s=-1;s<=1;s+=2){
            Box(cabin,"Montante da janela",new(2.38f*s,-3,0),new(.1f,1.65f,.18f),white);
            Box(cabin,"Montante da janela",new(0,-3,2.99f*s),new(.18f,1.65f,.1f),white);
        }
        Box(cabin,"Haste suspensa",new(0,-.96f,0),new(.38f,2,.38f),frame);
        Box(cabin,"Carro de roldanas",new(0,-.12f,0),new(.72f,.39f,1.32f),frame);
        return cabin;
    }

    static Mesh Hull(){
        var rim=new Vector2[]{new(-.32f,-.5f),new(.32f,-.5f),new(.5f,-.32f),new(.5f,.32f),new(.32f,.5f),new(-.32f,.5f),new(-.5f,.32f),new(-.5f,-.32f)};
        var verts=new Vector3[18];var faces=new List<int>();
        for(int i=0;i<8;i++){
            int j=(i+1)%8;
            verts[i]=new(rim[i].x,-.5f,rim[i].y);verts[i+8]=new(rim[i].x,.5f,rim[i].y);
            faces.AddRange(new[]{i,i+8,j,j,i+8,j+8,16,i,j,17,j+8,i+8});
        }
        verts[16]=Vector3.down*.5f;verts[17]=Vector3.up*.5f;
        var mesh=new Mesh{name="Cabine octogonal"};mesh.vertices=verts;mesh.triangles=faces.ToArray();mesh.RecalculateNormals();return mesh;
    }

    Mesh cube;
    void Box(Transform parent,string name,Vector3 at,Vector3 size,Material material){
        if(!cube)cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        var part=new GameObject(name);part.transform.SetParent(parent,false);
        part.transform.localPosition=at;part.transform.localScale=size;Render(part,cube,material);
    }
    static void Render(GameObject obj,Mesh mesh,Material material){
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=obj.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;
        renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
    }
    void OnDestroy(){
        foreach(var mesh in meshes)if(mesh)Destroy(mesh);
        foreach(var material in materials)if(material)Destroy(material);
    }
}
}
