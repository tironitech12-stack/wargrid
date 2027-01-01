using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;

namespace Wargrid {
public sealed partial class Morro {
    public static Vector3 Spawn(int team,int index)=>new((index%8-3.5f)*3.3f+(index/8==0?-.55f:.55f),0,(team==0?-1:1)*(69+index/8*3.6f));
    public const int Wall=8, Body=9;
    public const int Mask=1<<Wall;
    readonly Dictionary<string,Material> materials=new();
    readonly Dictionary<string,List<CombineInstance>> parts=new();
    readonly List<Bounds> doorApproaches=new();
    readonly List<(Transform panel,Vector3 closed,BoxCollider box)> gates=new();
    internal void OpenRoutes(){
        foreach(var g in gates)g.box.enabled=false;
    }
    internal void Doors(List<Operator> actors,float dt){
        foreach(var g in gates){
            var center=g.panel.parent.TransformPoint(g.closed);
            bool open=false;
            foreach(var p in actors){
                if(p.Alive&&(p.Pos+Vector3.up-center).sqrMagnitude<12){open=true;break;}
            }
            var goal=g.closed+Vector3.right*(open?1.83f:0);
            g.panel.localPosition=Vector3.MoveTowards(g.panel.localPosition,goal,dt*6);
            g.box.enabled=!open&&(g.panel.localPosition-g.closed).sqrMagnitude<.001f;
        }
    }
    readonly Transform root;
    internal AltoDaBolaCover streetFurniture=>root.GetComponentInChildren<AltoDaBolaCover>();
    readonly RoomDetails details;
    internal readonly RocinhaGround ground;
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
        list.Add(new CombineInstance{mesh=decal,transform=lot*Matrix4x4.TRS(p,Quaternion.LookRotation(normal),new Vector3(width,height,1))});
    }
    public Transform Part(Transform parent,Vector3 p,Vector3 size,string color,PrimitiveType type=PrimitiveType.Cube){
        var o=GameObject.CreatePrimitive(type);
        var col=o.GetComponent<Collider>();col.enabled=false;Object.Destroy(col);
        o.transform.SetParent(parent,false);o.transform.localPosition=p;o.transform.localScale=size;
        o.GetComponent<Renderer>().sharedMaterial=Paint(color);return o.transform;
    }
    void Block(Vector3 p,Vector3 size,string c,bool solid=false,float roll=0,Transform parent=null){
        if(!parts.TryGetValue(c,out var list))parts[c]=list=new();
        list.Add(new CombineInstance{mesh=cube,transform=lot*Matrix4x4.TRS(p,Quaternion.Euler(0,0,roll),size)});
        if(solid)Solid(p,size,parent);
    }
    void Solid(Vector3 p,Vector3 size,Transform parent=null,bool timber=false){
        var o=new GameObject(timber?"Madeira fina":"Parede"){layer=Wall};o.transform.SetParent(parent!=null?parent:root,false);o.transform.position=p;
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
    internal readonly List<Quaternion> lotAngles=new();
    Matrix4x4 lot=Matrix4x4.identity;

    void House(float x,float z,float w,float d,int floors,float y=0,bool distant=false,float angle=0,bool outsideSteps=false){
        var pivot=new Vector3(x,0,z);
        if(distant)angle=12*Mathf.Sin(x*21+z*3);
        var turn=Quaternion.Euler(0,angle,0);
        lot=Matrix4x4.TRS(pivot,turn,Vector3.one)*Matrix4x4.Translate(-pivot);
        bairro.SetLot(lot);
        details.floors.lot=lot;
        if(!distant)lotAngles.Add(turn);
        BuildLot(x,z,w,d,floors,y,distant,turn,outsideSteps);
        lot=details.floors.lot=Matrix4x4.identity;
        bairro.SetLot(lot);
    }
    void BuildLot(float x,float z,float w,float d,int floors,float y,bool distant,Quaternion turn,bool outsideSteps){
        float h=floors*FloorHeight;
        var p=new Vector3(x,y,z);
        int style=rnd.Next(Bricks.Length);
        // Reserve distinct façades along the central field as visual landmarks.
        if(!distant&&Mathf.Abs(x)<33&&Mathf.Abs(z)<16)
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
                bool lit=rnd.Next(6)==0;
                // Vary distant glazing without changing the procedural layout seed.
                string tint=lit?"B89772":(style+j+k)%3==0?"58616A":"424F59";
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
                    doorApproaches.Add(new Bounds(lot.MultiplyPoint3x4(p+new Vector3(u,top*.5f,front*(d*.5f+approachDepth*.5f))),
                        new Vector3(opening+2*edgeClearance+Mathf.Abs(turn.y)*2*approachDepth,top,approachDepth+.55f)));
                    for(int s=-1;s<=1;s+=2)WallPiece(sideWall,u+s*(opening/2+.05f),floor+top/2,.11f,top,frame,false,.116f,.10f);
                    WallPiece(sideWall,u,floor+top+.055f,opening+.20f,.11f,frame,false,.116f,.10f);
                    if(style%3==0){
                        var closed=new Vector3(u,top/2,front*(face+.174f));
                        var panel=Part(building,closed,new Vector3(opening-.04f,top-.06f,.07f),JoineryPrefix+shutter);
                        panel.gameObject.name="Madeira fina";panel.gameObject.layer=Wall;
                        var box=panel.gameObject.AddComponent<BoxCollider>();box.enabled=false;
                        gates.Add((panel,closed,box));
                        Part(panel,new Vector3(-.4f,0,front*.64f),new Vector3(.038f,.11f,.65f),"B9A477");
                        for(int n=-2;n<=2;n++)Part(panel,new Vector3(n*.18f,0,front*.52f),new Vector3(.009f,.98f,.06f),"524743");
                    }else{
                        WallPiece(sideWall,u+opening/2+.43f,floor+top/2,.78f,top-.12f,JoineryPrefix+shutter,false,.18f,.065f);
                        WallPiece(sideWall,u+opening/2+.12f,floor+1.05f,.10f,.045f,"B9A477",false,.226f,.045f);
                    }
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
                    if((style+index)%3==1)
                        for(int edge=-1;edge<=1;edge+=2)for(int pleat=0;pleat<3;pleat++)
                            WallPiece(sideWall,u+edge*(opening/2-.09f-.06f*pleat),middle,.069f,top-bottom-.12f,pleat==1?"B9A477":"D7C8A9",false,-.108f,.03f);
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
            InterioresMorro.Furnish((at,size,color,solid,shape,thinWood)=>{
                if(solid)Solid(p+at,size,building,thinWood);
                if(solid||size.sqrMagnitude>1.1f)furniture.Add((at,size,color,shape));
                else details.Add(at,size,color,shape);
            },floor,plan,j,w,d,front,innerSide,decor,details);
            FinishRooms(building,p,w,d,j,plan,front,stairSide,innerSide);
            // Preserve the random stream that determines the original house footprints.
            for(int k=0;k<3;k++)rnd.Next(6);
        }
        for(int s=-1;s<=1;s+=2){
            Piece(0,h+.40f,s*face,w,.80f,wall,facade);
            if(outsideSteps&&s==-innerSide){
                // Leave a 2.4 m opening onto the landing at the rear corner.
                Piece(s*side,h+.40f,front*1.2f,wall,.80f,d-2*wall-2.4f,facade);
            }else if((Mathf.Abs(x)<17||outsideSteps&&Mathf.Abs(x)==48)&&s==innerSide){
                const float edge=2.62f;
                float span=d*.5f-wall+edge;
                Piece(s*side,h+.40f,front*(span*.5f-edge),wall,.80f,span,facade);
            }else Piece(s*side,h+.40f,0,wall,.80f,d-2*wall,facade);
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
        building.rotation=turn;
    }
    // Offset plots, not the individual pieces, so stairs, interiors and the radar move together.
    void HillsideLot(int side,int end,int lane,int row){
        int width=rnd.Next(10,15),floors=rnd.Next(1,4);
        int key=lane*31+row*17+side*211+end*47;
        var plot=new System.Random(key);
        float Shift(float amount)=>(float)(2*plot.NextDouble()-1)*amount;
        float depth=row==73?8:plot.Next(2)==0?12:13;
        float x=lane switch{
            29=>Mathf.Clamp(28.5f+Shift(2.6f),21.1f+width*.5f,35.5f-width*.5f),
            48=>Mathf.Clamp(49+Shift(3),41.8f+width*.5f,56-width*.5f),
            _=>67+Shift(3.1f)
        };
        float z=row switch{11=>11+Shift(3.4f),35=>35+Shift(2.5f),55=>55+Shift(2.1f),_=>72+Shift(2.1f)};
        float angle=Shift(lane==29?9:lane==48?10:14);
        if(lane==29&&row==35)angle*=.5f;
        if(lane==67&&row==11&&side==1&&end==1){ChapelSquare();return;}
        House(side*x,end*z,width,depth,floors,angle:angle);
    }
    public Morro(Transform parent,bool paulista=false){
        root=new GameObject(paulista?"Paraisópolis":"Alto da Bola").transform;root.SetParent(parent);
        bairro=root.gameObject.AddComponent<Bairro>();
        decal=MasonryFinish.DecalMesh();
        var temp=GameObject.CreatePrimitive(PrimitiveType.Cube);cube=temp.GetComponent<MeshFilter>().sharedMesh;temp.SetActive(false);Object.Destroy(temp);
        details=root.gameObject.AddComponent<RoomDetails>();details.Setup(cube);
        Solid(new(0,-.32f,0),new(172,.6f,164));
        ground=RocinhaGround.Build(root,paulista);
        for(int s=-1;s<=1;s+=2){
            Block(new(18*s,.02f,0),new(.16f,.035f,54),"F4F1DE");
            Block(new(0,.02f,27*s),new(36,.035f,.16f),"F4F1DE");
            Block(new(0,.02f,20*s),new(17,.035f,.16f),"F4F1DE");
            for(int k=-1;k<=1;k+=2){
                Block(new(k*8.5f,.02f,23.5f*s),new(.16f,.035f,7),"F4F1DE");
                Block(new(k*3,1.25f,s*27),new(.16f,2.5f,.16f),"F7F4EB",true);
            }
            Block(new(0,2.5f,27*s),new(6.2f,.16f,.16f),"FFFFFF",true);
            // Continuous collision surfaces behind the mesh prevent tunnelling between strands.
            Solid(new(0,1.25f,28.6f*s),new(6.14f,2.5f,.07f));
            Solid(new(0,2.5f,27.8f*s),new(6.14f,.07f,1.6f));
            for(int side=-1;side<=1;side+=2){
                Solid(new(side*3,1.25f,27.8f*s),new(.07f,2.5f,1.6f));
                Block(new(side*3,1.25f,28.6f*s),new(.085f,2.5f,.085f),"E7E9DE");
                Block(new(side*3,2.5f,27.8f*s),new(.085f,.085f,1.6f),"E7E9DE");
                for(int j=0;j<=10;j++)Block(new(side*3,j*.25f,27.8f*s),new(.022f,.022f,1.6f),"F7F4EB");
            }
            for(int j=-12;j<=12;j++){
                Block(new(j*.25f,1.25f,28.6f*s),new(.021f,2.5f,.021f),"F7F4EB");
                Block(new(j*.25f,2.5f,27.8f*s),new(.021f,.021f,1.6f),"F7F4EB");
            }
            for(int j=0;j<=10;j++)Block(new(0,j*.25f,28.6f*s),new(6,.021f,.021f),"F7F4EB");
            for(int i=1;i<=8;i++){
                float z=(27+i*.2f)*s;
                Block(new(0,2.5f,z),new(6,.022f,.022f),"F7F4EB");
                foreach(int side in new[]{-1,1})Block(new(side*3,1.25f,z),new(.022f,2.5f,.022f),"F7F4EB");
            }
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
                if(paulista)continue;
                foreach(int x in new[]{29,48,67})
                    foreach(int z in new[]{11,35,55,73})HillsideLot(s,k,x,z);
                House((12+s*k*1.3f)*s,(49+s*k*2.3f)*k,14,12,2,angle:s*k*8);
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
            if(paulista)continue;
            Block(new(s*82,2,0),new(1,4,164),"BC8C69",true);
            Block(new(0,2,s*80),new(164,4,1),"BB805C",true);
            for(int row=0;row<5;row++)for(int i=-11;i<=11;i++){
                float height=row*8+Mathf.Sin(i*.44f)*row*2.7f+rnd.Next(-3,3);
                House(i*9+row%2*4+Mathf.Sin(i*15+row)*1.8f,s*(86+row*9+Mathf.Sin(i*4+row)*2),8.8f,9,rnd.Next(2,5),height,true);
                if(Mathf.Abs(i)<9)House(s*(88+row*9),i*10,9,10,rnd.Next(2,5),height,true);
            }
        }
        Block(new(0,.02f,0),new(36,.035f,.16f),"F4F1DE");
        for(int a=0;a<48;a++){
            float t=a*Mathf.PI/24;
            if(!parts.ContainsKey("FFFFFF"))parts["FFFFFF"]=new();
            parts["FFFFFF"].Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(new Vector3(Mathf.Sin(t)*5,.024f,Mathf.Cos(t)*5),Quaternion.Euler(0,t*Mathf.Rad2Deg,0),new Vector3(.68f,.035f,.13f))});
        }
        if(paulista)BuildParaisopolis();
        else for(int s=-1;s<=1;s+=2){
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
        BuildHighRoutes(paulista);
        foreach(var pair in parts){
            if(paulista&&pair.Value.Count>240&&!pair.Key.StartsWith(GlassPrefix)&&!pair.Key.StartsWith(MasonryFinish.StreetPrefix)){
                BakeDistrictCells(pair.Key,pair.Value);
                continue;
            }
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
        AltoDaBolaCover.Build(root,cube,doorApproaches,paulista);
    }
}
}