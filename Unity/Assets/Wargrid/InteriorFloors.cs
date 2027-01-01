using UnityEngine;
using System.Collections.Generic;
namespace Wargrid {
// One atlas for all floors. The stair opening belongs to the flight BELOW the landing.
internal sealed class InteriorFloors {
    internal Matrix4x4 lot=Matrix4x4.identity;
    const int Tile=112, Columns=12, Width=Tile*Columns;
    Color32[] pixels=new Color32[Width*Width];
    readonly List<Vector3> vertices=new();
    readonly List<Vector2> uv=new();
    readonly List<int>[] surfaces={new(),new(),new()};
    readonly List<Vector2> detailUV=new();
    readonly List<Bounds> shades=new();
    int index;
    Mesh mesh;
    readonly Material[] materials=new Material[3];
    Texture2D texture;
    public void Shade(Vector3 at,Vector3 size)=>shades.Add(new Bounds(at,size));
    public void Floor(Vector3 origin,float width,float depth,int level,int style,int front,float wallZ,float opening){
        if(index>=Columns*Columns)throw new System.InvalidOperationException("Atlas de pisos esgotado");
        int ox=index%Columns*Tile,oy=index/Columns*Tile;
        float hx=width*.5f-.24f,hz=depth*.5f-.24f;
        bool wood=style==2||style==5||style==7;
        bool cement=style==4||style==3;
        Color baseColor=wood?new(.74f,.51f,.32f):cement?new(.59f,.58f,.54f):new(.87f,.83f,.72f);
        for(int j=0;j<Tile;j++)for(int i=0;i<Tile;i++){
            float x=(i/(Tile-1f)*2-1)*hx,z=(j/(Tile-1f)*2-1)*hz;
            var color=baseColor*(.9f+.13f*Mathf.PerlinNoise(23+x,30+z));
            float edge=Mathf.Min(hx-Mathf.Abs(x),hz-Mathf.Abs(z));
            if(Mathf.Abs(x)>opening&&Mathf.Abs(x)<hx-1.62f)edge=Mathf.Min(edge,Mathf.Abs(z-wallZ));
            float ao=.6f+.4f*Mathf.Clamp01(edge*1.8f);
            float r=x*x+(z-front*1.4f)*(z-front*1.4f);
            float glow=1/(1+r*.18f);
            color*=ao;
            color*=new Color(1+.25f*glow,1+.16f*glow,1+.05f*glow);
            color.a=1;
            pixels[(oy+j)*Width+ox+i]=color;
        }
        foreach(var shadow in shades){
            var c=shadow.center;var e=shadow.extents;
            int left=Mathf.Max(0,(int)((c.x-e.x-.55f+hx)*.5f/hx*(Tile-1)));
            int bottom=Mathf.Max(0,(int)((c.z-e.z-.55f+hz)*.5f/hz*(Tile-1)));
            for(int j=bottom;j<Tile;j++){
                float z=(j/(Tile-1f)*2-1)*hz;
                if(z>c.z+e.z+.55f)break;
                for(int i=left;i<Tile;i++){
                    float x=(i/(Tile-1f)*2-1)*hx;
                    if(x>c.x+e.x+.55f)break;
                    float dx=Mathf.Max(0,Mathf.Abs(x-c.x)-e.x),dz=Mathf.Max(0,Mathf.Abs(z-c.z)-e.z);
                    int id=(oy+j)*Width+ox+i;
                    Color col=pixels[id];col*=1-.49f*Mathf.Pow(Mathf.Clamp01(1-2*Mathf.Sqrt(dx*dx+dz*dz)),2);
                    col.a=1;pixels[id]=col;
                }
            }
        }
        shades.Clear();
        var triangles=surfaces[wood?0:cement?1:2];
        void Point(float x,float z){
            detailUV.Add(new Vector2(x+hx,z+hz)/(wood?2.88f:cement?3.2f:2.56f));
            vertices.Add(lot.MultiplyPoint3x4(origin+new Vector3(x,level*Morro.FloorHeight+.009f,z)));
            uv.Add(new Vector2(ox+1+(Tile-2)*(.5f+.5f*x/hx),oy+1+(Tile-2)*(.5f+.5f*z/hz))/Width);
        }
        void Quad(float l,float r,float b,float t){
            int n=vertices.Count;
            Point(l,b);Point(l,t);Point(r,t);Point(r,b);
            triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
        }
        if(level==0)Quad(-hx,hx,-hz,hz);
        else {
            Quad(-hx,hx,-hz,-2.55f);Quad(-hx,hx,2.55f,hz);
            Quad(level%2==1?-hx+1.62f:-hx,level%2==1?hx:hx-1.62f,-2.55f,2.55f);
        }
        index++;
    }
    public void Bake(Transform root){
        texture=new Texture2D(Width,Width,TextureFormat.RGBA32,true){name="Pisos e sombras de contato",anisoLevel=4};
        texture.SetPixels32(pixels);texture.Apply(true,true);pixels=null;
        for(int k=0;k<3;k++){
            var mat=materials[k]=new Material(Resources.Load<Shader>("InteriorFloor")){mainTexture=texture};
            mat.SetTexture("_DetailTex",Pattern(k));
        }
        mesh=new Mesh{name=texture.name,subMeshCount=3};
        mesh.SetVertices(vertices);
        for(int k=0;k<3;k++)mesh.SetTriangles(surfaces[k],k);
        mesh.SetUVs(0,uv);mesh.SetUVs(1,detailUV);
        mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.UploadMeshData(true);
        var obj=new GameObject(texture.name);obj.transform.SetParent(root,false);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=obj.AddComponent<MeshRenderer>();renderer.sharedMaterials=materials;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    // High frequency detail repeats independently of the baked contact shadows.
    static Texture2D Pattern(int id){
        const int n=256;
        var tile=new Texture2D(n,n,TextureFormat.RGBA32,true,true){anisoLevel=4,filterMode=FilterMode.Trilinear};
        var data=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            int step=id==0?32:id==1?128:64;
            int row=x/step,shift=id==0?(row%3)*43:0;
            int course=id==0?128:step;
            int z=(y+shift)%n;
            float seam=Mathf.Min(x%step,z%course);
            float grain=Mathf.PerlinNoise(x*(id==0?.6f:.11f),y*(id==0?.034f:.11f));
            float shade=.5f+(grain-.5f)*(id==0?.18f:.065f);
            if(id==0)shade+=.09f*(Mathf.Repeat(row*.73f+z/course*.47f,1)-.5f);
            else if(id==2&&(row+z/course)%2==1)shade-=.039f;
            if(seam<1)shade*=id==1?.81f:.63f;
            else if(seam==1)shade+=.035f;
            data[y*n+x]=new Color(shade,shade,shade,1);
        }
        tile.SetPixels32(data);tile.Apply(true,true);return tile;
    }
    public void Dispose(){
        Object.Destroy(mesh);Object.Destroy(texture);
        foreach(var mat in materials)if(mat){Object.Destroy(mat.GetTexture("_DetailTex"));Object.Destroy(mat);}
    }
}
}
