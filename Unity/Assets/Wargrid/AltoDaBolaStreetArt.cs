using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wargrid {
internal sealed partial class AltoDaBolaCover {
    internal const string PoleSurfaceName="Superfície de impacto do poste";
    readonly List<Vector3> cableVertices=new();
    readonly List<int> cableTriangles=new();
    readonly List<Vector3> poles=new();
    internal readonly List<(Vector3 head,Vector3 foot)> lamps=new();
    GameObject polePrefab,litterPrefab;
    Mesh wreckHull,wreckRoof,bagShape;

    void PaulistaStreet(){
        foreach(int k in new[]{-1,1}){
            foreach(int s in new[]{-1,1}){
                Place(Kind.Van,k*40.5f,s*14,k*s*7);
                Place(Kind.Wreck,k*60,s*23,k*s*73);
                Place(Kind.Shop,k*29,s*23.5f,s>0?0:180);
                Place(Kind.Shop,k*67,s*4,s>0?180:0);
                Place(Kind.Bike,k*3.4f,s*32,k*s*25);
                Place(Kind.Bike,k*22,s*17,k*s*12);
                Place(Kind.Bike,k*22,s*13,k*s*21);
                Place(Kind.Bike,k*22,s*9,k*s*38);
                Place(k*s>0?Kind.Pickup:Kind.Compact,k*59,s*72,k*s*9,8);
                Place(Kind.Compact,k*78,s*65,k*s*12,8);
                Place(Kind.Bike,k*68,s*27,k*s*8);
                Place(Kind.Trash,k*46,s*23,k*s*14);
                Place(Kind.Pipe,k*76,s*24,85);
                Place(Kind.Rail,k*50,s*4,15);
                Place(Kind.Debris,k*34,s*30,32);
                Place(Kind.StreetProp,k*66,s*30,62);
                Place(Kind.Van,k*39,s*70,k*s*5,8);
                Place(Kind.Bike,k*4,s*60,k*s*12,8);
                Place(Kind.Shop,k*26,s*80,s>0?0:180,8);
                Place(Kind.Trash,k*56,s*74,29,8);
                foreach(float x in new[]{3.9f,22.6f,42.4f,55.7f,75.3f}){
                    Pole(k*x,s*33,true);
                    Pole(k*x,s*59,true,8);
                    Pole(k*x,s*79,false,8);
                    if(x>4)Pole(k*x,s*6,false);
                }
            }
        }
    }
    void StreetArt(bool paulista){
        polePrefab=Resources.Load<GameObject>("StreetArt/Poste");
        litterPrefab=Resources.Load<GameObject>("StreetArt/Lixo");
        wreckHull=Profile("Hatch — painéis vincados",new[]{new Vector3(.44f,0,.44f),new Vector3(.5f,.27f,.49f),new Vector3(.495f,.72f,.5f),new Vector3(.45f,1,.46f)});
        wreckRoof=Profile("Hatch — teto amassado",new[]{new Vector3(.47f,0,.46f),new Vector3(.50f,.27f,.49f),new Vector3(.44f,1,.44f)});
        bagShape=Profile("Sacaria irregular",new[]{new Vector3(.27f,0,.29f),new Vector3(.48f,.31f,.48f),new Vector3(.40f,.65f,.48f),new Vector3(.17f,1,.25f)});

        if(paulista)PaulistaStreet();
        else
        // Side lanes take most of the clutter; keep the pitch, spawns and objective centers clear.
        foreach(int side in new[]{-1,1}){
            foreach(int end in new[]{-1,1}){
                Place(Kind.Bike,side*17.1f,end*35.5f,side*end*57);
                Place(Kind.Bike,side*40.55f,end*6.3f,side*end*13);
                Place(Kind.Bike,side*59f,end*38.7f,-side*end*22);
                Place(Kind.Wreck,side*61.4f,end*25.6f,side*end*16+90);
                Place(Kind.Wreck,side*43.5f,end*69.1f,side*end*8);
                Place(Kind.Shop,side*31.3f,end*21.2f,end>0?180:0);
                Place(Kind.Shop,side*49.3f,end*46.7f,end>0?180:0);
                Place(Kind.Trash,side*36.5f,end*17.7f,side*end*31);
                Place(Kind.Trash,side*54.8f,end*30.1f,side*end*61);
                Place(Kind.Trash,side*70.4f,end*40.7f,side*end*25);
                Place(Kind.Trash,side*24.8f,end*49.5f,side*end*19);
                Place(Kind.Trash,side*54.7f,end*69.9f,side*end*44);
            }
            foreach(int position in new[]{-1,1}){
                bool garage=position==side;
                var kiosk=StreetSpot(garage?"Oficina do Morro":"Bar da Laje",new Vector3(side*80.25f,1.81f,position*3.63f),-side*90);
                Shop(kiosk,garage?5:0);
            }
            foreach(int z in new[]{-62,-41,-20,20,41,62}) Pole(side*55.32f,z,true);
            foreach(int z in new[]{-72,-67,-55,-47,-36,-23,-13,-3,7,15,25,36,46,60,70}) Pole(side*(z%3==0?42.08f:34.94f),z,false);
            foreach(int z in new[]{-65,-55,-36,-26,-17,-8,8,17,27,38,52,67}) Pole(side*20.24f,z,false);
            foreach(int z in new[]{-69,-49,-29,-9,9,29,49,69}) Pole(side*78.54f,z,false);
            foreach(int end in new[]{-1,1}){
                Place(Kind.Shop,side*23.8f,end*31.7f,end>0?180:0);
                Place(Kind.Shop,side*34.1f,end*7.8f,side>0?90:-90);
                Place(Kind.Shop,side*55.4f,end*6.7f,side>0?90:-90);
                Place(Kind.Shop,side*65.9f,end*46.8f,end>0?180:0);
                Place(Kind.Shop,side*75.4f,end*18.8f,side>0?-90:90);
                Place(Kind.StreetProp,side*23.3f,end*33.9f,side*23f);
                Place(Kind.StreetProp,side*35.25f,end*7.2f,side*91f);
                Place(Kind.StreetProp,side*52.8f,end*23.2f,side*12f);
                Place(Kind.StreetProp,side*75.5f,end*23.6f,side*41f);
                Place(Kind.StreetProp,side*55.58f,end*49.6f,side*113f);
            }
        }
        var rng=new System.Random(32381);
        var peers=new List<int>(poles.Count);
        var linked=new HashSet<(int,int)>();
        var axleLinks=new int[poles.Count];
        bool Connect(int from,int to,int strands){
            var pair=(Mathf.Min(from,to),Mathf.Max(from,to));
            if(linked.Contains(pair))return false;
            if(!Bundle(poles[from],poles[to],rng,strands))return false;
            linked.Add(pair);axleLinks[from]++;axleLinks[to]++;return true;
        }
        for(int i=0;i<poles.Count;i++){
            var a=poles[i];peers.Clear();
            for(int j=0;j<poles.Count;j++)if(j!=i&&Vector3.SqrMagnitude(poles[j]-a)<42*42)peers.Add(j);
            peers.Sort((j,k)=>(poles[j]-a).sqrMagnitude.CompareTo((poles[k]-a).sqrMagnitude));
            foreach(int j in peers){
                var b=poles[j];
                if(b.z>a.z&&Mathf.Abs(b.x-a.x)<3&&Connect(i,j,5+i%4))break;
            }
            if(i%2==0)foreach(int j in peers){
                var b=poles[j];
                if(Mathf.Abs(b.x-a.x)>6&&Connect(i,j,2+i%3))break;
            }
            DropToFacade(a,i,rng);
            if(i%3!=1) Coil(a,i);
        }
        for(int i=0;i<poles.Count;i++)if(axleLinks[i]==0){
            var a=poles[i];peers.Clear();
            for(int j=0;j<poles.Count;j++)if(i!=j&&(poles[j]-a).sqrMagnitude<52*52)peers.Add(j);
            peers.Sort((j,k)=>(poles[j]-a).sqrMagnitude.CompareTo((poles[k]-a).sqrMagnitude));
            foreach(int j in peers)if(Connect(i,j,3))break;
        }
        if(cableVertices.Count>0){
            var network=new GameObject("Rede aérea — feixes, derivações e laços");network.transform.SetParent(transform,false);
            int isolated=System.Array.FindAll(axleLinks,n=>n==0).Length;
            var mesh=MeshOf($"Rede aérea: {linked.Count} ligações entre postes, {isolated} sem ligação",cableVertices,cableTriangles);
            network.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=network.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            var material=new Material(Shader.Find("Standard")){color=new Color(.085f,.075f,.068f),name="Borracha fosca dos cabos"};
            material.SetFloat("_Glossiness",.04f);owned.Add(material);renderer.sharedMaterial=material;
        }
        cableVertices.Clear();cableTriangles.Clear();
        var signs=GetComponentsInChildren<TextMesh>();
        var signShader=Resources.Load<Shader>("WargridStreetSign");
        if(signShader&&signs.Length>0&&signs[0].font){
            var font=signs[0].font;
            foreach(var sign in signs)font.RequestCharactersInTexture(sign.text,sign.fontSize);
            var signMaterial=new Material(signShader){name="Letreiros com profundidade",mainTexture=font.material.mainTexture};
            owned.Add(signMaterial);
            foreach(var sign in signs)sign.GetComponent<Renderer>().sharedMaterial=signMaterial;
        }
    }

    void Pole(float x,float z,bool old,float elevation=0){
        var p=new Vector3(x,elevation,z);
        int seed=Mathf.RoundToInt(x*29+z*101);
        float h=old?8.3f:7.45f+Mathf.Abs(seed%9)*.16f;
        if(doorApproaches!=null)foreach(var approach in doorApproaches)if(approach.Contains(p+Vector3.up))return;
        if(Physics.CheckBox(transform.TransformPoint(p+Vector3.up*(h*.5f+.04f)),new(.36f,h*.5f,.36f),transform.rotation,Morro.Mask,QueryTriggerInteraction.Ignore))return;
        var t=StreetSpot("Poste de concreto",p,0);
        var shaft=new GameObject(PoleSurfaceName){layer=Morro.Wall};shaft.transform.SetParent(t,false);
        var collider=shaft.AddComponent<CapsuleCollider>();collider.center=Vector3.up*h*.5f;collider.height=h;collider.radius=.15f;
        if(polePrefab){
            var pole=Object.Instantiate(polePrefab,t,false).transform;
            // Prefab shaft is offset from its mesh center by the luminaire overhang.
            pole.localPosition=new(-.02f*h*.63f,h*.5f,-.095f*h*.63f);
            // The FBX wrapper rotates its local Z to world Y.
            pole.localScale=new(h*.63f,h*.63f,h);
        }else{
            Box(t,new(0,h*.5f,0),new(.24f,h,.24f),Finish.Concrete);
            Box(t,new(0,h-.37f,0),new(1.34f,.11f,.13f),Finish.Steel);
        }
        Box(t,new(0,1.51f,.15f),new(.19f,.24f,.035f),Finish.Paper,0,0,(seed%13)-6);
        Box(t,new(0,h*.79f,0),new(.32f,.16f,.31f),Finish.Steel);
        Physics.SyncTransforms();
        poles.Add(p+Vector3.up*h);
        float side=Mathf.Abs(x)>30&&Mathf.Abs(x)<39?Mathf.Sign(x):-Mathf.Sign(x);
        var head=new Vector3(side*1.42f,h-.78f,0);
        Box(t,new(side*.71f,h-.68f,0),new(1.52f,.085f,.09f),Finish.Steel);
        Box(t,head,new(.78f,.16f,.4f),Finish.Charcoal);
        lamps.Add((p+head-Vector3.up*.10f,p+Vector3.right*side*1.42f));
    }

    Transform StreetSpot(string label,Vector3 position,float yaw){
        var t=new GameObject(label).transform;t.SetParent(transform,false);
        t.SetLocalPositionAndRotation(position,Quaternion.Euler(0,yaw,0));return t;
    }
    bool Bundle(Vector3 a,Vector3 b,System.Random rng,int count){
        var tangent=(b-a);tangent.y=0;
        Vector3 side=Vector3.Cross(Vector3.up,tangent.normalized);
        float run=tangent.magnitude;
        int start=cableVertices.Count;
        for(int i=0;i<count;i++){
            float loose=(float)rng.NextDouble();
            float tier=i<2?.29f+i*.16f:.98f+(i-2)*.16f;
            var from=a-Vector3.up*tier+side*((i%3-1)*.078f);
            var to=b-Vector3.up*(tier+.17f*(i%3-1))+side*((i%4-1.5f)*.061f);
            float sag=run*(i==0?.026f:.035f+.049f*loose);
            if(Clearance(from,to,sag))Arc(from,to,sag,i==2?.032f:.017f+.009f*loose,(loose-.5f)*.22f);
        }
        return cableVertices.Count>start;
    }
    void DropToFacade(Vector3 a,int index,System.Random rng){
        for(int j=0;j<3;j++){
            float angle=(index*67+j*101)*Mathf.Deg2Rad;
            var dir=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
            var start=a-Vector3.up*(2.2f+j*.36f)+dir*.32f;
            if(!Physics.Raycast(transform.TransformPoint(start),transform.TransformDirection(dir),out var hit,13,Morro.Mask,QueryTriggerInteraction.Ignore)||hit.distance<1.3f)continue;
            var to=transform.InverseTransformPoint(hit.point)-dir*.018f;
            float sag=.27f+(float)rng.NextDouble()*.65f;
            if(Clearance(start,to,sag))Arc(start,to,sag,.021f,(j-1)*.12f);
        }
    }
    Vector3 ArcPoint(Vector3 a,Vector3 b,float t,float sag,float drift){
        var side=Vector3.Cross(Vector3.up,(b-a).normalized);
        return Vector3.Lerp(a,b,t)+(-Vector3.up*sag+side*drift)*(4*t*(1-t));
    }
    bool Clearance(Vector3 a,Vector3 b,float sag){
        int segments=Mathf.CeilToInt(Vector3.Distance(a,b)/2);
        var p=ArcPoint(a,b,.045f,sag,0);
        for(int j=1;j<=segments;j++){
            var q=ArcPoint(a,b,Mathf.Lerp(.045f,.955f,j/(float)segments),sag,0);
            if(q.y<3.7f||Physics.Linecast(transform.TransformPoint(p),transform.TransformPoint(q),Morro.Mask,QueryTriggerInteraction.Ignore))return false;
            p=q;
        }
        return true;
    }
    void Arc(Vector3 a,Vector3 b,float sag,float radius,float drift){
        const int rings=14;
        int start=cableVertices.Count;
        for(int i=0;i<=rings;i++){
            float t=(float)i/rings;
            var tangent=ArcPoint(a,b,t+.01f,sag,drift)-ArcPoint(a,b,t-.01f,sag,drift);
            CableRing(start,i,ArcPoint(a,b,t,sag,drift),tangent,radius);
        }
    }
    void Coil(Vector3 p,int index){
        const int rings=28;
        int start=cableVertices.Count;
        float h=1.32f+(index%6)*.11f;
        Vector3 axis=Quaternion.Euler(0,index*37,0)*Vector3.right;
        Vector3 center=p+axis*.37f-Vector3.up*h;
        for(int i=0;i<=rings;i++){
            float a=i*9.3f/rings;
            var point=center+axis*(Mathf.Sin(a)*.39f)-Vector3.up*(Mathf.Cos(a)*.54f);
            CableRing(start,i,point,axis*Mathf.Cos(a)+Vector3.up*Mathf.Sin(a),.023f);
        }
        Arc(p-Vector3.up*(h-.48f),center-Vector3.up*.54f,.42f,.023f,.12f);
    }
    void CableRing(int start,int ringIndex,Vector3 p,Vector3 tangent,float radius){
        const int sides=5;
        Vector3 normal=Vector3.Cross(tangent,Vector3.up).normalized;
        if(normal.sqrMagnitude<.01f)normal=Vector3.right;
        Vector3 up=Vector3.Cross(tangent.normalized,normal);
        int offset=start+ringIndex*sides;
        for(int i=0;i<sides;i++){
            float a=i*(Mathf.PI*2/sides);
            cableVertices.Add(p+radius*(normal*Mathf.Cos(a)+up*Mathf.Sin(a)));
            if(ringIndex==0)continue;
            int c=offset+i,d=offset+(i+1)%sides;
            cableTriangles.Add(c-sides);cableTriangles.Add(d-sides);cableTriangles.Add(c);
            cableTriangles.Add(c);cableTriangles.Add(d-sides);cableTriangles.Add(d);
        }
    }

    void Bike(Transform t,bool cg){
        Finish paint=cg?Finish.Red:Finish.Blue;
        Box(t,new(0,.66f,-.89f),new(.19f,.14f,.015f),Finish.Cream,12);
        Box(t,new(0,.71f,-.902f),new(.19f,.035f,.012f),Finish.Blue,12);
        for(int n=-2;n<=2;n++)Box(t,new(.03f*n,.655f,-.906f),new(.013f,.043f,.008f),Finish.Charcoal,12);
        float tankWidth=cg?.35f:.475f;
        for(int s=-1;s<=1;s+=2){
            var hub=new Vector3(0,.31f,s*.685f);
            float tire=cg?.095f:s<0?.184f:.124f;
            Part(t,ring,hub,new(.63f,.63f,tire),Finish.Rubber,0,90);
            Part(t,ring,hub,new(.485f,.485f,tire*.77f),cg?Finish.Zinc:Finish.Charcoal,0,90);
            Part(t,cylinder,hub,new(.12f,.12f,tire+.04f),Finish.Steel,0,90);
            int spokes=cg?12:5;
            for(int i=0;i<spokes;i++){
                float a=360f*i/spokes;
                var delta=Quaternion.Euler(a,0,0)*Vector3.up*.131f;
                Box(t,hub+delta,new(.039f,.196f,cg?.011f:.042f),cg?Finish.Zinc:Finish.Steel,a+10);
            }
            Part(t,ring,hub+Vector3.right*.065f,new(.25f,.25f,.014f),Finish.Zinc,0,90);
            Box(t,new(.10f*s,.642f,.565f),new(.043f,.758f,.045f),cg?Finish.Zinc:Finish.Amber,-19);
            Box(t,new(.104f*s,.37f,-.38f),new(.044f,.07f,.71f),Finish.Charcoal,11);
            Box(t,new(.116f*s,.54f,-.53f),new(.04f,.41f,.05f),Finish.Zinc,19);
            Box(t,new(.232f*s,1.105f,.45f),new(.02f,.22f,.02f),Finish.Steel,0,0,-s*27);
            Box(t,new(.30f*s,1.21f,.45f),new(.155f,.083f,.052f),Finish.Charcoal);
            Box(t,new(.30f*s,1.21f,.419f),new(.125f,.061f,.01f),Finish.Glass);
            Box(t,new(.32f*s,1.026f,.44f),new(.145f,.045f,.049f),Finish.Rubber);
            Box(t,new(.171f*s,.914f,.542f),new(.066f,.048f,.055f),Finish.Amber);
            Box(t,new(.151f*s,.61f,-.22f),new(.056f,.10f,.59f),Finish.Charcoal,24);
            // Tank graphics and seat seams sit just above the side panels.
            for(int stripe=0;stripe<3;stripe++)
                Box(t,new((tankWidth*.5f+.003f)*s,.79f+stripe*.022f,.135f-stripe*.017f),
                    new(.008f,.014f,.156f-stripe*.028f),cg?Finish.Cream:Finish.Zinc,-15);
            Box(t,new(.18f*s,.706f,-.44f),new(.012f,.025f,.29f),paint,9);
            Box(t,new(.142f*s,.582f,.435f),new(.014f,.074f,.036f),Finish.Amber,-19);
            for(int j=0;j<7;j++)Box(t,new(.12f*s,.438f+j*.029f,-.566f+j*.01f),new(.069f,.012f,.064f),Finish.Steel,19);
            Box(t,new(.192f*s,.31f,-.19f),new(.136f,.038f,.069f),Finish.Rubber);
        }
        Part(t,cylinder,new(0,cg?.926f:.98f,.17f),new(.099f,.099f,.012f),Finish.Steel,82);
        Box(t,new(0,.60f,.29f),new(.14f,.084f,.64f),Finish.Charcoal,-49);
        Box(t,new(0,.683f,.67f),new(.17f,.048f,.39f),paint,5);
        Box(t,new(0,.70f,-.811f),new(.19f,.16f,.032f),Finish.Cream,-17);
        Box(t,new(0,.802f,-.80f),new(.225f,.076f,.052f),Finish.Red);
        Box(t,new(0,.463f,.028f),new(cg?.25f:.43f,.326f,.395f),Finish.Charcoal);
        for(int fin=0;fin<5;fin++)Box(t,new(0,.46f+fin*.037f,.066f),new(cg?.284f:.453f,.013f,.275f),Finish.Steel);
        for(int i=0;i<(cg?1:4);i++){
            float x=cg?0:(i-1.5f)*.074f;
            Part(t,cylinder,new(x,.403f,.254f),new(.05f,.05f,.375f),Finish.Zinc,74);
            Part(t,cylinder,new(x,.239f,.031f),new(.05f,.05f,.52f),Finish.Steel);
        }
        Part(t,cylinder,new(0,.388f,-.063f),new(.23f,.23f,cg?.32f:.485f),Finish.Steel,0,90);
        Part(t,vanHull,new(0,.673f,.146f),new(tankWidth,cg?.214f:.269f,.51f),paint,-8);
        Part(t,vanCab,new(0,.865f,.15f),new(tankWidth*.93f,cg?.047f:.102f,.428f),paint,-8);
        Part(t,vanCab,new(0,.737f,-.397f),new(.335f,.099f,.749f),Finish.Rubber,6);
        Part(t,vanHull,new(0,.656f,-.536f),new(.30f,.103f,.512f),paint,10);
        Box(t,new(0,1.023f,.441f),new(.66f,.039f,.049f),Finish.Charcoal);
        Part(t,cylinder,new(0,.943f,.551f),new(.242f,.223f,.15f),Finish.Charcoal);
        Part(t,cylinder,new(0,.943f,.634f),new(.196f,.18f,.023f),Finish.Light);
        Box(t,new(-.216f,.164f,-.138f),new(.03f,.372f,.041f),Finish.Steel,0,0,-24);
        var exhaust=new Vector3(.222f,cg?.35f:.57f,-.53f);
        Part(t,cylinder,exhaust,new(.122f,.122f,.67f),cg?Finish.Zinc:Finish.Charcoal,14);
        Part(t,cylinder,exhaust+new Vector3(0,.081f,-.334f),new(.082f,.082f,.05f),Finish.Steel,14);
        HitBox(t,new(0,.48f,0),new(.42f,.80f,1.72f));
    }
    void Wreck(Transform t,int seed){
        bool pale=(seed&1)==0;
        Part(t,wreckHull,new(0,.14f,0),new(1.76f,.66f,3.97f),Finish.BurntMetal);
        Box(t,new(0,.28f,.1f),new(1.32f,.17f,3.3f),Finish.Charcoal);
        Part(t,wreckRoof,new(0,1.22f,-.38f),new(1.52f,.145f,1.67f),pale?Finish.Zinc:Finish.BurntMetal,3,0,seed%4);
        HitBox(t,new(0,.47f,0),new(1.72f,.70f,3.90f));
        HitBox(t,new(0,1.045f,-.34f),new(1.44f,.49f,1.65f));
        var rng=new System.Random(seed);
        float R()=>(float)rng.NextDouble();
        for(int s=-1;s<=1;s+=2){
            for(int w=-1;w<=1;w+=2){
                float z=w*1.28f;
                Part(t,ring,new(s*.79f,.246f,z),new(.51f,.49f,.21f),Finish.Rubber,0,90);
                Part(t,ring,new(s*.906f,.249f,z),new(.377f,.359f,.038f),Finish.Steel,0,90);
                for(int spoke=0;spoke<5;spoke++){
                    float a=spoke*Mathf.PI*.40f;
                    Box(t,new(s*.926f,.25f+Mathf.Cos(a)*.069f,z+Mathf.Sin(a)*.069f),new(.035f,.16f,.021f),Finish.Zinc,spoke*72);
                }
                Box(t,new(s*.56f,.68f,w*1.9f),new(.34f,.095f,.065f),w>0?Finish.Charcoal:Finish.Red,0,s*8f);
            }
            Box(t,new(s*.69f,1.02f,.45f),new(.062f,.48f,.075f),Finish.Charcoal,37,0,s*8);
            Box(t,new(s*.69f,1.02f,-.44f),new(.082f,.47f,.082f),Finish.Steel,-8,0,s*9);
            Box(t,new(s*.69f,1.02f,-1.17f),new(.09f,.49f,.082f),Finish.Charcoal,-26,0,s*13);
            Box(t,new(s*.38f,.88f,-.33f),new(.36f,.50f,.13f),Finish.Charcoal,-16);
            Box(t,new(s*.79f,.79f,-.46f),new(.025f,.11f,1.78f),Finish.Charcoal);
            for(int j=0;j<3;j++){
                float z=.45f-j*.74f;
                Box(t,new(s*.864f,.621f,z),new(.022f,.31f,.019f),Finish.Charcoal,0,0,-s*3f);
                Box(t,new(s*.878f,.724f,z-.1f),new(.029f,.026f,.137f),Finish.Zinc);
            }
        }
        Box(t,new(0,.82f,1.11f),new(1.51f,.06f,1.10f),Finish.BurntMetal,seed%2==0?-10:13,0,3);
        Box(t,new(.18f,.86f,1.32f),new(.94f,.064f,.52f),Finish.Charcoal,-12,7,5);
        Box(t,new(0,.37f,-1.97f),new(1.58f,.11f,.13f),Finish.Charcoal,0,3,-6);
        Box(t,new(-.06f,.50f,-1.95f),new(.30f,.08f,.045f),Finish.Zinc,0,4);
        for(int j=0;j<15;j++)Box(t,new((R()-.5f)*2.1f,.019f,(R()-.5f)*4.05f),new(.06f+R()*.25f,.015f,.05f+R()*.30f),j%3==0?Finish.Rust:Finish.Charcoal,0,R()*180);
    }

    void Trash(Transform t,int seed){
        if(litterPrefab){
            var pile=Object.Instantiate(litterPrefab,t,false).transform;
            float s=.89f+Mathf.Abs(seed%8)*.047f;
            pile.localScale=new(s,s,s*.62f);
            pile.localPosition=new(0,.228f*s,0);
        }
        var rng=new System.Random(seed);
        float R()=>(float)rng.NextDouble();
        for(int i=0;i<(litterPrefab?2:4);i++){
            float h=.20f+R()*.22f;
            var p=new Vector3((R()-.5f)*1.6f,.015f,(R()-.5f)*.8f);
            Part(t,bagShape,p,new(.24f+R()*.32f,h,.28f+R()*.19f),i%3==0?Finish.Bag:Finish.Rubber,0,R()*180);
            Box(t,p+Vector3.up*h,new(.07f,.042f,.059f),Finish.Bag,7,R()*180);
        }
        for(int i=0;i<15;i++){
            var p=new Vector3((R()-.5f)*2.23f,.017f+R()*.024f,(R()-.5f)*1.18f);
            if(i%4==0)Part(t,cylinder,p+Vector3.up*.029f,new(.065f,.066f,.16f),i%8==0?Finish.Blue:Finish.Steel,8,R()*180);
            else Box(t,p,new(.06f+R()*.21f,.012f+R()*.03f,.07f+R()*.22f),i%3==0?Finish.Brick:i%3==1?Finish.Paper:Finish.Grime,0,R()*180,11-R()*22);
        }
    }

    void Shop(Transform t,int seed){
        bool garage=seed==5;
        int style=garage?4:Mathf.Abs(seed)%5;
        string[] names={"BOTECO DA ESQUINA","MERCEARIA DO ALTO","HORTIFRÚTI DA VILA","LANCHES DA PRAÇA","ARMAZÉM SÃO JORGE"};
        if(seed!=0){
            if(style==1&&t.position.x<0)names[1]="PADARIA DA VILA";
            if(style==2&&t.position.z<0)names[2]="FARMÁCIA DO ALTO";
            if(style==4&&t.position.x>0)names[4]="BARBEARIA";
        }
        var wall=style switch{0=>Finish.Brick,1=>Finish.Green,2=>Finish.Amber,3=>Finish.Blue,_=>Finish.Cream};
        var roof=style switch{0=>Finish.Blue,1=>Finish.Red,2=>Finish.Green,3=>Finish.Amber,_=>Finish.Zinc};
        bool closed=style==4;
        float pitch=style==2?23:style==0?13:8;
        Box(t,new(0,.12f,0),new(3.39f,.24f,1.65f),Finish.Concrete);
        Box(t,new(0,1.30f,-.69f),new(3.27f,2.49f,.16f),wall);
        for(int s=-1;s<=1;s+=2){
            Box(t,new(s*1.56f,1.30f,-.05f),new(.15f,2.50f,1.38f),wall);
            Box(t,new(s*1.55f,1.10f,.64f),new(.12f,2.13f,.16f),Finish.Zinc);
        }
        Box(t,new(0,2.55f,-.002f),new(3.29f,.16f,1.53f),Finish.Charcoal);
        Box(t,new(0,2.22f,.69f),new(3.19f,.38f,.18f),style is 0 or 3?Finish.Charcoal:Finish.Cream);
        if(closed){
            Box(t,new(0,1.12f,.62f),new(2.93f,1.82f,.07f),Finish.Steel);
            for(int j=0;j<24;j++)Box(t,new(0,.24f+j*.075f,.661f),new(2.95f,.019f,.027f),Finish.Zinc);
            Box(t,new(0,.54f,.692f),new(.16f,.10f,.036f),Finish.Charcoal);
        }else{
            float counter=style==2?.68f:style==3?1.10f:.98f;
            Box(t,new(0,counter*.5f,.61f),new(3.03f,counter-.18f,.23f),wall);
            Box(t,new(0,counter,.61f),new(3.19f,.085f,.40f),style==3?Finish.Zinc:Finish.Cream);
            for(int j=0;j<2;j++){
                Box(t,new(0,1.25f+j*.35f,-.44f),new(2.89f,.05f,.27f),Finish.Grime);
                for(int i=0;i<13;i++){
                    float x=(i-6)*.196f;
                    var ink=i%5==0?Finish.Red:i%4==0?Finish.Cream:i%3==0?Finish.Blue:Finish.Amber;
                    float h=.106f+((i*13+j*5)%6)*.029f;
                    Part(t,cylinder,new(x,1.275f+j*.35f+h*.5f,-.38f),new(.085f,.085f,h),ink,90);
                }
            }
            if(style==2){
                for(int k=0;k<3;k++){
                    float x=(k-1)*.92f;
                    Box(t,new(x,.75f,.71f),new(.82f,.115f,.43f),Finish.Gravel,-7);
                    for(int j=0;j<8;j++)Part(t,bagShape,new(x+(j%4-1.5f)*.154f,.795f,.63f+(j/4)*.145f),new(.16f,.12f,.16f),k==0?Finish.Green:k==1?Finish.Amber:Finish.Red,0,j*21);
                }
            }else{
                Box(t,new(1.24f,.44f,.24f),new(.43f,.55f,.51f),style==3?Finish.Steel:Finish.Blue);
                Box(t,new(1.24f,.734f,.24f),new(.45f,.05f,.53f),Finish.Cream);
                for(int i=0;i<2;i++){
                    float z=.43f-i*.46f;
                    Box(t,new(-1.24f,.32f,z),new(.44f,.31f,.37f),style==0?Finish.Red:Finish.Green);
                    for(int j=0;j<4;j++)Box(t,new(-1.39f+j*.102f,.34f,z+.189f),new(.045f,.12f,.014f),Finish.Charcoal);
                }
                if(style==0){
                    Box(t,new(.96f,1.64f,.70f),new(.61f,.82f,.054f),Finish.Steel);
                    for(int j=0;j<12;j++)Box(t,new(.96f,1.26f+j*.068f,.733f),new(.60f,.018f,.025f),Finish.Zinc);
                }else if(style==3){
                    Box(t,new(-.78f,1.63f,.68f),new(.55f,.38f,.035f),Finish.Charcoal,0,0,-4);
                    for(int j=0;j<3;j++)Box(t,new(-.78f,1.73f-j*.074f,.705f),new(.38f-.042f*j,.021f,.014f),Finish.Paper);
                }
            }
        }
        if(style is 2 or 3){
            for(int i=0;i<12;i++)Box(t,new((i-5.5f)*.286f,1.98f,1.04f),new(.29f,.038f,.74f),i%2==0?roof:Finish.Cream,pitch);
            for(int i=0;i<12;i++)Box(t,new((i-5.5f)*.286f,1.85f,1.39f),new(.283f,.10f+(i%2)*.029f,.039f),i%2==0?roof:Finish.Cream);
        }else{
            for(int i=0;i<27;i++){
                float x=(i-13)*.132f;
                Box(t,new(x,2.00f,1.02f),new(.142f,.044f,closed?.45f:.75f),roof,pitch);
                Box(t,new(x,2.032f,1.019f),new(.029f,.025f,closed?.45f:.752f),i%5==0?Finish.Grime:roof,pitch);
            }
        }
        HitBox(t,new(0,1.13f,-.10f),new(3.25f,2.26f,1.42f));
        var sign=new GameObject("Letreiro da fachada").transform;sign.SetParent(t,false);
        sign.SetLocalPositionAndRotation(new Vector3(0,2.233f,.79f),Quaternion.Euler(0,180,0));
        var text=sign.gameObject.AddComponent<TextMesh>();text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;
        text.fontSize=64;text.characterSize=.048f;text.text=garage?"BORRACHARIA  24H":names[style];
        if(garage){
            for(int i=0;i<4;i++)
                Part(t,ring,new(-1.15f,.37f+.17f*i,.93f),new(.64f,.64f,.165f),Finish.Rubber,90);
            Part(t,ring,new(.96f,.58f,.79f),new(.69f,.69f,.17f),Finish.Rubber);
            Part(t,ring,new(.96f,.58f,.89f),new(.50f,.50f,.04f),Finish.Zinc);
            HitBox(t,new(-1.15f,.51f,.93f),new(.63f,1.02f,.63f));
        }
        text.color=style is 0 or 3?new Color(.95f,.83f,.56f):new Color(.18f,.31f,.26f);
    }
}
}
