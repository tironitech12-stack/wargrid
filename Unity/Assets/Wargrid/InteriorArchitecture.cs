using UnityEngine;
namespace Wargrid {
public sealed partial class Morro {
    static readonly string[] Accent={"3C7976","457983","A6684F","52716E","496276","945744","56847B","6C788F"};
    void FinishRooms(Transform building,Vector3 p,float w,float d,int j,int plan,int front,int stairSide,int windowSide){
        float y=j*FloorHeight,half=w*.5f-.24f,end=d*.5f-.24f,limit=half-1.62f;
        float zWall=-front*(d*.5f-3.25f);
        string trim=plan%2==0?"684735":"DFCFB0",paint=Accent[plan];
        void Box(float x,float h,float z,float width,float height,float depth,string color,bool solid=false)=>
            Block(p+new Vector3(x,y+h,z),new(width,height,depth),color,solid,0,building);
        void Detail(float x,float h,float z,float width,float height,float depth,string color,int shape=0,float angle=0)=>
            details.Add(new Vector3(x,y+h,z),new Vector3(width,height,depth),color,shape,angle);
        if(root.name=="Paraisópolis"){
            // Fabric, ceiling fans and wall-mounted televisions stay outside the circulation strips.
            float screenWall=-front*(end-.065f);
            if(plan%2==0){
                Detail(.95f,2.1f,screenWall,1.55f,.96f,.105f,"24282E");
                Detail(.95f,2.1f,screenWall+front*.065f,1.42f,.82f,.028f,"506F83");
            }
            for(int n=-1;n<=1;n+=2){
                float bay=n*(w-.48f)*.31f;
                for(int fold=0;fold<5;fold++)
                    Detail(bay+n*(.45f+fold*.09f),1.74f,front*(end-.1f-fold%2*.04f),.105f,1.8f,.045f,fold%2==0?paint:"E5D4B4");
            }
            Detail(0,3.21f,1.4f,.11f,.4f,.11f,"514B40");
            Detail(0,3.01f,1.4f,1.85f,.046f,.15f,"8B6953");
            Detail(0,3.01f,1.4f,.15f,.046f,1.85f,"8B6953");
        }
        // Keep both side landings clear and leave a straight central route even in the narrowest houses.
        float opening=plan%3==0?1.64f:1.17f;
        bool divide=d>=11;
        if(divide){
            for(int s=-1;s<=1;s+=2){
                float right=limit-.16f;
                float start=opening;
                float h=plan%3==1&&s==windowSide?1.06f:3.41f;
                float x=s*(right+start)*.5f,width=right-start;
                Box(x,h*.5f,zWall,width,h,.15f,"DECBAA",true);
                foreach(int f in new[]{-1,1}){
                    Box(x,.51f,zWall+f*.079f,width,1.02f,.014f,paint);
                    Box(x,1.02f,zWall+f*.09f,width,.065f,.036f,trim);
                    Box(x,.07f,zWall+f*.09f,width,.14f,.037f,trim);
                }
                Box(s*start,h*.5f,zWall,.105f,h,.21f,trim);
                Box(s*right,h*.5f,zWall,.085f,h,.18f,trim);
                if(h<2)Box(x,h,zWall,width,.083f,.28f,"654635",true);
                else {
                    float face=zWall+front*.13f;
                    if(s==windowSide){
                        Detail(x,2.18f,face,.68f,.082f,.68f,"44372E",2,90);
                        Detail(x,2.18f,face+front*.045f,.59f,.019f,.59f,"FFF1CF",2,90);
                        Detail(x,2.28f,face+front*.061f,.028f,.22f,.018f,"312D28");
                        Detail(x+s*.07f,2.18f,face+front*.061f,.165f,.035f,.018f,"312D28");
                    }else{
                        Detail(x,2,face,1.03f,.76f,.066f,"543829");
                        Detail(x,2,face+front*.04f,.936f,.66f,.024f,"F5DFBB");
                        Detail(x,2,face+front*.056f,.82f,.55f,.01f,"ECA974");
                        Detail(x+.19f,2.12f,face+front*.067f,.19f,.01f,.19f,"FFF0BB",2,90);
                        Detail(x,1.84f,face+front*.069f,.82f,.23f,.015f,"366071");
                        Detail(x-.12f,1.92f,face+front*.08f,.45f,.13f,.012f,"507B72",1);
                    }
                    Detail(s*(start+.23f),1.26f,zWall+front*.097f,.095f,.13f,.025f,"F3EADA");
                    Detail(s*(start+.23f),1.26f,zWall+front*.116f,.044f,.058f,.02f,"77756E");
                }
            }
            if(plan%3!=1){
                Box(0,2.94f,zWall,opening*2,.94f,.15f,"DECBAA",true);
                Box(0,2.47f,zWall,opening*2+.1f,.11f,.2f,trim);
            }
        }
        // Interior wall linings stop at the two solid faces, leaving all exterior openings intact.
        float rear=-front*end;
        Box(0,.59f,rear+front*.012f,2*half,1.18f,.02f,paint);
        Box(0,1.19f,rear+front*.026f,2*half,.065f,.045f,trim);
        Box(0,.07f,rear+front*.03f,2*half,.14f,.05f,trim);
        Box(-windowSide*(half-.018f),1.14f,0,.036f,.06f,2*end,trim);

        for(int s=-1;s<=1;s+=2){
            Box(s*(half-.05f),3.345f,0,.10f,.13f,2*end,trim);
            Box(0,3.37f,s*(end-.05f),2*half,.08f,.085f,trim);
            Box(s*(half-.022f),.075f,0,.044f,.15f,2*end,trim);
            Box(s*(half+.92f)*.5f,.075f,front*(end-.025f),half-.92f,.15f,.05f,trim);
        }
        // Rafters and pendant are confined to the solid slab over the central passage.
        for(int i=-1;i<=1;i++)
            Box(i*1.85f,3.36f,0,.105f,.115f,2*end,"79604B");
        float lampZ=front*1.4f;
        Detail(0,3.21f,lampZ,.025f,.37f,.025f,"3D3731");
        Detail(0,3.02f,lampZ,.18f,.13f,.18f,"43372E",2);
        Detail(0,2.94f,lampZ,.48f,.11f,.48f,paint,2);
        Detail(0,2.88f,lampZ,.40f,.04f,.40f,"FFE3A3",2);
        Detail(0,2.84f,lampZ,.115f,.11f,.115f,"FFF2D5",1);
        details.Lamp(p+Vector3.up*y,new Vector3(w-.25f,3.6f,d-.25f),new Vector3(0,2.64f,lampZ));
        // A runner with stitched borders and contrasting woven bands.
        if(plan!=4&&plan!=3){
            float rugZ=front*(d>10?1.35f:.8f);
            float len=d>10?3.2f:2.3f;
            Detail(0,.017f,rugZ,2.06f,.01f,len,paint);
            for(int s=-1;s<=1;s+=2){
                Detail(s*.93f,.025f,rugZ,.052f,.01f,len-.12f,"E0C79D");
                for(int row=0;row<3;row++)
                    Detail(0,.026f,rugZ+s*(len*.5f-.12f-row*.095f),1.82f,.01f,.047f,row==1?"C27847":"E0C79D");
            }
        }
        // Keep the rail over the outer edge of the ascending flight.
        float railX=stairSide*(half-.105f);
        for(int i=0;i<=5;i++){
            float t=.03f+.94f*i/5f;
            Detail(railX,.5f+t*3.6f,front*(2.55f-t*5.1f),.047f,.94f,.047f,"394343");
        }
        Detail(railX,2.77f,0,.074f,.075f,6.09f,"614633",0,front*35.22f);
        // Compact tiled splashback and upper shelves on the service wall.
        if(plan==1||plan==6||plan==4){
            float z=rear+front*.125f;
            Box(0,1.79f,z,2.64f,1.08f,.16f,"D9D5BE");
            for(int i=-4;i<=4;i++)Detail(i*.28f,1.79f,z+front*.09f,.016f,1.08f,.016f,"879590");
            for(int i=-1;i<=1;i++)Detail(0,1.79f+i*.28f,z+front*.09f,2.64f,.016f,.016f,"879590");
            Box(0,1.62f,z+front*.2f,2.58f,.08f,.39f,trim);
            for(int i=-3;i<=3;i++){
                Detail(i*.29f,1.79f,z+front*.22f,.16f,.26f,.16f,i%2==0?paint:"B97642",2);
                Detail(i*.29f,1.935f,z+front*.22f,.17f,.04f,.17f,"E8D9BF",2);
            }
        }else {
            Box(0,2.1f,rear+front*.06f,1.68f,1.16f,.085f,trim);
            Box(0,2.1f,rear+front*.11f,1.51f,1,.04f,"E7D0A0");
            Box(0,1.94f,rear+front*.145f,1.38f,.52f,.038f,paint);
            Detail(.34f,2.35f,rear+front*.17f,.29f,.025f,.29f,"DA8A49",2,90);
        }
        details.floors.Floor(p,w,d,j,plan,front,zWall,divide?opening:half);
    }
}
}
