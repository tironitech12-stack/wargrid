using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wargrid {
internal static class WeaponHeroArt {
    const string Steel="3A4148", Black="202429", Edge="515A60", Polymer="303437", Wood="875333", WoodEdge="A47248", Olive="63715A", OliveDark="4B5745", Silver="808A90", Grip="292A2A", Lens="35484B";
    static Mesh tubeMesh;
    static readonly Dictionary<string,Material> finishes=new();
    static readonly Texture2D[] grain=new Texture2D[3];
    static Material Finish(string color,Func<string,Material> paint){
        if(finishes.TryGetValue(color,out var cached)&&cached)return cached;
        int kind=color==Wood||color==WoodEdge||color=="805333"?2:
            color==Polymer||color==Grip||color==Black||color=="22272C"||color=="303638"?1:0;
        if(!grain[kind]){
            const int n=128;
            var tex=grain[kind]=new Texture2D(n,n,TextureFormat.RGBA32,true);
            var rng=new System.Random(71+kind);
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float noise=(float)rng.NextDouble();
                float stripe=Mathf.PerlinNoise(x*.027f,y*.62f);
                float value=kind==2?.61f+.34f*stripe+.05f*noise:
                    kind==1?.72f+.24f*noise:.69f+.19f*stripe+.12f*noise;
                pixels[y*n+x]=new Color(value,value,value,1);
            }
            tex.SetPixels32(pixels);tex.Apply(true,true);
        }
        var mat=new Material(paint(color)){mainTexture=grain[kind]};
        mat.SetFloat("_Metallic",kind==0?.36f:.04f);
        mat.SetFloat("_Glossiness",kind==0?.42f:.23f);
        return finishes[color]=mat;
    }
    static readonly Dictionary<(string model,string piece),(Mesh mesh,Vector3 pivot)> contourMeshes=new();

    public static Transform Build(string name,Transform parent,Func<string,Material> paint){
        bool roster=WeaponRosterArt.HasModel(name);
        if(!roster&&name!="AK-47"&&name!="M4A1-S"&&name!="AWP"&&name!="Desert Eagle"&&name!="R8 Revolver")return null;
        var root=new GameObject(name).transform;
        root.SetParent(parent,false);

        void Profile(string label,string color,float width,params (float z,float y)[] outline)=>
            ProfileAt(label,color,width,0f,outline);

        void ProfileAt(string label,string color,float width,float x,params (float z,float y)[] outline){
            var key=(name,label);
            if(!contourMeshes.TryGetValue(key,out var entry)||!entry.mesh){
                var mesh=SideMesh(label,width,outline);
                var pivot=label==WeaponVisuals.ReloadMagazineName?mesh.bounds.center:Vector3.zero;
                if(pivot!=Vector3.zero){
                    var vertices=mesh.vertices;
                    for(int i=0;i<vertices.Length;i++)vertices[i]-=pivot;
                    mesh.vertices=vertices;mesh.RecalculateBounds();
                }
                contourMeshes[key]=entry=(mesh,pivot);
            }
            Piece(root,label,entry.mesh,Finish(color,paint)).localPosition=entry.pivot+Vector3.right*x;
        }
        void Tube(string label,string color,float z,float y,float length,float diameter,float x=0){
            if(!tubeMesh)tubeMesh=MakeTube();
            var part=Piece(root,label,tubeMesh,Finish(color,paint));
            part.localPosition=new Vector3(x,y,z);part.localScale=new Vector3(diameter,diameter,length);
        }
        void SidearmsFinish(){
            // Shallow exterior embellishments only. Keep the original grip and mounting silhouette.
            var (nose,side,high,topColor,lowerColor,padColor)=name switch {
                "Glock-18"=>(.174f,.034f,.091f,"535A63","363D45","24292E"),
                "USP-S"=>(.181f,.035f,.094f,"5B6570","393F47","242B2C"),
                "P2000"=>(.159f,.033f,.086f,"A3AFB5","59646D","343C3D"),
                "P250"=>(.151f,.036f,.081f,"707982","454D54","303333"),
                "Dual Berettas"=>(.203f,.038f,.080f,"A0A9B0","48505A","26282D"),
                "Five-SeveN"=>(.199f,.039f,.100f,"555E65","626D56","424B3B"),
                "Tec-9"=>(.226f,.043f,.105f,"626C72","454A4E","343739"),
                "CZ75-Auto"=>(.184f,.035f,.082f,"515961","48505A","343234"),
                "Desert Eagle"=>(.256f,.040f,.104f,"A6B0B6","69737A","383A3D"),
                "R8 Revolver"=>(.269f,.034f,.094f,"909CA2","596369","303437"),
                _=>(0f,0f,0f,"","","")
            };
            if(nose==0f)return;
            bool revolver=name=="R8 Revolver", tec=name=="Tec-9";
            bool heroGrip=revolver||name=="Desert Eagle";
            for(int sign=-1;sign<=1;sign+=2){
                void Trim(string label,string color,float x,params (float z,float y)[] outline)=>
                    ProfileAt(label,color,.004f,sign*x,outline);
                float start=revolver?.123f:tec?.040f:-.065f;
                float end=nose-.023f;
                Trim("Chanfrado superior",topColor,side-.001f,(start,high-.017f),(end-.013f,high-.017f),(end,high-.006f),(start+.008f,high-.006f));
                Trim("Faixa inferior",lowerColor,side*.92f,(.012f,.019f),(end-.022f,.020f),(end,.033f),(.020f,.030f));
                Trim("Textura da empunhadura",padColor,.027f,(-.083f,-.028f),(-.042f,-.027f),(-.057f,-.087f),(-.074f,-.101f),(-.094f,-.091f));
                for(int i=0;i<3;i++){
                    float z=-.077f+i*.011f;
                    if(revolver){
                        float y=.048f+i*.013f;
                        Trim("Relevo do tambor "+i,Black,.052f,(.015f,y),(.073f,y),(.083f,y+.005f),(.022f,y+.005f));
                    }else if(!tec){
                        Trim("Ranhura decorativa "+i,Black,side,(z,high-.041f),(z+.005f,high-.041f),(z+.010f,high-.020f),(z+.005f,high-.020f));
                    }else{
                        float front=.076f+i*.030f;
                        Trim("Inserto frontal "+i,Black,side,(front,.082f),(front+.018f,.082f),(front+.015f,.093f),(front+.003f,.093f));
                    }
                }
                if(heroGrip)Trim("Detalhe da empunhadura",Edge,.029f,(-.087f,-.064f),(-.075f,-.056f),(-.065f,-.064f),(-.078f,-.073f));
            }
        }
        void RifleFinish(){
            // These are decorative overlays in the character's art space, not functional parts.
            var (panelX,upperY,rear,front,accent,shade)=name switch {
                "AK-47"=>(.042f,.079f,-.132f,.148f,"626A70","2A3035"),
                "M4A4"=>(.045f,.093f,-.123f,.286f,"727A81","343B42"),
                "M4A1-S"=>(.040f,.081f,-.128f,.172f,"626D75","2A3239"),
                "FAMAS"=>(.048f,.089f,-.242f,.245f,"606870","363D43"),
                "Galil AR"=>(.047f,.078f,-.119f,.285f,"7C8075","353D39"),
                "SG 553"=>(.044f,.093f,-.121f,.305f,"77836D","3D4839"),
                "SSG 08"=>(.037f,.071f,-.124f,.309f,"859278","435041"),
                "AWP"=>(.046f,.065f,-.163f,.362f,"849575","435442"),
                "G3SG1"=>(.046f,.095f,-.125f,.325f,"7B8876","3A4540"),
                "SCAR-20"=>(.050f,.086f,-.128f,.362f,"BAA582","625746"),
                "Nova"=>(.046f,.071f,-.125f,.341f,"767E83","40484E"),
                "XM1014"=>(.047f,.082f,-.125f,.320f,"6D7780","404950"),
                "MAG-7"=>(.055f,.089f,-.121f,.247f,"7E8991","424B54"),
                "Sawed-Off"=>(.053f,.065f,-.119f,.205f,"B27A51","694831"),
                "M249"=>(.062f,.094f,-.123f,.361f,"95977C","535B4B"),
                "Negev"=>(.059f,.105f,-.121f,.330f,"818C94","444F57"),
                _=>(0f,0f,0f,0f,"","")
            };
            if(front==0f)return;
            for(int sign=-1;sign<=1;sign+=2){
                void Relief(string label,string color,float x,params (float z,float y)[] outline)=>
                    ProfileAt(label,color,.006f,x*sign,outline);
                Relief("Acabamento lateral do rifle",accent,panelX,(rear,upperY-.014f),(front-.015f,upperY-.015f),(front,upperY),(rear+.022f,upperY));
                Relief("Inserto lateral fosco",shade,panelX+.001f,(rear+.072f,.038f),(front-.057f,.038f),(front-.029f,.051f),(rear+.090f,.056f));
                if(name=="AK-47"){
                    for(int i=0;i<3;i++){
                        float y=.042f+i*.012f;
                        Relief("Veio de madeira frontal "+i,i==1?Wood:WoodEdge,.043f,(.169f,y),(.235f,y+.006f),(.277f,y+.004f),(.288f,y+.008f),(.232f,y+.011f),(.171f,y+.004f));
                        Relief("Veio de madeira traseiro "+i,i==1?WoodEdge:Wood,.036f,(-.399f,y-.005f),(-.314f,y+.002f),(-.248f,y+.011f),(-.263f,y+.013f),(-.340f,y+.006f),(-.399f,y-.001f));
                    }
                }else{
                    float handguardX=name=="M4A1-S"?.048f:panelX+.002f;
                    float start=name=="M4A1-S"?.190f:Mathf.Max(.047f,front-.157f);
                    for(int i=0;i<4;i++){
                        float z=start+i*.025f;
                        Relief("Textura do apoio frontal "+i,shade,handguardX,(z,.029f),(z+.008f,.029f),(z+.019f,.065f),(z+.011f,.065f));
                    }
                }
            }
        }
        void PistolGrip(string color)=>Profile("Empunhadura",color,.054f,(-.076f,.018f),(-.023f,.021f),(-.053f,-.110f),(-.114f,-.110f),(-.103f,-.069f),(-.083f,-.035f));
        void LongGrip(string color)=>Profile("Empunhadura",color,.055f,(-.069f,.019f),(-.014f,.018f),(-.036f,-.092f),(-.065f,-.117f),(-.111f,-.101f));
        void Sights(float rear,float front,float height){
            Profile("Mira traseira",Black,.041f,(rear-.020f,height),(rear+.015f,height),(rear+.010f,height+.020f),(rear-.017f,height+.020f));
            Profile("Massa de mira",Black,.027f,(front-.013f,height-.006f),(front+.013f,height-.006f),(front+.006f,height+.023f),(front-.007f,height+.023f));
        }
        void Guard(float z){
            Profile("Guarda inferior",Black,.023f,(z-.014f,-.036f),(z+.057f,-.036f),(z+.073f,-.024f),(z+.071f,-.036f),(z+.058f,-.045f),(z-.015f,-.045f));
            Profile("Arco frontal",Black,.025f,(z+.062f,-.032f),(z+.070f,.021f),(z+.081f,.021f),(z+.071f,-.036f));
            Profile("Gatilho",Edge,.014f,(z+.028f,.019f),(z+.041f,.019f),(z+.026f,-.013f),(z+.033f,-.027f),(z+.021f,-.021f),(z+.018f,-.013f));
            Profile("Base da armação",Polymer,.043f,(z-.034f,-.004f),(z+.088f,-.004f),(z+.11f,.021f),(z-.040f,.025f));
        }
        if(roster){
            WeaponRosterArt.Build(name,Profile,Tube);
            if(name!="Faca")Guard(-.012f);
            SidearmsFinish();
            RifleFinish();
            return root;
        }
        switch(name){
        case "AK-47":
            Profile("Caixa escura",Steel,.083f,(-.167f,.012f),(.167f,.012f),(.190f,.067f),(.153f,.100f),(-.138f,.104f),(-.169f,.078f));
            Profile("Tampa estampada",Edge,.075f,(-.161f,.087f),(.143f,.087f),(.124f,.117f),(-.127f,.125f),(-.157f,.111f));
            Profile("Coronha de madeira",Wood,.071f,(-.416f,-.050f),(-.221f,.025f),(-.154f,.028f),(-.152f,.095f),(-.268f,.086f),(-.423f,.057f));
            Profile("Soleira",Black,.077f,(-.433f,-.052f),(-.415f,-.051f),(-.423f,.056f),(-.442f,.057f));
            Profile("Guarda-mão de madeira",WoodEdge,.087f,(.157f,.012f),(.291f,.026f),(.300f,.097f),(.169f,.108f));
            Tube("Perfil frontal",Steel,.365f,.066f,.185f,.031f);
            Tube("Ponteira escura",Black,.452f,.066f,.035f,.038f);
            Profile("Base da massa de mira",Steel,.028f,(.378f,.066f),(.412f,.066f),(.409f,.101f),(.385f,.101f));
            Sights(.119f,.396f,.099f);
            LongGrip(Wood);Guard(-.014f);
            Profile(WeaponVisuals.ReloadMagazineName,Black,.062f,(.059f,.027f),(.158f,.027f),(.157f,-.039f),(.135f,-.095f),(.107f,-.153f),(.068f,-.202f),(.006f,-.164f),(.036f,-.109f),(.054f,-.043f));
            break;
        case "M4A1-S":
            Profile("Receptor em dois tons",Steel,.078f,(-.156f,.006f),(.199f,.006f),(.198f,.101f),(-.128f,.108f),(-.161f,.083f));
            Profile("Faixa superior",Black,.067f,(-.144f,.090f),(.168f,.090f),(.168f,.118f),(-.143f,.118f));
            Profile("Guarda-mão",Polymer,.094f,(.168f,.015f),(.322f,.038f),(.323f,.095f),(.170f,.112f));
            Tube("Extensão frontal",Black,.363f,.067f,.117f,.026f);
            Tube("Silhueta do supressor",Steel,.460f,.067f,.203f,.054f);
            Tube("Extremidade frontal",Black,.563f,.067f,.018f,.051f);
            Tube("Linha da coronha",Black,-.224f,.072f,.175f,.047f);
            Profile("Coronha angular",Polymer,.081f,(-.388f,-.037f),(-.289f,-.011f),(-.250f,.051f),(-.253f,.088f),(-.390f,.102f));
            Profile("Soleira reta",Black,.086f,(-.408f,-.042f),(-.389f,-.042f),(-.388f,.098f),(-.407f,.098f));
            Sights(-.104f,.293f,.112f);LongGrip(Polymer);Guard(-.021f);
            Profile(WeaponVisuals.ReloadMagazineName,Edge,.060f,(.070f,.025f),(.155f,.025f),(.166f,-.097f),(.139f,-.127f),(.061f,-.111f));
            break;
        case "AWP":
            Profile("Chassi verde integral",Olive,.090f,(-.470f,-.056f),(-.280f,-.024f),(-.183f,.005f),(.385f,.021f),(.385f,.073f),(.300f,.093f),(-.170f,.091f),(-.263f,.048f),(-.470f,.087f));
            Profile("Apoio de rosto",OliveDark,.085f,(-.451f,.065f),(-.244f,.064f),(-.292f,.115f),(-.451f,.121f));
            Profile("Soleira larga",Black,.095f,(-.491f,-.054f),(-.469f,-.054f),(-.468f,.123f),(-.489f,.122f));
            Profile("Ação externa",Steel,.075f,(-.185f,.070f),(.148f,.070f),(.162f,.118f),(-.182f,.118f));
            Tube("Linha longa frontal",Steel,.440f,.079f,.545f,.032f);
            Tube("Extremidade frontal larga",Black,.706f,.079f,.057f,.046f);
            Profile("Base da luneta",Black,.052f,(-.124f,.107f),(.089f,.107f),(.089f,.156f),(-.124f,.156f));
            Tube("Corpo da luneta",Black,.014f,.188f,.236f,.060f);
            Tube("Campânula frontal",Steel,.151f,.188f,.104f,.098f);
            Tube("Borda da lente",Lens,.207f,.188f,.012f,.079f);
            Tube("Ocular",Black,-.133f,.188f,.080f,.080f);
            LongGrip(OliveDark);Guard(-.018f);
            Profile(WeaponVisuals.ReloadMagazineName,Black,.067f,(.074f,.036f),(.167f,.036f),(.173f,-.080f),(.075f,-.083f));
            break;
        case "Desert Eagle":
            Profile("Estrutura pesada",Steel,.069f,(-.102f,-.010f),(.176f,-.010f),(.239f,.016f),(.249f,.061f),(-.105f,.060f));
            Profile("Ferrolho facetado",Silver,.078f,(-.105f,.040f),(.256f,.040f),(.272f,.074f),(.237f,.116f),(-.096f,.112f),(-.115f,.094f));
            Profile("Faixa superior",Edge,.056f,(-.100f,.095f),(.234f,.099f),(.254f,.118f),(-.096f,.125f));
            Sights(-.073f,.228f,.116f);PistolGrip(Grip);Guard(-.014f);
            Profile(WeaponVisuals.ReloadMagazineName,Black,.051f,(-.111f,-.101f),(-.048f,-.101f),(-.050f,-.120f),(-.114f,-.120f));
            break;
        case "R8 Revolver":
            Profile("Armação do revólver",Steel,.068f,(-.108f,.012f),(.122f,.011f),(.169f,.050f),(.123f,.109f),(-.071f,.110f),(-.122f,.073f));
            Profile("Linha frontal prolongada",Silver,.066f,(.108f,.018f),(.269f,.020f),(.282f,.090f),(.115f,.113f));
            Tube("Tambor externo",Edge,.044f,.067f,.105f,.108f);
            Tube("Faixa frontal do tambor",Steel,.093f,.067f,.018f,.111f);
            Sights(-.064f,.244f,.109f);PistolGrip(Grip);Guard(-.029f);
            break;
        }
        SidearmsFinish();
        RifleFinish();
        return root;
    }

    static Transform Piece(Transform root,string name,Mesh mesh,Material material){
        var part=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        part.transform.SetParent(root,false);
        part.GetComponent<MeshFilter>().sharedMesh=mesh;
        part.GetComponent<MeshRenderer>().sharedMaterial=material;
        return part.transform;
    }

    static Mesh SideMesh(string name,float width,(float z,float y)[] outline){
        var vertices=new List<Vector3>();var indices=new List<int>();
        int n=outline.Length;
        var points=new Vector2[n];
        float area=0f;
        for(int i=0;i<n;i++){
            points[i]=new Vector2(outline[i].y,outline[i].z);
            var next=outline[(i+1)%n];area+=outline[i].y*next.z-next.y*outline[i].z;
        }
        if(area<0f)Array.Reverse(points);
        Vector2 center=Vector2.zero;foreach(var p in points)center+=p;center/=n;
        void Face(params Vector3[] face){int start=vertices.Count;vertices.AddRange(face);for(int i=1;i<face.Length-1;i++){indices.Add(start);indices.Add(start+i);indices.Add(start+i+1);}}
        var near=new Vector3[n];var far=new Vector3[n];
        for(int i=0;i<n;i++){
            var inner=Vector2.Lerp(points[i],center,.092f);
            near[i]=new Vector3(width*.5f,inner.x,inner.y);
            far[i]=new Vector3(-width*.5f,inner.x,inner.y);
        }
        for(int i=0;i<n;i++){
            int j=(i+1)%n;
            var a=points[i];var b=points[j];
            var a0=new Vector3(-width*.39f,a.x,a.y);var b0=new Vector3(-width*.39f,b.x,b.y);
            var a1=new Vector3(width*.39f,a.x,a.y);var b1=new Vector3(width*.39f,b.x,b.y);
            Face(a0,b0,b1,a1);Face(a1,b1,near[j],near[i]);Face(far[i],far[j],b0,a0);
        }
        // Clip the planar caps by ears instead of using a fan across concave silhouettes.
        var rim=new List<int>(n);
        for(int i=0;i<n;i++)rim.Add(i);
        float Cross(Vector2 a,Vector2 b,Vector2 c)=>(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
        while(rim.Count>3){
            bool clipped=false;
            for(int i=0;i<rim.Count;i++){
                int a=rim[(i+rim.Count-1)%rim.Count],b=rim[i],c=rim[(i+1)%rim.Count];
                if(Cross(points[a],points[b],points[c])<=0f)continue;
                bool contains=false;
                foreach(int p in rim){
                    if(p==a||p==b||p==c)continue;
                    if(Cross(points[a],points[b],points[p])>=0f&&Cross(points[b],points[c],points[p])>=0f&&Cross(points[c],points[a],points[p])>=0f){contains=true;break;}
                }
                if(contains)continue;
                Face(near[a],near[b],near[c]);Face(far[c],far[b],far[a]);
                rim.RemoveAt(i);clipped=true;break;
            }
            if(!clipped)break;
        }
        for(int i=1;i<rim.Count-1;i++){
            Face(near[rim[0]],near[rim[i]],near[rim[i+1]]);
            Face(far[rim[i+1]],far[rim[i]],far[rim[0]]);
        }
        return MeshFrom(name,vertices,indices);
    }

    static Mesh MakeTube(){
        const int sides=18;
        var vertices=new List<Vector3>();var indices=new List<int>();
        Vector3 At(int i,float z){float a=2f*Mathf.PI*i/sides;return new Vector3(Mathf.Cos(a)*.5f,Mathf.Sin(a)*.5f,z);}
        void Triangle(Vector3 a,Vector3 b,Vector3 c){int i=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);indices.Add(i);indices.Add(i+1);indices.Add(i+2);}
        for(int i=0;i<sides;i++){
            var a=At(i,-.5f);var b=At(i+1,-.5f);var c=At(i+1,.5f);var d=At(i,.5f);
            Triangle(a,b,c);Triangle(a,c,d);Triangle(new Vector3(0,0,.5f),d,c);Triangle(new Vector3(0,0,-.5f),b,a);
        }
        return MeshFrom("Acabamento cilíndrico",vertices,indices);
    }

    static Mesh MeshFrom(string name,List<Vector3> vertices,List<int> indices){
        var mesh=new Mesh{name=name,hideFlags=HideFlags.DontSave};
        mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
        var texcoords=new Vector2[vertices.Count];
        var normals=mesh.normals;
        for(int i=0;i<vertices.Count;i++){
            var v=vertices[i];var normal=normals[i];
            texcoords[i]=new Vector2(Mathf.Abs(normal.z)>.8f?v.x:v.z,Mathf.Abs(normal.y)>.8f?v.x:v.y)*5;
        }
        mesh.uv=texcoords;
        return mesh;
    }
}
}
