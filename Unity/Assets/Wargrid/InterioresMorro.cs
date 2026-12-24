using UnityEngine;

namespace Wargrid {
static class InterioresMorro {
    public delegate void Piece(Vector3 center,Vector3 size,string color,bool solid);
    enum Item { Sofa, Estante, Mesa, Pia, Fogao, Geladeira, Cama, Armario, Lavanderia, Oficina, Vazio }
    static readonly Item[][] layouts={
        new[]{Item.Sofa,Item.Estante,Item.Mesa,Item.Pia},
        new[]{Item.Pia,Item.Fogao,Item.Geladeira,Item.Mesa},
        new[]{Item.Cama,Item.Armario,Item.Estante,Item.Vazio},
        new[]{Item.Lavanderia,Item.Armario,Item.Mesa,Item.Vazio},
        new[]{Item.Oficina,Item.Estante,Item.Armario,Item.Vazio},
        new[]{Item.Sofa,Item.Estante,Item.Cama,Item.Armario},
        new[]{Item.Lavanderia,Item.Pia,Item.Geladeira,Item.Mesa},
        new[]{Item.Cama,Item.Mesa,Item.Armario,Item.Lavanderia}
    };
    static readonly string[] Fabrics={"5E746B","527081","985743","A47B49","6D5C73","8C7764","81936D","BB815B"};
    static readonly string[] Woods={"5A4033","795742","977553","685042"};

    public static void Furnish(Piece part,float floor,int layout,int floorIndex,float width,System.Random random){
        var items=layouts[layout];
        int shuffle=random.Next(4);
        float aisle=Mathf.Clamp(width*.215f,2.12f,2.62f);
        string textile=Fabrics[(layout+random.Next(Fabrics.Length))%Fabrics.Length];
        string wood=Woods[random.Next(Woods.Length)];
        for(int i=0;i<4;i++){
            int bay=i^shuffle;
            float side=bay<2?-1:1, depth=bay%2==0?-1:1;
            float x=side*(aisle+((float)random.NextDouble()-.5f)*.10f),z=depth*1.28f;
            void Box(float a,float b,float c,float w,float h,float d,string color,bool solid=false)=>
                part(new Vector3(x+side*a,floor+b,z+depth*c),new Vector3(w,h,d),color,solid);
            void Legs(float w,float d,float h,string color){
                for(int m=-1;m<=1;m+=2)for(int n=-1;n<=1;n+=2)Box(m*w/2,h/2,n*d/2,.08f,h,.08f,color);
            }
            switch(items[i]){
                case Item.Sofa:
                    Box(0,.25f,0,.85f,.50f,2.04f,textile,true);
                    Box(.35f,.68f,0,.18f,.82f,2.07f,textile,true);
                    for(int m=-1;m<=1;m+=2){
                        Box(0,.53f,m*.43f,.68f,.13f,.81f,textile);
                        Box(-.02f,.65f,m*.92f,.76f,.28f,.19f,textile);
                        Box(.22f,.79f,m*.51f,.16f,.34f,.39f,m>0?"CC9D5C":"C9B6A0");
                        Box(.01f,.07f,m*.83f,.76f,.14f,.11f,wood);
                    }
                    break;
                case Item.Estante:
                    Box(.10f,.29f,0,.58f,.58f,1.57f,wood,true);
                    Box(.10f,.61f,0,.64f,.10f,1.66f,wood);
                    if(floorIndex%2==0){
                        Box(.15f,.94f,0,.39f,.54f,.89f,"26272A",true);
                        Box(-.05f,.95f,0,.024f,.42f,.75f,"3B5158");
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
                    Box(-.07f,.91f,.07f,.35f,.07f,.33f,"B8B5A4");
                    Box(.12f,.25f,-.89f,.42f,.11f,.40f,wood,true);
                    Box(.12f,.51f,-1.06f,.43f,.46f,.09f,wood,true);
                    for(int m=-1;m<=1;m+=2)Box(.12f+m*.16f,.10f,-.89f,.06f,.20f,.32f,wood);
                    break;
                case Item.Pia:
                    Box(.12f,.42f,0,.59f,.84f,1.68f,"CBC4AD",true);
                    Box(-.19f,.47f,-.43f,.025f,.60f,.76f,textile);
                    Box(-.19f,.47f,.43f,.025f,.60f,.76f,"B4B09D");
                    Box(.11f,.86f,0,.65f,.09f,1.77f,"8E9B9B");
                    Box(.09f,.91f,.20f,.40f,.016f,.54f,"546568");
                    Box(.32f,1.02f,.20f,.04f,.23f,.046f,"D0D7CE");
                    Box(.23f,1.13f,.20f,.21f,.045f,.046f,"D0D7CE");
                    Box(.12f,.97f,-.55f,.13f,.16f,.14f,"C99B49");
                    break;
                case Item.Fogao:
                    Box(.15f,.43f,0,.59f,.86f,.70f,"E2D8BD",true);
                    Box(-.16f,.42f,0,.034f,.33f,.60f,"373934");
                    Box(-.20f,.60f,0,.06f,.04f,.50f,"666965");
                    for(int m=-1;m<=1;m+=2)for(int n=-1;n<=1;n+=2)Box(.15f+m*.14f,.88f,n*.18f,.17f,.036f,.17f,"30332F");
                    Box(.17f,.98f,.16f,.24f,.16f,.24f,"89999A");
                    Box(.17f,.88f,-.64f,.43f,.07f,.44f,wood);
                    Box(.17f,.38f,-.64f,.36f,.78f,.39f,wood,true);
                    break;
                case Item.Geladeira:
                    Box(.16f,.85f,0,.65f,1.7f,.75f,"DED9C6",true);
                    Box(-.17f,1.33f,0,.022f,.025f,.77f,"797B72");
                    Box(-.21f,1.19f,-.22f,.051f,.19f,.052f,"5F6966");
                    Box(-.21f,1.44f,-.22f,.051f,.10f,.052f,"5F6966");
                    Box(-.18f,1.04f,.19f,.019f,.13f,.11f,"D39F5B");
                    break;
                case Item.Cama:
                    Legs(.81f,1.65f,.22f,wood);
                    Box(0,.28f,0,.97f,.18f,2.02f,wood,true);
                    Box(0,.42f,0,.94f,.19f,1.97f,"C8B99E");
                    Box(0,.54f,-.31f,.95f,.10f,1.31f,textile);
                    Box(0,.57f,.63f,.63f,.14f,.32f,"E9D8BB");
                    Box(0,.48f,1.01f,1.01f,.83f,.095f,wood,true);
                    break;
                case Item.Armario:
                    Box(.14f,.91f,0,.63f,1.82f,1.16f,wood,true);
                    for(int m=-1;m<=1;m+=2){
                        Box(-.187f,1.01f,m*.287f,.028f,1.51f,.54f,wood);
                        Box(-.22f,.99f,m*.061f,.043f,.16f,.042f,"B9A78A");
                    }
                    Box(.14f,1.83f,0,.69f,.07f,1.23f,wood);
                    break;
                case Item.Lavanderia:
                    Box(.12f,.46f,.40f,.62f,.92f,.70f,"D4D0BE",true);
                    Box(.11f,.94f,.40f,.63f,.048f,.71f,"8C9894");
                    Box(.14f,.48f,-.48f,.64f,.97f,.73f,"B0ADA0",true);
                    Box(.15f,1.01f,-.48f,.70f,.13f,.80f,"AEAEA4");
                    Box(.14f,1.09f,-.48f,.45f,.03f,.54f,"6B7772");
                    Box(.18f,1.14f,.40f,.23f,.31f,.24f,textile);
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
