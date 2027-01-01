using UnityEngine;
using System.Collections.Generic;
namespace Wargrid {
public sealed partial class Morro {
    // Cull distant trim without disappearing walls, road surfaces or gameplay cover.
    void BakeDistrictCells(string paint,List<CombineInstance> items){
        var cells=new Dictionary<Vector3Int,List<CombineInstance>>();
        foreach(var item in items){
            var m=item.transform;
            bool fine=m.GetColumn(0).sqrMagnitude+m.GetColumn(1).sqrMagnitude+m.GetColumn(2).sqrMagnitude<.46f;
            var key=new Vector3Int(Mathf.FloorToInt(m.m03/62),fine?1:0,Mathf.FloorToInt(m.m23/62));
            if(!cells.TryGetValue(key,out var batch))cells[key]=batch=new();
            batch.Add(item);
        }
        foreach(var cell in cells){
            var o=new GameObject(paint);o.transform.SetParent(root,false);
            var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.CombineMeshes(cell.Value.ToArray());
            if(paint.StartsWith(MasonryFinish.BrickPrefix))MasonryFinish.ProjectBrickUV(mesh);
            else if(paint=="E5D4B4")MasonryFinish.ProjectBrickUV(mesh,2.75f,1.45f);
            else if(paint=="C1B3A0"||paint.StartsWith(MasonryFinish.PlasterPrefix)||paint.StartsWith(DistantPlasterPrefix))MasonryFinish.ProjectBrickUV(mesh,5.6f,3.6f);
            o.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=o.AddComponent<MeshRenderer>();renderer.sharedMaterial=Paint(paint);
            if(cell.Key.y==1){
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                var group=o.AddComponent<LODGroup>();
                group.localReferencePoint=mesh.bounds.center;group.size=10;
                group.SetLODs(new[]{new LOD(.054f,new Renderer[]{renderer})});
            }
            mesh.UploadMeshData(true);
        }
    }
    // Continuous elevated lane. Its mesh is also the collision surface.
    void Hillside(int k,int s){
        var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
        var rng=new System.Random(91+k*19+s*3);
        Vector3 previous=default;
        for(int i=0;i<=32;i++){
            float u=i/32f,t=u*Mathf.PI;
            float z=s*(30+i),x=k*59+1.7f*Mathf.Sin(2*t)*Mathf.Sin(t)+.55f*k*Mathf.Sin(3*t);
            float y=Mathf.Clamp((i-4)/3f,0,8)+Mathf.Sin(t)*(.95f+.65f*Mathf.Sin(4*t+k*s*.7f))+.018f;
            var p=new Vector3(x,y,z);
            float w=1.55f+.38f*Mathf.Cos(4*t);
            int n=v.Count;
            for(int a=-1;a<=1;a+=2){
                v.Add(p+Vector3.right*a*w);uv.Add(new(a*w/4f,i/4f));
                if(i==0)continue;
                var from=v[n-2+(a+1)/2];var to=v[v.Count-1];var delta=to-from;
                var q=Quaternion.LookRotation(delta);
                var center=(to+from)*.5f;
                RoadPart(center-Vector3.up*.98f,new(.18f,2,delta.magnitude+.08f),q,"C1B3A0",true);
                if(i>3&&i<29&&i%9!=0)
                    RoadPart(center+Vector3.up*.37f,new(.16f,.74f,delta.magnitude+.03f),q,i%5==0?"D6AC73":"B2B0A8",true);
            }
            if(i>0){
                if(s>0)tris.AddRange(new[]{n-2,n,n+1,n-2,n+1,n-1});
                else tris.AddRange(new[]{n-2,n+1,n,n-2,n-1,n+1});
                var d=p-previous;
                if(i%3==0)RoadPart((p+previous)*.5f+Vector3.up*.014f,new(.095f,.012f,.81f),Quaternion.LookRotation(d),"D5AF66",false);
            }
            previous=p;
        }
        var lane=new GameObject("Travessa do Mirante"){layer=Wall};lane.transform.SetParent(root,false);
        var mesh=new Mesh{name="Travessa curva"};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);
        mesh.RecalculateNormals();mesh.RecalculateTangents();
        lane.AddComponent<MeshFilter>().sharedMesh=mesh;
        lane.AddComponent<MeshRenderer>().sharedMaterial=ground.RoadMaterial;
        lane.AddComponent<MeshCollider>().sharedMesh=mesh;

        // Stepped plots along the perimeter leave a winding footpath in front.
        for(int i=0;i<8;i++){
            float x=k*(27+6.98f*i),z=s*(105+.95f*Mathf.Sin(i*2+k)),level=8+.48f*(i%4);
            float h=3.2f*rng.Next(1,4);
            Block(new(x,level-1,z),new(7,2,4.35f),"C1B3A0",true);
            Block(new(x,level+h*.5f,z),new(6.95f,h,4.1f),MasonryFinish.BrickPrefix+Bricks[rng.Next(11)],true);
            Block(new(x,level+h,z),new(7.15f,.24f,4.35f),"B2B0A8");
            for(float a=level+1.5f;a<level+h;a+=3.2f){
                Block(new(x,a,z-s*2.1f),new(6.9f,2.9f,.12f),Painted[(i+k+2)%11]);
                foreach(int b in new[]{-1,1}){
                    Block(new(x+1.7f*b,a,z-s*2.21f),new(1.63f,1.4f,.13f),SteelSP);
                    for(int l=-2;l<=2;l++)Block(new(x+1.7f*b+l*.3f,a,z-s*2.31f),new(.043f,1.4f,.05f),"A9A695");
                }
            }
        }
        // Walk-in garage with a roof terrace and a stair around a central column.
        float gx=k*69,gz=s*28;
        Block(new(gx,1.58f,gz+2.4f*s),new(6.4f,3.16f,.22f),"C1B3A0",true);
        foreach(int a in new[]{-1,1})Block(new(gx+a*3.1f,1.58f,gz),new(.2f,3.16f,5),MasonryFinish.BrickPrefix+"FFA989",true);
        Block(new(gx,3.13f,gz),new(6.4f,.22f,5),"C1B3A0",true);
        Block(new(gx,2.8f,gz-s*2.45f),new(6,.5f,.16f),"8E8D80",true);
        for(int i=0;i<6;i++)Block(new(gx,2.55f+i*.09f,gz-s*2.56f),new(6,.028f,.04f),SteelSP);
        Block(new(gx,4.16f,gz+s*2.4f),new(6.4f,1.84f,.22f),"B2B0A8",true);
        for(int i=0;i<3;i++)Block(new(gx-k*2,3.42f+i*.3f,gz),new(1.2f,.31f,.75f),"DEDDD4",true);
        var post=new Vector3(gx+k*4.6f,0,gz);
        Block(post+Vector3.up*2,new(.22f,4,.22f),SteelSP,true);
        for(int i=0;i<18;i++){
            float a=(i-17)*18+(k==1?180:0);
            var q=Quaternion.Euler(0,a,0);
            var at=post+Vector3.up*((i+1)*.18f-.055f);
            RoadPart(at+q*Vector3.right*.89f,new(1.78f,.11f,.51f),q,SteelSP,true);
            if(i%2==0&&i<16)RoadPart(at+q*Vector3.right*1.7f+Vector3.up*.48f,new(.07f,1,.07f),q,"EFA62F",true);
        }
    }

    void Market(int s){
        foreach(int k in new[]{-1,1}){
            var cart=new Vector3(13*k,0,31*s);
            Block(cart+Vector3.up*.63f,new(1.9f,.83f,.92f),k>0?"B54B33":"EFA62F",true);
            Block(cart+Vector3.up*1.09f,new(2,.1f,1),ChalkSP);
            Block(cart+Vector3.up*1.7f,new(.08f,1.5f,.08f),SteelSP);
            for(int i=0;i<12;i++){
                var q=Quaternion.Euler(0,i*30,0);
                RoadPart(cart+Vector3.up*2.36f+q*Vector3.forward*.54f,new(.59f,.08f,1.1f),q*Quaternion.Euler(17,0,0),i%2==0?"B54B33":ChalkSP,false);
            }
            DistrictSign(cart+new Vector3(0,.69f,-s*.48f),Vector3.back*s,k>0?"PASTEL":"HOT DOG",.037f);
            for(int i=0;i<4;i++){
                var p=cart+new Vector3(k*(1.6f+i*.51f),.31f,0);
                Block(p,new(.46f,.59f,.43f),i==0?"657481":"267875",true);
                for(int j=0;j<3;j++)Block(p+new Vector3(0,j*.14f-.12f,-s*.224f),new(.36f,.055f,.03f),SteelSP);
            }
            var t=new Vector3(50*k,0,s*25);
            Block(t+Vector3.up*.84f,new(1.33f,.11f,1.3f),ChalkSP,true);
            foreach(int a in new[]{-1,1}){
                foreach(int b in new[]{-1,1})Block(t+new Vector3(a*.54f,.42f,b*.54f),new(.09f,.84f,.09f),ChalkSP);
                Block(t+new Vector3(a*1.12f,.42f,0),new(.52f,.09f,.55f),"B54B33",true);
                Block(t+new Vector3(a*1.36f,.72f,0),new(.09f,.65f,.55f),"B54B33");
                foreach(int b in new[]{-1,1})Block(t+new Vector3(a*1.12f,.21f,b*.22f),new(.44f,.42f,.06f),"B54B33");
            }
        }
    }

    void CharacterDetails(){
        foreach(int s in new[]{-1,1}){
            Market(s);
            foreach(int k in new[]{-1,1}){
                Hillside(k,s);
                // Field-side bleachers, changing hut and club colours.
                for(int i=0;i<4;i++){
                    float h=.36f*(i+1);
                    Block(new(k*(21+i*.74f),h*.5f,s*3.75f),new(.76f,h,4.1f),i%2==0?"267875":ChalkSP,true);
                }
                var shed=new Vector3(k*28,0,s*3);
                Block(shed+Vector3.up*2.8f,new(5.6f,.24f,4.7f),"267875",true);
                Block(shed+new Vector3(2.68f*k,1.4f,0),new(.22f,2.8f,4.6f),"C1B3A0",true);
                foreach(int edge in new[]{-1,1})Block(shed+new Vector3(0,1.4f,edge*2.2f),new(5.5f,2.8f,.2f),"C1B3A0",true);
                for(int i=-2;i<=2;i++){
                    var locker=shed+new Vector3(k*2,1,i*.73f);
                    Block(locker,new(.75f,2,.7f),i%2==0?"267875":"457983",true);
                    Block(locker-Vector3.right*k*.39f,new(.05f,.14f,.37f),SteelSP);
                }
                DistrictSign(shed+new Vector3(-2.83f*k,2.8f,0),Vector3.left*k,"VESTIÁRIO",.038f);
                for(int row=0;row<4;row++){
                    float z=s*(35.8f+row*6.6f),h=5.1f+(Mathf.Abs(z)-34)/3;
                    var a=new Vector3(k*4.9f,h,z);
                    RoadPart(a*.5f+new Vector3(0,h*.5f,z*.5f),new(.045f,.045f,4.94f),Quaternion.LookRotation(Vector3.right*k),SteelSP,false);
                    for(int j=0;j<7;j++)
                        Block(new(k*(j+.5f)*.66f,h-.22f,z),new(.46f,.45f,.035f),j%3==0?"EFA62F":j%3==1?"267875":"2F5680",false,j*11);
                }
                for(int i=0;i<12;i++){
                    float x=90+i%4*3,z=s*(19+i/4*9);
                    Block(new(x,3.3f,z),new(.16f,2.4f,.16f),"926B4C");
                    for(int j=0;j<6;j++)Block(new(x,4.7f,z),new(2.8f,1.5f,1.65f),j%2==0?"427E43":"396440",false,j*30);
                }
                for(int i=0;i<28;i++){
                    float a=i*.72f;
                    var p=new Vector3(-58+k*(3.45f+.62f*Mathf.Sin(a)),.3f+i*.18f,s*2.31f);
                    Block(p,new(.42f,.35f,.54f),i%2==0?"B48559":"754F3A",false,a*53);
                    Block(p+Vector3.forward*s*.3f,new(.18f,.17f,.08f),Painted[i%11],false,a*39);
                }
            }
        }
    }
}

public partial class Match {
    AudioClip streetBed;
    void NeighbourhoodSound(){
        if(worker||!inSP)return;
        if(!streetBed){
            const int rate=22050;
            var buffer=new float[rate*23];
            var rng=new System.Random(79);
            double phase=0;
            float noise=0;
            for(int i=0;i<buffer.Length;i++){
                float t=i/(float)rate;
                noise=.91f*noise+.09f*((float)rng.NextDouble()*2-1);
                float bike=Mathf.Clamp01(1-Mathf.Abs(t-8)/4);
                phase+=Mathf.PI*2*(73+27*bike+6*Mathf.Sin(t*5))/rate;
                float sample=noise*.17f+bike*bike*(.17f*Mathf.Sin((float)phase)+.08f*Mathf.Sin((float)phase*3)+noise*.36f);
                float bark=(t-14)%1.1f;
                if(t>=14&&t<16.2f&&bark<.3f)
                    sample+=Mathf.Sin(bark*10.47f)*(.34f*Mathf.Sin(bark*(2260-3000*bark))+noise*.8f);
                for(int j=0;j<3;j++){
                    float envelope=Mathf.Max(0,Mathf.Sin(t*3.3f+j*1.8f))*Mathf.Abs(Mathf.Sin(t*(11+j)));
                    sample+=envelope*noise*.15f*Mathf.Sin(t*(900+j*140)+Mathf.Sin(t*15)*7);
                }
                buffer[i]=sample*Mathf.Clamp01(Mathf.Min(t,23-t)*4);
            }
            streetBed=AudioClip.Create("Rua • motor, vozes e latidos",buffer.Length,1,rate,false);
            streetBed.SetData(buffer,0);
        }
        for(int i=0;i<6;i++){
            var source=new GameObject("Som do bairro").AddComponent<AudioSource>();
            source.transform.SetParent(round,false);
            source.transform.position=new Vector3((i%3-1)*42,4,i<3?42:-42);
            source.clip=streetBed;source.spatialBlend=1;source.rolloffMode=AudioRolloffMode.Linear;
            source.maxDistance=52;source.minDistance=4;source.loop=true;source.volume=.19f;
            source.time=i*3.7f;source.Play();
        }
    }
}
}

