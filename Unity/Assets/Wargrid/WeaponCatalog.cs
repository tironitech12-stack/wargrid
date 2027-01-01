namespace Wargrid {
internal enum WeaponGroup { Pistols, Rifles, Smgs, Snipers, Shotguns, MachineGuns, Melee }

internal sealed class WeaponSpec {
    public readonly string Name;
    public readonly WeaponGroup Group;
    public readonly int Capacity, Reserve, Damage;
    public readonly float Interval, Reload, Spread;
    public readonly int Pellets;
    public bool IsMelee=>Group==WeaponGroup.Melee;
    public bool Automatic=>Group==WeaponGroup.Rifles||Group==WeaponGroup.Smgs||Group==WeaponGroup.MachineGuns||Name=="CZ75-Auto";
    public string TriggerLabel=>IsMelee?"CORPO A CORPO":Automatic?"AUTOMÁTICO":Pellets>1?"TIRO COM MÚLTIPLOS PROJÉTEIS":"SEMI-AUTOMÁTICO";
    public float Kick=>GroupKick*(Name switch{
        "AK-47"=>1.14f,"M4A1-S"=>.81f,"M4A4"=>.91f,"FAMAS"=>.87f,
        "Nova"=>1.14f,"Sawed-Off"=>1.26f,"XM1014"=>.86f,"MP5-SD"=>.8f,
        "MP9"=>.89f,"P90"=>.91f,"AWP"=>1.14f,"M249"=>1.09f,
        _=>1f
    });
    float GroupKick=>Group switch {
        WeaponGroup.Melee=>0f,
        WeaponGroup.Snipers=>1.25f+Damage*.008f,
        WeaponGroup.Shotguns=>1.15f+Damage*.022f,
        WeaponGroup.Pistols=>.35f+Damage*.018f,
        WeaponGroup.Smgs=>.32f+Damage*.013f,
        WeaponGroup.MachineGuns=>.60f+Damage*.013f,
        _=>.48f+Damage*.018f
    };

    public WeaponSpec(string name,WeaponGroup group,int capacity,int reserve,int damage,float interval,float reload,float spread,int pellets=1){
        Name=name;Group=group;Capacity=capacity;Reserve=reserve;Damage=damage;Interval=interval;Reload=reload;Spread=spread;Pellets=pellets;
    }
}

internal static class WeaponCatalog {
    const WeaponGroup P=WeaponGroup.Pistols,R=WeaponGroup.Rifles,S=WeaponGroup.Smgs,N=WeaponGroup.Snipers,H=WeaponGroup.Shotguns,M=WeaponGroup.MachineGuns;
    public static readonly string[] Labels={"PISTOLAS","RIFLES","SMGs","PRECISÃO","ESCOPETAS","METRALHADORAS"};
    public static readonly WeaponSpec[][] Groups={
        new WeaponSpec[]{
            new("Glock-18",P,20,100,24,.16f,1.55f,.016f), new("USP-S",P,12,36,31,.20f,1.60f,.010f),
            new("P2000",P,13,52,29,.18f,1.55f,.012f), new("P250",P,13,26,34,.19f,1.65f,.017f),
            new("Dual Berettas",P,30,90,22,.125f,2.15f,.025f), new("Five-SeveN",P,20,100,27,.15f,1.70f,.016f),
            new("Tec-9",P,18,90,28,.135f,1.75f,.024f), new("CZ75-Auto",P,12,12,25,.095f,2.05f,.026f),
            new("Desert Eagle",P,7,35,62,.34f,1.95f,.016f), new("R8 Revolver",P,8,8,78,.54f,2.25f,.012f)
        },new WeaponSpec[]{
            new("AK-47",R,30,90,36,.105f,2.15f,.015f), new("M4A4",R,30,90,30,.093f,2.10f,.012f),
            new("M4A1-S",R,20,80,32,.10f,2.15f,.010f), new("FAMAS",R,25,90,27,.091f,2.10f,.014f),
            new("Galil AR",R,35,90,28,.096f,2.17f,.018f), new("AUG",R,30,90,30,.103f,2.35f,.009f),
            new("SG 553",R,30,90,34,.112f,2.25f,.008f)
        },new WeaponSpec[]{
            new("MAC-10",S,30,100,21,.079f,1.72f,.027f), new("MP9",S,30,120,20,.070f,1.55f,.024f),
            new("MP7",S,30,120,24,.086f,1.82f,.017f), new("MP5-SD",S,30,120,23,.085f,1.90f,.015f),
            new("UMP-45",S,25,100,29,.104f,1.92f,.020f), new("P90",S,50,100,20,.071f,2.30f,.023f),
            new("PP-Bizon",S,64,120,19,.084f,2.10f,.025f)
        },new WeaponSpec[]{
            new("SSG 08",N,10,90,88,.85f,2.40f,.006f), new("AWP",N,5,30,135,1.17f,2.75f,.004f),
            new("G3SG1",N,20,90,60,.28f,2.70f,.010f), new("SCAR-20",N,20,90,57,.25f,2.50f,.009f)
        },new WeaponSpec[]{
            new("Nova",H,8,32,24,.83f,2.25f,.053f,9), new("XM1014",H,7,32,21,.35f,2.45f,.065f,9),
            new("MAG-7",H,5,32,26,.82f,2.10f,.049f,9), new("Sawed-Off",H,7,32,27,.89f,2.35f,.085f,9)
        },new WeaponSpec[]{
            new("M249",M,100,200,25,.081f,3.50f,.024f), new("Negev",M,150,200,22,.072f,4.00f,.022f)
        }
    };
    public static readonly WeaponSpec Knife=new("Faca",WeaponGroup.Melee,0,0,50,.48f,0f,0f);
}
}
