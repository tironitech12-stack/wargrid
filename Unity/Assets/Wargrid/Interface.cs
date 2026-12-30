using UnityEngine;
using System.Collections.Generic;

namespace Wargrid {
public partial class Match {
    static readonly Color amber=new(1,.66f,.085f), ink=new(.043f,.072f,.096f,.94f),steel=new(.13f,.19f,.23f,.94f),cyan=new(.28f,.84f,1),green=new(.54f,.92f,.44f);
    bool interact,redDotActive;
    enum MenuPage { Landing, Modes, Training, Lobby, Arsenal, Lan }
    MenuPage menuPage=MenuPage.Landing;
    Texture2D menuBackdrop;
    const float AimFov=43f, RedDotMagnification=2f, PrecisionMagnification=4f;
    static bool HasPrecisionScope(WeaponSpec spec)=>spec?.Group==WeaponGroup.Snipers;
    static float OpticMagnification(WeaponSpec spec)=>HasPrecisionScope(spec)?PrecisionMagnification:RedDotMagnification;
    const int RedDotAction=12;
    const float MoveSpeed=5.25f, SprintSpeed=7.7f, AimMoveSpeed=3.3f, CrouchMoveSpeed=2.4f;
    const float GroundAcceleration=35f, SprintAcceleration=42f, GroundBraking=77f, PrecisionBraking=100f;
    const float AirTurnBraking=135f, PrecisionAirTurnBraking=155f;
    const float StickDeadZone=.10f, SprintForwardDot=.60f;
    Vector2 stick;
    Vector3 playerPlanarVelocity;
    Operator locomotionOwner;
    readonly Dictionary<int,int> fingers=new();
    readonly string[] actions={"TIRO","MIRA","PULO","BAIXO","ARMA","REC","USAR","LANÇAR","TIPO","SOLTAR","CORRER","II","RED DOT","CURA"};
    float scale=>Mathf.Min(Screen.safeArea.width/1280f,Screen.safeArea.height/720f);
    float W=>Screen.safeArea.width/scale;
    float H=>Screen.safeArea.height/scale;
    Rect Key(int i){
        float x=W,y=H;
        return i switch {
            0=>new(x-164,y-244,122,110),1=>new(x-130,y-347,90,80),2=>new(x-253,y-296,78,75),
            3=>new(x-248,y-195,78,76),4=>new(x-135,y-100,99,74),5=>new(x-250,y-100,96,74),
            6=>new(x-370,y-242,100,78),7=>new(x-354,y-149,88,70),8=>new(x-354,y-71,88,58),
            9=>new(35,y-374,105,65),10=>new(157,y-344,110,72),RedDotAction=>new(x-130,y-432,90,73),13=>new(35,y-452,105,65),_=>new(x-94,18,70,60)};
    }
    int MovePlayer(Vector2 axis,bool run,bool low,bool aiming,bool jump,Quaternion rotation,float dt,bool canTraverse,out bool traversing,out float animationSpeed){
        return MoveControlled(hero,ref playerPlanarVelocity,ref locomotionOwner,ref stick,yaw,axis,run,low,aiming,jump,rotation,dt,canTraverse,out traversing,out animationSpeed);
    }
    static int MoveControlled(Operator hero,ref Vector3 playerPlanarVelocity,ref Operator locomotionOwner,ref Vector2 stick,float yaw,Vector2 axis,bool run,bool low,bool aiming,bool jump,Quaternion rotation,float dt,bool canTraverse,out bool traversing,out float animationSpeed){
        float inputLength=axis.magnitude;
        Vector2 direction=inputLength>StickDeadZone?axis/inputLength:Vector2.zero;
        stick=direction*Mathf.InverseLerp(StickDeadZone,1f,inputLength);
        traversing=hero.Traversal!=TraversalKind.None;
        if(locomotionOwner!=hero||traversing){
            locomotionOwner=hero;
            playerPlanarVelocity=Vector3.zero;
        }
        if(!traversing){
            bool sprint=run&&!low&&!aiming&&direction.y>=SprintForwardDot;
            float speed=low?CrouchMoveSpeed:aiming?AimMoveSpeed:sprint?SprintSpeed:MoveSpeed;
            var worldDirection=rotation*new Vector3(direction.x,0,direction.y);
            float targetSpeed=speed*stick.magnitude;
            bool precision=low||aiming;
            float braking=precision?PrecisionBraking:GroundBraking;
            bool grounded=hero.motor.isGrounded;
            if(targetSpeed<=0f){
                playerPlanarVelocity=grounded?Vector3.zero:Vector3.MoveTowards(playerPlanarVelocity,Vector3.zero,braking*dt);
            }else{
                float alignedSpeed=Vector3.Dot(playerPlanarVelocity,worldDirection);
                var lateralVelocity=playerPlanarVelocity-worldDirection*alignedSpeed;
                alignedSpeed=Mathf.Max(0f,alignedSpeed);
                float rate=alignedSpeed>targetSpeed?braking:sprint?SprintAcceleration:GroundAcceleration;
                alignedSpeed=Mathf.MoveTowards(alignedSpeed,targetSpeed,rate*dt);
                playerPlanarVelocity=worldDirection*alignedSpeed;
                // Only keep sideways momentum while airborne; grounded turns follow the stick immediately.
                if(!grounded)playerPlanarVelocity+=Vector3.MoveTowards(lateralVelocity,Vector3.zero,(precision?PrecisionAirTurnBraking:AirTurnBraking)*dt);
            }
        }
        var origin=hero.Pos;
        int fallDamage=hero.Move(playerPlanarVelocity,low,jump,yaw,dt,canTraverse);
        traversing|=hero.Traversal!=TraversalKind.None;
        if(traversing)playerPlanarVelocity=Vector3.zero;
        var displacement=hero.Pos-origin;
        displacement.y=0f;
        animationSpeed=!traversing&&dt>0f?Mathf.Clamp01(displacement.magnitude/(dt*SprintSpeed)):0f;
        return fallDamage;
    }

    Magazine heldAutomaticWeapon;
    void Controls(float dt){
        var axis=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
        bool fire=Input.GetMouseButton(0)&&!Application.isMobilePlatform,run=Input.GetKey(KeyCode.LeftShift),low=Input.GetKey(KeyCode.C);
        bool firePressed=!Application.isMobilePlatform&&Input.GetMouseButtonDown(0);
        bool jump=Input.GetKeyDown(KeyCode.Space),swap=Input.GetKeyDown(KeyCode.Q),reload=Input.GetKeyDown(KeyCode.R),drop=Input.GetKeyDown(KeyCode.X),launch=Input.GetKeyDown(KeyCode.G);
        bool heal=Input.GetKeyDown(KeyCode.H);
        bool scoped=!Application.isMobilePlatform&&Input.GetMouseButton(1);
        ads=scoped;interact=Input.GetKey(KeyCode.E);
        if(Input.GetKeyDown(KeyCode.F))shoulder=-shoulder;
        if(Input.GetKeyDown(KeyCode.T))selected=(selected+1)%4;
        for(int i=0;i<4;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))selected=i;
        Vector2 look=Application.isMobilePlatform?Vector2.zero:new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*2.25f;
        for(int n=0;n<Input.touchCount;n++){
            Touch t=Input.GetTouch(n);var safe=Screen.safeArea;Vector2 pos=new Vector2(t.position.x-safe.xMin,safe.yMax-t.position.y)/scale;
            bool began=t.phase==TouchPhase.Began;
            if(began){
                int code=pos.x<W*.4f?-1:-2;
                for(int j=0;j<actions.Length;j++)if((j!=RedDotAction||Application.isMobilePlatform)&&Key(j).Contains(pos)){code=j;break;}
                fingers[t.fingerId]=code;
            }
            if(!fingers.TryGetValue(t.fingerId,out int k))continue;
            if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled){fingers.Remove(t.fingerId);continue;}
            switch(k){
                case -1:axis=Vector2.ClampMagnitude(new Vector2(pos.x-147,H-148-pos.y)/91,1);break;
                case -2:look+=t.deltaPosition/scale*.155f;break;
                case 0:fire=true;firePressed|=began;look+=t.deltaPosition/scale*.155f;break;
                case 1:ads=true;look+=t.deltaPosition/scale*.155f;break;
                case 2:jump|=began;break;case 3:low=true;break;
                case 4:swap|=began;break;case 5:reload|=began;break;case 6:interact=true;break;
                case 7:launch|=began;break;case 8:if(began)selected=(selected+1)%4;break;
                case 9:drop|=began;break;case 10:run=true;break;case 11:if(began){paused=true;Unlock(true);}break;
                case RedDotAction:scoped=ads=true;look+=t.deltaPosition/scale*.155f;break;
                case 13:heal|=began;break;
            }
        }
        requestedSlot=-1;
        float wheel=Input.mouseScrollDelta.y;
        if(Input.GetKeyDown(KeyCode.V))requestedSlot=previousSlot;
        else if(wheel!=0)requestedSlot=(hero.slot+(wheel>0?2:1))%3;
        swap|=requestedSlot>=0;
        bool precision=HasPrecisionScope(hero.Gun.Spec);
        if(precision&&ads)scoped=true;
        if(hero.Gun.IsMelee)ads=scoped=false;
        float sensitivity=ads?.56f*aimSensitivity:lookSensitivity;
        if(scoped)sensitivity/=OpticMagnification(hero.Gun.Spec);yaw+=look.x*sensitivity;pitch=Mathf.Clamp(pitch-look.y*sensitivity,-68,68);
        recoil=Mathf.MoveTowards(recoil,0,dt*7);
        var rotation=Quaternion.Euler(0,yaw,0);
        if(WebGuest||LanGuest){
            if(hero.Traversal!=TraversalKind.None||heroVisual&&(heroVisual.IsSwapping||heroVisual.HandsOccupied))ads=scoped=false;
            SendControls(axis,run,low,jump,fire,firePressed,swap,reload,drop,launch,heal,scoped);
            ApplyAimCamera(scoped,rotation,dt);
            return;
        }
        bool canTraverse=smokePoseAt<0f||clock-smokePoseAt>=.56f;
        int fallDamage=MovePlayer(axis,run,low,ads,jump,rotation,dt,canTraverse,out bool traversing,out float animationSpeed);
        if(!ResolveFall(hero,fallDamage))return;
        if(traversing){
            fire=ads=scoped=interact=false;
        }else{
            if(swap&&rules.carrier!=hero.id&&(!heroVisual||!heroVisual.IsSwapping&&!heroVisual.HandsOccupied)){
                SwitchSlot(hero,requestedSlot);
            }
            if(hero.Gun.IsMelee)ads=scoped=false;
            if(drop&&rules.carrier==hero.id){rules.Drop(hero.id,Flat(hero.Pos));hero.dropLock=clock+1.25f;}
            if(reload&&!hero.Gun.IsMelee&&(!heroVisual||!heroVisual.IsSwapping)&&!hero.Gun.Reload(clock)&&hero.Gun.reserve==0)Toast("SEM RESERVA   /   TROQUE DE ARMA");
            if(heal&&!paused){
                int recovered=hero.UseMedicalKit();
                Toast(recovered>0?"CURA   +"+recovered+" PV":hero.MedicalKits==0?"SEM KITS NO STASH":"VIDA CHEIA");
            }
            if(launch)RequestThrow();
        }
        UpdateThrowPose();
        bool handsBusy=heroVisual&&(heroVisual.HandsOccupied||heroVisual.IsSwapping);
        if(handsBusy)ads=scoped=false;
        if(heroVisual)heroVisual.Pose(pitch-recoil,ads,animationSpeed,dt);
        ApplyAimCamera(scoped,rotation,dt);
        var weapon=hero.Gun;
        bool canFire=!traversing&&!paused&&!handsBusy;
        bool continued=canFire&&fire&&!firePressed&&heldAutomaticWeapon==weapon;
        heldAutomaticWeapon=canFire&&fire&&weapon.Spec?.Automatic==true?weapon:null;
        if(canFire&&weapon.WantsTrigger(fire,firePressed)){
            focus=TraceShot(hero,cam.transform.position,cam.transform.forward).point;
            Fire(hero,(focus-hero.Eye).normalized,weapon.spread*(ads?.38f:1f)*SpreadMultiplier(),continued?dt:0f);
        }
    }
    float SpreadMultiplier(){
        float movement=Mathf.Clamp01(playerPlanarVelocity.magnitude/MoveSpeed);
        float stance=hero.Airborne?1.8f:hero.low?.82f:1f;
        return stance*(1f+.38f*movement+.055f*recoil);
    }
    public static float MagnifiedFov(float fov,float magnification)=>2f*Mathf.Atan(Mathf.Tan(fov*.5f*Mathf.Deg2Rad)/magnification)*Mathf.Rad2Deg;
    void ApplyAimCamera(bool scoped,Quaternion rotation,float dt){
        redDotActive=scoped;
        var aim=Quaternion.Euler(pitch-recoil,yaw,0);
        // Ao usar a óptica, a câmera sai do ombro e passa para o centro do visor.
        Vector3 offset=scoped?rotation*new Vector3(0,0,.48f):aim*new Vector3(.68f*shoulder,.26f,ads?-1.6f:-3.4f);
        cam.transform.rotation=aim;
        float clearance=scoped?.075f:.16f;
        cam.transform.position=hero.Eye+offset.normalized*(Physics.SphereCast(hero.Eye,clearance,offset.normalized,out var h,offset.magnitude,Morro.Mask)?Mathf.Max(.05f,h.distance-.04f):offset.magnitude);
        float fov=scoped?MagnifiedFov(AimFov,OpticMagnification(hero.Gun.Spec)):ads?AimFov:66f;
        cam.fieldOfView=Mathf.Lerp(cam.fieldOfView,fov,1f-Mathf.Exp(-dt*18f));
    }

    static Texture2D precisionLens;
    void DrawPrecisionScope(Rect safe){
        if(!precisionLens)precisionLens=BuildPrecisionLens();
        var view=cam.pixelRect.center;
        var center=new Vector2((view.x-safe.xMin)/scale,(safe.yMax-view.y)/scale);
        float half=Mathf.Min(W,H)*.455f;
        float left=center.x-half,right=center.x+half,top=center.y-half,bottom=center.y+half;
        var bezel=new Color(.012f,.017f,.023f);
        float screenLeft=-safe.xMin/scale,screenTop=(safe.yMax-Screen.height)/scale;
        float screenRight=(Screen.width-safe.xMin)/scale,screenBottom=safe.yMax/scale;
        Panel(Rect.MinMaxRect(screenLeft,screenTop,screenRight,top),bezel);
        Panel(Rect.MinMaxRect(screenLeft,bottom,screenRight,screenBottom),bezel);
        Panel(Rect.MinMaxRect(screenLeft,top,left,bottom),bezel);
        Panel(Rect.MinMaxRect(right,top,screenRight,bottom),bezel);
        GUI.DrawTexture(Rect.MinMaxRect(left,top,right,bottom),precisionLens);
        Color line=new(.02f,.035f,.044f,.88f);
        float arm=half*.77f;
        for(int i=-1;i<=1;i+=2){
            float x=center.x+i*(arm+4)*.5f,y=center.y+i*(arm+4)*.5f;
            Panel(new(x-(arm-4)*.5f,center.y-.65f,arm-4,1.3f),line);
            Panel(new(center.x-.65f,y-(arm-4)*.5f,1.3f,arm-4),line);
        }
        for(int i=1;i<=5;i++){
            float tick=half*(i%2==0?.07f:.036f);
            Panel(new(center.x-tick,center.y+i*half*.124f,tick*2,1.4f),line);
        }
        Panel(new(center.x-1.5f,center.y-1.5f,3,3),clock<marker?amber:new Color(.83f,.28f,.17f));
        float badgeX=center.x+half*.55f,badgeY=center.y+half*.55f;
        Panel(new(badgeX-21,badgeY-12,42,24),ink);
        Text(new(badgeX-21,badgeY-12,42,24),"4×",17,amber);
    }
    static Texture2D BuildPrecisionLens(){
        const int size=512;
        var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Wargrid Luneta 4x",wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
        var pixels=new Color32[size*size];
        for(int row=0;row<size;row++)for(int col=0;col<size;col++){
            float x=(col+.5f)*2f/size-1f,y=(row+.5f)*2f/size-1f;
            float r=Mathf.Sqrt(x*x+y*y);
            float housing=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.825f,.834f,r));
            float vignette=.77f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.59f,.832f,r));
            float sheen=(.65f+.35f*y)*Mathf.SmoothStep(1,0,Mathf.InverseLerp(.978f,.997f,r))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.829f,.865f,r));
            float ridge=Mathf.Max(0,1-Mathf.Abs(r-.92f)*80f)*.11f+Mathf.Max(0,1-Mathf.Abs(r-.865f)*100f)*.085f;
            float metal=(.035f+ridge)*sheen;
            pixels[row*size+col]=Color.Lerp(new Color(.017f,.032f,.041f,vignette),new Color(.012f+metal,.017f+metal*1.15f,.023f+metal*1.33f,1),housing);
        }
        texture.SetPixels32(pixels);texture.Apply(false,true);
        return texture;
    }

    Texture2D redDotLens;
    void DrawRedDot(Rect safe){
        if(!redDotLens)redDotLens=BuildRedDotLens();
        var view=cam.pixelRect.center;
        var center=new Vector2((view.x-safe.xMin)/scale,(safe.yMax-view.y)/scale);
        float height=Mathf.Min(H*.87f,W*1.10f);
        float width=height*.83f;
        GUI.DrawTexture(new Rect(center.x-width*.5f,center.y-height*.40f,width,height),redDotLens);
        if(clock<marker){
            Panel(new(center.x-16,center.y-1,7,2),amber);
            Panel(new(center.x+9,center.y-1,7,2),amber);
        }
    }
    static Texture2D BuildRedDotLens(){
        const int width=512,height=616;
        var texture=new Texture2D(width,height,TextureFormat.RGBA32,false){name="Wargrid Visor Reflex 2x",wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
        var pixels=new Color32[width*height];
        const float aa=.002f;
        float Box(float x,float y,float cx,float cy,float hx,float hy,float radius){
            var q=new Vector2(Mathf.Abs(x-cx)-hx+radius,Mathf.Abs(y-cy)-hy+radius);
            return new Vector2(Mathf.Max(0,q.x),Mathf.Max(0,q.y)).magnitude+Mathf.Min(Mathf.Max(q.x,q.y),0)-radius;
        }
        float Edge(float distance)=>1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(-aa,aa,distance));
        for(int row=0;row<height;row++)for(int col=0;col<width;col++){
            float x=(col+.5f)/width-.5f;
            float y=1f-(row+.5f)/height;
            float outer=Box(x,y,0,.397f,.407f,.234f,.178f);
            float inner=Box(x,y,0,.396f,.347f,.191f,.142f);
            float lens=Edge(inner),frame=Edge(outer)*(1f-lens);
            var color=new Color(.45f,.55f,.46f,lens*(.09f+.06f*Mathf.Clamp01((.43f-y)*3f)));
            if(frame>0f){
                float shine=Mathf.Exp(-Mathf.Pow((outer+.018f)*89f,2f))*(.48f+Mathf.Clamp01((.47f-y)*2f));
                float bevel=Mathf.Exp(-Mathf.Pow((inner-.011f)*115f,2f))*.035f;
                float value=.045f+shine*.095f+bevel;
                color=new Color(value,value*1.10f,value*1.25f,frame+color.a);
            }
            float taper=Mathf.Clamp01((y-.55f)*2.8f);
            float chassis=Box(x,y,0,.83f,.32f+taper*.166f,.279f,.07f);
            float brow=Box(x,y,0,.63f,.359f,.074f,.055f);
            float baseEdge=Mathf.Min(chassis,brow);
            float cover=Edge(baseEdge);
            if(cover>0f){
                float shine=.09f*Mathf.Exp(-Mathf.Pow((y-.712f)*44f,2f))+.033f*Mathf.Exp(-Mathf.Pow((baseEdge+.018f)*98f,2f));
                float value=.048f+shine+(1f-Mathf.Abs(x)*2f)*.024f;
                if(Box(x,y,0,.759f,.143f,.028f,.013f)<0)value*=.31f;
                float rivet=new Vector2((Mathf.Abs(x)-.28f)*1.20f,y-.669f).magnitude;
                if(rivet<.019f)value=rivet>.013f?.14f:.031f;
                var body=new Color(value,value*1.10f,value*1.26f,1f);
                color=Color.Lerp(color,body,cover);
            }
            float notch=Edge(Box(x,y,0,.178f,.032f,.024f,.009f));
            if(notch>0)color=Color.Lerp(color,new Color(.081f,.11f,.127f,1),notch);
            float dot=new Vector2(x,(y-.40f)*height/width).magnitude;
            float glow=.24f*Mathf.Exp(-Mathf.Pow(dot*61f,2f));
            if(dot<.045f)color=Color.Lerp(color,new Color(1f,.075f,.025f,1f),Mathf.Max(glow,Edge(dot-.0055f)));
            pixels[row*width+col]=color;
        }
        texture.SetPixels32(pixels);texture.Apply(false,true);return texture;
    }
    void OnDestroy(){
        CloseLan();
        arsenalPreview?.Dispose();
        foreach(var clip in weaponReports.Values)if(clip)Destroy(clip);
        weaponReports.Clear();
        if(grenadeReport)Destroy(grenadeReport);
        if(redDotLens)Destroy(redDotLens);
        if(bloodMaterial)Destroy(bloodMaterial);
        if(bloodTexture)Destroy(bloodTexture);
        if(radar)Destroy(radar);
    }
    GUIStyle style;
    void Panel(Rect r,Color color){GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;}
    void Text(Rect r,string s,int size,Color color,bool left=false){
        style??=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,clipping=TextClipping.Clip,wordWrap=false};
        style.fontSize=size;style.alignment=left?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;style.normal.textColor=color;
        GUI.Label(r,s,style);
    }
    bool Button(Rect r,string s,bool hot=false,int size=21){
        bool press=GUI.Button(r,GUIContent.none,GUIStyle.none);
        Panel(r,hot?amber:steel);Text(r,s,size,hot?ink:Color.white);return press;
    }
    void DrawMenuBackdrop(){
        if(!menuBackdrop)menuBackdrop=Resources.Load<Texture2D>("MenuBackdrop");
        if(!menuBackdrop)return;
        // Deslocar as UVs mantém o retângulo fixo e evita saltos de pixels no IMGUI.
        float t=Time.unscaledTime;
        float imageAspect=(float)menuBackdrop.width/menuBackdrop.height;
        float screenAspect=W/H;
        float width=(imageAspect>screenAspect?screenAspect/imageAspect:1f)*.98f;
        float height=(imageAspect>screenAspect?1f:imageAspect/screenAspect)*.98f;
        float x=(1f-width)*.5f+Mathf.Sin(t*.12f)*(1f-width)*.25f;
        float uvY=(1f-height)*.5f+Mathf.Sin(t*.10f+.8f)*(1f-height)*.25f;
        GUI.DrawTextureWithTexCoords(new Rect(0,0,W,H),menuBackdrop,new Rect(x,uvY,width,height));
    }
    int arsenalGroup=(int)WeaponGroup.Rifles;
    bool inspectKnife;
    ArsenalPreview arsenalPreview;
    void DrawArsenal(){
        DrawMenuBackdrop();
        Panel(new(0,0,W,H),new Color(.015f,.025f,.035f,.72f));
        float x=(W-1160f)*.5f,y=(H-660f)*.5f;
        Panel(new(x,y,1160,660),ink);Panel(new(x,y,1160,5),amber);
        Text(new(x+26,y+14,620,42),"WARGRID  ///  ARSENAL DO TREINO",30,Color.white,true);
        if(Button(new(x+995,y+19,137,35),"VOLTAR",false,16)){menuPage=MenuPage.Training;return;}
        for(int i=0;i<WeaponCatalog.Labels.Length;i++)
            if(Button(new(x+26+i*185,y+69,178,41),WeaponCatalog.Labels[i],arsenalGroup==i&&!inspectKnife,14)){arsenalGroup=i;inspectKnife=false;}
        var choices=WeaponCatalog.Groups[arsenalGroup];
        bool choosingPistol=arsenalGroup==(int)WeaponGroup.Pistols;
        var selection=choosingPistol?trainingPistol:trainingPrimary;
        Text(new(x+26,y+122,540,32),choosingPistol?"02  /  ESCOLHA A PISTOLA":"01  /  ESCOLHA A ARMA PRIMÁRIA",16,cyan,true);
        for(int i=0;i<choices.Length;i++){
            var spec=choices[i];
            if(!Button(new(x+26,y+157+i*42,546,37),spec.Name,spec==selection&&!inspectKnife,18))continue;
            if(choosingPistol)trainingPistol=spec;else trainingPrimary=spec;
            selection=spec;inspectKnife=false;
        }
        Panel(new(x+600,y+123,532,454),new Color(.075f,.106f,.135f,1f));
        Panel(new(x+600,y+123,4,454),cyan);
        if(Button(new(x+623,y+541,482,25),"03   FACA  /  VER ARTE",inspectKnife,14))inspectKnife=true;
        bool equipped=inspectKnife||(int)selection.Group==arsenalGroup;
        var preview=inspectKnife?WeaponCatalog.Knife:equipped?selection:choices[0];
        Text(new(x+623,y+131,315,34),preview.Name,25,amber,true);
        Text(new(x+944,y+132,163,32),equipped?"EQUIPADA":"PRÉVIA",14,cyan);
        var artRect=new Rect(x+620,y+172,492,172);
        Panel(artRect,new Color(.078f,.108f,.139f,1f));
        if(Event.current.type==EventType.Repaint&&map!=null){
            arsenalPreview??=new ArsenalPreview(map.Paint,ImportedWeaponPrefab);
            var art=arsenalPreview.Show(preview);
            if(art)GUI.DrawTexture(artRect,art,ScaleMode.ScaleToFit,false);
        }
        Panel(new(x+623,y+351,482,1),steel);
        string shot=preview.Pellets>1?preview.Pellets+" × "+preview.Damage:preview.Damage.ToString();
        Text(new(x+623,y+359,482,27),"DANO   "+shot+(inspectKnife?"":"      MUNIÇÃO   "+preview.Capacity+" / "+preview.Reserve),17,Color.white,true);
        if(!inspectKnife)Text(new(x+623,y+389,482,27),$"CADÊNCIA   {60f/preview.Interval:0} / min      RECARGA   {preview.Reload:0.00} s",17,Color.white,true);
        Text(new(x+623,y+420,482,25),preview.TriggerLabel,14,cyan,true);
        Panel(new(x+623,y+452,482,1),steel);
        Text(new(x+623,y+461,482,23),"EQUIPAMENTO  /  AO NASCER",14,cyan,true);
        Text(new(x+623,y+487,482,25),"01   "+trainingPrimary.Name,17,Color.white,true);
        Text(new(x+623,y+514,482,25),"02   "+trainingPistol.Name,17,Color.white,true);
        Text(new(x+26,y+598,550,42),"SELEÇÃO LIVRE  •  SEM ECONOMIA NO TREINO",16,cyan,true);
        if(Button(new(x+600,y+590,532,53),"CONFIRMAR E INICIAR    »",true,23))Begin(bots,level);
    }
    void OnGUI(){
        var safe=Screen.safeArea;
        GUI.matrix=Matrix4x4.TRS(new(safe.xMin,Screen.height-safe.yMax,0),Quaternion.identity,Vector3.one*scale);
        float mid=W/2;
        if(playing&&rules.ended&&graphicsOpen)CloseGraphics();
        if(graphicsOpen){DrawScenery(mid);return;}
        if(!playing){
            if(menuPage==MenuPage.Lan){DrawLan();return;}
            if(menuPage==MenuPage.Arsenal){DrawArsenal();return;}
            if(menuPage==MenuPage.Landing){
                DrawMenuBackdrop();
                Panel(new(0,0,W,78),new Color(.015f,.025f,.035f,.77f));
                Panel(new(0,H-84,W,84),new Color(.015f,.025f,.035f,.73f));
                Panel(new(60,H*.27f,7,H*.38f),amber);
                Text(new(83,H*.27f,560,38),"RIO DE JANEIRO   /   CORE WAR",21,amber,true);
                Text(new(79,H*.32f,660,113),"WARGRID",76,Color.white,true);
                Text(new(84,H*.46f,530,50),"ALTO DA BOLA",31,Color.white,true);
                Text(new(84,H*.53f,570,38),"DISPUTE CADA CONEXÃO.",20,Color.white,true);
                if(Button(new(84,H*.63f,410,77),"JOGAR AGORA    »",true,30))menuPage=MenuPage.Modes;
                Text(new(84,H*.63f+86,410,31),"ESCOLHA UM MODO DE JOGO",15,Color.white,true);
                if(Button(new(W-242,17,205,44),"AJUSTES",false,18))graphicsOpen=true;
                Text(new(55,H-70,600,56),"WARGRID  ///  ALTO DA BOLA",18,Color.white,true);
                Text(new(W-425,H-70,390,56),"ENTRE NO CAMPO. CONTROLE O CORE.",16,amber);
                return;
            }
            if(menuPage==MenuPage.Modes){
                DrawMenuBackdrop();
                Panel(new(0,0,W,H),new Color(.015f,.025f,.035f,.55f));
                Panel(new(0,0,W,78),ink);
                Text(new(52,0,620,78),"WARGRID  ///  MODOS DE JOGO",30,Color.white,true);
                if(Button(new(W-170,22,120,36),"VOLTAR",false,16))menuPage=MenuPage.Landing;
                Text(new(80,120,W-160,58),"ESCOLHA SUA PARTIDA",42,Color.white,true);
                Text(new(80,178,W-160,34),"ALTO DA BOLA  /  RIO DE JANEIRO",19,amber,true);
                Panel(new(80,252,530,300),ink);Panel(new(80,252,530,5),amber);
                Text(new(108,276,475,43),"TREINO LOCAL",30,Color.white,true);
                Text(new(108,325,475,70),"Pratique com bots e ajuste a dificuldade.",18,Color.white,true);
                Text(new(108,401,475,28),"SOLO  •  DISPONÍVEL",16,cyan,true);
                if(Button(new(108,461,470,62),"CONFIGURAR TREINO    »",true,22))menuPage=MenuPage.Training;
                Panel(new(630,252,570,300),ink);Panel(new(630,252,570,5),cyan);
                Text(new(658,276,510,43),"MULTIPLAYER",30,Color.white,true);
#if UNITY_WEBGL && !UNITY_EDITOR
                Text(new(658,325,510,60),"Crie uma sala ou entre com um código.",18,Color.white,true);
                Text(new(658,401,510,28),"ONLINE  •  ATÉ 16 × 16",16,cyan,true);
                if(Button(new(658,461,510,62),"LOBBY ONLINE    »",true,22))OpenWeb();
#else
                Text(new(658,325,510,70),"Jogue com um amigo na mesma rede Wi-Fi ou por cabo.",18,Color.white,true);
                if(Button(new(658,395,510,58),"REDE LOCAL  /  LAN    »",true,22)){menuPage=MenuPage.Lan;BrowseLan();}
                if(Button(new(658,463,510,58),"LOBBY ONLINE POR CÓDIGO",false,18))menuPage=MenuPage.Lobby;
#endif
                return;
            }
            if(menuPage==MenuPage.Lobby){
                DrawMenuBackdrop();
                Panel(new(0,0,W,H),new Color(.015f,.025f,.035f,.7f));
                Panel(new(0,0,W,78),ink);
                Text(new(52,0,650,78),"WARGRID  ///  LOBBY ONLINE",30,Color.white,true);
                if(Button(new(W-170,22,120,36),"VOLTAR",false,16))LeaveLobby();
                Panel(new(80,118,W-160,505),ink);Panel(new(80,118,W-160,5),cyan);
                Text(new(112,143,W-220,45),"SALA PRIVADA  /  2 JOGADORES",30,Color.white,true);
                Text(new(112,190,W-220,32),"ALTO DA BOLA  •  CONEXÃO VIA UNITY RELAY",17,cyan,true);
                if(lobbySession==null){
                    Text(new(112,251,480,35),"CRIAR SALA",23,amber,true);
                    Text(new(112,291,480,48),"Convide um amigo usando o código gerado.",17,Color.white,true);
                    if(!lobbyBusy&&Button(new(112,360,445,63),"CRIAR SALA    »",true,22))CreateLobby();
                    Text(new(638,251,480,35),"ENTRAR NA SALA",23,amber,true);
                    lobbyCodeInput=GUI.TextField(new Rect(638,299,445,45),lobbyCodeInput,12).ToUpperInvariant();
                    if(!lobbyBusy&&Button(new(638,360,445,63),"ENTRAR COM CÓDIGO    »",true,22))JoinLobby();
                }else{
                    Text(new(112,255,550,40),lobbyHost?"SUA SALA ESTÁ ABERTA":"VOCÊ ENTROU NA SALA",25,amber,true);
                    Text(new(112,315,550,60),"CÓDIGO:  "+LobbyCode,29,Color.white,true);
                    Text(new(638,315,440,60),LobbyPlayers+" / 2 JOGADORES",23,cyan,true);
                    Text(new(112,405,950,48),"Partida em rede ainda em desenvolvimento. Não inicie o treino local como multiplayer.",17,Color.white,true);
                    if(!lobbyBusy&&Button(new(112,478,445,60),"SAIR DA SALA",false,19))LeaveLobby();
                }
                Text(new(112,562,W-225,42),lobbyMessage,16,Color.white,true);
                return;
            }
            Panel(new(0,0,W,H),new Color(.015f,.025f,.035f,.18f));
            Panel(new(0,0,W,78),ink);Panel(new(0,78,W,2),steel);
            Panel(new(42,19,7,39),amber);
            Text(new(65,0,350,78),"WARGRID  ///",37,Color.white,true);
            if(Button(new(W-405,24,104,30),"MODOS",true,16))menuPage=MenuPage.Modes;
            Text(new(W-286,0,266,78),"TREINO LOCAL  /  CORE WAR",17,Color.white);
            float y=(H-552)/2+48;
            Panel(new(44,y,505,552),ink);Panel(new(44,y,505,5),amber);
            Text(new(76,y+15,435,27),"01  /  RIO DE JANEIRO     •     TREINO LOCAL",16,amber,true);
            Text(new(76,y+42,435,55),"ALTO DA BOLA",42,Color.white,true);
            Panel(new(76,y+104,437,2),steel);
            Text(new(76,y+112,437,25),"01    ESCOLHA SEU OPERADOR",16,cyan,true);
            int team=avatarTeam;
            if(Button(new(76,y+143,214,49),"POLICIAL  /  AZUL",team==0,17))team=0;
            if(rubroVisualPrefab){
                if(Button(new(299,y+143,214,49),"RUBRO",team==1,17))team=1;
            }else{
                Panel(new(299,y+143,214,49),steel);
                Text(new(299,y+143,214,49),"RUBRO INDISPONÍVEL",14,Color.white);
            }
            if(team!=avatarTeam){avatarTeam=team;PlayerPrefs.SetInt(AvatarTeamKey,team);}
            Panel(new(76,y+205,437,1),steel);
            Text(new(76,y+211,437,27),"02    TAMANHO DA EQUIPE",16,cyan,true);
            if(Button(new(76,y+241,61,48),"−"))bots=Mathf.Max(0,bots-1);
            if(Button(new(452,y+241,61,48),"+"))bots=Mathf.Min(31,bots+1);
            Text(new(146,y+238,295,46),bots+" BOTS",27,Color.white);
            int allies=1+bots/2,enemies=(bots+1)/2;
            Text(new(146,y+279,295,20),(team==0?allies:enemies)+" AZUL    ×    "+(team==1?allies:enemies)+" RUBRO",14,amber);
            for(int i=0;i<6;i++){
                int n=i switch {0=>1,1=>3,2=>7,3=>9,4=>15,_=>31};
                if(Button(new(76+i*74,y+306,70,34),((n+1)/2)+" × "+((n+1)/2),bots==n,15))bots=n;
            }
            Panel(new(76,y+352,437,1),steel);
            Text(new(76,y+357,437,27),"03    DIFICULDADE",16,cyan,true);
            for(int i=0;i<3;i++)if(Button(new(76+i*148,y+390,141,45),Difficulty[i],level==i,16))level=i;
            if(Button(new(76,y+456,437,70),"ESCOLHER ARMAS    »",true,27))menuPage=MenuPage.Arsenal;
            Panel(new(W-537,H-253,498,199),ink);Panel(new(W-537,H-253,5,199),amber);
            Text(new(W-507,H-237,455,24),"BRIEFING  /  ALTO DA BOLA",16,amber,true);
            Text(new(W-507,H-207,455,47),"CAPTURE O CORE",28,Color.white,true);
            Panel(new(W-507,H-155,453,1),steel);
            Text(new(W-507,H-145,455,31),"CAMPO   ›   2 TERMINAIS   ›   CENTRAL",17,cyan,true);
            Text(new(W-507,H-103,455,34),"Defenda cada conexão para vencer.",17,Color.white,true);
            return;
        }
        if(WebActive&&(!webReady||WebGuest&&!stateReady)||LanActive&&!rules.ended&&(LanGuest&&!stateReady||LanHost&&!peerReady)){
            Panel(new(0,0,W,H),ink);
            Text(new(mid-390,H/2-36,780,72),"SINCRONIZANDO PARTIDA…",27,cyan);
            return;
        }
        if(paused||rules.ended){
            Panel(new(0,0,W,H),new Color(0,0,0,.56f));Panel(new(mid-282,H/2-175,564,350),ink);
            string title=paused?(WebActive?"ONLINE  •  EM CURSO":LanActive?"REDE LOCAL  •  JOGO EM CURSO":"PAUSA"):bots==0&&!hero.Alive?"ELIMINADO":rules.winner<0?"EMPATE":rules.winner==hero.team?"VITÓRIA":"DERROTA";
            Text(new(mid-270,H/2-158,540,78),title,46,amber);
            Text(new(mid-270,H/2-80,540,55),hero.kills+" ABATES   /   "+hero.damageDealt+" DANO   /   "+Accuracy(hero)+" ACERTO",18,Color.white);
            if(!paused)Text(new(mid-260,H/2-30,520,25),(lanRound>0?$"LAN  /  RODADA {lanRound}  •  ":"")+(rules.elimination?"ELIMINAÇÃO":rules.remaining<=0?"TEMPO ESGOTADO":bots==0&&!hero.Alive?"TREINO ENCERRADO":"CORE ATIVADO"),15,cyan);
            if(paused&&Button(new(mid-115,H/2-230,230,44),"AJUSTES",false,18))graphicsOpen=true;
            var replayButton=new Rect(mid-205,H/2,410,67);
            if(WebActive&&rules.ended){
                if(Button(replayButton,"VOLTAR AO LOBBY",true)){EndWeb(true);Menu();return;}
            }else if(lanRound>0&&rules.ended){
                if(wantsReplay){
                    Panel(replayButton,steel);
                    Text(replayButton,peerWantsReplay?"REINICIANDO…":"AGUARDANDO O OUTRO JOGADOR…",17,Color.white);
                }else if(Button(replayButton,peerWantsReplay?"ACEITAR REVANCHE LAN":"JOGAR DE NOVO NA LAN",true)){
                    RequestReplay();
                }
            }else if(Button(replayButton,paused?"CONTINUAR":"JOGAR DE NOVO",true)){
                if(paused){paused=false;Unlock(false);}else {Menu();menuPage=MenuPage.Arsenal;}
            }
            if(Button(new(mid-205,H/2+82,410,60),"VOLTAR AO MENU"))Menu();
            return;
        }
        if(Event.current.type!=EventType.Repaint)return;
        if(Input.GetKey(KeyCode.Tab)){Scoreboard(mid);return;}
        var gun=hero.Gun;
        bool precisionScope=HasPrecisionScope(gun.Spec);
        bool scoped=redDotActive&&hero.Alive;
        if(scoped){
            if(precisionScope)DrawPrecisionScope(safe);
            else DrawRedDot(safe);
        }
        int seconds=Mathf.Max(0,Mathf.CeilToInt(rules.remaining));
        Panel(new(mid-214,12,428,53),ink);
        Text(new(mid-205,12,115,53),"AZUL  "+aliveBlue,18,cyan);
        Text(new(mid-100,12,200,53),$"{seconds/60:00}:{seconds%60:00}",29,Color.white);
        Text(new(mid+86,12,125,53),"RUBRO  "+aliveRed,18,new(1,.49f,.33f));
        int links=rules.Count(hero.team);
        string objective=rules.site>=0?Morro.Names[rules.site]+(rules.owner==0?"  AZUL":"  RUBRO")+(rules.contested?"   DISPUTA":rules.owner==hero.team?"   DEFENDA":"   ROUBE")+"   "+Mathf.CeilToInt((rules.site<4?20:30)-rules.progress)+" s":
            rules.carrier==hero.id?(links<2?"INSTALE NO TERMINAL":"ATIVE N1 OU N2"):rules.carrier<0?"PEGUE O CORE":"CORE EM TRANSPORTE";
        Panel(new(mid-245,70,490,40),ink);Text(new(mid-245,70,490,40),objective+"     /     "+links+" DE 2",18,amber);
        if(rules.site>=0)Panel(new(mid-245,108,490*rules.progress/(rules.site<4?20:30),5),cyan);
        for(int i=0;i<feed.Count;i++){
            var entry=feed[feed.Count-1-i];
            if(entry.until<=clock)continue;
            DrawElimination(i,entry.attacker,entry.victim,entry.source);
        }
        if(rules.removing>0){
            Panel(new(mid-135,160,270,34),ink);
            Text(new(mid-135,160,270,30),rules.thief==0?"SEGURE PARA ROUBAR":"ROUBO EM ANDAMENTO",15,amber);
            Panel(new(mid-135,190,135*rules.removing,4),amber);
        }
        if(!hero.Alive&&watched){
            Panel(new(mid-270,H-96,540,76),ink);
            Text(new(mid-270,H-91,540,32),"ASSISTINDO   "+watched.name+"   /   "+watched.hp+" PV   /   "+watched.Gun.name,19,cyan);
            Text(new(mid-270,H-56,540,26),Application.isMobilePlatform?"TOQUE PARA TROCAR":"ESPAÇO   TROCAR ALIADO      TAB   PLACAR",15,Color.white);
            return;
        }
        if(damageUntil>clock){
            DrawThreat(mid);
        }
        if(toastUntil>clock)Text(new(mid-310,119,620,40),notice,20,Color.white);
        GUI.DrawTexture(new Rect(24,24,182,182),radar);
        for(int i=0;i<6;i++)MapDot(Morro.Sites[i],Morro.Names[i],rules.Allowed(hero.team,i)?amber:i<4&&(rules.links[hero.team]&(1<<i))!=0?green:Color.gray);
        Color allyColor=hero.team==0?cyan:new Color(1,.49f,.33f);
        foreach(var p in actors)if(p!=hero&&p.team==hero.team&&p.Alive){
            Panel(new(111+p.Pos.x,111-p.Pos.z,8,8),ink);
            Panel(new(112.5f+p.Pos.x,112.5f-p.Pos.z,5,5),allyColor);
        }
        var coreCenter=new Vector2(115+CorePos.x,115-CorePos.z);
        var originalMatrix=GUI.matrix;
        GUIUtility.RotateAroundPivot(45,coreCenter);
        Panel(new(coreCenter.x-6,coreCenter.y-6,12,12),ink);
        Panel(new(coreCenter.x-4,coreCenter.y-4,8,8),amber);
        GUI.matrix=originalMatrix;
        PlayerArrow();
        if(!scoped)foreach(var mate in actors){
            if(mate==hero||!mate.Alive||mate.team!=hero.team||(mate.Pos-hero.Pos).sqrMagnitude>900)continue;
            var point=cam.WorldToScreenPoint(mate.Pos+Vector3.up*2.16f);
            if(point.z<=0||Smoky(hero.Eye,mate.Eye)||Physics.Linecast(hero.Eye,mate.Eye,Morro.Mask))continue;
            var x1=(point.x-safe.xMin)/scale;
            var y1=(safe.yMax-point.y)/scale;
            if(y1<130||y1>H-135)continue;
            Panel(new(x1-27,y1,54,19),ink);
            Text(new(x1-62,y1,124,19),mate.name,11,cyan);
            Panel(new(x1-27,y1+19,54f*mate.hp/Operator.MaxHealth,3),green);
        }
        var target=rules.carrier==hero.id?Destination(hero):CorePos;
        var sp=cam.WorldToScreenPoint(target+Vector3.up*2.7f);
        if(!scoped&&sp.z>0&&!Smoky(hero.Eye,target+Vector3.up)){
            float x=Mathf.Clamp((sp.x-safe.xMin)/scale,92,W-92),y=Mathf.Clamp((safe.yMax-sp.y)/scale,154,H-125);
            Panel(new(x-80,y-17,160,34),ink);Text(new(x-80,y-17,160,34),(rules.carrier==hero.id?"DESTINO":"CORE")+"   "+(int)Vector3.Distance(hero.Pos,target)+" m",16,amber);
        }
        if(!scoped)for(int i=-1;i<=1;i+=2){
            Color c=clock<marker?amber:Color.white;
            float gap=gun.IsMelee?12f:Mathf.Clamp(9+gun.spread*SpreadMultiplier()*240+recoil*1.5f,10,42);
            Panel(new(mid+i*gap-5,H/2-1,10,2),c);Panel(new(mid-1,H/2+i*gap-5,2,10),c);
        }
        DrawConfirmation(mid);
        if(clock<marker&&lastShotDamage>0){
            string shotLabel=(lastHeadshot?"CABEÇA  •  ":"CORPO  •  ")+lastShotDamage;
            Panel(new(mid-86,H/2-75,172,30),ink);
            Text(new(mid-86,H/2-75,172,30),shotLabel,16,lastHeadshot?amber:Color.white);
        }
        Panel(new(mid-250,H-80,500,64),ink);
        if(gun.finish>clock){
            float progress=Mathf.Clamp01(1-(gun.finish-clock)/Mathf.Max(.01f,gun.duration));
            Panel(new(mid-63,H-83,288*progress,4),amber);
        }
        Panel(new(mid-230,H-42,145f*hero.hp/Operator.MaxHealth,6),green);
        Text(new(mid-230,H-78,165,34),"VIDA  "+hero.hp+" / "+Operator.MaxHealth,17,Color.white,true);
        Text(new(mid-230,H-35,173,18),(Application.isMobilePlatform?"KITS  ×":"H  KIT MÉDICO  ×")+hero.MedicalKits,13,hero.MedicalKits>0?green:Color.white,true);
        Text(new(mid-68,H-77,308,42),gun.IsMelee?gun.name:gun.name+"    "+(gun.finish>0?"RECARGA":gun.loaded+" / "+gun.reserve),24,Color.white);
        Text(new(mid-68,H-38,308,20),gun.ammunition,13,amber);
        Panel(new(mid-111,H-118,222,34),ink);
        Text(new(mid-180,H-119,360,33),Types[selected]+"   × "+stock[selected],20,amber);
        if(Application.isMobilePlatform){
            Panel(new(49,H-246,196,196),new Color(0,0,0,.35f));
            Panel(new(116+stick.x*69,H-179-stick.y*69,62,62),amber);
            for(int i=0;i<actions.Length;i++){
                if(i==9&&rules.carrier!=hero.id)continue;
                bool hot=i==0||(i==RedDotAction&&scoped);
                Panel(Key(i),hot?amber:ink);
                Text(Key(i),i==13?actions[i]+" ×"+hero.MedicalKits:i==RedDotAction&&precisionScope?"LUNETA 4×":actions[i],15,i==13&&hero.MedicalKits>0?green:hot?ink:Color.white);
            }
        }else {
            Panel(new(W-372,22,350,140),ink);
            Text(new(W-366,25,338,32),"E  Usar    X  Soltar    Q  Trocar    V  Voltar",15,Color.white);
            Text(new(W-366,57,338,32),"1 a 4  Granada     G  Lançar",16,amber);
            Text(new(W-366,89,338,32),"R  Recarga    TAB  Placar    ESC  Menu",15,Color.white);
            Text(new(W-366,121,338,32),precisionScope?"BOTÃO DIREITO  /  LUNETA 4×":"BOTÃO DIREITO  /  RED DOT 2×",16,scoped?amber:Color.white);
        }
        if(hero.hurt>clock)Panel(new(0,0,W,H),new Color(1,.08f,.02f,.17f));
        if(Smoky(cam.transform.position,cam.transform.position))Panel(new(0,0,W,H),new Color(.49f,.51f,.5f,.91f));
        if(hero.blind>clock)Panel(new(0,0,W,H),new Color(1,1,1,Mathf.Clamp01(hero.blind-clock)));
    }
    static string Accuracy(Operator p)=>p.shots==0?"—":Mathf.RoundToInt(100f*p.hits/p.shots)+"%";
    void Scoreboard(float mid){
        float top=H/2-300;
        Panel(new(mid-545,top,1090,600),ink);
        for(int team=0;team<2;team++){
            float x=mid-525+team*535;
            var tint=team==0?cyan:new Color(1,.49f,.33f);
            Text(new(x,top+10,510,38),(team==0?"AZUL":"RUBRO")+"     /     "+rules.Count(team)+" DE 2 CONEXÕES",22,tint);
            Text(new(x,top+52,160,26),"OPERADOR",15,tint,true);
            Text(new(x+160,top+52,80,26),"PV",15,tint);
            Text(new(x+240,top+52,90,26),"ABATES",15,tint);
            Text(new(x+330,top+52,90,26),"DANO",15,tint);
            Text(new(x+420,top+52,90,26),"ACERTO",15,tint);
            float y=top+84;
            foreach(var p in actors){
                if(p.team!=team)continue;
                var color=!p.Alive?Color.gray:p==hero?amber:Color.white;
                if(p==hero)Panel(new(x,y,510,29),new Color(1,1,1,.09f));
                Text(new(x,y,160,29),p.name+(p.id==rules.carrier?"  ◆":""),16,color,true);
                Text(new(x+160,y,80,29),p.team!=hero.team&&p.Alive?"—":p.hp.ToString(),16,color);
                Text(new(x+240,y,90,29),p.kills.ToString(),16,color);
                Text(new(x+330,y,90,29),p.damageDealt.ToString(),16,color);
                Text(new(x+420,y,90,29),Accuracy(p),16,color);
                y+=31;
            }
        }
    }
    void MapDot(Vector3 p,string s,Color c)=>Text(new(99+p.x,102-p.z,32,26),s,15,c);
}
}
