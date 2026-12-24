using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;

namespace Wargrid {
public sealed class Morro {
    public static readonly Vector3[] Sites={new(-38,0,-24),new(38,0,-24),new(-38,0,24),new(38,0,24),new(-65,0,0),new(65,0,0)};
    public static readonly string[] Names={"A","B","C","D","N1","N2"};
    public static Vector3 Spawn(int team,int index)=>new((index%8-3.5f)*3,0,(team==0?-1:1)*(69+index/8*3));
    public const int Wall=8, Body=9;
    public const int Mask=1<<Wall;
    readonly Dictionary<string,Material> materials=new();
    readonly Dictionary<string,List<CombineInstance>> parts=new();
    readonly Transform root;
    readonly Mesh cube;
    readonly System.Random rnd=new(227);
    readonly string[] colors={"C57553","C69268","EBCE9C","CB7447","65A4A1","D9973E","A05F4E","AAC3BB","E6AC78","9DADA6","D67A63"};
    static Texture2D plaster;
    static Texture2D coverWood;
    public Material Paint(string hex){
        if(materials.TryGetValue(hex,out var m))return m;
        m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
        bool house=hex.StartsWith("H"),wood=hex.StartsWith("W");
        ColorUtility.TryParseHtmlString("#"+(house||wood?hex.Substring(1):hex),out var color);
        m.color=color;m.SetFloat("_Smoothness",.04f);m.SetFloat("_Glossiness",.05f);m.enableInstancing=true;
        if(house){
            if(plaster==null)plaster=Resources.Load<Texture2D>("HousePlaster");
            m.mainTexture=plaster;
            m.mainTextureScale=new Vector2(2,2);
        }
        if(wood){
            if(coverWood==null)coverWood=Resources.Load<Texture2D>("CoverWood");
            m.color=color*1.7f;
            m.mainTexture=coverWood;
        }
        materials[hex]=m;return m;
    }
    public Transform Part(Transform parent,Vector3 p,Vector3 size,string color,PrimitiveType type=PrimitiveType.Cube){
        var o=GameObject.CreatePrimitive(type);
        var col=o.GetComponent<Collider>();col.enabled=false;Object.Destroy(col);
        o.transform.SetParent(parent,false);o.transform.localPosition=p;o.transform.localScale=size;
        o.GetComponent<Renderer>().sharedMaterial=Paint(color);return o.transform;
    }
    void Block(Vector3 p,Vector3 size,string c,bool solid=false,float roll=0){
        if(!parts.TryGetValue(c,out var list))parts[c]=list=new();
        list.Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(p,Quaternion.Euler(0,0,roll),size)});
        if(!solid)return;
        var o=new GameObject("Parede"){layer=Wall};o.transform.SetParent(root);o.transform.position=p;
        o.AddComponent<BoxCollider>().size=size;
    }
    void House(float x,float z,float w,float d,int floors,float y=0,bool distant=false){
        float h=floors*3;
        var p=new Vector3(x,y,z);
        string facade="H"+colors[rnd.Next(colors.Length)];
        bool rooftopTank=rnd.Next(3)!=0;
        int front=z>0?-1:1;
        if(distant){
            Block(p+Vector3.up*h/2,new(w,h,d),facade);
            Block(p+Vector3.up*h,new(w+.32f,.26f,d+.32f),"C1B3A0");
            if(rooftopTank)Block(p+new Vector3(w*.22f,h+.65f,0),new(1.65f,1.25f,1.55f),"305276");
            for(int j=0;j<floors;j++)for(int k=-1;k<=1;k++){
                string tint=rnd.Next(6)==0?"FFCF79":"30404B";
                Block(p+new Vector3(k*w*.31f,1.65f+3*j,front*(d/2+.04f)),new(1.35f,1.27f,.1f),tint);
            }
            return;
        }

        const float wall=.24f, doorway=1.8f, doorHeight=2.24f, slab=.19f;
        const float stairWidth=1.62f, run=5.10f, guard=.92f;
        const int steps=16;
        float face=d/2-wall/2, side=w/2-wall/2;
        float endZone=(d-run)/2;
        void Piece(float px,float py,float pz,float width,float height,float depth,string color,bool solid=true)=>
            Block(p+new Vector3(px,py,pz),new(width,height,depth),color,solid);

        Piece(-side,h/2,0,wall,h,d,facade);
        Piece(side,h/2,0,wall,h,d,facade);
        Piece(0,h/2,-front*face,w-2*wall,h,wall,facade);
        float jamb=(w-2*wall-doorway)/2;
        for(int sign=-1;sign<=1;sign+=2){
            Piece(sign*(doorway+jamb)/2,h/2,front*face,jamb,h,wall,facade);
            Piece(sign*(doorway/2+.065f),doorHeight/2,front*d/2,.13f,doorHeight,.08f,"55463D",false);
        }
        Piece(0,(h+doorHeight)/2,front*face,doorway,h-doorHeight,wall,facade);
        Piece(0,doorHeight+.07f,front*d/2,doorway+.24f,.14f,.1f,"55463D",false);
        Piece(0,-.028f,0,w,.056f,d,"B7AEA0",false);

        for(int j=0;j<floors;j++){
            float floor=3*j, landing=floor+3;
            int stairSide=j%2==0?-1:1;
            float inner=w/2-wall-stairWidth;
            float stairX=stairSide*(inner+stairWidth/2);
            string floorColor=j==floors-1?"C1B3A0":"DFBE98";
            Piece(stairSide*(inner-w/2)/2,landing-slab/2,0,inner+w/2,slab,d,floorColor);
            for(int s=-1;s<=1;s+=2)
                Piece(stairX,landing-slab/2,s*(run+endZone)/2,stairWidth,slab,endZone,floorColor);
            Piece(stairSide*(inner-.055f),landing+guard/2,0,.11f,guard,run,"8B6953");
            int direction=-front;
            float tread=run/steps;
            for(int i=0;i<steps;i++){
                float top=(i+1)*3f/steps;
                float stepZ=direction*(-run/2+(i+.5f)*tread);
                Piece(stairX,floor+top/2,stepZ,stairWidth,top,tread+.002f,i%2==0?"AAA093":"B5AA9B");
            }
            // Mobília fora dos dois corredores laterais e do eixo da entrada.
            float furnitureX=-stairSide*w*.22f;
            Piece(furnitureX,floor+.42f,-front*.68f,.72f,.84f,1.46f,"765A47");
            Piece(furnitureX,floor+.87f,-front*.68f,.78f,.06f,1.51f,"C9B39A",false);
            Piece(furnitureX,floor+.29f,front*1.1f,.76f,.58f,1.75f,"536B68");
            Piece(furnitureX-stairSide*.17f,floor+.80f,front*1.1f,.31f,.45f,1.75f,"647D78");
            for(int k=-1;k<=1;k++){
                string tint=rnd.Next(6)==0?"FFCF79":"30404B";
                if(j!=0||k!=0)
                    Piece(k*w*.31f,1.65f+floor,front*(d/2+.04f),1.35f,1.27f,.1f,tint,false);
                Piece(-Mathf.Sign(x)*(w/2+.04f),1.65f+floor,k*d*.31f,.1f,1.2f,1.45f,tint,false);
            }
        }
        for(int s=-1;s<=1;s+=2){
            Piece(0,h+.40f,s*face,w,.80f,wall,facade);
            Piece(s*side,h+.40f,0,wall,.80f,d-2*wall,facade);
        }
        if(rooftopTank)Piece(w*.22f,h+.625f,0,1.65f,1.25f,1.55f,"305276");
        Piece(0,2.55f,front*(d/2+.55f),w*.65f,.13f,1.15f,rnd.Next(2)==0?"177D7E":"B6422C",false);
    }
    public Morro(Transform parent){
        root=new GameObject("Alto da Bola").transform;root.SetParent(parent);
        var temp=GameObject.CreatePrimitive(PrimitiveType.Cube);cube=temp.GetComponent<MeshFilter>().sharedMesh;temp.SetActive(false);Object.Destroy(temp);
        Block(new(0,-.32f,0),new(172,.6f,164),"AC9B85",true);
        for(int i=0;i<14;i++)Block(new(0,-.02f,-26+4*i),new(38,.04f,4),i%2==0?"337347":"407F51");
        for(int s=-1;s<=1;s+=2){
            Block(new(18*s,.02f,0),new(.16f,.035f,54),"F4F1DE");
            Block(new(0,.02f,27*s),new(36,.035f,.16f),"F4F1DE");
            Block(new(0,.02f,20*s),new(17,.035f,.16f),"F4F1DE");
            for(int k=-1;k<=1;k+=2){
                Block(new(k*8.5f,.02f,23.5f*s),new(.16f,.035f,7),"F4F1DE");
                Block(new(k*3,1.25f,s*27),new(.16f,2.5f,.16f),"F7F4EB",true);
            }
            Block(new(0,2.5f,27*s),new(6.2f,.16f,.16f),"FFFFFF");
            for(int k=-9;k<=9;k++)Block(new(k/3f,1.2f,28*s),new(.025f,2.4f,.025f),"F7F4EB");
            for(int j=0;j<7;j++)Block(new(0,j*.4f,28*s),new(6,.025f,.025f),"F7F4EB");
            for(int j=-2;j<=2;j++){
                float z=j*11;
                Block(new(s*19,2.7f,z),new(.16f,5.4f,.16f),"203D42",true);
                if(j==0)continue;
                Block(new(s*19,.54f,z),new(.32f,1.08f,8),"267875",true);
                for(int k=-9;k<=9;k++)Block(new(s*19,3,z+k*.42f),new(.024f,4,.024f),"38575B");
                for(int k=0;k<11;k++)Block(new(s*19,1+k*.4f,z),new(.025f,.025f,8),"38575B");
            }
            for(int k=-1;k<=1;k+=2){
                Block(new(s*21,6,k*29),new(.25f,12,.25f),"414948");
                Block(new(s*21,12,k*29),new(3.4f,1.6f,.32f),"313940");
                for(int l=-2;l<=2;l++)Block(new(s*21+l*.63f,12,k*28.8f),new(.47f,1.3f,.13f),"FFF3C4");
                foreach(int x in new[]{29,48,67})
                    foreach(int z in new[]{11,35,55,73})House(s*x,k*z,rnd.Next(10,15),z==73?8:13,rnd.Next(1,4));
                House(12*s,49*k,14,12,2);
                for(int i=0;i<3;i++)Block(new(s*(23+i),.24f*(i+1),k*23),new(1,.48f*(i+1),8),"BCA68D",true);
                foreach(int x in new[]{8,37,57}){
                    Block(new(s*x,.68f,k*32),new(4,1.36f,1.5f),"W745743",true);
                    Block(new(s*x,1.27f,k*32),new(4.04f,.14f,1.55f),"EFA62F");
                    for(int edge=-1;edge<=1;edge+=2){
                        Block(new(s*x+edge*1.78f,.69f,k*32+edge*.77f),new(.09f,1.25f,.08f),"49433D");
                        Block(new(s*x+edge*1.92f,.69f,k*32),new(.08f,1.25f,1.54f),"49433D");
                    }
                }
            }
            Block(new(s*82,2,0),new(1,4,164),"BC8C69",true);
            Block(new(0,2,s*80),new(164,4,1),"BB805C",true);
            for(int row=0;row<5;row++)for(int i=-11;i<=11;i++){
                float height=row*8+Mathf.Sin(i*.44f)*row*2.7f+rnd.Next(-3,3);
                House(i*9+row%2*4,s*(86+row*9),8.8f,9,rnd.Next(2,5),height,true);
                if(Mathf.Abs(i)<9)House(s*(88+row*9),i*10,9,10,rnd.Next(2,5),height,true);
            }
        }
        Block(new(0,.02f,0),new(36,.035f,.16f),"F4F1DE");
        for(int a=0;a<48;a++){
            float t=a*Mathf.PI/24;
            if(!parts.ContainsKey("FFFFFF"))parts["FFFFFF"]=new();
            parts["FFFFFF"].Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(new Vector3(Mathf.Sin(t)*5,.024f,Mathf.Cos(t)*5),Quaternion.Euler(0,t*Mathf.Rad2Deg,0),new Vector3(.68f,.035f,.13f))});
        }
        for(int s=-1;s<=1;s+=2){
            // Service lanes, rooftop terraces and the two concrete spectator stands.
            for(int k=-1;k<=1;k+=2){
                for(int r=0;r<4;r++){
                    Block(new(s*(1+r*2),.34f,k*60),new(1.9f,.68f,.65f),"E5D4B4",true);
                    Block(new(s*(28+r*2),.11f,k*25),new(1.95f,.22f,1.72f),"C9BBA3");
                }
                for(int n=0;n<6;n++){
                    Block(new(s*(26+n),.5f,k*43),new(.93f,1,1.04f),n%2==0?"E3AA42":"F4DED1",true);
                }
                for(int j=0;j<3;j++){
                    float poleZ=k*(20+21*j);
                    Block(new(s*56,4.15f,poleZ),new(.21f,8.3f,.21f),"584D44",true);
                    Block(new(s*56,7.85f,poleZ),new(2.3f,.14f,.18f),"453F3C");
                    for(int w=-1;w<=1;w++)if(j<2)Block(new(s*56+w*.8f,7.92f,poleZ+k*10.5f),new(.039f,.039f,21),"2D3339");
                }
            }
            for(int j=-6;j<=6;j++){
                Block(new(s*10,.006f,j*1.8f),new(.07f,.01f,.9f),"649E61");
                Block(new(s*38,.006f,j*3),new(.14f,.01f,1.4f),"D5C7AC");
            }
        }
        for(int i=0;i<6;i++){
            var p=Sites[i];
            for(int edge=0;edge<32;edge++){
                float a=edge*Mathf.PI/16;
                var tint=i<4?"22DFEF":"61ED90";
                if(!parts.ContainsKey(tint))parts[tint]=new();
                parts[tint].Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(p+new Vector3(Mathf.Sin(a)*7,.025f,Mathf.Cos(a)*7),Quaternion.Euler(0,a*Mathf.Rad2Deg,0),new Vector3(1.13f,.03f,.15f))});
            }
            Block(p+Vector3.up*.65f,new(1,1.3f,1), "233342",true);
            Block(p+Vector3.up*1.36f,new(1.12f,.14f,1.12f),i<4?"22DFEF":"61ED90");
        }
        foreach(var pair in parts){
            var o=new GameObject(pair.Key);o.transform.SetParent(root);
            var mesh=new Mesh{indexFormat=IndexFormat.UInt32};
            mesh.CombineMeshes(pair.Value.ToArray());
            o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=Paint(pair.Key);
        }
        parts.Clear();Physics.SyncTransforms();
    }
}
}
