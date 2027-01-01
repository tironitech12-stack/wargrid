using UnityEngine;
namespace Wargrid {
public sealed partial class Morro {
    const string SteelSP="394142",ChalkSP="F4F1DE";
    // Only the original footprint is solid. Trim stays out of navigation and cover tests.
    void BaseWall(int side,int end){
        float x=side*11,z=end*84;
        Block(new(x,9.35f,z),new(16,2.7f,1),MasonryFinish.BrickPrefix+"EAC8B7",true);
        Block(new(x,8.14f,z),new(16.02f,.28f,1.04f),"C1B3A0");
        Block(new(x,10.64f,z),new(16.08f,.12f,1.12f),"C1B3A0");
        for(int j=-2;j<=2;j++)
            Block(new(x+j*3.945f,9.41f,z),new(.21f,2.48f,1.065f),"C1B3A0");
    }
    void BaseWorkshop(float x,float z,float h,int side,int end,int style){
        string plaster=MasonryFinish.PlasterPrefix+Painted[3+style];
        Block(new(x,8+h/2,z),new(6,h,2.8f),plaster,true);
        Block(new(x,8.19f,z),new(6.045f,.38f,2.85f),"C1B3A0");
        Block(new(x,8+h-.11f,z),new(6.07f,.15f,2.9f),"C1B3A0");
        // The entrance faces the lane. A recessed-looking barred window faces spawn.
        float front=z+end*1.4f,wx=x-side*1.12f;
        Block(new(wx,9.68f,front+end*.025f),new(2.06f,1.3f,.08f),"C1B3A0");
        Block(new(wx,9.68f,front+end*.077f),new(1.88f,1.12f,.035f),"24373C");
        for(int j=-3;j<=3;j++)
            Block(new(wx+j*.24f,9.68f,front+end*.114f),new(.032f,1.14f,.045f),"738080");
        Block(new(wx,9.68f,front+end*.105f),new(1.9f,.04f,.05f),"738080");
        Block(new(wx,9.035f,front+end*.09f),new(2.18f,.105f,.22f),"C1B3A0");
        float door=x+side*1.44f;
        Block(new(door,9.16f,front+end*.052f),new(1.25f,2.32f,.116f),"C1B3A0");
        Block(new(door,9.11f,front+end*.123f),new(1.07f,2.22f,.048f),JoineryPrefix+"825D42");
        for(int i=1;i<5;i++)
            Block(new(door,8+i*.44f,front+end*.15f),new(1.03f,.026f,.02f),"49372D");
        Block(new(door-side*.37f,9,front+end*.18f),new(.14f,.05f,.07f),"C1B3A0");
        float vent=x-side*3.03f;
        Block(new(vent,10.12f,z),new(.09f,.66f,1.34f),SteelSP);
        for(int j=-2;j<=2;j++)
            Block(new(vent-side*.05f,10.12f+j*.117f,z),new(.055f,.047f,1.28f),"86938E");
    }
    void DenseBlocks(){
        // Split the long outer streets into short alleys, leaving both ends open.
        foreach(int k in new[]{-1,1})foreach(int s in new[]{-1,1}){
            for(int i=0;i<6;i++){
                float x=k*(78.7f+(i%3)*.36f),z=s*(9+i*4.1f),h=4+(i*7+k*s+9)%6;
                float w=3.9f+i%2*.7f;
                Block(new(x,h/2,z),new(w,h,4.12f),MasonryFinish.BrickPrefix+Bricks[i],true);
                Block(new(x,h,z),new(w+.4f,.22f,4.15f),"C1B3A0");
                Block(new(x-k*w/2,1.5f,z),new(.15f,3,3.95f),MasonryFinish.PlasterPrefix+Painted[i+2]);
                Block(new(x-k*(w/2+.1f),1.16f,z-.72f),new(.1f,2.32f,1.16f),SteelSP);
                for(float y=1.7f;y<h-.6f;y+=3)
                    Block(new(x-k*(w/2+.1f),y,z+1),new(.12f,1.1f,1.24f),"294352");
                footprints.Add(new Rect(x-w/2,z-2,w,4));lotAngles.Add(Quaternion.identity);
            }
            for(int i=0;i<4;i++){
                float x=k*(26+13*i),z=s*(87+i%2*.6f);
                float h=3.1f+(i%2)*.8f;
                BaseWorkshop(x,z,h,k,s,i);
                for(int n=-9;n<=9;n++)
                    RoadPart(new(x+n*.35f,8+h+(n%2)*.03f,z),new(.36f,.09f,3.5f),Quaternion.Euler(7*s,0,0),"8E8D80",false);
                Block(new(x,9.2f,z-s*1.42f),new(3,2.4f,.08f),SteelSP);
            }
        }
    }
    void RoofLife(float x,float z,float h,int seed){
        float side=Mathf.Sign(x);
        if(seed%2==0){
            Block(new(x-2*side,h+1.25f,z),new(4,2.5f,5),MasonryFinish.BrickPrefix+"FFA989");
            Block(new(x-4.03f*side,h+1.3f,z),new(.09f,1.2f,2),SteelSP);
            for(int i=-7;i<=7;i++)
                RoadPart(new(x-2*side,h+2.66f+i*.035f,z+i*.39f),new(4.7f,.1f,.42f),Quaternion.Euler(-5,0,0),i%2==0?"A9A695":"8E8D80",false);
        }else{
            foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1}){
                var p=new Vector3(x+a*4,h,z+b*3);
                Block(p+Vector3.up*.55f,new(.3f,1.1f,.3f),"B2B0A8");
                for(int i=-1;i<=1;i++)Block(p+new Vector3(i*.09f,1.46f,0),new(.038f,1,.038f),"734D39");
            }
        }
        float ledge=x-side*5.65f;
        Block(new(ledge,h-3,z),new(1.45f,.16f,4.8f),"C1B3A0");
        Block(new(ledge-side*.68f,h-2,z),new(.07f,.07f,4.8f),SteelSP);
        for(int j=-5;j<=5;j++)Block(new(ledge-side*.68f,h-2.5f,z+j*.46f),new(.05f,1,.05f),SteelSP);
        for(int j=-2;j<=2;j++)Block(new(ledge-side*.74f,h-2.34f,z+j*.86f),new(.05f,.74f,.68f),Painted[(seed+j)%Painted.Length]);
        Block(new(x-side*5.32f,h-1.2f,z+3),new(.68f,.68f,1.15f),"DEDDD4");
        for(int n=-2;n<=2;n++)Block(new(x-side*5.67f,h-1.2f+n*.09f,z+3),new(.03f,.04f,.9f),SteelSP);
    }

    void TerraceRoutes(){
        foreach(int s in new[]{-1,1})foreach(int k in new[]{-1,1}){
            // Broad steps beside the sloped street. Each rise stays below the controller step limit.
            for(int i=0;i<48;i++){
                float y=(i+1)/6f,z=s*(34.25f+i*.5f);
                Block(new(k*77,y-.105f,z),new(3.7f,.21f,.501f),"C1B3A0",true);
                Block(new(k*77,y-.08f,z-s*.253f),new(3.68f,.14f,.013f),Painted[(i/3)%Painted.Length]);
                if(i%6==0)Block(new(k*79,y+.45f,z),new(.09f,1.1f,.09f),SteelSP);
            }
            RoadPart(new(k*79,4.98f,s*46),new(.09f,.09f,25.3f),Quaternion.Euler(-s*18.435f,0,0),"EFA62F",true);
            for(int i=0;i<3;i++){
                float x=k*(i%2==0?57.2f:60.7f),z=s*(39+i*7);
                Block(new(x,(Mathf.Abs(z)-34)/3+1.35f,z),new(2.25f,2,1.55f),CoverWoodPrefix+"745743",true);
            }
        }
    }

    void Landmarks(){
        // Faceted circular balcony fronts, individual pools and planted parapets.
        for(int floor=0;floor<13;floor++){
            float y=floor*4;
            Block(new(102,y+2,0),new(2,3,20),"345061");
            for(int i=-13;i<=13;i++){
                float a=i*.089f;
                Vector3 p=new(108-13*Mathf.Cos(a),y,13*Mathf.Sin(a));
                var q=Quaternion.Euler(0,a*Mathf.Rad2Deg,0);
                RoadPart(p+q*Vector3.right*5,new(10.2f,.48f,1.32f),q,ChalkSP,false);
                RoadPart(p+Vector3.up*.56f,new(.32f,1.17f,1.26f),q,ChalkSP,false);
                if(Mathf.Abs(i)>3)RoadPart(p+q*Vector3.right*.65f+Vector3.up*1.06f,new(.96f,.7f+.24f*Mathf.Cos(i*31+floor),1.26f),q,i%2==0?"427E43":"396440",false);
                else RoadPart(p+q*Vector3.right*2.7f+Vector3.up*.87f,new(4.75f,.12f,1.27f),q,"36BCCB",false);
            }
            foreach(int k in new[]{-1,1})for(int j=0;j<5;j++)
                Block(new(105+j*3.3f,y+2,k*12.04f),new(1.72f,2.25f,.13f),"345061");
        }
        foreach(int k in new[]{-1,1}){
            for(int i=-5;i<=5;i++)Block(new(91+k*7.5f,4,i*3.2f),new(.085f,4,.085f),SteelSP);
            for(int i=0;i<19;i++)Block(new(91+k*7.5f,2.2f+i*.21f,0),new(.018f,.018f,32),SteelSP);
            for(int i=-4;i<=4;i++)Block(new(91+i*1.85f,4,k*16),new(.09f,4,.09f),SteelSP);
            for(int i=0;i<18;i++)Block(new(91,2.2f+i*.21f,k*16),new(15,.02f,.02f),SteelSP);
        }
        var rng=new System.Random(382);
        string[] tile={"E8B244","38888A","EBE0C8","B54B33","599AD0","427E43"};
        foreach(int face in new[]{-1,1})foreach(int k in new[]{-1,1}){
            for(int i=0;i<130;i++){
                float u=(float)rng.NextDouble(),v=(float)rng.NextDouble();
                var p=new Vector3(-58+k*(3.5f+u*3),.12f+v*5.9f,face*3.04f);
                float w=.1f+.25f*(float)rng.NextDouble();
                Block(p,new(w,w,.13f),i%4==0?tile[i%6]:i%2==0?"B48559":"754F3A",false,i*42);
            }
            for(int i=0;i<8;i++){
                var p=new Vector3(-58+k*(4+i%2*1.66f),.7f+i*.69f,face*3.17f);
                for(int n=0;n<6;n++)Block(p,new(.78f,.23f,.15f),tile[i%6],false,n*30);
                Block(p+Vector3.forward*face*.1f,new(.34f,.34f,.1f),tile[(i+2)%6],false,45);
            }
            for(int i=0;i<26;i++){
                float x=-58+k*(2.8f+i%7*.58f);
                Block(new(x,6+.48f*Mathf.Sin(i*5),face*(i%4)),new(1,.98f,1.3f),i%2==0?"427E43":"396440",false,27*i);
                if(i<8)Block(new(x,5.63f,face*3.3f),new(.17f,1.4f+.9f*Mathf.Sin(i),.23f),"427E43");
            }
        }
        foreach(int k in new[]{-1,1}){
            for(int i=0;i<3;i++)Block(new(k*20.5f,.2f+i*.38f,0),new(1+i*.65f,.38f,7),"267875",true);
            Block(new(k*19,4.5f,0),new(.13f,1,8),"267875");
            DistrictSign(new(k*18.9f,4.5f,0),-k*Vector3.right,"PALMEIRINHA",.13f);
        }
    }

    Material signMaterialSP;
    void DistrictSign(Vector3 p,Vector3 normal,string label,float scale){
        var sign=new GameObject(label).transform;sign.SetParent(root,false);
        sign.SetPositionAndRotation(p,Quaternion.LookRotation(-normal));
        var text=sign.gameObject.AddComponent<TextMesh>();
        text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;
        text.fontSize=64;text.characterSize=scale;text.text=label;
        var shader=Resources.Load<Shader>("WargridStreetSign");
        if(shader&&text.font){
            text.font.RequestCharactersInTexture(label,64);
            if(!signMaterialSP){
                signMaterialSP=new Material(shader){mainTexture=text.font.material.mainTexture};
                materials["placas-sp"]=signMaterialSP;
            }
            sign.GetComponent<Renderer>().sharedMaterial=signMaterialSP;
        }
    }

    void CommercialPassage(int k,int s,int x,float z,float top,string tint){
        string[] names={"PADARIA DA VILA","AÇOUGUE CENTRAL","BARBEARIA","ADEGA 12","MERCADINHO","OFICINA DE MOTOS","FARMÁCIA","CELULARES","HORTIFRÚTI","LANCHONETE","IGREJA DA PAZ","DEPÓSITO DE BEBIDAS"};
        int id=(x==10?0:x==29?4:8)+(s+1)+(k+1)/2;
        float cx=k*x;
        // Two doors across the slope, leaving a continuous aisle on the road grade.
        foreach(int face in new[]{-1,1}){
            Block(new(cx,top/2,z+face*3.78f),new(10,top,.24f),MasonryFinish.BrickPrefix+"FFA989",true);
            Block(new(cx+k*face*4.94f,top-1,z),new(.22f,2,7.6f),tint,true);
            foreach(int edge in new[]{-1,1})
                Block(new(cx+face*4.94f,top/2,z+edge*2.8f),new(.22f,top,2),tint,true);
        }
        Block(new(cx,top-.12f,z),new(10,.24f,7.6f),"C1B3A0",true);
        Block(new(cx-k*6.35f,top-1.18f,z),new(.23f,1.24f,7.4f),"203D42");
        DistrictSign(new(cx-k*6.49f,top-1.18f,z),-k*Vector3.right,names[id],.088f);
        for(int j=-7;j<=7;j++)Block(new(cx-k*5.65f,top-1.91f,z+j*.47f),new(1.48f,.18f,.47f),j%2==0?tint:ChalkSP);
        for(int row=0;row<3;row++){
            float h=4.2f+row*.56f;
            Block(new(cx,h,z-s*3.05f),new(7,.1f,1),"9B7151",true);
            for(int i=-6;i<=6;i++)Block(new(cx+i*.5f,h+.21f,z-s*3),new(.33f,.36f,.36f),Painted[(id+row+i+11)%11]);
        }
        Block(new(cx,5.15f,z+s*2.62f),new(5.4f,1.35f,1.15f),tint,true);
        Block(new(cx,5.86f,z+s*2.62f),new(5.55f,.12f,1.24f),ChalkSP);
        // Keep the centre free, with a distinct work area on the high side of each shop.
        var shelf=new Vector3(cx,5.97f,z+s*2.62f);
        if(id==0||id==8||id==1){
            for(int i=-3;i<=3;i++)for(int n=-1;n<=1;n++){
                var at=shelf+new Vector3(i*.69f,.04f,n*.3f);
                Block(at,id==0?new Vector3(.57f,.16f,.19f):new Vector3(.32f,.27f,.27f),
                    id==0?"D7984E":id==1?"AD493D":i%2==0?"427E43":"EFA62F",false,9*n);
            }
        }else if(id==2||id==7){
            for(int j=-1;j<=1;j++){
                var panel=shelf+new Vector3(j*1.8f,1.13f,s*.95f);
                Block(panel,new(1.48f,1.96f,.12f),SteelSP);
                Block(panel-Vector3.forward*s*.08f,new(1.31f,1.72f,.08f),id==2?"A8C5CA":"599AD0");
            }
        }else if(id==5){
            for(int j=0;j<3;j++)for(int i=0;i<12;i++){
                float a=i*Mathf.PI/6;
                Block(shelf+new Vector3((j-1)*1.52f+.48f*Mathf.Cos(a),.63f+.48f*Mathf.Sin(a),0),
                    new(.23f,.28f,.34f),"292D30",false,i*30);
            }
        }else if(id==6||id==10){
            var cross=shelf+new Vector3(0,1.36f,s*.88f);
            Block(cross,new(.28f,2,.15f),ChalkSP);
            Block(cross+Vector3.up*(id==10?.4f:0),new(1.47f,.28f,.15f),ChalkSP);
        }else{
            for(int i=-6;i<=6;i++){
                var at=shelf+Vector3.right*(i*.36f);
                Block(at+Vector3.up*.18f,new(.19f,.47f,.19f),i%2==0?"427E43":"A24D38");
                Block(at+Vector3.up*.45f,new(.11f,.18f,.11f),SteelSP);
            }
        }
        for(int n=-1;n<=1;n+=2){
            Block(new(cx+n*2.6f,top-.35f,z),new(1.65f,.1f,.27f),"FFF3C4");
            Block(new(cx-k*5.12f,5.74f,z+n*2.65f),new(.08f,1.03f,.8f),ChalkSP);
            for(int j=-2;j<=2;j++)
                Block(new(cx-k*5.18f,5.75f+j*.14f,z+n*2.65f),new(.06f,.064f,.56f),j==2?tint:SteelSP);
        }
        if(id==10){
            Block(new(cx-k*5.28f,6,z+2.82f),new(.12f,1.45f,.18f),ChalkSP);
            Block(new(cx-k*5.28f,6.24f,z+2.82f),new(.12f,.18f,1),ChalkSP);
        }
    }

    void StreetFinish(){
        foreach(int s in new[]{-1,1}){
            foreach(int k in new[]{-1,1}){
                foreach(int x in new[]{10,29,49,69}){
                    var face=new Vector3(k*x,2.25f,s*34.135f);
                    Mark(face,Vector3.back*s,5.6f,2.65f,(x+(s+1)*2+k+1)%MasonryFinish.Marks);
                    Block(face+new Vector3(k*3.1f,.82f,0),new(2.94f,.52f,.09f),"24485C");
                    DistrictSign(face+new Vector3(k*3.1f,.82f,-s*.06f),Vector3.back*s,x==10?"LADEIRA BRASIL":x==29?"RUA DO CAMPO":x==49?"RUA DA FEIRA":"ESCADÃO",.043f);
                    for(int n=0;n<3;n++){
                        var box=face+new Vector3(-k*3.8f,-.8f+n*.42f,-s*.14f);
                        Block(box,new(.42f,.39f,.32f),"686052");
                        Block(box-Vector3.forward*s*.18f,new(.29f,.19f,.04f),"345061");
                    }
                    Block(face+new Vector3(-k*4.15f,.6f,-s*.06f),new(.085f,5.65f,.1f),SteelSP);
                }
                for(int n=0;n<10;n++){
                    float z=s*(3+n*2.6f);
                    Block(new(k*41.9f,.03f,z),new(.26f,.12f,2.53f),n%3==0?"8E8D80":"A9A695",false,n%4-2);
                    if(n%3==0)Block(new(k*41.47f,.008f,z),new(.56f,.018f,.65f),SteelSP);
                }
            }
            // Double-sided mosaic gateway.
            Block(new(-58,6.38f,2.13f*s),new(5.6f,.83f,.24f),"754F3A");
            DistrictSign(new(-58,6.38f,2.28f*s),Vector3.forward*s,"CASA DE PEDRA",.078f);
        }
    }

    void Skyline(){
        var r=new System.Random(8742);
        for(int i=0;i<50;i++){
            float a=i*Mathf.PI/25;
            var rot=Quaternion.Euler(0,a*Mathf.Rad2Deg,0);
            var axis=rot*Vector3.forward;
            float distance=138+r.Next(15);
            var p=axis*distance;
            int floors=r.Next(8,21);
            float w=r.Next(8,16),h=floors*3;
            RoadPart(p+Vector3.up*h*.5f,new(w,h,10),rot,i%3==0?"A9A695":"BFCBC3",false);
            for(int j=3;j<floors;j++)
                RoadPart(p+Vector3.up*(j*3+1.6f)-axis*5.1f,new(w-.9f,1.55f,.24f),rot,j%4==0?"516875":"657481",false);
            RoadPart(p+Vector3.up*(h+1.5f),new(w*.56f,3,6),rot,"8E8D80",false);
            if(i%5==0)Block(p+Vector3.up*(h+6),new(.22f,10,.22f),SteelSP);
        }
    }
}
}

