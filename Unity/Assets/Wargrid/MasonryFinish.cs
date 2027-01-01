using UnityEngine;
using UnityEngine.Rendering;

namespace Wargrid {
static class MasonryFinish {
    public const string BrickPrefix="brick:";
    public const string PlasterPrefix="plaster:";
    public const string StreetPrefix="street:";
    public const int Marks=12;
    static readonly string[] words={"BOLA","VIVA","LUZ","ARTE","RUA","PAZ"};
    static readonly Color[] ink={new(.20f,.61f,.60f),new(.90f,.63f,.22f),new(.81f,.38f,.27f),new(.58f,.46f,.70f),new(.60f,.73f,.37f),new(.29f,.54f,.77f)};
    static string Glyph(char c)=>c switch {
        'A'=>"00 24 40/13 33",'B'=>"00 04 34 43 32 02/32 41 30 00",'E'=>"40 00 04 44/02 32",
        'I'=>"04 44/24 20/00 40",'L'=>"04 00 40",'O'=>"10 01 03 14 34 43 41 30 10",
        'P'=>"00 04 34 43 32 02",'R'=>"00 04 34 43 32 02/22 40",'T'=>"04 44/24 20",
        'U'=>"04 01 10 30 41 44",'V'=>"04 20 44",_=>"04 44 00 40"
    };

    public static Texture2D Brick(){
        const int size=256;
        var tex=new Texture2D(size,size,TextureFormat.RGBA32,true){name="Tijolo cerâmico aparente",wrapMode=TextureWrapMode.Repeat,anisoLevel=4};
        var pixels=new Color32[size*size];
        var mortar=new Color(.57f,.49f,.42f);
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            const int brickW=64,brickH=32;
            int row=y/brickH,sx=(x+(row%2)*brickW/2)%size,col=sx/brickW;
            int bx=sx%brickW,by=y%brickH;
            float edge=Mathf.Min(Mathf.Min(bx,brickW-1-bx)*.68f,Mathf.Min(by,brickH-1-by));
            float grain=Mathf.PerlinNoise(x*.14f+3,y*.14f+5),pit=Mathf.PerlinNoise(x*.37f+5,y*.37f+9);
            float stains=Mathf.PerlinNoise(x*.027f+29,y*.052f+11);
            var fired=Color.Lerp(new Color(.56f,.29f,.19f),new Color(.84f,.51f,.34f),Mathf.Repeat(col*.69f+row*.29f+row*col*.17f,1));
            float grooves=Mathf.Abs(Mathf.Sin((by+grain*.65f)*1.55f));
            fired*=.76f+grain*.25f+stains*.14f-pit*.14f+grooves*.085f;
            if(pit>.69f&&grain>.54f)fired*=.79f;
            if(stains<.32f)fired=Color.Lerp(fired,new Color(.44f,.34f,.28f),(.32f-stains)*1.6f);
            float face=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.95f,2.6f,edge+(grain-.5f)*2.9f+(pit-.5f)*1.6f));
            var color=Color.Lerp(mortar*(.79f+grain*.26f),fired,face);
            if(face>.6f&&by<4)color*=.88f;
            pixels[y*size+x]=new Color32((byte)(color.r*255),(byte)(color.g*255),(byte)(color.b*255),255);
        }
        Match.Instance?.relief?.Register(tex,pixels);
        tex.SetPixels32(pixels);tex.Apply(true,true);return tex;
    }

    public static Texture2D Plaster(){
        const int size=256;
        var texture=new Texture2D(size,size,TextureFormat.RGBA32,true){name="Reboco mineral",wrapMode=TextureWrapMode.Repeat,anisoLevel=4};
        var pixels=new Color32[size*size];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            float u=x/(float)size,v=y/(float)size;
            float Tile(float scaleX,float scaleY,float offset){
                float a=u*scaleX,b=v*scaleY;
                float left=Mathf.Lerp(Mathf.PerlinNoise(a+offset,b),Mathf.PerlinNoise(a+offset-scaleX,b),u);
                float right=Mathf.Lerp(Mathf.PerlinNoise(a+offset,b-scaleY),Mathf.PerlinNoise(a+offset-scaleX,b-scaleY),u);
                return Mathf.Lerp(left,right,v);
            }
            float cloud=Tile(4.8f,5.2f,31),grain=Tile(72,71,153),runoff=Tile(21,2.8f,67);
            float stain=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.60f,.82f,runoff));
            float moisture=Mathf.Clamp01(1-v*5+(runoff-.5f)*1.5f);
            float streak=Mathf.Clamp01((v-.65f)*3)*runoff;
            float wear=cloud+.19f*grain-.24f*moisture-.12f*streak;
            float shade=.72f+cloud*.33f+grain*.11f-stain*.19f-moisture*.24f-streak*.18f;
            if(wear<.35f)shade=wear<.325f?.48f+grain*.28f:1;
            pixels[y*size+x]=new Color(shade,shade-.035f*moisture,shade-.085f*moisture,1);
        }
        Match.Instance?.relief?.Register(texture,pixels);
        texture.SetPixels32(pixels);texture.Apply(true,true);return texture;
    }

    public static void ProjectBrickUV(Mesh mesh,float width=1.12f,float height=.96f){
        var vertices=mesh.vertices;var normals=mesh.normals;
        var uv=new Vector2[vertices.Length];
        for(int i=0;i<uv.Length;i++){
            var v=vertices[i];var n=normals[i];
            uv[i]=Mathf.Abs(n.y)>.5f?new(v.x/width,v.z/height):new((Mathf.Abs(n.x)>.5f?v.z:v.x)/width,v.y/height);
        }
        mesh.uv=uv;mesh.RecalculateTangents();
    }

    public static Mesh DecalMesh(){
        var mesh=new Mesh{name="Plano de tinta"};
        mesh.vertices=new Vector3[]{new(-.5f,-.5f,0),new(.5f,-.5f,0),new(.5f,.5f,0),new(-.5f,.5f,0)};
        mesh.uv=new Vector2[]{new(1,0),new(0,0),new(0,1),new(1,1)};
        mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateNormals();return mesh;
    }

    public static void ApplyInk(Material material,int id){
        bool tag=id>=words.Length;
        var word=words[id%words.Length];
        const int w=256,h=96;
        var strokes=new System.Collections.Generic.List<(Vector2,Vector2)>();
        var random=new System.Random(117+id*1171);
        float cell=(w-28f)/word.Length;
        for(int i=0;i<word.Length;i++){
            int tilt=random.Next(-8,9),rise=random.Next(-6,7);
            Vector2 Point(string node){
                float y=(node[1]-'0')*.25f;
                return new Vector2(15+i*cell+(node[0]-'0')*cell*.19f+tilt*y,22+y*(tag?51:49)+rise);
            }
            foreach(var path in Glyph(word[i]).Split('/')){
                var nodes=path.Split(' ');
                for(int j=1;j<nodes.Length;j++)strokes.Add((Point(nodes[j-1]),Point(nodes[j])));
            }
        }
        Vector2 under=new(16,16),end=new(w-16,9+id%5*3);
        strokes.Add((under,end));
        if(tag){strokes.Add((new(w-37,14),new(w-15,29)));strokes.Add((new(20,75),new(32,86)));}
        var pixels=new Color32[w*h];
        var outline=tag?new Color(.12f,.09f,.08f):new Color(.11f,.12f,.14f);
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            Vector2 p=new(x+.5f,y+.5f);float distance=10000;
            foreach(var (a,b) in strokes){
                Vector2 dir=b-a;float along=Mathf.Clamp01(Vector2.Dot(p-a,dir)/dir.sqrMagnitude);
                distance=Mathf.Min(distance,(p-a-dir*along).sqrMagnitude);
            }
            float d=Mathf.Sqrt(distance)+(Mathf.PerlinNoise(x*.30f,y*.25f)-.5f)*2.1f;
            var color=tag?outline:Color.Lerp(ink[id%ink.Length]*.70f,ink[id%ink.Length]*1.16f,y/(float)h);
            if(!tag)color=Color.Lerp(color,outline,Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.7f,6.5f,d)));
            color.a=Mathf.Clamp01((tag?2.55f:8.5f)-d);
            if(color.a>.01f&&random.Next(21)==0)color.a*=.12f;
            pixels[y*w+x]=color;
        }
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,true){name=word+(tag?" — pichação":" — grafite"),wrapMode=TextureWrapMode.Clamp,anisoLevel=4};
        tex.SetPixels32(pixels);tex.Apply(true,true);
        material.mainTexture=tex;material.color=Color.white;
        material.SetOverrideTag("RenderType","TransparentCutout");material.SetFloat("_Mode",1);material.SetFloat("_Cutoff",.43f);
        material.EnableKeyword("_ALPHATEST_ON");material.renderQueue=(int)RenderQueue.AlphaTest;
    }
}
}
