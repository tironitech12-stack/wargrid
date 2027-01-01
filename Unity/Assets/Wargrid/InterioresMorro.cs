using UnityEngine;

namespace Wargrid {
static class InterioresMorro {
    public delegate void Piece(Vector3 center,Vector3 size,string color,bool solid,int shape,bool thinWood);
    enum Item { Sofa, Estante, Mesa, Pia, Fogao, Geladeira, Cama, Armario, Lavanderia, Oficina, Banheiro, Bar, Vazio }
    static readonly Item[][] layouts={
        new[]{Item.Sofa,Item.Mesa,Item.Estante,Item.Pia},
        new[]{Item.Pia,Item.Fogao,Item.Geladeira,Item.Mesa},
        new[]{Item.Sofa,Item.Cama,Item.Estante,Item.Banheiro},
        new[]{Item.Lavanderia,Item.Mesa,Item.Armario,Item.Banheiro},
        new[]{Item.Oficina,Item.Armario,Item.Estante,Item.Mesa},
        new[]{Item.Sofa,Item.Cama,Item.Estante,Item.Armario},
        new[]{Item.Bar,Item.Pia,Item.Mesa,Item.Geladeira},
        new[]{Item.Mesa,Item.Cama,Item.Armario,Item.Banheiro}
    };
    static readonly string[] Fabrics={"5E746B","527081","985743","A47B49","6D5C73","8C7764","81936D","BB815B"};
    static readonly string[] Woods={"5A4033","795742","977553","685042"};

    public static void Furnish(Piece part,float floor,int layout,int floorIndex,float width,float length,int front,int windowSide,System.Random random,RoomDetails art){
        var items=layouts[layout];
        int shuffle=random.Next(4);
        float aisle=width*.5f-2.55f;
        string textile=Fabrics[(layout+random.Next(Fabrics.Length))%Fabrics.Length];
        string wood=Woods[random.Next(Woods.Length)];
        for(int i=0;i<4;i++){
            int bay=i^(shuffle&2);
            float side=bay<2?-1:1, depth=bay%2==0?front:-front;
            float jitter=((float)random.NextDouble()-.5f)*.10f;
            bool rear=bay%2==1;
            float x=side*(aisle+jitter),z=depth*(rear?length*.5f-1.65f:1.46f);
            if(length<10)z=depth*1.52f;
            if(items[i]==Item.Mesa)x-=side*.38f;
            if(rear&&length>=10&&floorIndex==0)x+=side*.18f;
            // The lower flight changes sides on each storey. Never place furniture on its opening.
            bool againstWall=floorIndex==0&&side>0&&length>=10&&windowSide<0;
            if(againstWall&&items[i]!=Item.Mesa&&items[i]!=Item.Bar)x=width*.5f-.83f;
            art.floors.Shade(new Vector3(x,0,z),new Vector3(.87f,0,items[i]==Item.Geladeira?.8f:1.84f));
            void Round(float a,float b,float c,float diameter,float h,string color,float angle=0)=>
                art.Add(new Vector3(x+side*a,floor+b,z+depth*c),new Vector3(diameter,h,diameter),color,2,angle);

            void Box(float a,float b,float c,float w,float h,float d,string color,bool solid=false,int form=0)=>
                part(new Vector3(x+side*a,floor+b,z+depth*c),new Vector3(w,h,d),color,solid,form,solid&&color==wood&&Mathf.Min(w,h,d)<=.12f);
            void Legs(float w,float d,float h,string color){
                for(int m=-1;m<=1;m+=2)for(int n=-1;n<=1;n+=2)Box(m*w/2,h/2,n*d/2,.08f,h,.08f,color);
            }
            switch(items[i]){
                case Item.Sofa:
                    Box(-.05f,.016f,0,1.74f,.022f,2.32f,layout%2==0?"88624A":"526975");
                    for(int line=-1;line<=1;line+=2)Box(-.05f,.031f,line*1.06f,1.67f,.012f,.055f,"D8C295");
                    Box(0,.25f,0,.85f,.50f,2.04f,textile,true,1);
                    Box(.35f,.68f,0,.18f,.82f,2.07f,textile,true,1);
                    for(int m=-1;m<=1;m+=2){
                        Box(0,.53f,m*.43f,.68f,.13f,.81f,textile,false,1);
                        Box(-.02f,.65f,m*.92f,.76f,.28f,.19f,textile,false,1);
                        Box(.146f,.774f,m*.56f,.20f,.36f,.41f,m>0?"CC9D5C":"C9B6A0",false,1);
                        Box(.01f,.07f,m*.83f,.76f,.14f,.11f,wood);
                    }
                    // A folded throw over one arm, with the fringe hanging outside the seat.
                    Box(-.09f,.805f,.92f,.46f,.034f,.24f,"E1C7A5");
                    Box(-.09f,.58f,1.046f,.46f,.46f,.024f,"E1C7A5");
                    for(int stripe=0;stripe<2;stripe++)
                        Box(-.09f,.414f+stripe*.055f,1.061f,.46f,.023f,.009f,"985743");
                    Box(-.428f,.16f,0,.018f,.085f,1.94f,wood);
                    break;
                case Item.Estante:
                    if(layout!=4){
                        for(int book=0;book<5;book++)Box(-.12f,.80f,book*.058f-.746f,.18f,.26f,.052f,book%2==0?"A45336":"69786B");
                    }
                    for(int k=-1;k<=1;k++){
                        Box(-.204f,.31f,k*.48f,.034f,.39f,.45f,wood);
                        Box(-.229f,.41f,k*.48f,.035f,.035f,.14f,"B49871");
                    }
                    Box(.10f,.29f,0,.58f,.58f,1.57f,wood,true);
                    Box(.10f,.61f,0,.64f,.10f,1.66f,wood);
                    if(layout!=4){
                        Box(.15f,.94f,0,.39f,.54f,.89f,"26272A",true);
                        Box(-.05f,.95f,0,.024f,.42f,.75f,"3B5158");
                        // Sunset skyline on the screen, inset from the bezel.
                        Box(-.065f,.84f,0,.009f,.17f,.71f,"506F83");
                        for(int block=0;block<6;block++){
                            float h=.06f+.033f*((block*5+floorIndex+shuffle)%5);
                            Box(-.072f,.754f+h/2,block*.112f-.28f,.008f,h,.105f,"24282E");
                        }
                        Box(-.069f,1.066f,.21f,.012f,.085f,.088f,"ECA974");
                        Box(-.078f,.706f,.34f,.02f,.018f,.024f,"B24B3A");
                        Box(.14f,.685f,0,.43f,.07f,.34f,"242424");
                    }else{
                        for(int j=0;j<4;j++)Box(.09f,.78f,(j-1.5f)*.18f,.24f,.24f+j*.03f,.14f,Fabrics[(layout+j)%Fabrics.Length]);
                        Box(.12f,.79f,-.55f,.27f,.26f,.26f,"AD7751");
                    }
                    break;
                case Item.Mesa:
                    Legs(.66f,1.07f,.78f,wood);
                    Box(0,.81f,0,.82f,.09f,1.25f,wood,true);
                    Box(0,.86f,.01f,.68f,.025f,.51f,textile);
                    Round(-.07f,.89f,.07f,.32f,.034f,"F2E9CF");
                    Round(-.07f,.91f,.07f,.24f,.008f,"83A2A2");
                    Round(.18f,.95f,.36f,.11f,.18f,"B76D44");
                    Box(-.25f,.887f,.03f,.023f,.015f,.22f,"ABB4B1");
                    Box(.12f,.422f,-.89f,.42f,.11f,.40f,wood,true);
                    Box(.12f,.703f,-1.06f,.43f,.46f,.09f,wood,true);
                    for(int m=-1;m<=1;m+=2)for(int n=-1;n<=1;n+=2)
                        Box(.12f+m*.16f,.19f,-.89f+n*.145f,.06f,.38f,.06f,wood);
                    Box(.12f,.743f,-1.109f,.35f,.235f,.02f,textile);
                    Round(.18f,1.042f,.36f,.084f,.006f,"44372E");
                    Box(.18f,.95f,.428f,.04f,.082f,.058f,"B76D44");
                    break;
                case Item.Pia:
                    Box(.12f,.42f,0,.59f,.84f,1.68f,"CBC4AD",true);
                    Box(-.19f,.47f,-.43f,.025f,.60f,.76f,textile);
                    Box(-.19f,.47f,.43f,.025f,.60f,.76f,"B4B09D");
                    Box(.11f,.86f,0,.65f,.09f,1.77f,"8E9B9B");
                    Box(.09f,.91f,.20f,.40f,.016f,.54f,"546568");
                    Box(.32f,1.02f,.20f,.04f,.23f,.046f,"D0D7CE");
                    Box(.23f,1.13f,.20f,.21f,.045f,.046f,"D0D7CE");
                    Round(.12f,.99f,-.55f,.13f,.16f,"C99B49");
                    for(int k=-1;k<=1;k+=2)Box(-.22f,.66f,k*.21f,.04f,.037f,.23f,"524743");
                    Box(.415f,1.16f,0,.045f,.55f,1.76f,"689C99");
                    for(int j=-3;j<=3;j++)Box(.388f,1.16f,j*.25f,.01f,.55f,.012f,"DFDFCA");
                    Box(.388f,1.16f,0,.01f,.012f,1.75f,"DFDFCA");
                    Box(.145f,1.089f,.2f,.04f,.09f,.046f,"D0D7CE");
                    Box(-.012f,.924f,-.49f,.113f,.038f,.19f,"D9B87F");
                    Box(-.013f,.947f,-.49f,.115f,.012f,.19f,"345D46");
                    Box(-.248f,.51f,-.22f,.018f,.35f,.19f,"F2E9CF");
                    Box(-.26f,.39f,-.22f,.009f,.03f,.19f,textile);
                    break;
                case Item.Fogao:
                    Box(.15f,.43f,0,.59f,.86f,.70f,"E2D8BD",true);
                    Box(-.16f,.42f,0,.034f,.33f,.60f,"373934");
                    Box(-.20f,.60f,0,.06f,.04f,.50f,"666965");
                    for(int m=-1;m<=1;m+=2)for(int n=-1;n<=1;n+=2)Box(.15f+m*.14f,.88f,n*.18f,.17f,.036f,.17f,"30332F");
                    Round(.17f,.98f,.16f,.24f,.16f,"89999A");
                    Round(.17f,1.07f,.16f,.25f,.025f,"C6C6BA");
                    Round(.17f,1.10f,.16f,.055f,.052f,"30332F");
                    Box(.17f,1,-.02f,.048f,.045f,.22f,"30332F");
                    for(int knob=0;knob<4;knob++)Box(-.17f,.753f,-.21f+knob*.14f,.05f,.055f,.055f,"30332F");
                    Round(.13f,1.049f,-.63f,.115f,.27f,"547260");
                    Round(.13f,1.207f,-.63f,.054f,.055f,"E2B454");
                    Round(.13f,1.04f,-.63f,.119f,.105f,"E8DEC8");
                    Box(.17f,.88f,-.64f,.43f,.07f,.44f,wood);
                    Box(.17f,.38f,-.64f,.36f,.78f,.39f,wood,true);
                    break;
                case Item.Geladeira:
                    Box(.16f,.85f,0,.65f,1.7f,.75f,"DED9C6",true,1);
                    Box(-.17f,.75f,.06f,.018f,.22f,.15f,"E9DCAB");
                    Box(-.19f,.83f,.06f,.024f,.05f,.05f,"B24B3A");
                    Box(-.17f,1.33f,0,.022f,.025f,.77f,"797B72");
                    Box(-.21f,1.19f,-.22f,.051f,.19f,.052f,"5F6966");
                    Box(-.21f,1.44f,-.22f,.051f,.10f,.052f,"5F6966");
                    Box(-.18f,1.04f,.19f,.019f,.13f,.11f,"D39F5B");
                    break;
                case Item.Cama:
                    Box(-.39f,.36f,-.45f,.15f,.38f,.77f,textile,false,1);
                    for(int fold=0;fold<3;fold++)
                        Box(-.466f,.25f,-.33f-fold*.08f,.014f,.042f,.035f,"E1C7A5");
                    Legs(.81f,1.65f,.22f,wood);
                    Box(0,.28f,0,.97f,.18f,2.02f,wood,true);
                    Box(0,.42f,0,.94f,.19f,1.97f,"C8B99E",false,1);
                    Box(0,.54f,-.31f,.95f,.10f,1.31f,textile,false,1);
                    for(int band=0;band<3;band++)Box(0,.594f,.12f-band*.09f,.86f,.012f,.04f,"E1C7A5");
                    Box(0,.57f,.63f,.63f,.14f,.32f,"E9D8BB",false,1);
                    Box(0,.48f,1.01f,1.01f,.83f,.095f,wood,true);
                    // Inlaid headboard and folded quilt at the foot.
                    Box(0,.744f,.954f,.86f,.208f,.025f,textile);
                    for(int tuck=-1;tuck<=1;tuck++)Box(tuck*.25f,.75f,.937f,.033f,.033f,.02f,"B9A78A");
                    Box(0,.625f,-.746f,.93f,.074f,.322f,"E9D8BB",false,1);
                    Box(0,.666f,-.82f,.93f,.012f,.048f,textile);
                    break;
                case Item.Armario:
                    Box(.14f,.91f,0,.63f,1.82f,1.16f,wood,true);
                    for(int m=-1;m<=1;m+=2){
                        Box(-.187f,1.01f,m*.287f,.028f,1.51f,.54f,wood);
                        Box(-.22f,.99f,m*.061f,.043f,.16f,.042f,"B9A78A");
                    }
                    Box(.14f,1.83f,0,.69f,.07f,1.23f,wood);
                    for(int drawer=0;drawer<2;drawer++){
                        Box(-.208f,.395f+drawer*.221f,0,.028f,.208f,1.096f,wood);
                        Box(-.237f,.44f+drawer*.221f,0,.032f,.026f,.22f,"B9A78A");
                    }
                    Box(-.211f,1.353f,.286f,.026f,.652f,.405f,"9DBFC6");
                    Box(.14f,1.984f,-.22f,.47f,.232f,.598f,textile);
                    Box(.14f,2.088f,-.22f,.49f,.053f,.62f,"C8B99E");
                    break;
                case Item.Lavanderia:
                    Box(.12f,.46f,.40f,.62f,.92f,.70f,"D4D0BE",true);
                    Box(.11f,.94f,.40f,.63f,.048f,.71f,"8C9894");
                    Box(.14f,.48f,-.48f,.64f,.97f,.73f,"B0ADA0",true);
                    Box(.15f,1.01f,-.48f,.70f,.13f,.80f,"AEAEA4");
                    Box(.14f,1.09f,-.48f,.45f,.03f,.54f,"6B7772");
                    Box(.18f,1.14f,.40f,.23f,.31f,.24f,textile);
                    Box(.18f,1.326f,.40f,.12f,.068f,.13f,"B24B3A");
                    Box(.06f,1.137f,.40f,.018f,.134f,.174f,"F2E9CF");
                    Box(-.199f,.787f,.40f,.025f,.124f,.64f,"546568");
                    for(int dial=0;dial<3;dial++)Box(-.221f,.79f,.23f+dial*.16f,.032f,.061f,.061f,"D4D0BE");
                    Box(.35f,1.25f,-.48f,.048f,.35f,.044f,"D0D7CE");
                    Box(.246f,1.42f,-.48f,.252f,.04f,.044f,"D0D7CE");
                    Box(.12f,1.38f,-.48f,.04f,.11f,.044f,"D0D7CE");
                    break;
                case Item.Banheiro:
                    Box(.28f,.96f,0,.12f,1.92f,2.12f,"709A99",true);
                    for(int j=-3;j<=3;j++)Box(.211f,.96f,j*.29f,.012f,1.92f,.016f,"D9E0D5");
                    for(int j=0;j<6;j++)Box(.21f,.16f+j*.31f,0,.014f,.013f,2.11f,"D9E0D5");
                    Box(.12f,.76f,-.5f,.18f,.53f,.46f,"DDDCCE",true,1);
                    Round(-.16f,.23f,-.5f,.44f,.44f,"E9E9DC");
                    Round(-.16f,.46f,-.5f,.47f,.058f,"CAD0C6");
                    Box(-.06f,.42f,.51f,.51f,.84f,.70f,"674D3C",true);
                    Box(-.06f,.87f,.51f,.6f,.11f,.79f,"EAE6DA",false,1);
                    Round(-.06f,.93f,.51f,.35f,.025f,"8EABA9");
                    Box(.164f,1.45f,.51f,.065f,.81f,.66f,"394445");
                    Box(.119f,1.45f,.51f,.028f,.72f,.58f,"9DBFC6");
                    Box(.122f,1.003f,.51f,.044f,.16f,.04f,"8E9B9B");
                    Box(.054f,1.08f,.51f,.155f,.04f,.04f,"8E9B9B");
                    Box(-.107f,.952f,.765f,.115f,.047f,.082f,"F2E9CF");
                    Box(.157f,1.494f,-.46f,.066f,.036f,.56f,"D0D7CE");
                    Box(.117f,1.284f,-.46f,.026f,.457f,.397f,textile);
                    Box(.098f,1.085f,-.46f,.014f,.04f,.397f,"E1C7A5");
                    break;
                case Item.Bar:
                    Box(0,.48f,0,.67f,.96f,1.94f,wood,true);
                    Box(0,1,0,.79f,.08f,2.08f,"433B37",true);
                    for(int n=0;n<7;n++){
                        string glass=n%2==0?"345D46":"98482F";
                        Round(.17f,1.16f,n*.19f-.65f,.091f,.24f,glass);
                        Round(.17f,1.32f,n*.19f-.65f,.041f,.10f,glass);
                        Round(.17f,1.155f,n*.19f-.65f,.096f,.085f,"D9B87F");
                    }
                    break;
                case Item.Oficina:
                    Legs(.63f,1.48f,.89f,wood);
                    Box(.10f,.90f,0,.69f,.12f,1.68f,wood,true);
                    Box(.38f,1.24f,0,.10f,.61f,1.58f,"8F7454");
                    for(int j=0;j<5;j++)Box(.31f,1.22f+(j%2)*.10f,(j-2)*.22f,.06f,.28f,.05f,"514D41");
                    Box(-.08f,1.02f,.51f,.31f,.16f,.38f,"9E5840");
                    Box(.07f,.36f,-.30f,.48f,.42f,.72f,textile,true);
                    break;
            }
        }
    }
}
}
