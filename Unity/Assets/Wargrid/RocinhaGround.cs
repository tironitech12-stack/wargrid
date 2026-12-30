using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wargrid {
internal sealed class RocinhaGround:MonoBehaviour {
    enum Surface { Earth, Asphalt, Repair, Concrete, Pavers, TurfDark, TurfLight }
    readonly List<Object> assets=new();
    readonly Dictionary<Surface,Patch> patches=new();
    readonly List<(Surface surface,Rect rect,float priority)> zones=new();
    static readonly float[] RepeatSize={5,7,7,3.6f,2.4f,3.2f,3.2f};
    static readonly string[] Labels={"Terra batida e saibro","Asfalto da via principal","Remendos de asfalto","Cimento dos becos e calçadas","Bloquetes do largo","Grama da quadra — faixa escura","Grama da quadra — faixa clara"};
    const float DirtY=-.017f,RoadY=-.012f,WalkY=-.008f,DetailY=-.004f;

    internal static RocinhaGround Build(Transform parent){
        var root=new GameObject("Pisos da Rocinha");root.transform.SetParent(parent,false);
        var ground=root.AddComponent<RocinhaGround>();ground.Layout();ground.Bake();return ground;
    }

    void Layout(){
        Rect(Surface.Earth,0,0,172,164,DirtY);
        // Keep the same field footprint and leave the existing game markings above the turf.
        for(int i=0;i<14;i++)Rect(i%2==0?Surface.TurfDark:Surface.TurfLight,0,-26+4*i,38,4,0);
        for(int s=-1;s<=1;s+=2){
            // The two continuous lanes run between existing rows of houses.
            Rect(Surface.Asphalt,s*38.5f,0,6.5f,156,RoadY);
            Rect(Surface.Concrete,s*34.65f,0,1.15f,155,WalkY);
            Rect(Surface.Concrete,s*42.35f,0,1.15f,155,WalkY);
            Rect(Surface.Concrete,s*57.6f,0,4.7f,153,WalkY);
            Rect(Surface.Pavers,s*22,0,3.7f,54,WalkY);
            Rect(Surface.Pavers,s*76.9f,0,4.0f,150,WalkY);
            for(int k=-1;k<=1;k+=2){
                Rect(Surface.Concrete,0,k*30.6f,37,4.0f,WalkY);
                Rect(Surface.Concrete,s*61,k*24,38,4.6f,WalkY);
                Rect(Surface.Concrete,s*59,k*45.1f,40,4.1f,WalkY);
                Rect(Surface.Pavers,s*24,k*63,16,12,WalkY);
                Rect(Surface.Asphalt,s*22,k*39,28,5.3f,RoadY);
                for(int i=0;i<6;i++){
                    float z=k*(8.5f+i*11.1f);
                    float x=s*(38.5f+Mathf.Sin(i*8.7f+k)*1.62f);
                    if(Mathf.Abs(z)>74)continue;
                    BrokenPatch(Surface.Repair,x,z,0.9f+(i%3)*.34f,1.25f+(i%4)*.47f,DetailY,i+s*4+k*7);
                }
                // Narrow bands of dirt collect beside the paving rather than covering whole blocks.
                for(int i=0;i<4;i++)BrokenPatch(Surface.Earth,s*(22.9f+i*.19f),k*(5+i*5.6f),.59f,1.45f,DetailY,i*13+s+k);
            }
        }
        for(int s=-1;s<=1;s+=2)Rect(Surface.Concrete,0,s*57.4f,18,5.2f,WalkY);
        TileZones();
    }

    void TileZones(){
        var xEdges=new SortedSet<float>();var zEdges=new SortedSet<float>();
        foreach(var zone in zones){
            xEdges.Add(zone.rect.xMin);xEdges.Add(zone.rect.xMax);
            zEdges.Add(zone.rect.yMin);zEdges.Add(zone.rect.yMax);
        }
        var xs=new List<float>(xEdges);var zs=new List<float>(zEdges);
        for(int j=1;j<zs.Count;j++)for(int i=1;i<xs.Count;i++){
            var center=new Vector2((xs[i-1]+xs[i])*.5f,(zs[j-1]+zs[j])*.5f);
            float best=float.NegativeInfinity;Surface surface=Surface.Earth;
            foreach(var zone in zones)if(zone.priority>=best&&zone.rect.Contains(center)){
                best=zone.priority;surface=zone.surface;
            }
            if(float.IsNegativeInfinity(best))continue;
            EmitRect(surface,xs[i-1],xs[i],zs[j-1],zs[j],best==0?0:-.02f);
        }
        zones.Clear();
    }

    Patch For(Surface surface){
        if(!patches.TryGetValue(surface,out var patch))patches[surface]=patch=new Patch();
        return patch;
    }
    void Rect(Surface surface,float x,float z,float width,float depth,float priority){
        zones.Add((surface,new Rect(x-width*.5f,z-depth*.5f,width,depth),priority));
    }
    void EmitRect(Surface surface,float l,float r,float b,float t,float y){
        var patch=For(surface);int i=patch.Vertices.Count;
        patch.Vertices.Add(new(l,y,b));patch.Vertices.Add(new(l,y,t));
        patch.Vertices.Add(new(r,y,t));patch.Vertices.Add(new(r,y,b));
        patch.Triangles.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
    }
    void BrokenPatch(Surface surface,float x,float z,float rx,float rz,float y,int seed){
        var patch=For(surface);int center=patch.Vertices.Count;
        patch.Vertices.Add(new(x,y,z));
        const int edges=9;
        for(int i=0;i<edges;i++){
            float a=i*2*Mathf.PI/edges;
            float uneven=.73f+.3f*Random01(i,seed);
            patch.Vertices.Add(new(x+Mathf.Cos(a)*rx*uneven,y,z+Mathf.Sin(a)*rz*uneven));
            patch.Triangles.Add(center);patch.Triangles.Add(center+1+(i+1)%edges);patch.Triangles.Add(center+1+i);
        }
    }

    internal Texture Concrete {get;private set;}
    void Bake(){
        var shader=GraphicsSettings.currentRenderPipeline?Shader.Find("Universal Render Pipeline/Lit"):Shader.Find("Standard");
        var turf=TextureFor(Surface.TurfDark);
        foreach(var pair in patches){
            var surface=pair.Key;var batch=pair.Value;int id=(int)surface;
            var mesh=new Mesh{name=Labels[id]};assets.Add(mesh);
            var uv=new List<Vector2>(batch.Vertices.Count);
            foreach(var p in batch.Vertices)uv.Add(new(p.x/RepeatSize[id],p.z/RepeatSize[id]));
            mesh.SetVertices(batch.Vertices);mesh.SetTriangles(batch.Triangles,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateTangents();
            var material=new Material(shader){name=Labels[id]};assets.Add(material);
            material.mainTexture=surface==Surface.TurfDark||surface==Surface.TurfLight?turf:TextureFor(surface);
            if(surface==Surface.Concrete)Concrete=material.mainTexture;
            Match.Instance?.relief?.Bind(material);
            material.color=surface==Surface.TurfLight?Color.white:surface==Surface.TurfDark?new Color(.81f,.89f,.82f):Color.white;
            material.SetFloat("_Glossiness",.06f);material.SetFloat("_Smoothness",.06f);
            var ground=new GameObject(Labels[id]);ground.transform.SetParent(transform,false);
            ground.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=ground.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
    }

    Texture2D TextureFor(Surface surface){
        const int size=256;
        var tex=new Texture2D(size,size,TextureFormat.RGBA32,true){name=Labels[(int)surface]+" — cor",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=8};
        assets.Add(tex);
        var pixels=new Color32[size*size];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            float u=(x+.5f)/size,v=(y+.5f)/size;
            float macro=Tile(u,v,6,5,13),grain=Random01(x,y),mottle=Tile(u,v,31,29,81);
            float grit=(grain-.5f)*.075f+(mottle-.5f)*.12f;
            Color color;
            switch(surface){
                case Surface.Earth:
                    color=Color.Lerp(new(.37f,.24f,.16f),new(.63f,.47f,.30f),macro);
                    if(grain>.956f&&mottle>.39f)color=Color.Lerp(color,new(.61f,.58f,.47f),.64f);
                    if(macro>.65f&&mottle>.49f)color=Color.Lerp(color,new(.29f,.34f,.17f),.32f);
                    break;
                case Surface.Asphalt:
                case Surface.Repair:
                    bool repair=surface==Surface.Repair;
                    color=Color.Lerp(repair?new(.13f,.14f,.15f):new(.235f,.24f,.245f),repair?new(.30f,.31f,.32f):new(.39f,.39f,.38f),macro);
                    float oil=Mathf.InverseLerp(.56f,.79f,Tile(u,v,4,7,98)+.08f*(grain-.5f));
                    float gritPatch=Tile(u,v,21,18,42);
                    color*=1-.32f*oil-.12f*gritPatch;
                    if(grain>.87f&&gritPatch>.62f)color*=1.35f;
                    if(grain>.925f)color=Color.Lerp(color,new(.60f,.58f,.51f),.35f*mottle);
                    if(!repair){
                        float warp=Tile(u,v,5,3,53);
                        float fracture=Mathf.Abs(Tile(u,v,13,10,21)-.50f);
                        if(warp>.58f&&fracture<.032f)color*=Mathf.Lerp(.67f,1,fracture/.032f);
                    }
                    break;
                case Surface.Concrete:
                    float jointU=PeriodicDistance(u*3+.024f*(mottle-.5f));
                    float jointV=PeriodicDistance(v*3+.018f*(mottle-.5f));
                    color=Color.Lerp(new(.43f,.40f,.35f),new(.67f,.64f,.57f),macro);
                    float seam=Mathf.Min(jointU,jointV);
                    if(seam<.07f&&mottle+.21f*grain>.7f)color*=.66f+grain*.24f;
                    if(seam<.024f)color*=Mathf.Lerp(.60f,1,seam/.024f);
                    if(Tile(u,v,5,17,291)>.59f)color=Color.Lerp(color,new(.38f,.37f,.28f),.34f);
                    break;
                case Surface.Pavers:
                    float row=v*12;int j=Mathf.FloorToInt(row);
                    float course=u*8+(j%2)*.5f;int i=Mathf.FloorToInt(course)%8;
                    float dy=PeriodicDistance(row),dx=PeriodicDistance(course);
                    float edge=Mathf.Min(dx,dy)+(mottle-.5f)*.088f;
                    float tone=Random01(i+33,j+3);
                    var block=Color.Lerp(new(.41f,.36f,.30f),new(.61f,.59f,.53f),tone);
                    if(tone>.86f)block=Color.Lerp(block,new(.58f,.38f,.29f),.42f);
                    block*=.87f+macro*.22f;
                    var mortar=Color.Lerp(new(.25f,.23f,.18f),new(.33f,.34f,.22f),macro);
                    color=Color.Lerp(mortar,block,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.025f,.086f,edge)));
                    if(edge>.060f&&edge<.105f&&PeriodicDistance(course-.1f)<.20f)color*=1.07f;
                    break;
                default:
                    float blades=Tile(u,v,174,56,211);
                    float nap=Tile(u,v,40,126,221);
                    blades=.56f*blades+.24f*nap+.20f*mottle;
                    float dry=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.61f,.78f,macro*.76f+mottle*.24f));
                    color=Color.Lerp(new(.08f,.26f,.11f),new(.39f,.59f,.23f),blades);
                    color=Color.Lerp(color,new(.57f,.47f,.25f),dry*.52f);
                    grit*=.87f;
                    break;
            }
            pixels[y*size+x]=new Color(color.r+grit,color.g+grit,color.b+grit,1);
        }
        Match.Instance?.relief?.Register(tex,pixels);
        tex.SetPixels32(pixels);tex.Apply(true,true);return tex;
    }
    static float PeriodicDistance(float a)=>Mathf.Abs(a-Mathf.Round(a));
    static float Tile(float u,float v,float sx,float sy,float seed){
        float x=u*sx+seed,y=v*sy+8.23f;
        return Mathf.Lerp(Mathf.Lerp(Mathf.PerlinNoise(x,y),Mathf.PerlinNoise(x-sx,y),u),
            Mathf.Lerp(Mathf.PerlinNoise(x,y-sy),Mathf.PerlinNoise(x-sx,y-sy),u),v);
    }
    static float Random01(int x,int y){
        unchecked{
            uint h=(uint)x*0x8DA6B343u^(uint)y*0xD8163841u;h=(h^(h>>13))*0x85EBCA6Bu;
            return ((h^(h>>16))&65535u)/65535f;
        }
    }
    void OnDestroy(){foreach(var asset in assets)if(asset)Destroy(asset);}
    sealed class Patch {
        internal readonly List<Vector3> Vertices=new();
        internal readonly List<int> Triangles=new();
    }
}
}
