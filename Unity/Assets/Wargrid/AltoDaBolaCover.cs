using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wargrid {
internal sealed partial class AltoDaBolaCover:MonoBehaviour {
    enum Kind { Van, Pipe, Rail, Debris, Wreck, Trash, Shop, StreetProp, Bike, Pickup, Compact }
    enum Finish { Concrete, Grime, Brick, Rust, Rubber, Steel, Cream, Green, Glass, Light, Red, Gravel, Charcoal, Zinc, Bag, Paper, Blue, Amber, BurntMetal }
    readonly Dictionary<Finish,List<CombineInstance>> batches=new();
    readonly List<Object> owned=new();
    Mesh cube,cylinder,ring,vanHull,vanCab;
    IReadOnlyList<Bounds> doorApproaches;
    static readonly Vector2[] Adjustments={Vector2.zero,new(0,1.6f),new(0,-1.6f),new(.65f,0),new(-.65f,0),new(0,3.2f),new(0,-3.2f)};
    static readonly Vector2[] ShopSidesteps={new(.8f,0),new(-.8f,0),new(1.6f,0),new(-1.6f,0),new(2.4f,0),new(-2.4f,0),new(3.2f,0),new(-3.2f,0),new(4f,0),new(-4f,0),new(4.8f,0),new(-4.8f,0),new(5.6f,0),new(-5.6f,0),new(3.2f,1.6f),new(-3.2f,1.6f),new(3.2f,-1.6f),new(-3.2f,-1.6f),new(4.8f,1.6f),new(-4.8f,1.6f),new(4.8f,-1.6f),new(-4.8f,-1.6f)};
    static readonly Color[] Palette={new(.71f,.67f,.58f),new(.41f,.37f,.31f),new(.68f,.37f,.25f),new(.41f,.24f,.16f),
        new(.125f,.13f,.126f),new(.28f,.31f,.31f),new(.83f,.76f,.62f),new(.34f,.48f,.43f),new(.20f,.30f,.33f),
        new(.89f,.83f,.60f),new(.57f,.19f,.14f),new(.49f,.40f,.33f),new(.15f,.132f,.118f),new(.60f,.64f,.62f),
        new(.18f,.205f,.178f),new(.76f,.72f,.60f),new(.21f,.38f,.48f),new(.80f,.52f,.19f)};

    internal static void Build(Transform parent,Mesh cube,IReadOnlyList<Bounds> doorApproaches=null,bool paulista=false){
        var root=new GameObject(paulista?"Comércio e ruas de Paraisópolis":"Coberturas urbanas do Alto da Bola");root.transform.SetParent(parent,false);
        var art=root.AddComponent<AltoDaBolaCover>();art.cube=cube;art.doorApproaches=doorApproaches;
        art.cylinder=art.Tube("Tambor / aro",0);
        art.ring=art.Tube("Anel aberto de concreto",.74f);
        art.vanHull=art.Profile("Carroceria chanfrada",new[]{new Vector3(.43f,0,.45f),new Vector3(.50f,.21f,.50f),new Vector3(.49f,.84f,.49f),new Vector3(.45f,1,.46f)});
        art.vanCab=art.Profile("Teto arredondado",new[]{new Vector3(.49f,0,.49f),new Vector3(.47f,.20f,.48f),new Vector3(.44f,.80f,.43f),new Vector3(.38f,1,.38f)});
        if(!paulista)art.Layout();
        art.StreetArt(paulista);art.Bake();
    }

    void Layout(){
        // Each set sits against the edge of an existing street or open pocket, never across its full width.
        Place(Kind.Van,39.7f,-20,3); Place(Kind.Van,-39.4f,19,-6);
        Place(Kind.Van,57.25f,46,4); Place(Kind.Van,-57.3f,-46,7);
        Place(Kind.Pipe,25,19,90); Place(Kind.Pipe,-25,-19,90);
        Place(Kind.Pipe,45.8f,-24,75); Place(Kind.Pipe,-46,24,99);
        Place(Kind.Pipe,70.5f,24,68); Place(Kind.Pipe,-70.5f,-24,94);
        Place(Kind.Rail,22.25f,3.8f,86); Place(Kind.Rail,-22.25f,-3.8f,95);
        Place(Kind.Rail,57.1f,-14,88); Place(Kind.Rail,-57.5f,14,93);
        Place(Kind.Rail,75.1f,-48,90); Place(Kind.Rail,-75.1f,48,90);
        Place(Kind.Rail,20,60,15); Place(Kind.Rail,-20,-60,-12);
        Place(Kind.Debris,35.6f,29,78); Place(Kind.Debris,-35.6f,-29,92);
        Place(Kind.Debris,48.5f,23,11); Place(Kind.Debris,-48.5f,-23,-9);
        Place(Kind.Debris,10.8f,-39,18); Place(Kind.Debris,-10.8f,39,-13);
        Place(Kind.Debris,72.1f,62,68); Place(Kind.Debris,-72.1f,-62,74);
    }

    void Place(Kind kind,float x,float z,float yaw,float elevation=0){
        Vector2 footprint=kind switch {
            Kind.Bike=>new(.85f,2.16f),Kind.Van or Kind.Pickup or Kind.Compact=>new(2.10f,4.6f),Kind.Pipe=>new(2.82f,2.50f),Kind.Rail=>new(3.08f,1.00f),
            Kind.Wreck=>new(2.12f,4.20f),Kind.Trash=>new(2.48f,1.42f),Kind.Shop=>new(3.68f,2.24f),_=>new(2.94f,1.46f)};
        var rotation=Quaternion.Euler(0,yaw,0);
        float depthCenter=kind==Kind.Shop?.30f:0;
        float height=kind==Kind.Shop?2.67f:1.80f;
        var half=new Vector3(footprint.x*.5f+.10f,height*.5f,footprint.y*.5f+.10f);
        var right=rotation*Vector3.right;
        var forward=rotation*Vector3.forward;
        var boundsSize=new Vector3(Mathf.Abs(right.x)*half.x+Mathf.Abs(forward.x)*half.z,half.y,
            Mathf.Abs(right.z)*half.x+Mathf.Abs(forward.z)*half.z)*2;
        bool Fits(Vector2 offset,out Vector3 at,out bool blocksDoor){
            blocksDoor=false;
            at=new Vector3(x+offset.x,elevation,z+offset.y);
            if(elevation>0&&Mathf.Abs(at.z)-boundsSize.z/2<58)return false;
            var center=at+rotation*new Vector3(0,height*.5f+.045f,depthCenter);

            if(Physics.CheckBox(transform.TransformPoint(center),half,transform.rotation*rotation,Morro.Mask,QueryTriggerInteraction.Ignore))return false;
            if(doorApproaches!=null){
                var bounds=new Bounds(center,boundsSize);
                foreach(var approach in doorApproaches)if(approach.Intersects(bounds)){blocksDoor=true;return false;}
            }
            return true;
        }
        Vector3 at=default;
        bool found=false;
        foreach(var adjust in Adjustments){
            if(Fits(adjust,out at,out bool blocksDoor)){found=true;break;}
            if(!blocksDoor)continue;
            foreach(var offset in ShopSidesteps)if(Fits(adjust+offset,out at,out _)){found=true;break;}
            if(found)break;
        }
        if(found){
            string label=kind switch {Kind.Bike=>x*z>0?"CG 160":"Hornet 600",Kind.Pickup=>"Utilitário de entregas",Kind.Compact=>"Compacto",Kind.Van=>"Kombi abandonada",Kind.Pipe=>"Manilhas de concreto",Kind.Rail=>"Viga, pneus e tambor",
                Kind.Wreck=>"Hatch queimado",Kind.Trash=>"Lixo de sarjeta",Kind.Shop=>"Comércio de bairro",_=>"Entulho e chapas"};
            var spot=StreetSpot(label,at,yaw);
            if(kind==Kind.Pickup||kind==Kind.Compact||kind==Kind.Van||kind==Kind.Wreck||kind==Kind.Bike)spot.gameObject.AddComponent<MetalSurface>();
            int seed=Mathf.RoundToInt(x*13+z*27);
            switch(kind){
                case Kind.Bike: Bike(spot,x*z>0);break;
                case Kind.Pickup: case Kind.Compact: LocalCar(spot,kind==Kind.Pickup,seed);break;
                case Kind.Van: Van(spot,seed);break;
                case Kind.Pipe: Pipes(spot,seed);break;
                case Kind.Rail: Rail(spot,seed);break;
                case Kind.Wreck: Wreck(spot,seed);break;
                case Kind.Trash: Trash(spot,seed);break;
                case Kind.Shop: Shop(spot,seed);break;
                case Kind.StreetProp: StreetProp(spot,seed);break;
                default: Debris(spot,seed);break;
            }
            Physics.SyncTransforms();
            return;
        }
    }

    void StreetProp(Transform t,int seed){
        switch(Mathf.Abs(seed)%4){
            case 0:
                t.name="Carrinho de feira";
                Box(t,new(0,.55f,.04f),new(1.42f,.20f,.72f),Finish.Green);
                Box(t,new(.80f,.73f,0),new(.66f,.075f,.11f),Finish.Steel,0,0,20);
                for(int s=-1;s<=1;s+=2){
                    Part(t,ring,new(s*.47f,.23f,.36f),new(.43f,.43f,.08f),Finish.Rubber);
                    Part(t,cylinder,new(s*.47f,.23f,.40f),new(.24f,.24f,.05f),Finish.Zinc);
                    Box(t,new(s*.59f,.37f,-.22f),new(.08f,.65f,.08f),Finish.Steel);
                }
                HitBox(t,new(0,.39f,.02f),new(1.43f,.70f,.70f));
                break;
            case 1:
                t.name="Lixeiras de rua";
                for(int s=-1;s<=1;s+=2){
                    float h=s<0?.65f:.54f;
                    Part(t,cylinder,new(s*.30f,h*.5f,0),new(.49f,.49f,h),s<0?Finish.Green:Finish.Steel,90);
                    Part(t,cylinder,new(s*.30f,h,0),new(.53f,.53f,.07f),Finish.Charcoal,90);
                    Box(t,new(s*.30f,h+.066f,0),new(.17f,.051f,.09f),Finish.Steel);
                }
                HitBox(t,new(0,.34f,0),new(1.08f,.68f,.50f));
                break;
            case 2:
                t.name="Caixotes com frutas";
                for(int c=0;c<3;c++){
                    float x=(c-1)*.53f,y=c==1?.28f:.13f;
                    Box(t,new(x,y-.11f,0),new(.50f,.05f,.48f),Finish.Grime);
                    for(int s=-1;s<=1;s+=2){
                        Box(t,new(x,y,s*.23f),new(.51f,.23f,.031f),Finish.Gravel);
                        Box(t,new(x+s*.239f,y,0),new(.03f,.23f,.46f),Finish.Gravel);
                    }
                    for(int j=0;j<9;j++)Part(t,bagShape,new(x+(j%3-1)*.128f,y+.065f,(j/3-1)*.126f),new(.15f,.12f,.14f),j%4==0?Finish.Red:c==0?Finish.Green:Finish.Amber,0,j*71);
                }
                break;
            default:
                t.name="Carretel e rolo de mangueira";
                Part(t,cylinder,new(0,.28f,0),new(.49f,.49f,.47f),Finish.Charcoal,90);
                for(int j=0;j<7;j++)Part(t,ring,new(0,.08f+j*.061f,0),new(.55f,.55f,.034f),Finish.Rubber,90);
                for(int j=0;j<2;j++)Part(t,cylinder,new(0,.042f+j*.49f,0),new(.72f,.72f,.076f),Finish.Gravel,90);
                Box(t,new(.60f,.10f,.15f),new(.37f,.19f,.30f),Finish.Blue,0,18);
                HitBox(t,new(0,.28f,0),new(.68f,.56f,.68f));
                break;
        }
    }

    void LocalCar(Transform t,bool pickup,int seed){
        var paint=pickup?Finish.Cream:seed%3==0?Finish.Red:Finish.Blue;
        float z=pickup?.65f:-.24f,length=pickup?1.57f:2.48f;
        Part(t,vanHull,new(0,.29f,0),new(1.82f,.65f,4.12f),paint);
        Part(t,vanCab,new(0,.93f,z),new(1.68f,.65f,length),Finish.Glass);
        Box(t,new(0,1.56f,z),new(1.51f,.09f,length*.89f),paint);
        HitBox(t,new(0,.63f,0),new(1.8f,.73f,4));
        HitBox(t,new(0,1.24f,z),new(1.53f,.65f,length*.92f));
        foreach(int s in new[]{-1,1}){
            Box(t,new(.82f*s,1.22f,z),new(.08f,.6f,.12f),paint);
            Box(t,new(.92f*s,1.08f,z+.54f),new(.24f,.15f,.24f),Finish.Charcoal);
            Box(t,new(.57f*s,.72f,2.02f),new(.44f,.18f,.09f),Finish.Light);
            Box(t,new(.62f*s,.71f,-2.02f),new(.32f,.19f,.07f),Finish.Red);
            Box(t,new(0,.42f,s*2.03f),new(1.71f,.14f,.14f),Finish.Charcoal);
            if(pickup)Box(t,new(.84f*s,1.06f,-1.07f),new(.12f,.38f,1.83f),paint);
            foreach(int a in new[]{-1,1}){
                Part(t,cylinder,new(s*.86f,.32f,a*1.31f),new(.64f,.64f,.21f),Finish.Rubber,0,90);
                Part(t,cylinder,new(s*.97f,.32f,a*1.31f),new(.35f,.35f,.04f),Finish.Zinc,0,90);
            }
        }
        if(pickup){
            Box(t,new(0,.96f,-1.06f),new(1.57f,.08f,1.8f),Finish.Charcoal);
            for(int n=0;n<3;n++)Box(t,new(.49f*(n-1),1.25f,-.74f),new(.45f,.5f,.85f),Finish.Grime);
        }
    }

    void Van(Transform t,int seed){
        for(int s=-1;s<=1;s+=2){
            Box(t,new(s*.943f,.77f,0),new(.018f,.042f,3.72f),Finish.Cream);
            Box(t,new(s*.949f,1.01f,-.34f),new(.027f,.036f,.22f),Finish.Steel);
        }
        var paint=seed%2==0?Finish.Green:Finish.Cream;
        Part(t,vanHull,new(0,.32f,0),new(1.87f,.79f,4.34f),paint);
        Part(t,vanCab,new(0,1.09f,-.10f),new(1.77f,.70f,4.0f),Finish.Cream);
        HitBox(t,new(0,.69f,0),new(1.78f,.84f,4.24f));
        HitBox(t,new(0,1.40f,-.10f),new(1.51f,.61f,3.56f));
        for(int s=-1;s<=1;s+=2){
            Box(t,new(0,.42f,s*2.11f),new(1.85f,.14f,.18f),Finish.Steel);
            for(int k=-1;k<=1;k+=2){
                Part(t,cylinder,new(s*.88f,.32f,k*1.40f),new(.66f,.66f,.235f),Finish.Rubber,0,90);
                Part(t,cylinder,new(s*1.008f,.32f,k*1.40f),new(.34f,.34f,.026f),Finish.Steel,0,90);
                Part(t,cylinder,new(k*.64f,.83f,s*2.12f),new(s>0?.24f:.15f,s>0?.24f:.15f,.065f),s>0?Finish.Light:Finish.Red);
            }
            for(int j=0;j<3;j++){
                float zz=-1.13f+j*.98f;
                Box(t,new(s*.82f,1.401f,zz),new(.04f,.335f,.85f),Finish.Glass,0,0,-s*7f);
                Box(t,new(s*.892f,.94f,zz+.22f),new(.045f,.047f,.16f),Finish.Steel);
                Box(t,new(s*.928f,.54f,zz-.06f),new(.016f,.09f+.032f*j,.53f),Finish.Rust,0,0,-s*3);
            }
            Box(t,new(s*.357f,1.43f,1.718f),new(.676f,.38f,.035f),Finish.Glass,20);
        }
        Box(t,new(0,1.43f,-1.865f),new(1.12f,.34f,.041f),Finish.Glass,-14);
        Box(t,new(0,.72f,2.12f),new(.59f,.12f,.051f),Finish.Rubber);
        Box(t,new(0,.5f,-2.14f),new(.29f,.10f,.04f),Finish.Grime);
        var rng=new System.Random(seed);
        float R()=>(float)rng.NextDouble();
        for(int s=-1;s<=1;s+=2){
            Box(t,new(s*.91f,.76f,0),new(.038f,.051f,3.37f),Finish.Zinc);
            for(int j=0;j<3;j++)Box(t,new(s*.907f,.82f,.91f-j*.94f),new(.035f,.48f,.017f),Finish.Grime);
            for(int j=0;j<6;j++)Box(t,new(s*.879f,.91f,-1.41f-j*.054f),new(.025f,.17f,.024f),Finish.Charcoal);
            Box(t,new(s*.33f,1.338f,1.772f),new(.41f,.020f,.035f),Finish.Charcoal,19,0,s*12f);
            Box(t,new(s*.64f,.84f,2.153f),new(.29f,.045f,.027f),Finish.Zinc,0,0,s*2);
            for(int j=0;j<20;j++){
                float z=(R()-.5f)*3.34f,y=.47f+R()*.21f;
                Box(t,new(s*.919f,y,z),new(.027f,.018f+R()*.045f,.060f+R()*.19f),j%4==0?Finish.Grime:Finish.Rust,0,0,s*4f);
            }
        }
        for(int j=0;j<5;j++)Box(t,new(0,.79f+j*.042f,-2.118f),new(.66f,.017f,.029f),Finish.Charcoal);
    }

    void Pipes(Transform t,int seed){
        for(int i=-1;i<=1;i+=2){
            var center=new Vector3(i*.643f,.565f,i*.055f);
            var rotation=Quaternion.Euler(0,i*3,0);
            var size=new Vector3(1.15f,1.15f,2.23f);
            Part(t,ring,center,size,Finish.Concrete,0,i*3);
            Part(t,ring,center+rotation*new Vector3(0,0,1.055f),new(1.23f,1.23f,.17f),Finish.Grime,0,i*3);
            var solid=new GameObject("Casco oco"){layer=Morro.Wall};solid.transform.SetParent(t,false);
            solid.transform.SetLocalPositionAndRotation(center,rotation);solid.transform.localScale=size;
            solid.AddComponent<MeshCollider>().sharedMesh=ring;
        }
        Scatter(t,seed,8,1.22f,1.12f,.14f);
    }

    void Rail(Transform t,int seed){
        for(int s=-1;s<=1;s+=2){
            Box(t,new(s*1.20f,.08f,0),new(.47f,.16f,.62f),Finish.Concrete);
            Box(t,new(s*1.20f,.58f,0),new(.19f,1.03f,.26f),Finish.Rust);
            HitBox(t,new(s*1.20f,.57f,0),new(.27f,1.14f,.31f));
        }
        Box(t,new(0,.71f,0),new(2.93f,.10f,.28f),Finish.Rust);
        Box(t,new(0,.94f,0),new(2.93f,.08f,.28f),Finish.Steel);
        Box(t,new(0,.81f,0),new(2.88f,.20f,.12f),Finish.Rust);
        HitBox(t,new(0,.82f,0),new(2.91f,.31f,.28f));
        for(int i=0;i<3;i++)Box(t,new(-.57f+i*.26f,.829f,.071f),new(.055f,.079f,.017f),i==1?Finish.Cream:Finish.Grime);
        var prop=new Vector3(seed%2==0?.83f:-.83f,.483f,.20f);
        Part(t,cylinder,prop,new(.57f,.57f,.94f),Finish.Steel,90);
        Part(t,cylinder,prop+Vector3.up*.477f,new(.56f,.56f,.038f),Finish.Concrete,90);
        for(int j=-1;j<=1;j++)Part(t,cylinder,prop+Vector3.up*(j*.29f),new(.585f,.585f,.045f),Finish.Rust,90);
        HitBox(t,prop,new(.54f,.96f,.54f));
        for(int j=0;j<2;j++)Part(t,ring,new(-.65f,.091f+j*.167f,.12f),new(.66f,.66f,.176f),Finish.Rubber,90);
    }

    void Debris(Transform t,int seed){
        Scatter(t,seed,32,1.32f,.66f,.26f);
        Box(t,new(-.52f,.285f,.04f),new(1.49f,.49f,.66f),Finish.Concrete,0,13,-6);
        Box(t,new(.46f,.49f,.03f),new(1.48f,.48f,.65f),Finish.Grime,0,-6,9);
        Box(t,new(-.72f,.56f,-.12f),new(.87f,.26f,.49f),Finish.Brick,-7,19,-9);
        Box(t,new(.38f,.595f,-.22f),new(1.39f,.58f,.072f),Finish.Steel,-13,-7,-10);
        HitBox(t,new(-.48f,.35f,.03f),new(1.47f,.70f,.69f),0,13);
        HitBox(t,new(.49f,.37f,.02f),new(1.40f,.74f,.62f),0,-6);
    }
    void Scatter(Transform t,int seed,int count,float rx,float rz,float height){
        var rng=new System.Random(seed);
        float Next()=>(float)rng.NextDouble();
        for(int i=0;i<count;i++){
            float x=(Next()*2-1)*rx,z=(Next()*2-1)*rz;
            float h=.05f+Next()*height,w=.12f+Next()*.42f;
            Box(t,new(x,h*.42f,z),new(w,h,.12f+Next()*.24f),i%4==0?Finish.Brick:i%3==1?Finish.Concrete:Finish.Gravel,Next()*22,Next()*180,Next()*34-17);
        }
    }

    void HitBox(Transform t,Vector3 center,Vector3 size,float pitch=0,float yaw=0){
        var shape=new GameObject("Colisão da cobertura"){layer=Morro.Wall};shape.transform.SetParent(t,false);
        shape.transform.SetLocalPositionAndRotation(center,Quaternion.Euler(pitch,yaw,0));
        shape.AddComponent<BoxCollider>().size=size;
    }
    void Box(Transform t,Vector3 p,Vector3 size,Finish material,float pitch=0,float yaw=0,float roll=0)=>Part(t,cube,p,size,material,pitch,yaw,roll);
    void Part(Transform t,Mesh shape,Vector3 p,Vector3 size,Finish material,float pitch=0,float yaw=0,float roll=0){
        if(!batches.TryGetValue(material,out var parts))batches[material]=parts=new();
        var local=Matrix4x4.TRS(t.localPosition,t.localRotation,Vector3.one)*Matrix4x4.TRS(p,Quaternion.Euler(pitch,yaw,roll),size);
        parts.Add(new CombineInstance{mesh=shape,transform=local});
    }

    void Bake(){
        var mineral=MasonryFinish.Plaster();owned.Add(mineral);
        var shader=GraphicsSettings.currentRenderPipeline?Shader.Find("Universal Render Pipeline/Lit"):Shader.Find("Standard");
        foreach(var pair in batches){
            var batch=new GameObject("Arte — "+pair.Key);batch.transform.SetParent(transform,false);
            var mesh=new Mesh{name=batch.name,indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(pair.Value.ToArray());owned.Add(mesh);
            var material=new Material(shader){name=batch.name,color=pair.Key==Finish.BurntMetal?Color.white:Palette[(int)pair.Key]};owned.Add(material);
            bool glass=pair.Key==Finish.Glass;
            material.SetFloat("_Glossiness",glass?.31f:.07f);material.SetFloat("_Smoothness",glass?.31f:.07f);
            if(pair.Key==Finish.Red||pair.Key==Finish.Blue||pair.Key==Finish.Zinc){
                material.SetFloat("_Glossiness",.46f);
                material.SetFloat("_Metallic",pair.Key==Finish.Zinc?.42f:.15f);
            }
            if(pair.Key==Finish.BurntMetal){
                var burnt=BurntMetalTexture();owned.Add(burnt);material.mainTexture=burnt;
                MasonryFinish.ProjectBrickUV(mesh,2.6f,1.05f);
            }else if(!glass&&pair.Key!=Finish.Light&&pair.Key!=Finish.Red){
                material.mainTexture=mineral;
                MasonryFinish.ProjectBrickUV(mesh,1.2f,1.05f);
            }
            batch.AddComponent<MeshFilter>().sharedMesh=mesh;batch.AddComponent<MeshRenderer>().sharedMaterial=material;
        }
        batches.Clear();
    }

    Texture2D BurntMetalTexture(){
        const int size=256;
        var texture=new Texture2D(size,size,TextureFormat.RGB24,true){name="Tinta estourada, fuligem e ferro oxidado",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
        var pixels=new Color32[size*size];
        var paint=new Color(.57f,.54f,.47f);var metal=new Color(.32f,.31f,.29f);
        var rust=new Color(.32f,.19f,.125f);var soot=new Color(.105f,.091f,.083f);
        float Noise(float x,float y,float period,float offset){
            float a=x*period+offset,b=y*period+offset*1.83f;
            return Mathf.Lerp(Mathf.Lerp(Mathf.PerlinNoise(a,b),Mathf.PerlinNoise(a-period,b),x),
                Mathf.Lerp(Mathf.PerlinNoise(a,b-period),Mathf.PerlinNoise(a-period,b-period),x),y);
        }
        for(int y=0;y<size;y++)for(int x=0;x<size;x++){
            float u=(x+.5f)/size,v=(y+.5f)/size;
            float wear=Noise(u,v,4,7)*.65f+Noise(u,v,13,11)*.25f+Noise(u,v,39,21)*.1f;
            float grain=Noise(u,v,84,37);
            var color=Color.Lerp(rust,metal,Mathf.SmoothStep(0,1,(Noise(u,v,11,33)-.27f)*2.2f));
            color=Color.Lerp(color,paint,Mathf.SmoothStep(0,1,(wear-.46f)*18));
            color=Color.Lerp(color,soot,Mathf.SmoothStep(0,1,(.465f-wear)*10));
            pixels[y*size+x]=color*Mathf.Lerp(.78f,1.20f,grain);
        }
        texture.SetPixels32(pixels);texture.Apply(true,true);
        return texture;
    }

    Mesh Tube(string label,float inner){
        const int segments=24;
        var vertices=new List<Vector3>();var tris=new List<int>();
        Vector3 At(int i,float r,float z){float a=i*Mathf.PI*2/segments;return new(Mathf.Cos(a)*r,Mathf.Sin(a)*r,z);}
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){int i=vertices.Count;vertices.AddRange(new[]{a,b,c,d});tris.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});}
        for(int i=0;i<segments;i++){
            int j=(i+1)%segments;const float r=.5f;float h=r*inner;
            Quad(At(i,r,-r),At(j,r,-r),At(j,r,r),At(i,r,r));
            if(inner>0)Quad(At(j,h,-r),At(i,h,-r),At(i,h,r),At(j,h,r));
            if(inner>0){
                Quad(At(j,r,-r),At(i,r,-r),At(i,h,-r),At(j,h,-r));
                Quad(At(i,r,r),At(j,r,r),At(j,h,r),At(i,h,r));
            }else{
                int v=vertices.Count;
                vertices.AddRange(new[]{At(j,r,-r),At(i,r,-r),new Vector3(0,0,-r),At(i,r,r),At(j,r,r),new Vector3(0,0,r)});
                tris.AddRange(new[]{v,v+1,v+2,v+3,v+4,v+5});
            }
        }
        return MeshOf(label,vertices,tris);
    }
    Mesh Profile(string label,Vector3[] levels){
        var outline=new Vector2[]{new(1,-.81f),new(1,.81f),new(.81f,1),new(-.81f,1),new(-1,.81f),new(-1,-.81f),new(-.81f,-1),new(.81f,-1)};
        var vertices=new List<Vector3>();var triangles=new List<int>();
        for(int row=0;row<levels.Length;row++){
            var p=levels[row];foreach(var v in outline)vertices.Add(new(v.x*p.x,p.y,v.y*p.z));
            if(row==0)continue;
            for(int i=0;i<8;i++){
                int a=(row-1)*8+i,b=(row-1)*8+(i+1)%8;
                triangles.AddRange(new[]{a,a+8,b,b,a+8,b+8});
            }
        }
        int top=(levels.Length-1)*8;
        for(int i=1;i<7;i++)triangles.AddRange(new[]{0,i,i+1,top,top+i+1,top+i});
        return MeshOf(label,vertices,triangles);
    }
    Mesh MeshOf(string label,List<Vector3> vertices,List<int> triangles){
        var mesh=new Mesh{name=label,indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();owned.Add(mesh);return mesh;
    }
    void OnDestroy(){foreach(var asset in owned)if(asset)Destroy(asset);}
}
}
