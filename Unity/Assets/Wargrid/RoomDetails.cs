using UnityEngine;
using System.Collections.Generic;
namespace Wargrid {
// Furniture accents share one palette. Solid cover always remains in the main batches.
internal sealed class RoomDetails:MonoBehaviour {
    readonly List<(Renderer renderer,Transform house,Vector3 extent,int side,int front)> rooms=new();
    readonly List<CombineInstance> boxes=new();
    readonly List<Vector2> uv=new();
    readonly Dictionary<string,int> indices=new();
    readonly Color32[] colors=new Color32[256];
    Mesh cube,rounded,cylinder;
    readonly Dictionary<Mesh,Vector2[]> coords=new();
    readonly List<Mesh> owned=new();
    internal readonly InteriorFloors floors=new();
    readonly List<(Bounds bounds,Vector3 lamp,Matrix4x4 inverse)> lights=new();
    Light glow;
    public void Lamp(Vector3 origin,Vector3 size,Vector3 pos){
        lights.Add((new Bounds(origin+Vector3.up*size.y*.5f,size),floors.lot.MultiplyPoint3x4(origin+pos),floors.lot.inverse));
    }
    static Mesh Cushion(){
        var mesh=new Mesh{name="Estofado"};
        var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
        foreach(var n in new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back}){
            var u=Mathf.Abs(n.y)>.5f?Vector3.forward:Vector3.up;
            var r=Vector3.Cross(u,n);
            for(int j=0;j<4;j++)for(int i=0;i<4;i++){
                float x=i==0?-.5f:i==3?.5f:i==1?-.34f:.34f;
                float y=j==0?-.5f:j==3?.5f:j==1?-.34f:.34f;
                var point=n*.5f+r*x+u*y;
                var core=new Vector3(Mathf.Clamp(point.x,-.34f,.34f),Mathf.Clamp(point.y,-.34f,.34f),Mathf.Clamp(point.z,-.34f,.34f));
                int k=v.Count;v.Add(core+(point-core).normalized*.16f);uv.Add(new Vector2(.5f+x,.5f+y));
                if(i<3&&j<3)tris.AddRange(new[]{k,k+1,k+5,k,k+5,k+4});
            }
        }
        mesh.SetVertices(v);mesh.SetTriangles(tris,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();return mesh;
    }
    Material finish;
    Texture2D palette;
    Camera view;
    float refresh;
    public void Setup(Mesh shape){
        cube=shape;view=Match.Instance?Match.Instance.SceneCamera:Camera.main;
        rounded=Cushion();
        var tmp=GameObject.CreatePrimitive(PrimitiveType.Cylinder);tmp.SetActive(false);
        cylinder=tmp.GetComponent<MeshFilter>().sharedMesh;Destroy(tmp);
        foreach(var m in new[]{cube,rounded,cylinder})coords[m]=m.uv;
        glow=new GameObject("Luz do cômodo").AddComponent<Light>();glow.transform.SetParent(transform,false);
        glow.type=LightType.Point;glow.color=new Color(1,.81f,.57f);glow.range=6.7f;glow.intensity=1.35f;
        glow.shadows=LightShadows.None;glow.renderMode=LightRenderMode.ForcePixel;glow.enabled=false;
        palette=new Texture2D(512,512,TextureFormat.RGBA32,false){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
        finish=new Material(Shader.Find("Standard")){mainTexture=palette,name="Detalhes de interiores"};
        finish.SetFloat("_Glossiness",.09f);
    }
    public void Add(Vector3 p,Vector3 size,string tint,int form=0,float angle=0){
        if(!indices.TryGetValue(tint,out int i)){
            i=indices.Count;
            ColorUtility.TryParseHtmlString("#"+tint,out var color);
            colors[i]=color;indices.Add(tint,i);
        }
        var shape=form==1?rounded:form==2?cylinder:cube;
        if(form==2)size.y*=.5f;
        boxes.Add(new CombineInstance{mesh=shape,transform=Matrix4x4.TRS(p,Quaternion.Euler(angle,0,0),size)});
        var start=new Vector2((i%16)*32+1,i/16*32+1);
        foreach(var t in coords[shape])uv.Add((start+30*t)/512);
    }
    public void Bake(Transform house,Vector3 extent,int side,int front,bool permanent=false){
        if(boxes.Count==0)return;
        var mesh=new Mesh{name=permanent?"Mobiliário":"Acabamentos"};
        if(uv.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.CombineMeshes(boxes.ToArray());mesh.SetUVs(0,uv);mesh.UploadMeshData(true);owned.Add(mesh);
        var obj=new GameObject(mesh.name);obj.transform.SetParent(house,false);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=obj.AddComponent<MeshRenderer>();r.sharedMaterial=finish;
        if(!permanent){
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            rooms.Add((r,house,extent,side,front));
        }
        boxes.Clear();uv.Clear();
    }
    public void Finish(){
        var texels=new Color32[512*512];
        for(int i=0;i<indices.Count;i++)for(int y=0;y<32;y++)for(int x=0;x<32;x++){
            Color col=colors[i];
            bool wood=col.r>col.b*1.3f&&col.g>col.b*1.09f&&col.g>col.r*.59f;
            float grain=wood?Mathf.PerlinNoise(i+x*.12f,y*.71f)*.21f-.1f:
                ((x+y)%2==0?.027f:-.027f);
            float edge=Mathf.Min(Mathf.Min(x,31-x),Mathf.Min(y,31-y));
            col*=1+grain-.15f*Mathf.Clamp01(1-edge/3);col.a=1;
            texels[(i/16*32+y)*512+i%16*32+x]=col;
        }
        palette.SetPixels32(texels);palette.Apply(false,true);
        floors.Bake(transform);
    }
    void LateUpdate(){
        if(Time.unscaledTime<refresh)return;
        refresh=Time.unscaledTime+.12f;
        if(!view)view=Camera.main;
        if(!view||!Match.Instance)return;
        float range=22+Match.Instance.SceneQuality*12;
        var eye=view.transform.position;
        glow.enabled=false;
        if(Match.Instance.SceneQuality>0)foreach(var room in lights){
            if(!room.bounds.Contains(room.inverse.MultiplyPoint3x4(eye)))continue;
            glow.transform.position=room.lamp;glow.enabled=true;break;
        }
        foreach(var room in rooms){
            var offset=room.house.InverseTransformPoint(eye);
            // Two solid walls and a solid ceiling. Only cull from the closed quadrant.
            bool hidden=offset.y>room.extent.y+.1f||
                (offset.x*room.side<room.extent.x-.3f&&offset.z*room.front<room.extent.z-.3f&&
                (offset.x*room.side< -room.extent.x-.2f||offset.z*room.front< -room.extent.z-.2f));
            bool visible=!hidden&&offset.sqrMagnitude<range*range;
            if(room.renderer.enabled!=visible)room.renderer.enabled=visible;
        }
    }
    void OnDestroy(){
        foreach(var mesh in owned)Destroy(mesh);
        floors.Dispose();if(rounded)Destroy(rounded);
        if(finish)Destroy(finish);if(palette)Destroy(palette);
    }
}
}
