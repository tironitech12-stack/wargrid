using UnityEngine;

namespace Wargrid {
public partial class Match {
    const float Radius=.155f;
    GameObject ball;
    Vector3 ballVelocity,ballTarget;
    float returnAt,kickAt;
    static Material leather;

    static Material FootballLeather(){
        if(leather)return leather;
        // Twelve panels centred on the vertices of an icosahedron.
        const int n=256;
        var tex=new Texture2D(n,n/2,TextureFormat.RGBA32,true);
        var pixels=new Color32[n*n/2];
        for(int j=0;j<n/2;j++)for(int i=0;i<n;i++){
            float a=i*2*Mathf.PI/n,b=(j*2f/n-.5f)*Mathf.PI;
            var p=new Vector3(Mathf.Cos(b)*Mathf.Sin(a),Mathf.Sin(b),Mathf.Cos(b)*Mathf.Cos(a));
            float x=Mathf.Abs(p.x),y=Mathf.Abs(p.y),z=Mathf.Abs(p.z);
            float d=Mathf.Max(x+1.618f*y,Mathf.Max(y+1.618f*z,z+1.618f*x));
            pixels[j*n+i]=d>1.78f?new Color32(25,38,49,255):d>1.76f?new Color32(235,132,25,255):new Color32(255,250,231,255);
        }
        tex.SetPixels32(pixels);tex.Apply(true,true);
        return leather=new Material(Shader.Find("Standard")){mainTexture=tex};
    }
    void CreateBall(){
        ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name="Bola";ball.transform.SetParent(round,false);
        ball.GetComponent<Collider>().enabled=false;
        ball.GetComponent<Renderer>().sharedMaterial=FootballLeather();
        ball.transform.localScale=Vector3.one*(2*Radius);
        ball.transform.position=ballTarget=Vector3.up*(Radius+.05f);
        ballVelocity=Vector3.zero;kickAt=returnAt=0;
    }
    void RollBall(Vector3 pos){
        var delta=Flat(pos-ball.transform.position);
        if(delta.sqrMagnitude>.000001f)ball.transform.Rotate(Vector3.Cross(Vector3.up,delta.normalized),delta.magnitude*Mathf.Rad2Deg/Radius,Space.World);
        ball.transform.position=pos;
    }
    void PopBall(Vector3 point){
        ball.SetActive(false);ballVelocity=Vector3.zero;returnAt=clock+4;
        Shards(point,true);Sound(point,1.5f);
    }
    void UpdateBall(float dt){
        if(!ball.activeSelf){
            if(clock<returnAt)return;
            ball.transform.position=Vector3.up*(Radius+.05f);ball.SetActive(true);
        }
        var pos=ball.transform.position;
        if(clock>=kickAt)foreach(var p in actors){
            if(!p.Alive)continue;
            var diff=pos-p.Pos;
            if(diff.y<-.1f||diff.y>1.25f||diff.sqrMagnitude>2.25f)continue;
            bool kick=p==hero&&!worker?interact:IsRemote(p)&&inputs[p.id].remoteUse;
            var forward=Quaternion.Euler(0,p==hero&&!worker?yaw:p.angle,0)*Vector3.forward;
            if(mode==Format.Football&&(IsRemote(p)?substitutes.Contains(p.id):p!=hero)){
                kick=true;
                forward=Flat(Vector3.forward*(Side(p.team)==0?27:-27)-pos).normalized;
            }
            if(Physics.Linecast(p.Pos+Vector3.up*.55f,pos,Morro.Mask))continue;
            if(kick&&Vector3.Dot(forward,Flat(diff).normalized)>-.15f){
                ballVelocity=forward*16+Vector3.up*4.1f;kickAt=clock+.4f;Sound(pos,.65f);break;
            }
            if(Flat(diff).sqrMagnitude<.32f){
                var away=Flat(diff).normalized;
                if(away==Vector3.zero)away=forward;
                ballVelocity=away*Mathf.Max(3.8f,ballVelocity.magnitude*.65f)+Vector3.up*.95f;
                kickAt=clock+.15f;break;
            }
        }
        // Sweep the full path even when a WebGL frame stalls.
        while(dt>0){
            float h=Mathf.Min(dt,.012f);dt-=h;
            ballVelocity.y-=12*h;
            var step=ballVelocity*h;
            if(Physics.SphereCast(pos,Radius,step.normalized,out var hit,step.magnitude,Morro.Mask,QueryTriggerInteraction.Ignore)){
                pos+=step.normalized*hit.distance+hit.normal*.002f;
                ballVelocity=Vector3.Reflect(ballVelocity,hit.normal)*.57f;
            }else pos+=step;
            if(pos.y<Radius+.045f){
                pos.y=Radius+.045f;
                float bounce=ballVelocity.y<-.65f?-ballVelocity.y*.54f:0;
                ballVelocity=Vector3.MoveTowards(Flat(ballVelocity),Vector3.zero,h*3.8f)+Vector3.up*bounce;
            }
        }
        if(mode==Format.Football&&Mathf.Abs(pos.z)>27.14f&&Mathf.Abs(pos.x)<3&&pos.y<2.5f){
            int scorer=pos.z>0?0:1;
            ScoreObjective(scorer);Toast(scorer==0?"GOL DO AZUL":"GOL DO RUBRO");
            ballVelocity=Vector3.zero;pos=Vector3.up*(Radius+.05f);kickAt=clock+1;
        }
        if(Mathf.Abs(pos.x)>20||Mathf.Abs(pos.z)>29){
            ballVelocity=Vector3.zero;pos=Vector3.up*(Radius+.05f);
        }
        RollBall(pos);
    }
}
}
