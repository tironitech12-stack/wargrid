using UnityEngine;
namespace Wargrid {
public partial class Match {
    Texture2D radar;
    int requestedSlot=-1,previousSlot=1;
    float killUntil,lookSensitivity,aimSensitivity;
    bool SwitchSlot(Operator actor,int request){
        int slot=request<0?(actor.slot+1)%actor.guns.Length:request;
        if(slot==0&&!actor.primary)slot=actor.slot==1?2:1;
        if(slot>=actor.guns.Length||slot==actor.slot)return false;
        if(actor==hero)previousSlot=actor.slot;
        actor.Gun.finish=0;actor.slot=slot;return true;
    }
    float RadarZ=>inSP?.8f:1f;
    void BuildRadar(){
        const int size=364;
        var pixels=new Color32[size*size];
        void RectAt(float x,float z,float w,float h,Color color){
            int l=Mathf.Clamp(Mathf.RoundToInt(182+2*x-w),0,size);
            int r=Mathf.Clamp(Mathf.RoundToInt(182+2*x+w),0,size);
            int b=Mathf.Clamp(Mathf.RoundToInt(182+(2*z-h)*RadarZ),0,size);
            int t=Mathf.Clamp(Mathf.RoundToInt(182+(2*z+h)*RadarZ),0,size);
            for(int j=b;j<t;j++)for(int i=l;i<r;i++)pixels[j*size+i]=color;
        }
        RectAt(0,0,182,182/RadarZ,ink);
        RectAt(0,0,164,inSP?216:160,new Color(.105f,.15f,.18f,.95f));
        var street=new Color(.19f,.26f,.29f);
        for(int s=-1;s<=1;s+=2){
            if(inSP){
                RectAt(0,s*46,164,24,street);
                var walls=new Color(.35f,.39f,.41f);
                foreach(int x in new[]{10,29,49,69})
                    for(int k=-1;k<=1;k+=2)RectAt(k*x,s*46,10,24,walls);
                foreach(int k in new[]{-1,1}){
                    foreach(int x in new[]{10,29,49})RectAt(k*x,s*46,10,3,street);
                    RectAt(k*39,s*19,7,2,amber);
                    RectAt(k*77,s*46,3,24,amber);
                }
                RectAt(s*11,s*84,16,1,walls);
                RectAt(-s*11,s*84,16,1,walls);
                RectAt(0,s*80,8,1,walls);
                RectAt(-58+s*5,0,4,6,amber);
                RectAt(0,s*76,10,2,amber);
                foreach(int k in new[]{-1,1})foreach(int x in new[]{11,28,48,69}){
                    float z=s*(x==11?70:13);
                    RectAt(k*(x+7),z,2,14,amber);
                }
                continue;
            }
            RectAt(s*38.5f,0,7,156,street);
            RectAt(0,s*39,80,5,street);
            RectAt(s*57.6f,0,4,153,street);
        }
        for(int n=0;n<map.footprints.Count;n++){
            var house=map.footprints[n];
            var inverse=Quaternion.Inverse(map.lotAngles[n]);
            int cx=182+Mathf.RoundToInt(2*house.center.x),cz=182+Mathf.RoundToInt(2*RadarZ*house.center.y);
            for(int j=-21;j<=21;j++)for(int i=-21;i<=21;i++){
                var v=inverse*new Vector3(i,0,j/RadarZ);
                if(Mathf.Abs(v.x)<=house.width&&Mathf.Abs(v.z)<=house.height)
                    pixels[(cz+j)*size+cx+i]=new Color(.32f,.37f,.39f);
            }
        }
        var line=new Color(.47f,.64f,.56f);
        RectAt(0,0,38,56,line);RectAt(0,0,36,54,new Color(.14f,.34f,.27f));
        RectAt(0,0,36,1,line);
        RectAt(0,0,1,54,line);
        for(int side=-1;side<=1;side+=2){
            RectAt(0,side*27,6,2,Color.white);
            if(inSP)continue;
            RectAt(side*79,0,4,27,amber);
            Vector3 a=Morro.RoofExit(-1,side),b=Morro.RoofExit(1,side);
            for(int j=0;j<=24;j++){
                var point=Vector3.Lerp(a,b,j/24f);
                RectAt(point.x,point.z,2,2,amber);
            }
        }
        radar=new Texture2D(size,size,TextureFormat.RGBA32,false){name=inSP?"Paraisópolis":"Planta do Alto da Bola",wrapMode=TextureWrapMode.Clamp};
        radar.SetPixels32(pixels);radar.Apply(false,true);
    }
    void PlayerArrow(){
        var pos=new Vector2(115+hero.Pos.x,115-hero.Pos.z*RadarZ);
        var matrix=GUI.matrix;
        GUIUtility.RotateAroundPivot(yaw,pos);
        Panel(new(pos.x-5,pos.y-5,10,10),ink);
        for(int j=0;j<5;j++)Panel(new(pos.x-1-j,pos.y-8+2*j,2+j*2,2),Color.white);
        Panel(new(pos.x-2,pos.y+2,4,3),Color.white);
        GUI.matrix=matrix;
    }
    void DrawThreat(float mid){
        Vector3 dir=damageOrigin-hero.Pos;
        float bearing=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg-yaw;
        var matrix=GUI.matrix;
        for(int j=-3;j<=3;j++){
            GUIUtility.RotateAroundPivot(bearing+j*7,new(mid,H*.5f));
            Panel(new(mid-6,H*.5f-102,12,7-Mathf.Abs(j)),new Color(1,.19f,.08f,Mathf.Clamp01((damageUntil-clock)*3)*(1-Mathf.Abs(j)*.16f)));
            GUI.matrix=matrix;
        }
    }
    void DrawConfirmation(float mid){
        bool kill=clock<killUntil;
        if(!kill&&clock>=marker)return;
        var tint=kill?new Color(1,.29f,.14f):lastHeadshot?amber:Color.white;
        var matrix=GUI.matrix;
        float gap=kill?9:6;
        for(int i=0;i<4;i++){
            GUIUtility.RotateAroundPivot(45+90*i,new(mid,H*.5f));
            Panel(new(mid+gap,H*.5f-1.25f,kill?11:7,2.5f),tint);GUI.matrix=matrix;
        }
        if(kill)Text(new(mid-95,H*.5f+36,190,26),"ELIMINAÇÃO",16,tint);
    }
    void DrawElimination(int index,string attacker,string victim,byte source){
        float x=W-197,y=177+index*32;
        Panel(new(x-175,y-6,350,29),ink);
        Text(new(x-172,y-6,145,29),attacker,14,attacker==hero.name?cyan:Color.white);
        Text(new(x+27,y-6,145,29),victim,14,victim==hero.name?amber:Color.white);
        if(source==0){Text(new(x-26,y-6,52,29),"QUEDA",11,amber);return;}
        if(source>=8){Text(new(x-26,y-6,52,29),source==8?"FOGO":"FRAG",12,amber);return;}
        void Bar(float left,float top,float w,float h)=>Panel(new(x+left,y+top,w,h),amber);
        var group=(WeaponGroup)(source-1);
        if(group==WeaponGroup.Melee){Bar(-18,6,35,4);Bar(-6,3,2,10);Bar(14,5,6,2);return;}
        bool pistol=group==WeaponGroup.Pistols;
        Bar(-10,4,pistol?22:17,6);Bar(-8,9,5,7);
        if(pistol)return;
        Bar(-20,6,10,4);Bar(-20,9,4,4);Bar(6,5,group==WeaponGroup.Smgs?8:15,2);
        if(group==WeaponGroup.Snipers){Bar(-6,0,13,3);Bar(-2,3,5,2);}
        if(group==WeaponGroup.Shotguns)Bar(5,7,12,4);
        else Bar(1,9,group==WeaponGroup.MachineGuns?9:4,6);
    }
}
}
