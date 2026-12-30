using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;
namespace Wargrid {
// Static, collision-free batches. UV.x stores the displacement allowed at each vertex.
internal sealed class Bairro:MonoBehaviour {
    sealed class Batch {
        readonly List<Vector3> points=new(),weights=new();
        readonly List<Color32> colors=new();
        readonly List<int> faces=new();
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color bottom,Color top,float sway=0,float flight=-1){
            int n=points.Count;
            points.Add(a);points.Add(b);points.Add(c);points.Add(d);
            colors.Add(bottom);colors.Add(bottom);colors.Add(top);colors.Add(top);
            Vector3 pin=new(0,flight<0?0:2,flight);
            weights.Add(pin);weights.Add(pin);pin.x=sway;weights.Add(pin);weights.Add(pin);
            faces.Add(n);faces.Add(n+1);faces.Add(n+2);faces.Add(n);faces.Add(n+2);faces.Add(n+3);
        }
        public Mesh Bake(string label){
            var mesh=new Mesh{name=label,indexFormat=points.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetUVs(0,weights);mesh.SetTriangles(faces,0);
            var bounds=mesh.bounds;bounds.Expand(label=="Andorinhas"?52:1);mesh.bounds=bounds;
            mesh.UploadMeshData(true);
            points.Clear();colors.Clear();weights.Clear();faces.Clear();
            points.TrimExcess();colors.TrimExcess();weights.TrimExcess();faces.TrimExcess();
            return mesh;
        }
    }
    readonly Batch ground=new(),plants=new(),roofs=new(),birds=new();
    readonly List<Object> assets=new();
    readonly System.Random random=new(876);
    float Rand()=> (float)random.NextDouble();
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    Material wind;
    Renderer flock;
    public void Quality(int level){
        if(flock)flock.enabled=level>0;
        if(wind&&wind.HasProperty("_Motion"))wind.SetFloat("_Motion",level==0?0:1);
    }
    void Tuft(Vector3 p,float height,int count){
        for(int i=0;i<count;i++){
            float a=i*2.4f;
            var outwards=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            var side=Vector3.Cross(outwards,Y)*height*(.045f+Rand()*.07f);
            var center=p+outwards*height*Rand()*.32f;
            var tip=center+(outwards*(.12f+Rand()*.48f)+Y*(.35f+Rand()*.68f))*height;
            var green=Color.Lerp(new Color(.19f,.34f,.16f),new Color(.63f,.67f,.25f),Rand());
            plants.Quad(center-side,center+side,tip+side*.07f,tip-side*.07f,green*.36f,green,height*.1f);
        }
    }
    public void Home(Vector3 p,float w,float d,float h,int front,int style){
        for(int sign=-1;sign<=1;sign+=2){
            Shade(p+sign*Z*d*.5f,X*w*.5f,Z*sign);
            Shade(p+sign*X*w*.5f,Z*d*.5f,X*sign);
            var basePoint=p+sign*X*(w*.5f-.5f)-front*Z*(d*.5f+.21f);
            Tuft(basePoint,.31f,13);
            Tuft(basePoint-X*sign*.38f,.18f,10);
            Tuft(basePoint+Y*.47f+X*sign*.72f+front*Z*.75f,.68f,20);
        }
        if(style%2==0)return;
        Color[] tones={new(.19f,.39f,.58f),new(.85f,.53f,.21f),new(.92f,.86f,.73f),new(.68f,.23f,.16f)};
        for(int j=0;j<4;j++){
            var hook=p+Y*(h+1.96f)-Z*front*(d*.5f+.04f)+X*(j*.91f-1.38f);
            Color dye=tones[(j+style)%4];
            for(int i=0;i<6;i++){
                float u=i*.1f-.3f;
                var a=hook+X*u+Z*(.027f*Mathf.Cos(i*2));
                var b=hook+X*(u+.1f)+Z*(.027f*Mathf.Cos((i+1)*2));
                var hem=Y*(j%2==0?.76f:.6f);
                var c=dye*(i%2==0?.86f:1);
                plants.Quad(a,b,b-hem,a-hem,c,c*.76f,.16f);
            }
            if(j%2==0)for(int s=-1;s<=1;s+=2){
                var a=hook+X*s*.3f;
                plants.Quad(a,a+X*s*.15f-Y*.08f,a+X*s*.1f-Y*.29f,a-Y*.22f,dye,dye*.84f,.045f);
            }
        }
    }
    void Shade(Vector3 p,Vector3 half,Vector3 outward){
        p.y=-.012f;
        var dark=new Color(.12f,.07f,.045f,.47f);
        ground.Quad(p-half,p+half,p+half+outward*.64f,p-half+outward*.64f,dark,new Color(.12f,.07f,.045f,0));
    }
    public void Roof(Vector3 p,float w,float d){
        bool zinc=Rand()<.35f;
        float pitch=zinc?.52f:1.26f;
        Color tile=(zinc?new Color(.54f,.56f,.56f):new Color(.71f,.345f,.19f))*(.72f+.36f*Rand());
        var ridge=p+Y*pitch;
        for(int s=-1;s<=1;s+=2){
            var edge=p+Z*s*(d*.5f+.22f);
            var side=X*s*(w*.5f+.22f);
            roofs.Quad(p+side,edge+side,ridge+side,ridge+side,tile*.52f,tile*.86f);
            int rows=zinc?1:8;
            for(int j=0;j<rows;j++){
                var a=Vector3.Lerp(edge,ridge,j/(float)rows);
                var b=Vector3.Lerp(edge,ridge,(j+1f)/rows);
                var shade=tile*(s>0?.74f:1);
                roofs.Quad(a-side,a+side,b+side,b-side,shade,shade*(zinc?.84f:.7f));
            }
            if(zinc)for(int j=-9;j<=9;j++){
                var shift=side*(j*.1f)+Y*.025f;
                roofs.Quad(edge+shift,edge+shift+X*.06f,ridge+shift+X*.06f,ridge+shift,tile*.66f,tile*.73f);
            }
        }
    }
    void Cracks(Vector3 p,float direction,int steps,float width){
        var dark=new Color(.13f,.11f,.09f,.46f);
        for(int i=0;i<steps;i++){
            direction+=Rand()*1.6f-.8f;
            var dir=new Vector3(Mathf.Cos(direction),0,Mathf.Sin(direction));
            var next=p+dir*(.05f+Rand()*.22f);
            var edge=Vector3.Cross(dir,Y)*width;
            ground.Quad(p-edge,p+edge,next+edge,next-edge,dark,dark);
            if(i==5&&steps>7)Cracks(next,direction+1,5,width*.6f);
            p=next;width*=.92f;
        }
    }
    void Palm(Vector3 foot,float height){
        Vector3 top=foot+Y*height+X*(Rand()-.5f)*2;
        Color bark=new(.31f,.22f,.15f);
        for(int i=0;i<5;i++){
            Vector3 Rim(int j)=>new Vector3(Mathf.Sin(j*1.256637f),0,Mathf.Cos(j*1.256637f))*.25f;
            plants.Quad(foot+Rim(i),foot+Rim(i+1),top+Rim(i+1)*.65f,top+Rim(i)*.65f,bark*.56f,bark);
        }
        for(int i=0;i<15;i++){
            float angle=i*2.4f,lift=Rand()*3.4f;
            Vector3 axis=new(Mathf.Cos(angle),0,Mathf.Sin(angle));
            Vector3 side=Vector3.Cross(axis,Y);
            Vector3 Spine(float t)=>top+axis*t*(4-lift*.44f)+Y*(t*(lift+2)-3.6f*t*t);
            var leaf=Color.Lerp(new Color(.085f,.19f,.085f),new Color(.43f,.52f,.18f),lift*.29f);
            for(int j=0;j<12;j++){
                float t=j/12f;
                var a=Spine(t);var b=Spine(t+1/12f);
                for(int s=-1;s<=1;s+=2){
                    var edge=(side*s*.48f-Y*.45f+axis*.32f)*Mathf.Sin((t+.04f)*Mathf.PI);
                    plants.Quad(a,b,b+edge*.88f,a+edge,leaf*.83f,leaf,.17f*t);
                }
            }
        }
    }
    // Short, non-musical bird calls with a quiet interval at the loop boundary.
    void Calls(){
        const int rate=22050;
        var clip=AudioClip.Create("Cantos na encosta",rate*9,1,rate,false);
        var samples=new float[clip.samples];
        for(int i=0;i<5;i++){
            int start=(int)(rate*(i<3?.4f+i*.21f:5.5f+(i-3)*.28f));
            float phase=0;
            for(int j=0;j<rate/7;j++){
                float t=j*7f/rate;
                phase+=6.283185f*(2450+820*Mathf.Sin(t*4+i*.58f)-490*t)/rate;
                samples[start+j]=Mathf.Sin(phase)*Mathf.Sin(Mathf.PI*t)*.24f;
            }
        }
        clip.SetData(samples,0);assets.Add(clip);
        for(int i=0;i<4;i++){
            var go=new GameObject("Aves");go.transform.SetParent(transform,false);
            go.transform.localPosition=new Vector3(i<2?-33:33,8,i%2==0?-44:44);
            var source=go.AddComponent<AudioSource>();source.clip=clip;source.loop=true;
            source.spatialBlend=1;source.rolloffMode=AudioRolloffMode.Linear;
            source.minDistance=2;source.maxDistance=30;source.volume=.18f;source.priority=230;
            source.time=i*2;source.Play();
        }
    }
    void StreetWear(int sign){
        // Broken tyre tracks approach the pitch but stop before the touch line.
        for(int lane=-1;lane<=1;lane+=2){
            for(int i=0;i<180;i++){
                float t=i*.13f;
                Vector3 Center(float distance)=>new Vector3(.95f*lane+.74f*Mathf.Sin(distance*.24f),-.009f,sign*(30+distance));
                float opacity=.18f*Mathf.PerlinNoise(i*.11f,7f+lane)*Mathf.Clamp01(t*.55f)*Mathf.Clamp01((23-t)*.48f);
                var dust=new Color(.17f,.105f,.055f,opacity);
                var a=Center(t);var b=Center(t+.125f);
                ground.Quad(a-X*.115f,a+X*.115f,b+X*.115f,b-X*.115f,dust,dust);
            }
            // Worn center lines on the main avenues, interrupted at junctions.
            for(int i=1;i<24;i++){
                float z=i*3.1f;
                if(Mathf.Abs(z-24)<6||Mathf.Abs(z-39)<4)continue;
                var a=new Vector3(lane*38.5f,-.002f,z*sign);
                var b=a+Z*sign*1.45f;
                var paint=new Color(.88f,.72f,.36f,.55f);
                ground.Quad(a-X*.065f,a+X*.065f,b+X*.065f,b-X*.065f,paint,paint*.75f);
            }
        }
    }
    public void Finish(int level){
        Calls();StreetWear(-1);StreetWear(1);
        for(int s=-1;s<=1;s+=2)for(int i=-4;i<=4;i++){
            Palm(new Vector3(i*17+Rand()*6,0,s*81),9+Rand()*11);
            Palm(new Vector3(s*83,0,i*17+Rand()*6),10+Rand()*10);
        }
        for(int s=-1;s<=1;s+=2){
            for(int i=0;i<64;i++){
                var p=new Vector3(s*(i%2==0?34.8f:38+Rand()*3),-.011f,Rand()*144-72);
                Cracks(p,Rand()*6,12,.021f);
                if(i%2==0)Tuft(p,.16f,8);
            }
            for(int i=0;i<16;i++)Cracks(new Vector3(Rand()*16-8,-.011f,s*(56+Rand()*3)),Rand()*6,10,.017f);
            for(int i=0;i<6;i++){
                var p=new Vector3(s*22+Rand()*7,23+Rand()*4,s*31+Rand()*6);
                for(int wing=-1;wing<=1;wing+=2){
                    var tip=p+X*wing*.52f;
                    birds.Quad(p,p+Z*.24f,tip+Z*.14f,tip+Z*.14f,Color.black,Color.black,.26f,s+1);
                }
            }
        }
        wind=new Material(Resources.Load<Shader>("Bairro")??Shader.Find("Sprites/Default"));
        var fade=new Material(Shader.Find("Sprites/Default"));
        assets.Add(wind);assets.Add(fade);
        Renderer Set(Batch b,string label,Material mat){
            var o=new GameObject(label);o.transform.SetParent(transform,false);
            var mesh=b.Bake(label);assets.Add(mesh);
            o.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;
            return r;
        }
        Set(ground,"Contato e fissuras",fade);Set(roofs,"Telhados",wind);
        Set(plants,"Varais e folhagem",wind);flock=Set(birds,"Andorinhas",wind);Quality(level);
    }
    void OnDestroy(){foreach(var asset in assets)Destroy(asset);}
}
}
