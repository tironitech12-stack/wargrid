using UnityEngine;

namespace Wargrid {
public partial class Match {
    bool chooseSP,inSP;
    Morro rio,paulista;
    void SwitchDistrict(bool sp){
        if(sp==inSP)return;
        streets?.Dispose();streets=null;
        rio??=map;
        map.Show(false);
        paulista??=new Morro(transform,true);
        map=sp?paulista:rio;
        map.Show(true);
        foreach(var name in new[]{"Morros do horizonte","Rio de Janeiro — Pão de Açúcar e Bondinho"}){
            var scenery=transform.Find(name);
            if(scenery)scenery.gameObject.SetActive(!sp);
        }
        inSP=sp;
        if(radar)Destroy(radar);
        BuildRadar();
        Physics.SyncTransforms();
    }
}
public sealed partial class Morro {
    internal void Show(bool visible)=>root.gameObject.SetActive(visible);
    internal static Vector3 PaulistaSpawn(int side,int index)=>
        new((index%8-3.5f)*5,8,(side==0?-1:1)*(92+index/8*3.6f));

    void ExternalStair(float x,float z,float baseY,float width,float depth){
        float side=Mathf.Sign(x),end=Mathf.Sign(z);
        float lane=x+side*(width/2+1.05f),rear=z+end*(depth/2-.25f);
        const float run=12,rise=2*FloorHeight,landing=2.4f;
        const string metal="394142",yellow="EFA62F";
        float start=rear-end*(landing+run);
        Vector3 At(float u,float h,float dist)=>new(lane+u*side,baseY+h,start+dist*end);
        // One sloped collision surface keeps the controller and navigation on the same grade.
        var rot=Quaternion.Euler(-end*Mathf.Atan(rise/run)*Mathf.Rad2Deg,0,0);
        float len=Mathf.Sqrt(run*run+rise*rise);
        RoadPart(At(0,rise/2,run/2)-rot*Vector3.up*.125f,new(2.1f,.25f,len),rot,"686052",true);
        for(int i=0;i<40;i++){
            float h=(i+1)*rise/40,d=(i+.5f)*run/40;
            Block(At(0,h-.105f,d),new(2.1f,.21f,.302f),i%2==0?"B2B0A8":"A9A695");
            if(i%5==0)Block(At(0,h+.006f,d-.117f),new(2.08f,.015f,.067f),yellow);
        }
        Block(At(0,rise-.12f,run+landing/2),new(2.1f,.24f,landing),"C1B3A0",true);
        foreach(float d in new[]{4f,8,12,14.25f}){
            float h=Mathf.Min(rise,d*rise/run);
            Block(At(.87f,h/2-.12f,d),new(.24f,h-.24f,.24f),metal,true);
        }
        for(int i=0;i<=12;i++)Block(At(.98f,i*rise/12+.49f,i),new(.09f,1,.09f),metal);
        foreach(float h in new[]{.46f,.96f}){
            RoadPart(At(.98f,rise/2+h,run/2),new(.11f,.1f,len),rot,h>.5f?yellow:metal,true);
            if(Mathf.Abs(x)!=28)Block(At(.98f,rise+h,run+landing/2),new(.11f,.1f,landing),metal,true);
            Block(At(0,rise+h,run+landing),new(2.1f,.1f,.11f),metal,true);
        }
        Block(At(.98f,rise+.48f,run+landing),new(.12f,1,.12f),metal);
    }

    void StreetDetails(){
        // Local longitudinal distances follow the tilted pavement.
        foreach(float x in new[]{-78f,-59,-39,-19.5f,0,19.5f,39,59,78}){
            float half=x==0?3.5f:3;
            for(int edge=-1;edge<=1;edge+=2){
                for(int j=-6;j<=6;j++){
                    float z=j*1.94f;
                    Block(new(x+edge*half,.035f,z),new(.18f,.084f,1.92f),j%3==0?"8E8D80":"A9A695");
                    if(j%5!=0)continue;
                    float drain=x+edge*(half-.31f);
                    Block(new(drain,.016f,z),new(.38f,.025f,.8f),"34393A");
                    for(int n=-3;n<=3;n++)Block(new(drain,.034f,z+n*.1f),new(.37f,.016f,.035f),"696C65");
                }
            }
            if(x!=0)for(int j=-3;j<=3;j++)
                Block(new(x,.016f,j*3.5f),new(.105f,.012f,1.6f),"D5AF66");
            if(Mathf.Abs(x)==39||x==0)foreach(int sign in new[]{-1,1})
                for(int n=-3;n<=3;n++)Block(new(x+n*.8f,.019f,sign*10.8f),new(.41f,.016f,1.8f),"DED7BE");
        }
    }

    // The valley stays at pitch level. Both streets rise eight metres over 24 m.
    void BuildParaisopolis(){
        const string cream="F4F1DE",iron="30404B";
        CharacterDetails();
        DenseBlocks();
        TerraceRoutes();
        string[] colors={"267875","EFA62F","599AD0","B54B33"};
        for(int s=-1;s<=1;s+=2){
            Block(new(s*82,1,0),new(1,2,68),MasonryFinish.BrickPrefix+"EAC8B7",true);
            Solid(new(s*82,8,0),new(1,24,218));
            for(int end=-1;end<=1;end+=2){
                Block(new(s*82,5,end*83),new(1,10,50),MasonryFinish.BrickPrefix+"EAC8B7");
                for(int i=0;i<12;i++)Block(new(s*82,1+i/3f,end*(35+i*2)),new(1,2+i*2/3f,2),MasonryFinish.BrickPrefix+"EAC8B7");
            }
            Block(new(0,11,s*108),new(164,6,1),MasonryFinish.BrickPrefix+"EBD5BA",true);
            Solid(new(0,3.5f,s*83),new(164,9,50));
            var tilt=Quaternion.Euler(-s*Mathf.Atan(1f/3)*Mathf.Rad2Deg,0,0);
            lot=Matrix4x4.TRS(new(0,4,s*46),tilt,Vector3.one);
            float length=Mathf.Sqrt(640);
            var center=new Vector3(0,-.5f,0);
            var size=new Vector3(164,1,length);
            StreetDetails();
            var ramp=new GameObject("Ladeira de Paraisópolis"){layer=Wall};
            ramp.transform.SetParent(root,false);
            ramp.transform.SetPositionAndRotation(lot.MultiplyPoint3x4(center),tilt);
            ramp.AddComponent<BoxCollider>().size=size;
            // Painted flag, laid on the same plane as the road.
            Block(new(0,.012f,0),new(7,.02f,10),"267875");
            lot*=Matrix4x4.Rotate(Quaternion.Euler(0,45,0));
            Block(new(0,.026f,0),new(4,.012f,4),"EFA62F");
            for(int i=0;i<8;i++){
                lot*=Matrix4x4.Rotate(Quaternion.Euler(0,22.5f,0));
                Block(new(0,.04f,0),new(2.9f,.015f,.6f),"2F5680");
            }
            lot=Matrix4x4.identity;
            for(int k=-1;k<=1;k+=2){
                foreach(int x in new[]{28,48,69}){
                    House(k*x,s*14,12,14,2,outsideSteps:true);
                    ExternalStair(k*x,s*14,0,12,14);
                    House(k*x,s*(70+(x%3-1)*k),12+x%3,12,2+(x==48?1:0),8,angle:-s*k*(4+x%5));
                }
                House(k*11,s*71,12,14,2,8,outsideSteps:true);
                ExternalStair(k*11,s*71,8,12,14);
                BaseWall(k,s);
                Block(new(k*2,9.2f,s*80),new(4,2.4f,1),iron,true);
                foreach(int x in new[]{10,29,49,69}){
                    for(int j=0;j<3;j++){
                        float z=s*(38+j*8),top=7+j*2.66667f;
                        string tint=colors[(x+j)%4];
                        bool passage=j==1&&x!=69;
                        if(passage)CommercialPassage(k,s,x,z,top,tint);
                        else Block(new(k*x,top/2,z),new(10,top,7.7f),MasonryFinish.BrickPrefix+"FFA989",true);
                        int seed=x*7+j*13+(k+1)*4+(s+1)*2;
                        int levels=1+seed%3;
                        float roof=top+levels*3;
                        Block(new(k*x,top+levels*1.5f,z),new(10,levels*3,7.7f),MasonryFinish.BrickPrefix+Bricks[seed%Bricks.Length],true);
                        for(int floor=0;floor<levels;floor++){
                            float h=top+floor*3;
                            Block(new(k*x,h,z),new(10.25f,.22f,7.96f),"B2B0A8");
                            for(int face=-1;face<=1;face+=2){
                                if((seed+floor)%3==0)
                                    Block(new(k*x+face*5.02f,h+1.5f,z),new(.06f,2.8f,7.65f),MasonryFinish.PlasterPrefix+Painted[seed%Painted.Length]);
                                for(int col=-1;col<=1;col++){
                                    Block(new(k*x+face*5.08f,h+1.56f,z+col*2.45f),new(.14f,1.48f,1.45f),cream);
                                    Block(new(k*x+face*5.16f,h+1.56f,z+col*2.45f),new(.05f,1.28f,1.25f),iron);
                                    Block(new(k*x+face*5.2f,h+1.56f,z+col*2.45f),new(.05f,1.28f,.05f),"B2B0A8");
                                    Block(new(k*x+col*3,h+1.55f,z+face*3.86f),new(1.6f,1.45f,.09f),iron);
                                }
                                Block(new(k*x+face*5.04f,h+1.5f,z-3.7f),new(.24f,3,.25f),"B2B0A8");
                            }
                        }
                        Block(new(k*x,roof,z),new(10.4f,.24f,8),"C1B3A0");
                        RoofLife(k*x,z,roof,seed);
                        if(seed%3!=1){
                            Block(new(k*x+2,roof+.7f,z+1),new(1.6f,1.35f,1.6f),"2F5680");
                            Block(new(k*x+2,roof+1.4f,z+1),new(1.8f,.15f,1.8f),iron);
                        }
                        if(passage)continue;
                        Block(new(k*(x-5),top-2.9f,z),new(.12f,5.8f,7.4f),tint);
                        Block(new(k*(x-5.1f),top-3.2f,z),new(.16f,4.7f,4.8f),iron);
                        Block(new(k*(x-5.7f),top-.55f,z),new(1.6f,.18f,5.8f),tint);
                        for(int slat=0;slat<20;slat++)
                            Block(new(k*(x-5.2f),top-1-slat*.23f,z),new(.08f,.045f,4.75f),"56585B");
                        Block(new(k*(x-5.2f),top-3.1f,z+3),new(.25f,5.6f,.16f),cream);
                        if(x==10){
                            for(int n=-1;n<=1;n++)Block(new(0,top+1+n*.17f,z+n*.36f),new(11,.05f,.05f),iron);
                            for(int n=-6;n<=6;n++)Block(new(n*.72f,top+.76f,z),new(.54f,.5f,.04f),colors[(n+6+j)%4]);
                        }
                    }
                }
                foreach(int x in new[]{8,21,41,60,77}){
                    Block(new(k*x,.68f,s*28),new(3,1.36f,1.5f),CoverWoodPrefix+"745743",true);
                    Block(new(k*x,1.32f,s*28),new(3.1f,.12f,1.6f),"EFA62F");
                }
                for(int j=0;j<5;j++)House(k*(33+j*10),s*(95+Mathf.Sin(j*4+k)*1.6f),8.5f,12,2+(j+k+1)%2,8,angle:4*Mathf.Sin(j*5+s));
            }
            for(int row=0;row<3;row++){
                for(int i=-9;i<=9;i++)House(i*10,s*(116+row*10),10,10,rnd.Next(2,5),8+row*6,true);
                for(int i=-10;i<=10;i++){
                    if(s>0&&Mathf.Abs(i)<5){
                        House(130+row*10,i*10,10,10,rnd.Next(2,5),row*6,true);
                        continue;
                    }
                    House(s*(89+row*10),i*10,10,10,rnd.Next(2,5),row*5+Mathf.Min(8,Mathf.Max(0,Mathf.Abs(i)*10-34)/3f),true);
                }
            }
        }
        // Casa de Pedra: vaulted entrance and ceramic inlays.
        for(int i=0;i<=18;i++){
            float a=i*Mathf.PI/18;
            var p=new Vector3(-58+3*Mathf.Cos(a),3+3*Mathf.Sin(a),0);
            Block(p,new(1.35f,1.15f,4),"956645",false,a*Mathf.Rad2Deg);
            for(int s=-1;s<=1;s+=2){
                Block(p+Vector3.forward*s*2.03f,new(.65f,.65f,.09f),colors[i%4],false,i*27);
                Block(p+Vector3.forward*s*2.09f,new(.29f,.29f,.06f),cream,false,i*27);
            }
        }
        for(int s=-1;s<=1;s+=2){
            Block(new(-58+s*3,1.5f,0),new(1.4f,3,4),"956645",true);
            Block(new(-58+s*5,3,0),new(3,6,6),"956645",true);
        }
        Solid(new(-58,5,0),new(5,1,4));
        // White tower, terraced pools and tennis court across the wall.
        Block(new(120,-1,0),new(46,2,100),"427E43");
        for(int end=-1;end<=1;end+=2){
            Block(new(93,2.09f,28*end),new(13,.16f,14),cream);
            Block(new(93,2.2f,28*end),new(11,.1f,12),"42C8D2");
            for(int i=0;i<7;i++){
                float x=118+10*i;
                Block(new(x,12,54*end),new(10,24,12),"C1B3A0");
            }
        }
        Block(new(112,26,0),new(18,52,24),cream);
        Landmarks();
        StreetFinish();
        Skyline();
        Block(new(93,1,0),new(22,2,86),"427E43");
        Block(new(91,2.03f,0),new(16,.05f,33),"AC4844");
        Block(new(91,2.07f,0),new(11,.05f,24),"508663");
        for(int s=-1;s<=1;s+=2){
            Block(new(91+s*5.5f,2.11f,0),new(.15f,.04f,24),cream);
            foreach(int z in new[]{6,12})Block(new(91,2.11f,s*z),new(11,.04f,.15f),cream);
        }
        Block(new(91,2.6f,0),new(13,1,.08f),iron);
    }
}
}
