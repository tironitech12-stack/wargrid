using UnityEngine;

namespace Wargrid {
public sealed partial class Morro {
    internal static Vector3 RoofExit(int side,int end){
        int sign=side*end;
        var center=new Vector3(side*(12+sign*1.3f),2*FloorHeight,end*(49+sign*2.3f));
        return center+Quaternion.Euler(0,sign*8,0)*new Vector3(-side*6.87f,0,end*4.04f);
    }
    void RoadPart(Vector3 center,Vector3 size,Quaternion rotation,string color,bool solid){
        if(!parts.TryGetValue(color,out var batch))parts[color]=batch=new();
        batch.Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(center,rotation,size)});
        if(!solid)return;
        var obj=new GameObject("Passagem elevada"){layer=Wall};
        obj.transform.SetParent(root,false);obj.transform.SetPositionAndRotation(center,rotation);
        obj.AddComponent<BoxCollider>().size=size;
    }
    void BuildHighRoutes(bool paulista=false){
        const string iron="394142",wood="9B7151",edge="F0AA38";
        foreach(int end in new[]{-1,1}){
            Vector3 a=paulista?new Vector3(-5.15f,8+2*FloorHeight,end*76):RoofExit(-1,end);
            Vector3 b=paulista?new Vector3(5.15f,8+2*FloorHeight,end*76):RoofExit(1,end);
            float length=(b-a).magnitude;
            var rot=Quaternion.LookRotation(b-a);
            void Bridge(float x,float y,float z,Vector3 size,string tint,bool solid=false)=>
                RoadPart(a+rot*new Vector3(x,y,z),size,rot,tint,solid);
            Bridge(0,-.12f,length/2,new(2,.23f,length+1.22f),iron,true);
            int boards=Mathf.CeilToInt((length+.93f)/.31f);
            float step=(length+.93f)/boards;
            for(int i=0;i<boards;i++)
                Bridge(0,.005f,(i+.5f)*step-.465f,new(2,.034f,step-.009f),i%3==0?"B68860":wood);
            foreach(int side in new[]{-1,1}){
                Bridge(.95f*side,.48f,length/2,new(.09f,.96f,length-.5f),iron,true);
                Bridge(.95f*side,.98f,length/2,new(.124f,.062f,length-.46f),edge);
                for(int i=0;i<7;i++)
                    Bridge(side*.95f,.5f,.32f+(length-.64f)*i/6,new(.15f,1.16f,.14f),"576264");
            }
        }
        if(paulista){
            foreach(int k in new[]{-1,1})foreach(int s in new[]{-1,1}){
                float z=s*19;
                Block(new(k*39,7.08f,z),new(6.4f,.22f,1.94f),iron,true);
                for(int i=0;i<21;i++)Block(new(k*(36+i*.3f),7.208f,z),new(.29f,.038f,1.9f),i%2==0?wood:"B68860");
                foreach(int edgeSign in new[]{-1,1}){
                    float rail=z+edgeSign*.92f;
                    Block(new(k*39,7.72f,rail),new(6,.92f,.09f),iron,true);
                    Block(new(k*39,8.2f,rail),new(6,.07f,.13f),edge);
                }
            }
            return;
        }
        foreach(int side in new[]{-1,1})foreach(int end in new[]{-1,1}){
            float x=38.5f*side;
            for(int j=0;j<8;j++){
                float z=end*(45+4*j);
                RoadPart(new Vector3(x,-.011f,z),new(.09f,.006f,1.7f),
                    Quaternion.identity,"D5AF66",false);
            }
        }
        foreach(int side in new[]{-1,1})foreach(int edgeSign in new[]{-1,1}){
            float x=side*(38.5f+edgeSign*3.28f);
            for(int i=-38;i<=38;i++){
                float z=i*2;
                if(Mathf.Abs(z)<3||Mathf.Abs(Mathf.Abs(z)-39)<4||Mathf.Abs(Mathf.Abs(z)-24)<3)continue;
                Block(new(x,.012f,z),new(.17f,.063f,1.96f),i%3==0?"8E8D80":"A9A695");
                if(i%7!=0)continue;
                float drain=x-side*edgeSign*.29f;
                Block(new(drain,-.013f,z),new(.36f,.009f,.72f),"34393A");
                for(int j=-3;j<=3;j++)
                    Block(new(drain,-.006f,z+j*.09f),new(.33f,.008f,.028f),"696C65");
            }
        }
        // An uninterrupted ground lane runs beside each raised market.
        foreach(int side in new[]{-1,1}){
            float x=79.12f*side;
            Block(new(x,.9f,0),new(4.1f,1.8f,14),"E5D4B4",true);
            for(int i=-3;i<=3;i++){
                Block(new(side*77.035f,.9f,i*2.24f),new(.104f,1.79f,.16f),"BDB4A5");
                Block(new(side*77.048f,1.73f,i*2.24f),new(.13f,.1f,2.25f),"827462");
            }
            Mark(new Vector3(side*76.97f,.93f,3.38f),-side*Vector3.right,1.81f,1.12f,0);
            Block(new(x,1.795f,0),new(4.12f,.02f,14),"C1B3A0");
            for(int j=0;j<10;j++){
                float h=(j+1)*.18f,z=side*(-10.8f+(j+.5f)*.38f);
                Block(new(x,h/2,z),new(3.85f,h,.38f),j%2==0?"B69D84":"A78E76",true);
                Block(new(x,h+.005f,z-side*.15f),new(3.82f,.012f,.048f),edge);
            }
            float angle=side*Mathf.Atan2(1.8f,7)*Mathf.Rad2Deg;
            var ramp=Quaternion.Euler(angle,0,0);
            RoadPart(new Vector3(x,.9f,10.5f*side)-ramp*Vector3.up*.16f,
                new(3.86f,.32f,Mathf.Sqrt(52.24f)),ramp,"C1B3A0",true);
            for(int j=0;j<14;j++){
                float z=(j+.5f)*.5f;
                float h=(7-z)*1.8f/7;
                if(h>.32f)Block(new(x,(h-.24f)*.5f,(7+z)*side),new(3.82f,h-.24f,.5f),"BAA483",true);
            }
            // Striped fabric shades over the market counters, clear of the stairs.
            for(int j=-7;j<=7;j++){
                string cloth=j%2==0?"E5D4B4":side>0?"BA593C":"347C76";
                float z=j*.55f;
                RoadPart(new Vector3(side*78.78f,4.96f,z),new(3.88f,.055f,.548f),
                    Quaternion.Euler(0,0,side*8),cloth,false);
                Block(new(side*76.88f,4.58f,z),new(.052f,.24f,.548f),cloth);
            }
            for(int i=-1;i<=1;i+=2){
                // Steel cantilevers bolted to the concrete kiosk roofs.
                Block(new(side*80.25f,4.76f,i*3.65f),new(.11f,.78f,.11f),iron);
                RoadPart(new(side*78.78f,4.89f,i*3.65f),new(3.89f,.095f,.09f),
                    Quaternion.Euler(0,0,side*8),iron,false);
                RoadPart(new(side*79.68f,4.72f,i*3.65f),new(1.24f,.072f,.075f),
                    Quaternion.Euler(0,0,-side*21),iron,false);
                float z=i*4.55f;
                Block(new(side*77.19f,2.22f,z),new(.22f,.84f,4.8f),"347C76",true);
                for(int j=-2;j<=2;j++)
                    Block(new(side*77.052f,2.22f,z+j*.86f),new(.058f,.55f,.076f),"D8E4CF",false,28);
                Block(new(side*77.19f,2.66f,z),new(.25f,.06f,4.82f),edge);
            }
        }
    }
}
}
