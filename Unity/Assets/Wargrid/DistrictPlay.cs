using UnityEngine;

namespace Wargrid {
public partial class Match {
    internal Operator LocalActor=>hero;
    internal bool Friendly(Operator actor)=>hero&&hero.team==actor.team;
    readonly byte[] looks=new byte[64];
    static Color Dye(int code)=>code switch{
        1=>new Color(.79f,.89f,.68f),2=>new Color(.65f,.88f,1.12f),
        3=>new Color(1.13f,.74f,.52f),4=>new Color(1.16f,.94f,.35f),
        5=>new Color(.53f,1.12f,.93f),6=>new Color(.94f,.63f,1.16f),_=>Color.white
    };
    internal Color UniformLook(Operator p,Color fallback)=>WebActive?Dye(looks[p.id]>>4):fallback;
    internal void WeaponLook(Operator actor,GameObject model){
        if(!model||worker)return;
        if(!WebActive&&actor!=mannequin&&(LanActive||actor.id!=0))return;
        int code=WebActive?looks[actor.id]&15:weaponFinish;
        if(code==0&&actor!=mannequin)return;
        var block=new MaterialPropertyBlock();
        foreach(var renderer in model.GetComponentsInChildren<Renderer>(true)){
            var materials=renderer.sharedMaterials;
            for(int i=0;i<materials.Length;i++){
                var mat=materials[i];
                if(!mat)continue;
                string prop=mat.HasProperty("_BaseColor")?"_BaseColor":"_Color";
                if(!mat.HasProperty(prop))continue;
                renderer.GetPropertyBlock(block,i);
                block.SetColor(prop,mat.GetColor(prop)*Dye(code));
                renderer.SetPropertyBlock(block,i);
            }
        }
    }
    void DistrictLight(){
        if(worker||!RenderSettings.sun)return;
        int period=(rules.number-1)/3%3;
        var sun=RenderSettings.sun;
        sun.transform.rotation=Quaternion.Euler(period==0?22:period==1?54:32,-48+period*24,0);
        sun.intensity=period==0?1.1f:period==1?1.24f:.83f;
        sun.colorTemperature=period==0?4150:period==1?5700:6800;
        if(!sun.useColorTemperature)sun.color=period==0?new Color(1,.785f,.57f):period==1?new Color(1,.96f,.87f):new Color(.81f,.88f,1);
        RenderSettings.fogColor=period==0?new Color(.92f,.76f,.64f):period==1?new Color(.77f,.86f,.94f):new Color(.66f,.72f,.79f);
        RenderSettings.fogStartDistance=period==2?28:35;
        RenderSettings.fogEndDistance=period==2?136:158;
    }
    AudioClip metalClick,dryClick;
    internal void SurfaceStep(Vector3 pos,int material,float gain){
        if(worker)return;
        if(!dryClick)dryClick=WeaponAudio.Impact(false);
        if(material==3&&inSP){
            if(!metalClick)metalClick=WeaponAudio.Impact(true);
            PlayReport(pos,metalClick,gain*.21f,1.32f);
        }else PlayReport(pos,dryClick,gain*(material==3?.22f:.11f),material==3?1.56f:material==4?.88f:.62f);
    }
    internal void Mechanism(Operator p,bool close){
        if(worker||(p.Pos-cam.transform.position).sqrMagnitude>144)return;
        if(!metalClick)metalClick=WeaponAudio.Impact(true);
        if(!dryClick)dryClick=WeaponAudio.Impact(false);
        PlayReport(p.Eye,close?metalClick:dryClick,close?.12f:.17f,(close?1.3f:.81f)*(p.slot==1?1.19f:1));
    }
    float lastDebris;
    internal void Eject(Operator p,bool magazine){
        if(worker||!round||!cam||(p.Pos-cam.transform.position).sqrMagnitude>81)return;
        if(!magazine&&Time.unscaledTime-lastDebris<.044f)return;
        if(!magazine)lastDebris=Time.unscaledTime;
        var axes=p.transform;
        var origin=p.Eye+axes.forward*.43f+axes.right*.19f-Vector3.up*(magazine?.32f:.19f);
        var bit=map.Part(round,origin,magazine?new Vector3(.032f,.14f,.062f):new Vector3(.013f,.018f,.013f),
            magazine?"363A3D":"D9AB51",magazine?PrimitiveType.Cube:PrimitiveType.Cylinder);
        bit.gameObject.AddComponent<SpentPart>().Launch(axes,magazine);
    }
}
internal sealed class SpentPart:MonoBehaviour {
    Vector3 velocity;
    float age;
    bool settled;
    internal void Launch(Transform axes,bool mag){
        velocity=axes.right*(mag?.28f:1.65f)+Vector3.up*(mag?-.6f:1.4f)-axes.forward*.24f;
    }
    void Update(){
        float dt=Time.deltaTime;
        age+=dt;
        if(age>1.65f){Destroy(gameObject);return;}
        if(settled)return;
        velocity+=Physics.gravity*dt;
        var next=transform.position+velocity*dt;
        if(Physics.Linecast(transform.position,next,out var hit,Morro.Mask)){
            transform.position=hit.point+hit.normal*.018f;
            transform.rotation=Quaternion.FromToRotation(Vector3.right,hit.normal);
            settled=true;
        }else{transform.position=next;transform.Rotate(380*dt,90*dt,210*dt);}
    }
}
public sealed partial class Morro {
    void ChapelSquare(){
        void Piece(float x,float y,float z,float w,float h,float d,string color,bool solid=false)=>
            Block(new Vector3(67+x,y,11+z),new Vector3(w,h,d),color,solid);
        string lime=MasonryFinish.PlasterPrefix+"F6E6C7",trim=JoineryPrefix+"528090",wood=CoverWoodPrefix+"845035";
        string tile=CoverWoodPrefix+"B45B37";
        Piece(0,.014f,3.4f,6.62f,.024f,6.68f,"C1B3A0");
        for(int i=-4;i<=4;i++){
            Piece(i*.7f,.029f,3.4f,.012f,.004f,6.65f,"92857B");
            Piece(0,.029f,3.4f+i*.7f,6.62f,.004f,.012f,"92857B");
        }
        for(int i=-4;i<=4;i++)for(int j=-4;j<=-1;j++)
            Piece(i*1.4f,.014f,j*1.4f,1.39f,.02f,1.39f,(i+j)%2==0?"BFAD96":"CFBFA7");
        foreach(int side in new[]{-1,1}){
            Piece(side*3.45f,2.2f,3.4f,.3f,4.4f,6.5f,lime,true);
            foreach(float z in new[]{.15f,6.65f}){
                Piece(side*2.25f,2.2f,z,2.5f,4.4f,.3f,lime,true);
                Piece(side*1.1f,1.46f,z,.2f,2.92f,.42f,trim,true);
                Piece(side*2.26f,2.1f,z-.17f,.62f,1.38f,.05f,"516477");
            }
            for(int i=0;i<3;i++){
                Piece(side*2.23f,.32f,1.9f+i*1.46f,1.52f,.64f,.44f,wood,true);
                Piece(side*2.23f,.78f,2.1f+i*1.46f,1.52f,.34f,.07f,wood);
            }
            // Telhas, pilastras e caixilhos não alteram a largura das passagens.
            for(int j=0;j<22;j++){
                Block(new Vector3(67+side*1.89f,5.12f,10.74f+j*.348f),new Vector3(4.05f,.14f,.359f),
                    j%3==0?CoverWoodPrefix+"BF7145":tile,false,-side*16);
                Block(new Vector3(67+side*1.89f,5.2f,10.74f+j*.348f),new Vector3(4.05f,.062f,.074f),
                    "E08B55",false,-side*16);
            }
            Piece(side*2.29f,.31f,-.04f,2.56f,.59f,.18f,trim);
            Piece(side*3.4f,2.24f,-.07f,.29f,4.38f,.28f,trim);
            Piece(side*3.4f,4.04f,-.12f,.47f,.22f,.35f,"EFCF88");
            float wx=side*2.26f;
            Piece(wx,2.11f,-.062f,.85f,1.64f,.08f,trim);
            for(int m=-1;m<=1;m+=2)for(int n=-2;n<=2;n++)
                Piece(wx+m*.17f,2.11f+n*.279f,-.115f,.29f,.248f,.035f,
                    n==0?"D99C50":n%2==0?"577A91":"80B1B8");
            Piece(wx,1.26f,-.13f,1.01f,.11f,.34f,"D9B777");
            Piece(wx,2.97f,-.12f,.98f,.102f,.25f,"EFCF88");
            Piece(side*1.12f,2.93f,-.112f,.38f,.16f,.31f,"EFCF88");
            Piece(side*1.13f,1.44f,-.108f,.08f,2.86f,.07f,"EFCF88");
            Piece(side*4.7f,.38f,-3,2.14f,.14f,.59f,wood,true);
            for(int m=-1;m<=1;m+=2){
                Piece(side*4.7f+m*.81f,.21f,-3,.14f,.42f,.53f,"404546",true);
                Piece(side*4.7f+m*.81f,.66f,-2.78f,.07f,.58f,.07f,"404546");
            }
            for(int m=0;m<3;m++)Piece(side*4.7f,.56f+m*.15f,-2.83f,2.15f,.115f,.08f,wood);
            Piece(side*3.23f,.29f,-.87f,.68f,.58f,.68f,"B56946",true);
            Piece(side*3.23f,.59f,-.87f,.78f,.12f,.78f,"DB915B");
            for(int m=-3;m<=3;m++){
                Piece(side*3.23f+m*.076f,.86f,-.9f+.14f*Mathf.Sin(m*3.7f),.14f,.52f,.166f,m%2==0?"59714B":"899347");
                Piece(side*3.23f+m*.076f,1.13f,-.9f+.14f*Mathf.Sin(m*3.7f),.11f,.11f,.09f,m%2==0?"DC6058":"FFCB66");
            }
        }
        foreach(float z in new[]{.15f,6.65f})Piece(0,3.66f,z,2.1f,1.48f,.32f,lime,true);
        Piece(0,4.55f,3.4f,7.7f,.34f,7.4f,tile,true);
        Piece(0,4.27f,0,7.54f,.18f,.48f,trim);
        Piece(0,4.13f,-.065f,7.36f,.075f,.41f,"EFCF88");
        for(int i=0;i<12;i++)Piece(0,4.72f+i*.078f,.14f,6.8f-i*.51f,.085f,.24f,lime);
        Piece(0,3.04f,-.104f,2.42f,.19f,.33f,trim);
        for(int i=0;i<16;i++){
            float a=i*Mathf.PI/8;
            Block(new Vector3(67+.39f*Mathf.Cos(a),3.65f+.39f*Mathf.Sin(a),10.81f),new Vector3(.095f,.165f,.12f),trim,false,i*22.5f);
            Block(new Vector3(67,3.65f,10.88f),new Vector3(.71f,.13f,.047f),i%2==0?"62909D":"E8AF4E",false,i*22.5f);
        }
        Piece(0,5.98f,.7f,2.18f,2.58f,2,lime,true);
        Piece(0,6.03f,-.32f,1.16f,1.54f,.07f,"453C39");
        Piece(0,5.92f,-.41f,.56f,.62f,.16f,"D3A458");
        Piece(0,5.61f,-.42f,.83f,.12f,.18f,"EBC177");
        Piece(0,5.5f,-.4f,.13f,.18f,.13f,"865A31");
        Piece(0,6.38f,-.36f,.08f,.4f,.12f,wood);
        for(int i=0;i<6;i++)Piece(0,7.48f+i*.082f,.7f,2.47f-.34f*i,.09f,2.33f-.32f*i,tile);
        foreach(int side in new[]{-1,1})Piece(side*.92f,6.36f,-.31f,.14f,1.69f,.15f,trim);
        Piece(0,7.31f,.7f,2.56f,.26f,2.32f,trim);
        Piece(0,8.2f,.7f,.16f,1.64f,.16f,wood);
        Piece(0,8.45f,.7f,1.06f,.16f,.16f,wood);
    }
}
}
