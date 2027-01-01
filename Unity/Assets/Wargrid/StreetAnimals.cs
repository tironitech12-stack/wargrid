using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Wargrid {
public partial class Match {
    sealed class Critter {
        public Transform root,body,head,left,right;
        public bool rat,alive=true;
        public Vector3 home,target,flight;
        public float yaw,speed,next,flee,phase;
        public Vector3 Center=>root.position+Vector3.up*(rat?.11f:.30f);
    }
    readonly List<Critter> critters=new();
    readonly Dictionary<int,Mesh> animalParts=new();
    Material feather,animalShadow;
    Texture2D penumbra;
    Mesh shadeQuad;
    void AnimalShadow(Transform root,bool rat){
        if(!animalShadow){
            penumbra=new Texture2D(32,32,TextureFormat.RGBA32,true);
            for(int y=0;y<32;y++)for(int x=0;x<32;x++){
                float r=new Vector2(x-15.5f,y-15.5f).sqrMagnitude/225;
                penumbra.SetPixel(x,y,new Color(.06f,.033f,.015f,.52f*Mathf.Clamp01(1-r)));
            }
            penumbra.Apply(true,true);
            animalShadow=new Material(Shader.Find("Sprites/Default")){mainTexture=penumbra};
            shadeQuad=new Mesh{vertices=new[]{new Vector3(-1,0,-1),new Vector3(-1,0,1),new Vector3(1,0,1),new Vector3(1,0,-1)},
                uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right},triangles=new[]{0,1,2,0,2,3}};
        }
        var shade=new GameObject("Sombra").transform;shade.SetParent(root,false);
        shade.localScale=rat?new(.18f,1,.32f):new(.30f,1,.39f);
        shade.gameObject.AddComponent<MeshFilter>().sharedMesh=shadeQuad;
        shade.gameObject.AddComponent<MeshRenderer>().sharedMaterial=animalShadow;
    }
    AudioClip calls;
    System.Random wander;

    // One vertex-colour mesh per moving part, shared across rounds.
    Mesh AnimalPart(int part,bool rat,int species){
        int key=part+(rat?4:0)+species*8;
        if(animalParts.TryGetValue(key,out var mesh))return mesh;
        var verts=new List<Vector3>();var cols=new List<Color>();var tris=new List<int>();
        void Oval(Vector3 p,Vector3 size,string tint,float tilt=0){
            ColorUtility.TryParseHtmlString("#"+tint,out var color);
            var rot=Quaternion.Euler(tilt,0,0);
            int start=verts.Count;
            const int steps=9;
            for(int i=0;i<=5;i++){
                float lat=i*Mathf.PI/5-Mathf.PI*.5f;
                for(int j=0;j<steps;j++){
                    float lon=j*2*Mathf.PI/steps;
                    var normal=new Vector3(Mathf.Sin(lon)*Mathf.Cos(lat),Mathf.Sin(lat),Mathf.Cos(lon)*Mathf.Cos(lat));
                    verts.Add(p+rot*Vector3.Scale(normal,size)*.5f);
                    var c=color*(.74f+.23f*(rot*normal).y+.08f*(rot*normal).x);c.a=1;cols.Add(c);
                    if(i==0)continue;
                    int a=start+(i-1)*steps+j,b=start+(i-1)*steps+(j+1)%steps;
                    tris.AddRange(new[]{a,b,a+steps,a+steps,b,b+steps});
                }
            }
        }
        if(species==1||species==2){
            bool dog=species==1;
            string fur=dog?"BA7944":"857C73";
            if(part==0){
                Oval(new(0,.265f,0),new(.26f,.3f,.58f),fur);
                Oval(new(0,.37f,-.35f),new(.058f,.06f,.38f),fur,dog?32:69);
            }else if(part==1){
                Oval(Vector3.zero,new(.25f,.24f,.24f),fur);
                Oval(new(0,-.038f,.11f),new(.16f,.12f,dog?.22f:.12f),"F3DEBE");
                Oval(new(0,-.02f,dog?.21f:.167f),new(.069f,.055f,.05f),"27272A");
                foreach(int ear in new[]{-1,1}){
                    Oval(new(.099f*ear,dog?.024f:.108f,-.04f),new(.08f,dog?.21f:.14f,.085f),"473936",dog?19:0);
                    Oval(new(.069f*ear,.018f,.101f),new(.032f,.036f,.033f),"1C1B1B");
                }
            }else foreach(int end in new[]{-1,1}){
                Oval(new(.07f*end,-.012f,.17f*end),new(.075f,.275f,.085f),fur);
                Oval(new(.07f*end,-.125f,.17f*end+.02f),new(.09f,.055f,.13f),"EEE1C8");
            }
        }else if(species==3){
            if(part==0){
                Oval(new(0,.217f,0),new(.24f,.23f,.4f),"818B99");
                Oval(new(0,.236f,-.18f),new(.18f,.07f,.26f),"384554",15);
            }else if(part==1){
                Oval(Vector3.zero,new(.145f,.14f,.16f),"476263");
                Oval(new(0,0,.096f),new(.044f,.043f,.1f),"C89D81");
            }else Oval(new(0,-.069f,0),new(.021f,.14f,.026f),"AD6357");
        }else if(part==0){
            if(rat){
                Oval(new(0,.108f,0),new(.175f,.19f,.345f),"77695D");
                Oval(new(0,.059f,-.25f),new(.024f,.024f,.245f),"CF9080",-9);
                Oval(new(.005f,.039f,-.403f),new(.016f,.016f,.14f),"C28373");
            }else{
                Oval(new(0,.281f,0),new(.32f,.32f,.464f),"DF9D54");
                foreach(int side in new[]{-1,1}){
                    Oval(new(.123f*side,.296f,-.026f),new(.123f,.222f,.305f),"AC582D",18);
                    Oval(new(.052f*side,.376f,-.207f),new(.078f,.14f,.284f),"344044",43);
                }
                Oval(new(0,.408f,-.22f),new(.077f,.132f,.313f),"253339",50);
            }
        }else if(part==1){
            if(rat){
                Oval(Vector3.zero,new(.141f,.139f,.19f),"8D7B68",16);
                Oval(new(0,-.024f,.097f),new(.042f,.039f,.035f),"EC938D");
                foreach(int side in new[]{-1,1}){
                    Oval(new(side*.05f,.055f,-.02f),new(.056f,.064f,.02f),"CB8B7E");
                    Oval(new(side*.048f,.014f,.059f),Vector3.one*.024f,"171419");
                }
            }else{
                Oval(new(0,.061f,0),new(.171f,.255f,.161f),"F7DC9F",14);
                Oval(new(0,.172f,.036f),new(.15f,.151f,.17f),"FFF0BD");
                for(int j=-1;j<=1;j++)Oval(new(0,.25f,.032f+j*.039f),new(.038f,j==0?.096f:.071f,.055f),"DD2821");
                Oval(new(0,.103f,.097f),new(.052f,.089f,.041f),"CB251B");
                Oval(new(0,.164f,.131f),new(.069f,.055f,.10f),"FFAE22",9);
                foreach(int side in new[]{-1,1})Oval(new(side*.067f,.19f,.059f),Vector3.one*.029f,"151219");
            }
        }else{
            if(rat){
                Oval(new(0,-.024f,-.085f),new(.034f,.075f,.041f),"986956");
                Oval(new(0,-.045f,-.064f),new(.044f,.026f,.063f),"C99482");
            }
            float length=rat?.055f:.148f;
            Oval(new(0,-length*.5f,rat?.078f:0),new(.03f,length,.028f),rat?"BA897B":"FBA72A");
            Oval(new(0,-length,rat?.094f:.024f),new(.047f,.023f,rat?.059f:.094f),rat?"C99482":"E8961D");
        }
        mesh=new Mesh{name=rat?"Rato":"Galinha"};
        mesh.SetVertices(verts);mesh.SetColors(cols);mesh.SetTriangles(tris,0);mesh.UploadMeshData(true);
        animalParts[key]=mesh;return mesh;
    }
    void CreateCritters(){
        critters.Clear();wander=new System.Random(533+rules.number);
        if(!feather){feather=new Material(Resources.Load<Shader>("Bairro"));feather.SetFloat("_Motion",0);}
        if(!calls)calls=map.bairro.Calls();
        void Add(float x,float z,bool rat,int species=0){
            var home=new Vector3(x,.008f,z);
            for(int j=0;j<8&&Physics.CheckSphere(home+Vector3.up*.36f,.32f,Morro.Mask);j++)home.z+=1;
            var root=new GameObject(rat?"Rato":"Galinha").transform;
            root.SetParent(round,false);root.position=home;
            var a=new Critter{rat=rat,root=root,home=home,target=home,yaw=wander.Next(360)};
            Transform Part(int id,Vector3 pos){
                var t=new GameObject("Parte").transform;t.SetParent(root,false);t.localPosition=pos;
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=AnimalPart(id,rat,species);
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=feather;
                return t;
            }
            a.body=Part(0,Vector3.zero);
            a.head=Part(1,rat?new(0,.117f,.172f):new(0,.315f,.133f));
            a.left=Part(2,new(-.064f,rat?.055f:.148f,0));
            a.right=Part(2,new(.064f,rat?.055f:.148f,0));
            if(species!=0){
                a.head.localPosition=species==3?new Vector3(0,.36f,.14f):new Vector3(0,.38f,.25f);
                root.name=species==1?"Cachorro":species==2?"Gato":"Pombo";
                if(species==1)root.localScale=Vector3.one*1.34f;
            }
            if(!rat&&species is 0 or 3){
                var source=root.gameObject.AddComponent<AudioSource>();
                source.clip=calls;source.spatialBlend=1;source.minDistance=1.8f;source.maxDistance=17;
                source.rolloffMode=AudioRolloffMode.Linear;source.loop=true;source.volume=.32f;
                source.pitch=.66f+.027f*critters.Count;source.time=Mathf.Repeat(critters.Count*.76f,calls.length);source.Play();
            }
            AnimalShadow(root,rat);
            critters.Add(a);
        }
        if(inSP){
            foreach(int s in new[]{-1,1})foreach(int k in new[]{-1,1}){
                Add(k*4,s*13,false,k==1?3:0);Add(k*38,s*10,false,s==1?1:2);
                Add(k*55,s*19,true);Add(k*15,s*21,true);
            }
            return;
        }
        foreach(int s in new[]{-1,1}){
            Add(s*7,s*37,false);Add(s*14,-s*7,false);Add(s*4,s*55,false);Add(s*38,s*11,false);
            Add(s*20,s*15,true);Add(s*56,-s*21,true);Add(s*36,s*41,true);Add(s*9,-s*34,true);
        }
    }
    void ScareCritters(Vector3 point){
        foreach(var a in critters)if(a.alive&&(point-a.Center).sqrMagnitude<144){
            a.flee=clock+1.65f;a.flight=Flat(a.Center-point).normalized;
        }
    }
    void RemoveCritter(Critter a){
        if(!a.alive)return;
        Shards(a.Center);a.alive=false;a.root.gameObject.SetActive(false);
    }
    void UpdateCritters(float dt,bool guest){
        foreach(var a in critters){
            if(!a.alive)continue;
            var pos=a.root.position;
            if(guest)pos=Vector3.Lerp(pos,a.target,1-Mathf.Exp(-25*dt));
            else{
                if(clock>=a.next){
                    a.next=clock+.65f+(float)wander.NextDouble()*1.7f;
                    a.yaw=wander.Next(360);a.speed=wander.Next(4)==0?0:a.rat?1.45f:.72f;
                    if((pos-a.home).sqrMagnitude>36)a.yaw=Quaternion.LookRotation(a.home-pos).eulerAngles.y;
                }
                foreach(var p in actors)if(p.Alive&&(p.Pos-pos).sqrMagnitude<6.25f){
                    a.flee=clock+1;a.flight=Flat(pos-p.Pos).normalized;break;
                }
                if(clock<a.flee&&a.flight.sqrMagnitude>.5f){
                    a.yaw=Quaternion.LookRotation(a.flight).eulerAngles.y;a.speed=a.rat?4.5f:3.2f;
                }
                var forward=Quaternion.Euler(0,a.yaw,0)*Vector3.forward;
                if(a.speed>0&&Physics.SphereCast(pos+Vector3.up*.24f,.18f,forward,out _,a.speed*dt+.18f,Morro.Mask)){
                    a.yaw+=124;a.flight=Vector3.zero;a.flee=0;
                }else pos+=forward*a.speed*dt;
            }
            pos.y=.008f+(inSP?Mathf.Clamp((Mathf.Abs(pos.z)-34)/3,0,8):0);
            a.root.SetPositionAndRotation(pos,Quaternion.Euler(0,a.yaw,0));
            a.phase+=dt*a.speed*13;
            float step=a.speed>0?Mathf.Sin(a.phase):0;
            if(inSP&&scenery<2&&(pos-cam.transform.position).sqrMagnitude>2304)continue;
            a.left.localRotation=Quaternion.Euler(step*(a.rat?12:33),0,0);
            a.right.localRotation=Quaternion.Euler(-step*(a.rat?12:33),0,0);
            a.body.localPosition=Vector3.up*(Mathf.Abs(step)*.014f);
            a.head.localRotation=Quaternion.Euler(a.speed>0?step*9:a.rat?0:Mathf.Max(0,Mathf.Sin(clock*5))*98,0,0);
        }
    }
    void WriteCritters(BinaryWriter w){
        foreach(var a in critters){
            w.Write(a.alive);
            if(!a.alive)continue;
            var p=a.root.position;
            w.Write((short)Mathf.RoundToInt(p.x*100));w.Write((short)Mathf.RoundToInt(p.z*100));
            w.Write((byte)(Mathf.Repeat(a.yaw,360)*256/360));w.Write((byte)(a.speed*40));
        }
    }
    void ReadCritters(BinaryReader r){
        foreach(var a in critters){
            if(!r.ReadBoolean()){RemoveCritter(a);continue;}
            a.target=new Vector3(r.ReadInt16()*.01f,.008f,r.ReadInt16()*.01f);
            a.yaw=r.ReadByte()*360f/256;a.speed=r.ReadByte()/40f;
        }
    }
}
}
