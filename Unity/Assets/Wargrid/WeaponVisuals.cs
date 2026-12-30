using UnityEngine;
using System.Collections.Generic;

namespace Wargrid {
internal static class WeaponVisuals {
    internal const string ReloadMagazineName="Carregador removível";
    public static Transform ReloadMagazine(Transform model){
        for(int i=0;i<model.childCount;i++){
            var child=model.GetChild(i);
            if(child.name==ReloadMagazineName)return child;
        }
        return null;
    }

    static Mesh shellMesh;

    public static Transform Build(Morro map,Transform parent,int slot,WeaponSpec spec=null,GameObject prefab=null){
        spec??=Magazine.DefaultSpec(slot);
        var art=BuildImported(spec.Name,parent,prefab,map.Paint)??WeaponHeroArt.Build(spec.Name,parent,map.Paint);
        return art?art:BuildArsenalWeapon(map,parent,spec);
    }

    internal static bool UsesImport(string name,GameObject prefab){
        if(!prefab)return false;
        if(name!="AK-47")return true;
        var renderer=prefab.GetComponentInChildren<Renderer>(true);
        var mat=renderer?renderer.sharedMaterial:null;
        return mat&&(mat.mainTexture||!mat.HasProperty("_Color")||mat.color.grayscale<.72f);
    }

    internal static Transform BuildImported(string name,Transform parent,GameObject prefab,System.Func<string,Material> paint){
        if(!prefab)return null;
        // The untextured AK is a single mesh. The local version has a separate
        // magazine and a grip authored in the same coordinates as the other rifles.
        if(!UsesImport(name,prefab))return WeaponHeroArt.Build(name,parent,paint);
        // The imported silhouettes are X-long; the character's prop points along +Z.
        // Keep the imported rotation intact beneath the gameplay/preview root.
        var (yaw,scale,grip)=name switch {
            "AK-47"=>(180f,.78f,new Vector3(0f,-.095f,.150f)),
            "MAC-10"=>(90f,.35f,new Vector3(.010f,.115f,0f)),
            "MP9"=>(-90f,.56f,new Vector3(.100f,-.045f,0f)),
            "MP7"=>(90f,.65f,new Vector3(-.025f,-.090f,0f)),
            "MP5-SD"=>(-90f,.72f,new Vector3(-.255f,-.045f,0f)),
            "UMP-45"=>(90f,.66f,new Vector3(.065f,-.025f,0f)),
            "P90"=>(-90f,.52f,new Vector3(.080f,-.130f,0f)),
            "PP-Bizon"=>(90f,.68f,new Vector3(.135f,-.065f,0f)),
            _=>(0f,1f,Vector3.zero)
        };
        var root=new GameObject(name).transform;
        root.SetParent(parent,false);
        var mesh=Object.Instantiate(prefab,root,false).transform;
        mesh.name=prefab.name;
        // Some FBX exports contain a white placeholder instead of a diffuse map.
        // Keep authored materials and share the map palette for missing finishes.
        foreach(var renderer in mesh.GetComponentsInChildren<Renderer>(true)){
            var slots=renderer.sharedMaterials;
            bool changed=false;
            for(int i=0;i<slots.Length;i++){
                var m=slots[i];
                if(m&&m.shader.isSupported&&m.shader.name!="Hidden/InternalErrorShader"){
                    if(m.mainTexture&&m.mainTexture.width>4)continue;
                    if(m.HasProperty("_Color")&&m.color.grayscale<.72f)continue;
                }
                slots[i]=paint(i%2==0?"323A42":"535C63");
                changed=true;
            }
            if(changed)renderer.sharedMaterials=slots;
        }
        var align=Quaternion.Euler(0f,yaw,0f);
        mesh.localRotation=align*mesh.localRotation;
        mesh.localScale*=scale;
        mesh.localPosition=new Vector3(0f,-.046f,-.060f)+align*((mesh.localPosition-grip)*scale);
        return root;
    }

    static Transform BuildArsenalWeapon(Morro map,Transform parent,WeaponSpec spec){
        var root=new GameObject(spec.Name).transform;
        root.SetParent(parent,false);
        const string dark="222933",metal="687783",edge="AFC8D1";
        void Part(string label,Vector3 center,Vector3 size,string paint,float pitch=0f){
            var piece=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
            piece.transform.SetParent(root,false);
            piece.transform.localPosition=center;piece.transform.localScale=size;
            piece.transform.localRotation=Quaternion.Euler(pitch,0,0);
            if(!shellMesh)shellMesh=MakeShell();
            piece.GetComponent<MeshFilter>().sharedMesh=shellMesh;
            piece.GetComponent<MeshRenderer>().sharedMaterial=map.Paint(paint);
        }
        if(spec.IsMelee){
            Part("Cabo",new(0,0,-.015f),new(.052f,.053f,.15f),dark);
            Part("Guarda",new(0,0,.060f),new(.10f,.035f,.032f),metal);
            Part("Lâmina",new(0,0,.177f),new(.064f,.015f,.225f),edge);
            Part("Ponta",new(.007f,0,.279f),new(.039f,.013f,.068f),metal);
            return root;
        }
        var group=spec.Group;
        bool pistol=group==WeaponGroup.Pistols,smg=group==WeaponGroup.Smgs;
        bool sniper=group==WeaponGroup.Snipers,shotgun=group==WeaponGroup.Shotguns,heavy=group==WeaponGroup.MachineGuns;
        float front=group switch{WeaponGroup.Pistols=>.18f,WeaponGroup.Smgs=>.29f,WeaponGroup.Snipers=>.54f,WeaponGroup.Shotguns=>.47f,WeaponGroup.MachineGuns=>.45f,_=>.40f};
        bool extended=spec.Name=="M4A1-S"||spec.Name=="MP5-SD"||spec.Name=="USP-S";
        float width=pistol?.071f:heavy?.135f:.101f;
        string frame=group switch{WeaponGroup.Pistols=>"566174",WeaponGroup.Smgs=>"426873",WeaponGroup.Snipers=>"73765E",WeaponGroup.Shotguns=>"805645",WeaponGroup.MachineGuns=>"625F54",_=>"4F6551"};
        if(spec.Name=="AK-47")frame="9C6240";
        float length=front*(pistol?1.22f:.88f);
        Part("Empunhadura",new(0,-.042f,-.026f),new(.056f,.135f,.074f),dark,-14);
        Part("Corpo",new(0,.064f,length*.38f),new(width,.085f,length),frame);
        Part("Cobertura",new(0,.112f,length*.39f),new(width*.91f,.038f,length*.84f),metal);
        Part("Ponteira",new(0,.075f,front),new(extended?.055f:.046f,.047f,extended?.17f:.096f),dark);
        if(!pistol){
            float back=smg?-.15f:sniper?-.24f:-.19f;
            Part("Apoio traseiro",new(0,.054f,back),new(width*.80f,.078f,Mathf.Abs(back)*1.22f),frame);
            Part("Extremidade",new(0,.041f,back*1.57f),new(width*.85f,.116f,.04f),dark);
            if(shotgun)Part("Apoio frontal",new(0,.018f,.259f),new(.095f,.046f,.174f),frame);
            else Part("Caixa inferior",new(0,-.041f,smg?.075f:.122f),new(heavy?.14f:.071f,heavy?.135f:.155f,heavy?.152f:.081f),dark,heavy?0f:12f);
        }
        if(sniper||spec.Name=="AUG"||spec.Name=="SG 553")Part("Visor",new(0,.173f,.084f),new(.071f,.065f,sniper?.222f:.109f),dark);
        if(spec.Name=="R8 Revolver")Part("Volume central",new(0,.055f,.056f),new(.092f,.09f,.09f),metal);
        for(int side=-1;side<=1;side+=2)
            Part("Detalhe de cor",new(side*width*.48f,.067f,length*.40f),new(.009f,.020f,length*.32f),edge);
        return root;
    }

    static Mesh MakeShell(){
        const float outer=.5f, inset=.31f, cap=.42f;
        var profile=new[]{new Vector2(-inset,-outer),new Vector2(inset,-outer),new Vector2(outer,-inset),new Vector2(outer,inset),new Vector2(inset,outer),new Vector2(-inset,outer),new Vector2(-outer,inset),new Vector2(-outer,-inset)};
        var vertices=new List<Vector3>();
        var triangles=new List<int>();
        Vector3 At(int i,float z,float scale)=>new(profile[i].x*scale,profile[i].y*scale,z);
        void Face(params Vector3[] face){
            int start=vertices.Count;
            vertices.AddRange(face);
            for(int i=1;i<face.Length-1;i++){
                triangles.Add(start);triangles.Add(start+i);triangles.Add(start+i+1);
            }
        }
        for(int i=0;i<profile.Length;i++){
            int j=(i+1)%profile.Length;
            Face(At(i,-cap,1),At(j,-cap,1),At(j,cap,1),At(i,cap,1));
            Face(At(i,-outer,.82f),At(j,-outer,.82f),At(j,-cap,1),At(i,-cap,1));
            Face(At(i,cap,1),At(j,cap,1),At(j,outer,.82f),At(i,outer,.82f));
        }
        var front=new Vector3[profile.Length];var back=new Vector3[profile.Length];
        for(int i=0;i<profile.Length;i++){
            front[i]=At(i,outer,.82f);
            back[profile.Length-1-i]=At(i,-outer,.82f);
        }
        Face(front);Face(back);
        var mesh=new Mesh{name="Casco chanfrado Wargrid",hideFlags=HideFlags.DontSave};
        mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
        return mesh;
    }
}
}
