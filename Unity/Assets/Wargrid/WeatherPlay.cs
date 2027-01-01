using UnityEngine;
namespace Wargrid {
public partial class Match {
    readonly Transform[] breakables=new Transform[16];
    readonly Bounds[] fragileBounds=new Bounds[16];
    readonly Light[] streetLights=new Light[8];
    ushort brokenBits;
    ParticleSystem shower;
    int weather,trainingWeather;
    float nextRain,lightCheck;
    Color normalSky,normalGround,normalHorizon;
    void ResetSky(){
        cam.clearFlags=CameraClearFlags.Skybox;cam.backgroundColor=new Color(.44f,.74f,.93f);
        RenderSettings.ambientSkyColor=normalSky;
        RenderSettings.ambientGroundColor=normalGround;
        RenderSettings.ambientEquatorColor=normalHorizon;
        if(map!=null)map.ground.Wet(false);
        if(RenderSettings.sun){RenderSettings.sun.intensity=1.1f;RenderSettings.sun.color=new Color(1,.785f,.57f);}
        RenderSettings.fogColor=new Color(.92f,.76f,.64f);
        RenderSettings.fogStartDistance=39;RenderSettings.fogEndDistance=173;
    }
    void SetScene(){
        brokenBits=0;shower=null;lightCheck=0;nextRain=0;
        weather=!LanActive&&!WebActive&&trainingWeather>0?trainingWeather-1:(rules.number-1)%3;
        for(int i=0;i<16;i++){
            int sx=(i&1)==0?-1:1,sz=(i&2)==0?-1:1;
            bool glass=i>=8;
            float x=sx*(glass?((i&4)==0?8:37):((i&4)==0?17.2f:20.65f));
            float z=sz*(glass?32:((i&4)==0?19:12));
            Vector3 center=new(x,glass?1.54f:.34f,z);
            if(inSP){
                center=new Vector3(sx*(8+4*(i/4)),14,sz*(18+6*(i/4)));
                if(Physics.Raycast(center,Vector3.down,out var hit,32,Morro.Mask))center=hit.point+Vector3.up*(glass?.18f:.34f);
            }
            var item=new GameObject(glass?"Garrafa":"Caixote").transform;
            item.SetParent(round,false);item.position=center;
            breakables[i]=item;
            fragileBounds[i]=new Bounds(center,glass?new Vector3(.16f,.38f,.16f):new Vector3(.78f,.68f,.74f));
            if(worker)continue;
            if(glass){
                string c=i%3==0?"AA703D":"38685C";
                map.Part(item,new(0,-.053f,0),new(.132f,.126f,.132f),c,PrimitiveType.Cylinder);
                map.Part(item,new(0,.118f,0),new(.056f,.057f,.056f),c,PrimitiveType.Cylinder);
                map.Part(item,new(0,-.06f,0),new(.14f,.046f,.14f),"E7CE93",PrimitiveType.Cylinder);
            }else{
                for(int j=0;j<4;j++)map.Part(item,new(0,-.25f+j*.16f,0),new(.72f,.144f,.69f),j%2==0?"996843":"B58857");
                for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2)
                    map.Part(item,new(.337f*a,0,.329f*b),new(.09f,.675f,.09f),"714B34");
            }
        }
        if(worker)return;
        ResetSky();DistrictLight();NeighbourhoodSound();
        if(weather==3||weather==4){
            bool early=weather==3;
            RenderSettings.sun.transform.rotation=Quaternion.Euler(early?19:34,early?-57:45,0);
            RenderSettings.sun.color=early?new Color(1,.89f,.71f):new Color(1,.67f,.42f);
            RenderSettings.fogColor=early?new Color(.71f,.78f,.84f):new Color(.86f,.66f,.54f);
            RenderSettings.fogEndDistance=early?151:178;
        }
        if(weather==1){
            map.ground.Wet(true);
            RenderSettings.fogColor=new Color(.49f,.56f,.63f);
            RenderSettings.sun.intensity=.59f;
            RenderSettings.fogEndDistance=119;
            shower=CreateImpactParticles();shower.name="Chuva";
            var render=shower.GetComponent<ParticleSystemRenderer>();
            render.renderMode=ParticleSystemRenderMode.Stretch;render.velocityScale=.029f;render.lengthScale=1.8f;
            var main=shower.main;main.gravityModifier=0;main.maxParticles=480;
        }
        if(weather!=2)return;
        var sun=RenderSettings.sun;
        sun.intensity=.26f;sun.color=new Color(.54f,.66f,1f);sun.colorTemperature=8800;
        RenderSettings.ambientSkyColor=new(.19f,.24f,.41f);
        RenderSettings.ambientEquatorColor=new(.12f,.17f,.26f);
        RenderSettings.ambientGroundColor=new(.12f,.105f,.16f);
        RenderSettings.fogColor=new(.039f,.068f,.145f);
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=RenderSettings.fogColor;
        RenderSettings.fogStartDistance=24;RenderSettings.fogEndDistance=108;
        for(int i=0;i<8;i++){
            int sx=(i&1)==0?-1:1,sz=(i&2)==0?-1:1;
            var pos=new Vector3(sx*(i<4?18.55f:12),i<4?4.6f:2.7f,sz*(i<4?11:49));
            if(inSP&&Physics.Raycast(pos+Vector3.up*12,Vector3.down,out var floor,32,Morro.Mask))pos.y=floor.point.y+4;
            var lamp=map.Part(round,pos,new(.35f,.18f,.36f),"FFDC93");
            if(inSP)map.Part(round,pos-Vector3.up*2,new(.065f,4,.065f),"41494C");
            else if(i<4)map.Part(round,pos+Vector3.right*sx*.24f,new(.55f,.065f,.07f),"41494C");
            var light=streetLights[i]=lamp.gameObject.AddComponent<Light>();
            light.type=LightType.Point;light.color=i<4?new Color(.7f,.85f,1):new Color(1,.65f,.32f);
            light.range=i<4?17:8;light.intensity=i<4?3.5f:2.8f;light.shadows=LightShadows.None;
        }
    }
    void WeatherFrame(){
        if(!playing||worker||!cam)return;
        var eye=cam.transform.position;
        if(weather==2&&Time.unscaledTime>=lightCheck){
            lightCheck=Time.unscaledTime+.32f;
            foreach(var light in streetLights)if(light)light.enabled=(eye-light.transform.position).sqrMagnitude<(scenery==0?625:2704);
        }
        if(!shower||Time.unscaledTime<nextRain)return;
        nextRain=Time.unscaledTime+.045f;
        if(Physics.Raycast(eye,Vector3.up,10,Morro.Mask))return;
        for(int i=0;i<10+scenery*6;i++){
            float t=Time.frameCount*2.72f+i*7.56f;
            var p=eye+new Vector3(Mathf.Cos(t)*((i%8)+2),6+Mathf.Sin(t*3),Mathf.Sin(t)*((i%8)+2));
            shower.Emit(new ParticleSystem.EmitParams{position=p,velocity=new Vector3(1,-16,-.8f),
                startLifetime=.57f,startSize=.014f,startColor=new Color(.71f,.85f,1,.52f)},1);
        }
    }
    void Smash(int i){
        if((brokenBits&(1<<i))!=0)return;
        brokenBits|=(ushort)(1<<i);
        if(breakables[i])breakables[i].gameObject.SetActive(false);
        if(!worker){var pos=fragileBounds[i].center;Shards(pos,i<8);PlayReport(pos,i<8?stoneHit:steelHit,.26f,i<8?.78f:1.65f);}
    }
    bool BreakOnPath(Vector3 start,Vector3 end){
        var ray=new Ray(start,end-start);
        int nearest=-1;float limit=Vector3.Distance(start,end);
        for(int i=0;i<16;i++){
            if((brokenBits&(1<<i))!=0)continue;
            if(fragileBounds[i].IntersectRay(ray,out float distance)&&distance<limit){limit=distance;nearest=i;}
        }
        if(nearest<0)return false;
        Smash(nearest);return nearest<8;
    }
}
}
