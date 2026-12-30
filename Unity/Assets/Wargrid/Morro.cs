using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;

namespace Wargrid {
public sealed partial class Morro {
    public static readonly Vector3[] Sites={new(-38,0,-24),new(38,0,-24),new(-38,0,24),new(38,0,24),new(-65,0,0),new(65,0,0)};
    public static readonly string[] Names={"A","B","C","D","N1","N2"};
    public static Vector3 Spawn(int team,int index)=>new((index%8-3.5f)*3.3f+(index/8==0?-.55f:.55f),0,(team==0?-1:1)*(69+index/8*3.6f));
    public const int Wall=8, Body=9;
    public const int Mask=1<<Wall;
    readonly Dictionary<string,Material> materials=new();
    readonly Dictionary<string,List<CombineInstance>> parts=new();
    readonly List<Bounds> doorApproaches=new();
    readonly Transform root;
    readonly RoomDetails details;
    readonly RocinhaGround ground;
    internal readonly Bairro bairro;
    internal readonly List<Rect> footprints=new();
    internal readonly WindowPanes panes=new();
    readonly Mesh cube,decal;
    readonly System.Random rnd=new(227);
    readonly System.Random decor=new(9137);
    static readonly string[] Bricks={"FFFFFF","EAC8B7","EBD5BA","FFA989","D9B0A1","FFD0AC","DCAC94","F2D5C3","E8C496","F9C9B1","F2C1B3"};
    static readonly string[] Painted={"E2DDD0","B2B0A8","BFCBC3","78A9A6","599AD0","E6BD4E","B4A8CE","C97669","85AB68","DEDDD4","DC9B59"};
    Texture2D brickTexture,plasterTexture,distantPlasterTexture,coverWoodTexture,joineryTexture;
    const string DistantPlasterPrefix="distant-plaster:",CoverWoodPrefix="cover-wood:",JoineryPrefix="joinery:",GlassPrefix="glass:";
    public const float FloorHeight=3.6f;
    static string WallFinish(int style,int floor,int face,bool distant){
        string brick=MasonryFinish.BrickPrefix+Bricks[style];
        string Plaster(int tint)=>(distant?DistantPlasterPrefix:MasonryFinish.PlasterPrefix)+Painted[tint%Painted.Length];
if(style<=2)return brick;
        if(distant){
            if(style<7&&floor%2==1)return brick;
            int tint=style>=8&&floor%2==0?style:(style+floor)%3;
            return Plaster(tint);
        }
        if(style==3||style==6){
            if(face>=2||(floor>0&&(floor+style)%3!=0))return brick;
            return Plaster(face==0?style:(style+floor)%3);
        }
        if(style==4||style==5){
            if(face>=2&&floor>0)return brick;
            int tint=face==3?0:floor==0?style:face==0&&floor%2==1?(style==4?5:6):style;
            return Plaster(tint);
        }
        if(face>=2&&(style+face+floor)%3==0)return brick;
        if(face>=2)return Plaster((style+face+floor)%3);
        return Plaster(floor==0||face==1||(floor+style)%2==0?style:0);
    }
    public Material Paint(string hex){
        if(materials.TryGetValue(hex,out var m))return m;
        var shader=GraphicsSettings.currentRenderPipeline!=null?Shader.Find("Universal Render Pipeline/Lit"):null;
        m=new Material(shader??Shader.Find("Standard"));
        if(hex.StartsWith(MasonryFinish.StreetPrefix)){
            MasonryFinish.ApplyInk(m,int.Parse(hex.Substring(MasonryFinish.StreetPrefix.Length)));
        }else{
            bool brick=hex.StartsWith(MasonryFinish.BrickPrefix),plaster=hex.StartsWith(MasonryFinish.PlasterPrefix);
            bool distant=hex.StartsWith(DistantPlasterPrefix),wood=hex.StartsWith(CoverWoodPrefix);
            bool joinery=hex.StartsWith(JoineryPrefix),glass=hex.StartsWith(GlassPrefix);
            if(brick){if(!brickTexture)brickTexture=MasonryFinish.Brick();m.mainTexture=brickTexture;}
            if(hex=="C1B3A0")m.mainTexture=ground.Concrete;
            if(plaster||hex=="E5D4B4"){if(!plasterTexture)plasterTexture=MasonryFinish.Plaster();m.mainTexture=plasterTexture;}
            if(distant){
                if(!distantPlasterTexture)distantPlasterTexture=Resources.Load<Texture2D>("HousePlaster")??MasonryFinish.Plaster();
                m.mainTexture=distantPlasterTexture;
            }
            if(wood){if(!coverWoodTexture)coverWoodTexture=Resources.Load<Texture2D>("CoverWood");m.mainTexture=coverWoodTexture;}
            if(joinery){
                if(!joineryTexture)joineryTexture=Resources.Load<Texture2D>("PaintedJoinery");
                m.mainTexture=joineryTexture;
            }
            int prefix=brick?MasonryFinish.BrickPrefix.Length:plaster?MasonryFinish.PlasterPrefix.Length:distant?DistantPlasterPrefix.Length:wood?CoverWoodPrefix.Length:joinery?JoineryPrefix.Length:glass?GlassPrefix.Length:0;
            ColorUtility.TryParseHtmlString("#"+hex.Substring(prefix),out var color);
            m.color=wood&&coverWoodTexture?color*1.7f:joinery&&joineryTexture?color*1.7f:color;
            if(hex=="C1B3A0")m.color=new Color(1.45f,1.41f,1.35f);
            if(glass){
                m.color=new Color(color.r,color.g,color.b,.38f);
                m.SetOverrideTag("RenderType","Transparent");
                m.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite",0);
                m.SetFloat("_Surface",1);
                m.SetFloat("_Mode",3);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.EnableKeyword("_ALPHABLEND_ON");
                m.renderQueue=(int)RenderQueue.Transparent;
            }
}
        m.SetFloat("_Smoothness",hex.StartsWith(GlassPrefix)?.78f:.04f);
        m.SetFloat("_Glossiness",hex.StartsWith(GlassPrefix)?.78f:.05f);m.enableInstancing=true;
        Match.Instance?.relief?.Bind(m);
        materials[hex]=m;return m;
    }
    void Mark(Vector3 p,Vector3 normal,float width,float height,int variant){
        string key=MasonryFinish.StreetPrefix+variant;
        if(!parts.TryGetValue(key,out var list))parts[key]=list=new();
        list.Add(new CombineInstance{mesh=decal,transform=Matrix4x4.TRS(p,Quaternion.LookRotation(normal),new Vector3(width,height,1))});
    }
    public Transform Part(Transform parent,Vector3 p,Vector3 size,string color,PrimitiveType type=PrimitiveType.Cube){
        var o=GameObject.CreatePrimitive(type);
        var col=o.GetComponent<Collider>();col.enabled=false;Object.Destroy(col);
        o.transform.SetParent(parent,false);o.transform.localPosition=p;o.transform.localScale=size;
        o.GetComponent<Renderer>().sharedMaterial=Paint(color);return o.transform;
    }
    void Block(Vector3 p,Vector3 size,string c,bool solid=false,float roll=0,Transform parent=null){
        if(!parts.TryGetValue(c,out var list))parts[c]=list=new();
        list.Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(p,Quaternion.Euler(0,0,roll),size)});
        if(solid)Solid(p,size,parent);
    }
    void Solid(Vector3 p,Vector3 size,Transform parent=null){
        var o=new GameObject("Parede"){layer=Wall};o.transform.SetParent(parent!=null?parent:root,false);o.transform.position=p;
        o.AddComponent<BoxCollider>().size=size;
    }
    void FacadeDetails(Vector3 p,float w,float d,float h,int side,int front,int style){
        const string iron="30404B",cream="E5D4B4";
        void Box(float x,float y,float z,float a,float b,float c,string tint)=>
            Block(p+new Vector3(x,y,z),new(a,b,c),tint);
        float edge=side*(w*.5f+.055f),corner=front*(d*.5f-.42f);
        Box(edge,h*.5f,corner,.1f,h,.1f,iron);
        for(float y=.45f;y<h;y+=1.8f)Box(edge,y,corner,.14f,.055f,.17f,cream);
        if(style%3!=1){
            float at=front*(d*.5f-1.25f);
            Box(edge+side*.1f,2.96f,at,.36f,.62f,1.04f,cream);
            for(int j=0;j<6;j++)Box(edge+side*.29f,2.76f+j*.08f,at,.024f,.036f,.82f,iron);
            Box(edge+side*.06f,2.61f,at,.41f,.07f,1.08f,iron);
        }
        float rear=-front*(d*.5f+.04f);
        Box(0,.21f,rear,w,.42f,.08f,"95806B");
        Box(-side*w*.32f,1.63f,rear,.48f,.61f,.18f,iron);
        Box(-side*w*.32f,1.71f,rear-front*.1f,.34f,.19f,.048f,cream);
        Box(-side*w*.32f,2.66f,rear,.06f,1.5f,.08f,iron);
        if(style%2==0){
            float pole=-side*(w*.5f-.35f);
            Box(pole,h+1.3f,corner,.045f,2.6f,.045f,iron);
            Box(pole,h+2.44f,corner,1.6f,.04f,.04f,iron);
            for(int j=-2;j<=2;j++)Box(pole+j*.35f,h+2.44f,corner,.04f,.045f,.84f+j*.16f,iron);
        }else{
            for(int i=-1;i<=1;i+=2)Box(i*1.96f,h+1.03f,rear,.055f,2.06f,.055f,iron);
            Box(0,h+1.96f,rear,4,.026f,.026f,iron);

        }
    }
    void House(float x,float z,float w,float d,int floors,float y=0,bool distant=false){
        float h=floors*FloorHeight;
        var p=new Vector3(x,y,z);
        int style=rnd.Next(Bricks.Length);
        // Reserve distinct façades along the central field as visual landmarks.
        if(!distant&&Mathf.Abs(x)==29&&Mathf.Abs(z)==11)
            style=x>0?(z<0?4:8):(z<0?5:7);
        string facade=WallFinish(style,floors-1,0,false);
        bool rooftopTank=rnd.Next(3)==0;
        int front=z>0?-1:1;
        if(distant){
            float baseY=-3.1f;
            Block(new(x,(y+baseY)*.5f,z),new(w+.16f,y-baseY,d+.14f),"95806B");
            for(int floor=0;floor<floors;floor++)
                Block(p+Vector3.up*((floor+.5f)*FloorHeight),new(w,FloorHeight,d),WallFinish(style,floor,0,true));
            Block(p+Vector3.up*h,new(w+.32f,.26f,d+.32f),"C1B3A0");
            if(!rooftopTank)bairro.Roof(p+Vector3.up*(h+.13f),w,d);
            if(rooftopTank)Block(p+new Vector3(w*.22f,h+.65f,0),new(1.65f,1.25f,1.55f),"305276");
            for(int j=0;j<floors;j++)for(int k=-1;k<=1;k++){
                string tint=rnd.Next(6)==0?"AD9472":"30404B";
                float sillY=1.68f+FloorHeight*j;
                bool lateral=Mathf.Abs(x)>84&&Mathf.Abs(z)<85;
                if(lateral)
                    Block(p+new Vector3(-Mathf.Sign(x)*(w/2+.045f),sillY,k*d*.31f),new(.10f,1.27f,1.35f),tint);
                else
                    Block(p+new Vector3(k*w*.31f,sillY,front*(d/2+.045f)),new(1.35f,1.27f,.10f),tint);
                if(k==0&&(style+j)%3==0){
                    var ledge=lateral?new Vector3(-Mathf.Sign(x)*(w/2+.25f),sillY-.69f,0):new Vector3(0,sillY-.69f,front*(d/2+.25f));
                    Block(p+ledge,lateral?new(.56f,.15f,d*.87f):new(w*.87f,.15f,.56f),"BCA68D");
                }
            }
            return;
        }

        const float wall=.24f,doorway=1.8f,doorHeight=2.24f,slab=.19f;
        const float stairWidth=1.62f,run=5.10f,guard=.92f;
        const float sill=1.02f,head=2.38f,windowWidth=1.46f;
        const int steps=20;
        float face=d/2-wall/2,side=w/2-wall/2;
        float endZone=(d-run)/2;
        int innerSide=x>0?-1:1;
        footprints.Add(new Rect(x-w*.5f,z-d*.5f,w,d));
        FacadeDetails(p,w,d,h,innerSide,front,style);
        bairro.Home(p,w,d,h,front,style);
        for(int s=-1;s<=1;s+=2){
            var pot=p+new Vector3(s*(w*.5f+.22f),.22f,-front*(d*.5f-.54f));
            Block(pot,new(.37f,.46f,.42f),"A24D38");
            Block(pot+Vector3.up*.20f,new(.43f,.1f,.49f),"BC8C69");
            Block(pot+Vector3.up*.255f,new(.35f,.015f,.41f),"49433D");
        }
        int layout=decor.Next(8),layoutStride=2*decor.Next(4)+1;
        int shutterPattern=decor.Next(5);
        string frame=decor.Next(2)==0?"524743":"B0AB91";
        string shutter=new[]{"656E64","686052","4A635E","635448"}[decor.Next(4)];
        var building=new GameObject("Casa de tijolo").transform;
        building.SetParent(root,false);building.position=p;
        void Piece(float px,float py,float pz,float width,float height,float depth,string color,bool solid=true)=>
            Block(p+new Vector3(px,py,pz),new(width,height,depth),color,solid,0,building);
        void WallPiece(bool sideWall,float u,float height,float width,float sizeY,string color,bool solid=true,float offset=0,float thickness=wall){
            if(sideWall)Piece(innerSide*(side+offset),height,u,thickness,sizeY,width,color,solid);
            else Piece(u,height,front*(face+offset),width,sizeY,thickness,color,solid);
        }
        void Facade(bool sideWall,float floor,int floorIndex){
            string wallFinish=WallFinish(style,floorIndex,sideWall?1:0,false);
            float span=sideWall?d:w-2*wall;
            float spacing=(sideWall?d:w)*.31f;
            float cursor=-span/2;
            for(int q=-1;q<=1;q++){
                bool isDoor=!sideWall&&floorIndex==0&&q==0;
                float u=q*spacing,opening=isDoor?doorway:windowWidth;
                float a=u-opening/2,b=u+opening/2;
                float bottom=isDoor?0:sill,top=isDoor?doorHeight:head;
                WallPiece(sideWall,(cursor+a)/2,floor+FloorHeight/2,a-cursor,FloorHeight,wallFinish);
                if(bottom>0)WallPiece(sideWall,u,floor+bottom/2,opening,bottom,wallFinish);
                WallPiece(sideWall,u,floor+(FloorHeight+top)/2,opening,FloorHeight-top,wallFinish);
                cursor=b;
                if(isDoor){
                    const float approachDepth=4.8f,edgeClearance=.25f;
                    doorApproaches.Add(new Bounds(root.InverseTransformPoint(p+new Vector3(u,top*.5f,front*(d*.5f+approachDepth*.5f))),
                        new Vector3(opening+2*edgeClearance,top,approachDepth)));
                    for(int s=-1;s<=1;s+=2)WallPiece(sideWall,u+s*(opening/2+.05f),floor+top/2,.11f,top,frame,false,.116f,.10f);
                    WallPiece(sideWall,u,floor+top+.055f,opening+.20f,.11f,frame,false,.116f,.10f);
                    // Folha recolhida ao lado da passagem: a entrada continua livre.
                    WallPiece(sideWall,u+opening/2+.43f,floor+top/2,.78f,top-.12f,JoineryPrefix+shutter,false,.18f,.065f);
                    WallPiece(sideWall,u+opening/2+.12f,floor+1.05f,.10f,.045f,"B9A477",false,.226f,.045f);
                    continue;
                }
                int index=(sideWall?3:0)+q+1;
                bool open=(index+shutterPattern+floorIndex*2)%5<3;
                float middle=floor+(bottom+top)/2;
                if(!open){
                    WallPiece(sideWall,u,middle,opening,top-bottom,JoineryPrefix+shutter,true,0,.10f);
                    WallPiece(sideWall,u,middle,.037f,top-bottom,"403B34",false,.056f,.012f);
                    for(int slat=1;slat<9;slat++)
                        WallPiece(sideWall,u,floor+Mathf.Lerp(bottom,top,slat/9f),opening-.085f,.026f,frame,false,.061f,.024f);
                }else{
                    WallPiece(sideWall,u,middle,opening-.12f,top-bottom-.12f,GlassPrefix+"88A6AC",false,-.012f,.018f);
                    WallPiece(sideWall,u,middle,.052f,top-bottom-.10f,frame,false,.068f,.048f);
                    WallPiece(sideWall,u,middle,opening-.10f,.048f,frame,false,.068f,.048f);
                }
                for(int s=-1;s<=1;s+=2){
                    WallPiece(sideWall,u+s*(opening/2-.041f),middle,.082f,top-bottom,frame,true,.04f,.19f);
                    WallPiece(sideWall,u,middle+s*((top-bottom)/2-.038f),opening,.076f,frame,true,.04f,.19f);
                }
                WallPiece(sideWall,u,floor+bottom+.004f,opening+.21f,.072f,"A79B88",false,.09f,.30f);
            }
            WallPiece(sideWall,(cursor+span/2)/2,floor+FloorHeight/2,span/2-cursor,FloorHeight,wallFinish);
        }

        var furniture=new List<(Vector3 at,Vector3 size,string color,int shape)>();
        Piece(0,-.028f,0,w,.056f,d,"B7AEA0",false);
        for(int j=0;j<floors;j++){
            float floor=FloorHeight*j,landing=floor+FloorHeight;
            Piece(-innerSide*side,floor+FloorHeight/2,0,wall,FloorHeight,d,WallFinish(style,j,2,false));
            Piece(0,floor+FloorHeight/2,-front*face,w-2*wall,FloorHeight,wall,WallFinish(style,j,3,false));
            Facade(false,floor,j);Facade(true,floor,j);
            // Closed service windows on the rear wall. Keep the original solid cover.
            float rear=-front*(d*.5f+.035f);
            if(j>0){
                for(int bay=-1;bay<=1;bay++){
                    if(bay==0&&style%2==0)continue;
                    float wx=bay*w*.30f;
                    Piece(wx,floor+1.85f,rear,1.68f,1.32f,.07f,frame,false);
                    Piece(wx,floor+1.85f,rear-front*.05f,1.51f,1.16f,.045f,JoineryPrefix+shutter,false);
                    Piece(wx,floor+1.85f,rear-front*.08f,.045f,1.17f,.04f,frame,false);
                    Piece(wx,floor+1.16f,rear-front*.09f,1.86f,.095f,.29f,"A79B88",false);
                    if((bay+style+j)%2==0){
                        Piece(wx,floor+2.57f,rear-front*.24f,1.95f,.09f,.56f,Painted[style],false);
                        Piece(wx,floor+2.49f,rear-front*.49f,1.95f,.14f,.06f,Painted[style],false);
                    }
                }
            }
            float drainX=innerSide*(w*.5f-.38f);
            Piece(drainX,floor+FloorHeight*.5f,rear-front*.045f,.105f,FloorHeight,.105f,"686052",false);
            Piece(drainX,floor+.55f,rear-front*.045f,.17f,.085f,.15f,"403B34",false);
            Piece(0,landing-.085f,rear,w,.17f,.12f,"B2B0A8",false);
            if(style%3!=1){
                string concrete=MasonryFinish.PlasterPrefix+(style%2==0?"B2B0A8":"C4C0B3");
                Piece(0,landing-.075f,front*(d*.5f+.045f),w+.14f,.15f,.08f,concrete,false);
                Piece(innerSide*(w*.5f+.045f),landing-.075f,0,.08f,.15f,d,concrete,false);
            }
            int stairSide=j%2==0?-1:1;
            float inner=w/2-wall-stairWidth;
            float stairX=stairSide*(inner+stairWidth/2);
            string floorColor=j==floors-1?"C1B3A0":"DFBE98";
            Piece(stairSide*(inner-w/2)/2,landing-slab/2,0,inner+w/2,slab,d,floorColor);
            for(int s=-1;s<=1;s+=2)
                Piece(stairX,landing-slab/2,s*(run+endZone)/2,stairWidth,slab,endZone,floorColor);
            Piece(stairSide*(inner-.055f),landing+guard/2,0,.11f,guard,run,"8B6953");
            float tread=run/steps;
            for(int i=0;i<steps;i++){
                float top=(i+1)*FloorHeight/steps;
                float stepZ=-front*(-run/2+(i+.5f)*tread);
                Piece(stairX,floor+top/2,stepZ,stairWidth,top,tread+.002f,i%2==0?"AAA093":"B5AA9B");
            }
            int plan=(layout+j*layoutStride)%8;
            InterioresMorro.Furnish((at,size,color,solid,shape)=>{
                if(solid)Solid(p+at,size,building);
                if(solid||size.sqrMagnitude>1.1f)furniture.Add((at,size,color,shape));
                else details.Add(at,size,color,shape);
            },floor,plan,j,w,d,front,innerSide,decor,details);
            FinishRooms(building,p,w,d,j,plan,front,stairSide,innerSide);
            // Preserve the random stream that determines the original house footprints.
            for(int k=0;k<3;k++)rnd.Next(6);
        }
        for(int s=-1;s<=1;s+=2){
            Piece(0,h+.40f,s*face,w,.80f,wall,facade);
            Piece(s*side,h+.40f,0,wall,.80f,d-2*wall,facade);
        }
        details.Bake(building,new Vector3(w*.5f,h,d*.5f),innerSide,front);
        foreach(var item in furniture)details.Add(item.at,item.size,item.color,item.shape);
        details.Bake(building,new Vector3(w*.5f,h,d*.5f),innerSide,front,true);
        if(rooftopTank){
            float platform=(floors%2==0?-1:1)*w*.24f;
            Piece(platform,h+.08f,.15f,2.1f,.16f,2.04f,"A89F8C");
            CaixaDagua.Build(this,building,p+new Vector3(platform,h+.16f,.15f),1.58f+(float)decor.NextDouble()*.28f);
        }
        bool tealAwning=rnd.Next(2)==0;
        if(style%4!=2){
            string awning=style%3==0?"8D938C":tealAwning?"4E8585":"A55D49";
            float awningWidth=w*(style%2==0?.65f:.45f);
            Piece(0,2.55f,front*(d/2+.55f),awningWidth,.13f,1.15f,awning,false);
            for(int strip=-5;strip<=5;strip++){
                Piece(strip*awningWidth/11,2.43f,front*(d/2+1.11f),awningWidth/11,.18f,.04f,
                    strip%2==0?awning:"E5D4B4",false);
            }
        }
        if(decor.Next(5)<3){
            int art=decor.Next(MasonryFinish.Marks/2);
            Mark(p+new Vector3(w*.27f,.58f,front*(d/2+.006f)),front*Vector3.forward,Mathf.Min(2.45f,w*.22f),.76f,art);
        }
        if(decor.Next(5)<3){
            int tag=decor.Next(MasonryFinish.Marks/2,MasonryFinish.Marks);
            Mark(p+new Vector3(-innerSide*(w/2+.006f),1.78f,front*d*.25f),-innerSide*Vector3.right,2.68f,1.52f,tag);
        }
        if(decor.Next(5)<2){
            int art=decor.Next(MasonryFinish.Marks);
            Mark(p+new Vector3(-w*.19f,1.47f,-front*(d/2+.006f)),-front*Vector3.forward,3.55f,1.68f,art);
        }
    }
    // Lettering faces the approaching player on all four sides of each terminal.
    static readonly string[] Glyphs={
        "111101111101101","110101110101110","111100100100111","110101101101110",
        "1000111001101011001110001","010110010010111","110001010100111"
    };
    void TerminalSign(int id,Vector3 pos){
        for(int face=0;face<4;face++){
            var rot=Quaternion.Euler(0,90*face,0);
            void Stamp(float x,float y,float z,float w,float h,string color){
                var size=face%2==0?new Vector3(w,h,.012f):new Vector3(.012f,h,w);
                Block(pos+rot*new Vector3(x,y,-z),size,color);
            }
            Stamp(0,.69f,.505f,.91f,.81f,"19252C");
            Stamp(0,.19f,.506f,.9f,.074f,id<4?"F5B84F":"61ED90");
            int width=id<4?3:9;
            float pixel=id<4?.124f:.089f;
            void Letter(int glyph,int start,int columns){
                string mask=Glyphs[glyph];
                for(int n=0;n<mask.Length;n++)if(mask[n]=='1')
                    Stamp((start+n%columns-(width-1)*.5f)*pixel,.69f+(2-n/columns)*pixel,.516f,pixel,pixel,"F7F4EB");
            }
            if(id<4)Letter(id,0,3);
            else {Letter(4,0,5);Letter(id+1,6,3);}
        }
    }
    public Morro(Transform parent){
        root=new GameObject("Alto da Bola").transform;root.SetParent(parent);
        bairro=root.gameObject.AddComponent<Bairro>();
        decal=MasonryFinish.DecalMesh();
        var temp=GameObject.CreatePrimitive(PrimitiveType.Cube);cube=temp.GetComponent<MeshFilter>().sharedMesh;temp.SetActive(false);Object.Destroy(temp);
        details=root.gameObject.AddComponent<RoomDetails>();details.Setup(cube);
        Solid(new(0,-.32f,0),new(172,.6f,164));
        ground=RocinhaGround.Build(root);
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
                    Block(new(s*x,.68f,k*32),new(4,1.36f,1.5f),CoverWoodPrefix+"745743",true);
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
                    float barrierX=s*(1+r*2);
                    Block(new(barrierX,.34f,k*60),new(1.9f,.68f,.65f),"E5D4B4",true);
                    for(int face=-1;face<=1;face+=2){
                        Block(new(barrierX,.49f,k*60+face*.333f),new(1.78f,.22f,.012f),"353B3C");
                        for(int stripe=-2;stripe<=2;stripe++)
                            Block(new(barrierX+stripe*.34f,.49f,k*60+face*.343f),new(.146f,.202f,.008f),"EFA62F",false,28*s);
                    }
                    Block(new(s*(28+r*2),.11f,k*25),new(1.95f,.22f,1.72f),"C9BBA3");
                }
                for(int n=0;n<6;n++){
                    Block(new(s*(26+n),.5f,k*43),new(.93f,1,1.04f),n%2==0?"E3AA42":"F4DED1",true);
                }
            }
            for(int j=-6;j<=6;j++){
                Block(new(s*10,.006f,j*1.8f),new(.07f,.01f,.9f),"649E61");
                Block(new(s*38,.006f,j*3),new(.14f,.01f,1.4f),"D5C7AC");
            }
        }
        for(int i=0;i<6;i++){
            var p=Sites[i];
            TerminalSign(i,p);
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
            if(pair.Key.StartsWith(GlassPrefix))panes.Setup(mesh,pair.Value);
            if(pair.Key.StartsWith(MasonryFinish.BrickPrefix))MasonryFinish.ProjectBrickUV(mesh);
            else if(pair.Key=="E5D4B4")MasonryFinish.ProjectBrickUV(mesh,2.75f,1.45f);
            else if(pair.Key=="C1B3A0"||pair.Key.StartsWith(MasonryFinish.PlasterPrefix)||pair.Key.StartsWith(DistantPlasterPrefix))MasonryFinish.ProjectBrickUV(mesh,5.6f,3.6f);
            o.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=o.AddComponent<MeshRenderer>();renderer.sharedMaterial=Paint(pair.Key);
            if(pair.Key.StartsWith(MasonryFinish.StreetPrefix)||pair.Key.StartsWith(GlassPrefix))renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
        details.Finish();
        bairro.Finish(Match.Instance?Match.Instance.SceneQuality:1);
        parts.Clear();Physics.SyncTransforms();
        AltoDaBolaCover.Build(root,cube,doorApproaches);
    }
}
}