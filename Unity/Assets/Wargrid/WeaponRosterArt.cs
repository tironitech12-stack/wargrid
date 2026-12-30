using System.Collections.Generic;

namespace Wargrid {
internal static class WeaponRosterArt {
    internal delegate void Profile(string label,string color,float width,params (float z,float y)[] outline);
    internal delegate void Tube(string label,string color,float z,float y,float length,float diameter,float x=0);
    const string Black="22272C",Steel="414950",Gray="5B646B",Polymer="303638",DarkGreen="515A46",Sand="918168",Wood="805333",Silver="8A9297";
    const int Standard=0,Bullpup=1,Horizontal=2,Cylinder=3,TubeFeed=4,Box=5;
    const int Closed=0,Compact=1,Wire=2,Open=3,NoStock=4;

    readonly struct Shape {
        public readonly float Tail,Nose,BodyEnd,Top,Width,Cover,Optic;
        public readonly int Feed,Stock;
        public readonly string Color;
        public Shape(float tail,float nose,float bodyEnd,float top,float width,float cover,float optic,int feed,int stock,string color){
            Tail=tail;Nose=nose;BodyEnd=bodyEnd;Top=top;Width=width;Cover=cover;Optic=optic;Feed=feed;Stock=stock;Color=color;
        }
    }
    // Dimensions are art-space proportions around the shared hand pivot, not physical specifications.
    static readonly Dictionary<string,Shape> LongShapes=new(){
        {"M4A4",new(-.41f,.50f,.31f,.114f,.088f,0,0,Standard,Open,Steel)},
        {"FAMAS",new(-.35f,.44f,.28f,.111f,.094f,0,0,Bullpup,Closed,Black)},
        {"Galil AR",new(-.39f,.52f,.31f,.100f,.093f,0,0,Standard,Wire,Steel)},
        {"AUG",new(-.39f,.56f,.205f,.113f,.097f,0,.16f,Bullpup,Closed,DarkGreen)},
        {"SG 553",new(-.40f,.53f,.33f,.115f,.087f,0,.14f,Standard,Open,DarkGreen)},
        {"MAC-10",new(-.31f,.25f,.185f,.114f,.099f,0,0,Standard,Wire,Steel)},
        {"MP9",new(-.29f,.28f,.229f,.096f,.076f,0,0,Standard,Open,Black)},
        {"MP7",new(-.32f,.33f,.256f,.101f,.081f,0,0,Standard,Compact,Polymer)},
        {"MP5-SD",new(-.36f,.43f,.215f,.112f,.091f,.225f,0,Standard,Compact,Black)},
        {"UMP-45",new(-.39f,.39f,.283f,.109f,.097f,0,0,Standard,Open,Polymer)},
        {"P90",new(-.31f,.32f,.235f,.118f,.105f,0,0,Horizontal,Closed,DarkGreen)},
        {"PP-Bizon",new(-.36f,.43f,.30f,.103f,.091f,0,0,Cylinder,Wire,Steel)},
        {"SSG 08",new(-.43f,.67f,.335f,.091f,.073f,0,.30f,Standard,Closed,DarkGreen)},
        {"G3SG1",new(-.45f,.63f,.35f,.115f,.091f,0,.27f,Standard,Closed,DarkGreen)},
        {"SCAR-20",new(-.44f,.66f,.39f,.107f,.099f,0,.26f,Standard,Open,Sand)},
        {"Nova",new(-.43f,.66f,.365f,.088f,.090f,0,0,TubeFeed,Closed,Polymer)},
        {"XM1014",new(-.41f,.59f,.345f,.102f,.092f,0,0,TubeFeed,Compact,Black)},
        {"MAG-7",new(-.205f,.36f,.273f,.108f,.109f,0,0,Standard,NoStock,Steel)},
        {"Sawed-Off",new(-.227f,.42f,.23f,.084f,.105f,0,0,TubeFeed,NoStock,Wood)},
        {"M249",new(-.45f,.71f,.39f,.117f,.123f,0,0,Box,Compact,OliveGray)},
        {"Negev",new(-.44f,.65f,.355f,.126f,.117f,0,0,Box,Open,Steel)}
    };
    const string OliveGray="53564C";

    readonly struct Pistol {
        public readonly float Nose,Top,Grip,Width,Extension;
        public readonly string Frame,Slide;
        public Pistol(float nose,float top,float grip,float width,float extension,string frame,string slide){Nose=nose;Top=top;Grip=grip;Width=width;Extension=extension;Frame=frame;Slide=slide;}
    }
    static readonly Dictionary<string,Pistol> Pistols=new(){
        {"Glock-18",new(.174f,.106f,.113f,.064f,0,Black,Gray)},
        {"USP-S",new(.181f,.109f,.109f,.066f,.163f,Polymer,Steel)},
        {"P2000",new(.159f,.100f,.110f,.061f,0,Polymer,Silver)},
        {"P250",new(.151f,.094f,.102f,.067f,0,Steel,Gray)},
        {"Dual Berettas",new(.203f,.091f,.109f,.070f,0,Steel,Silver)},
        {"Five-SeveN",new(.199f,.114f,.125f,.072f,0,DarkGreen,Black)},
        {"Tec-9",new(.226f,.121f,.100f,.081f,0,Black,Steel)},
        {"CZ75-Auto",new(.184f,.095f,.120f,.064f,0,Steel,Black)}
    };
    public static bool HasModel(string name)=>name=="Faca"||Pistols.ContainsKey(name)||LongShapes.ContainsKey(name);

    public static void Build(string name,Profile p,Tube tube){
        void Panel(string label,string color,float width,float start,float end,float bottom,float top,float cut){
            p(label,color,width,(start,bottom+.008f),(start+cut,bottom),(end-cut,bottom),(end,bottom+.009f),(end,top-.010f),(end-cut,top),(start+cut,top),(start,top-.008f));
        }
        void Grip(float z,float depth,string color){
            p("Empunhadura",color,.055f,(z-.052f,.033f),(z+.019f,.028f),(z-.002f,-depth+.023f),(z-.020f,-depth),(z-.077f,-depth+.008f),(z-.075f,-depth*.60f));
        }
        void Pin(string label,float z,float y,float w){
            p(label,Gray,w,(z-.007f,y),(z-.004f,y-.006f),(z+.004f,y-.006f),(z+.007f,y),(z+.004f,y+.006f),(z-.004f,y+.006f));
            p(label+" miolo",Black,w+.002f,(z-.003f,y),(z,y-.0035f),(z+.003f,y),(z,y+.0035f));
        }
        void Trim(float back,float front,float top){
            Panel("Mira traseira",Black,.043f,back-.018f,back+.013f,top-.005f,top+.021f,.005f);
            Panel("Mira frontal",Gray,.027f,front-.015f,front+.014f,top-.006f,top+.023f,.007f);
        }
        if(name=="Faca"){
            Panel("Cabo",GripColor,.058f,-.104f,.056f,-.030f,.031f,.015f);
            Panel("Guarda",Steel,.075f,.035f,.061f,-.054f,.051f,.006f);
            p("Silhueta da lâmina",Silver,.018f,(.056f,-.025f),(.201f,-.026f),(.269f,-.015f),(.321f,.012f),(.246f,.028f),(.056f,.031f));
            p("Faixa escura da lâmina",Gray,.020f,(.075f,.004f),(.221f,.005f),(.265f,.015f),(.075f,.020f));
            return;
        }
        if(Pistols.TryGetValue(name,out var s)){
            Panel("Armação",s.Frame,s.Width,-.101f,s.Nose*.88f,-.014f,.063f,.020f);
            p("Ferrolho externo",s.Slide,s.Width*1.06f,(-.113f,.050f),(s.Nose-.015f,.046f),(s.Nose,.063f),(s.Nose-.014f,s.Top-.009f),(s.Nose*.76f,s.Top),(-.094f,s.Top-.002f),(-.115f,s.Top-.017f));
            Grip(-.027f,s.Grip,s.Frame);
            Panel("Inserto lateral",Black,s.Width*1.085f,-.049f,.038f,.064f,.079f,.009f);
            for(int i=0;i<6;i++){
                float z=-.101f+i*.007f;
                p("Serrilha "+i,Black,s.Width*1.09f,(z,.061f),(z+.003f,.061f),(z+.010f,s.Top-.008f),(z+.007f,s.Top-.008f));
            }
            Panel("Guia de acessórios",GripColor,s.Width*.93f,.049f,s.Nose*.84f,.001f,.016f,.004f);
            Pin("Pino da armação",-.03f,.025f,s.Width*1.08f);
            Panel("Retém",Gray,s.Width*1.15f,-.079f,-.035f,.032f,.047f,.004f);
            tube("Bocal",Black,s.Nose-.003f,.073f,.017f,.032f);
            for(int j=0;j<4;j++){
                float y=-.036f-j*.013f;
                p("Ranhura do cabo "+j,GripColor,.059f,(-.087f,y),(-.048f,y),(-.051f,y-.005f),(-.089f,y-.005f));
            }
            Trim(-.081f,s.Nose*.81f,s.Top);
            if(s.Extension>0f)tube("Volume frontal alongado",Black,s.Nose+s.Extension*.46f,.069f,s.Extension,.046f);
            if(name=="Dual Berettas")tube("Linha superior aparente",Gray,.109f,.087f,.154f,.035f);
            if(name=="Tec-9"){
                tube("Capa frontal arredondada",Black,.153f,.084f,.165f,.065f);
                p(WeaponVisuals.ReloadMagazineName,Steel,.054f,(.045f,.005f),(.105f,.005f),(.089f,-.135f),(.029f,-.123f));
            }else{
                float depth=name=="CZ75-Auto"?s.Grip+.037f:s.Grip+.007f;
                p(WeaponVisuals.ReloadMagazineName,Black,.051f,(-.095f,-s.Grip+.016f),(-.044f,-s.Grip+.016f),(-.048f,-depth),(-.100f,-depth));
            }
            return;
        }
        if(!LongShapes.TryGetValue(name,out var a))return;
        float rear=a.Feed==Bullpup||a.Feed==Horizontal?a.Tail+.018f:-.153f;
        float bottom=a.Feed==Horizontal?-.060f:.016f;
        Panel("Corpo externo",a.Color,a.Width,rear,a.BodyEnd,bottom,a.Top-.006f,.026f);
        Panel("Painel superior",Steel,a.Width*.79f,rear+.013f,a.BodyEnd-.029f,a.Top-.024f,a.Top+.018f,.014f);
        tube("Linha frontal",Steel,(a.BodyEnd+a.Nose)*.5f,.066f,a.Nose-a.BodyEnd+.026f,a.Width*.32f);
        tube("Ponteira",Black,a.Nose-.007f,.066f,.038f,a.Width*.41f);
        if(a.Cover>0f)tube("Capa frontal",Black,a.Nose-a.Cover*.48f,.066f,a.Cover,a.Width*.61f);
        if(a.Stock==Closed&&rear>-.30f){
            p("Coronha maciça",a.Color,a.Width*.92f,(a.Tail,-.046f),(rear-.050f,-.009f),(rear+.018f,.024f),(rear+.016f,.084f),(a.Tail,.087f));
        }else if(a.Stock==Compact||a.Stock==Open||a.Stock==Wire){
            if(a.Stock==Wire){
                tube("Haste lateral direita",Steel,(a.Tail+rear)*.5f,.048f,rear-a.Tail+.017f,.015f,a.Width*.26f);
                tube("Haste lateral esquerda",Steel,(a.Tail+rear)*.5f,.048f,rear-a.Tail+.017f,.015f,-a.Width*.26f);
            }else{
                tube("Linha traseira",Steel,(a.Tail+rear)*.5f,.071f,rear-a.Tail+.025f,a.Width*.44f);
                p("Apoio angular",a.Color,a.Width*.81f,(a.Tail,-.043f),(a.Tail+.067f,-.032f),(a.Tail+.115f,.041f),(a.Tail+.107f,.088f),(a.Tail,.092f));
            }
        }
        if(a.Feed!=Horizontal&&a.Feed!=Cylinder){
            Pin("Pino frontal",.136f,.04f,a.Width*1.06f);
            Pin("Pino traseiro",-.059f,.036f,a.Width*1.06f);
            p("Seletor",Black,a.Width*1.12f,(-.061f,.038f),(-.029f,.022f),(-.024f,.029f),(-.056f,.044f));
            for(int i=0;i<5;i++){
                float y=-.031f-i*.013f;
                p("Friso de polímero "+i,GripColor,.058f,(-.059f,y),(-.005f,y),(-.007f,y-.005f),(-.061f,y-.005f));
            }
            if(a.Feed!=TubeFeed&&name!="MAG-7"){
                for(int i=0;i<10;i++){
                    float z=-.069f+i*.018f;
                    p("Trilho superior "+i,Gray,.052f,(z,a.Top+.016f),(z+.011f,a.Top+.016f),(z+.011f,a.Top+.025f),(z,a.Top+.025f));
                }
            }
            Panel("Janela do mecanismo",Black,a.Width*1.03f,-.040f,.089f,.045f,.078f,.008f);
            Panel("Ferrolho acetinado",Gray,a.Width*1.045f,-.032f,.057f,.05f,.072f,.005f);
            for(int i=0;i<5;i++){
                float z=-.13f+i*.014f;
                Panel("Ranhura "+i,GripColor,a.Width*1.02f,z,z+.007f,.04f,.075f,.002f);
            }
            tube("Coroa externa",Gray,a.Nose-.01f,.066f,.022f,a.Width*.55f);
            tube("Boca escura",Black,a.Nose+.002f,.066f,.004f,a.Width*.38f);
            for(int i=0;i<7;i++){
                float z=.17f+i*(a.BodyEnd-.155f)/7;
                if(a.Feed==TubeFeed||name=="MAG-7")
                    Panel("Friso do guarda-mão "+i,GripColor,a.Width*1.14f,z,z+.009f,-.025f,.033f,.004f);
                else Panel("Ventilação "+i,Black,a.Width*1.02f,z,z+.008f,.053f,.078f,.003f);
            }
        }
        if(a.Stock!=NoStock)Panel("Soleira",Black,a.Width*.85f,a.Tail-.018f,a.Tail+.010f,-.045f,.090f,.005f);
        if(a.Feed!=Horizontal)Grip(0,.114f,a.Color);
        if(a.Feed==Horizontal){
            Panel(WeaponVisuals.ReloadMagazineName,"82745C",a.Width*.76f,rear+.044f,a.BodyEnd-.012f,a.Top+.010f,a.Top+.040f,.022f);
            Panel("Punho integral dianteiro",Polymer,a.Width*.88f,.043f,.180f,-.112f,.035f,.026f);
        }else if(a.Feed==Cylinder){
            tube(WeaponVisuals.ReloadMagazineName,Black,.169f,-.025f,.282f,.070f);
        }else if(a.Feed==TubeFeed){
            tube("Aro de conexão",Gray,a.BodyEnd+.093f,.04f,.027f,.094f);
            tube("Tampa inferior",Gray,a.Nose-.02f,.017f,.018f,.045f);
            tube("Volume inferior frontal",Black,(a.Nose+.16f)*.5f,.017f,a.Nose-.17f,.038f);
            Panel("Guarda-mão estriado",a.Color,a.Width*1.10f,.165f,a.BodyEnd+.070f,-.038f,.030f,.024f);
        }else if(a.Feed==Box){
            Panel(WeaponVisuals.ReloadMagazineName,a.Color,a.Width*1.05f,.054f,.229f,-.125f,.044f,.022f);
        }else{
            float z=a.Feed==Bullpup?-.182f:a.Nose<.30f?-.028f:.113f;
            float depth=a.Nose<.40f?.168f:a.Optic>.24f?.096f:.133f;
            p(WeaponVisuals.ReloadMagazineName,Black,a.Width*.67f,(z-.043f,.030f),(z+.041f,.030f),(z+.029f,-depth+.015f),(z+.004f,-depth),(z-.060f,-depth+.014f));
        }
        if(a.Optic>0f){
            Panel("Montagem da óptica",Black,.055f,-.091f,.086f,a.Top+.005f,a.Top+.065f,.013f);
            tube("Corpo da óptica",Black,.022f,a.Top+.076f,a.Optic,.055f);
            tube("Aro traseiro",Gray,.022f-a.Optic*.46f,a.Top+.076f,.030f,.068f);
            tube("Cristal", "204652",.022f+a.Optic*.48f+.020f,a.Top+.076f,.004f,a.Optic>.2f?.065f:.049f);
            tube("Aro frontal",Gray,.022f+a.Optic*.48f,a.Top+.076f,.038f,a.Optic>.2f?.083f:.066f);
        }else Trim(rear+.041f,a.BodyEnd-.031f,a.Top+.012f);
        if(name=="FAMAS"){
            Panel("Ponte superior",Black,.060f,-.180f,.191f,.162f,.199f,.025f);
            Panel("Suporte traseiro da ponte",Black,.054f,-.164f,-.117f,.107f,.184f,.010f);
            Panel("Suporte frontal da ponte",Black,.054f,.130f,.170f,.107f,.183f,.010f);
        }
        if(name=="AUG"||name=="MP7")Panel("Apoio frontal",Black,.045f,.144f,.193f,-.116f,.039f,.012f);
        if(a.Feed==Box)Panel("Alça superior",Black,.051f,.155f,.309f,a.Top+.035f,a.Top+.083f,.017f);
    }
    const string GripColor="302D28";
}
}
