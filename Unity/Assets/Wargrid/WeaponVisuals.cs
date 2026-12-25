using UnityEngine;
using System.Collections.Generic;

namespace Wargrid {
internal static class WeaponVisuals {
    static Mesh shellMesh;

    public static Transform Build(Morro map,Transform parent,int slot){
        string name=slot==0?"TRGL-7":slot==1?"VPR-9":"VLT-9";
        var root=new GameObject(name).transform;
        root.SetParent(parent,false);
        string frame=slot==0?"505949":slot==1?"40495B":"485A61";
        string accent=slot==0?"D5A455":slot==1?"A4AFC1":"57A9A8";
        const string graphite="222933",steel="66717A",inset="151C24";

        void Shell(string label,Vector3 center,Vector3 size,string color,float pitch=0){
            var part=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
            part.transform.SetParent(root,false);
            part.transform.localPosition=center;
            part.transform.localScale=size;
            part.transform.localRotation=Quaternion.Euler(pitch,0,0);
            if(!shellMesh)shellMesh=MakeShell();
            part.GetComponent<MeshFilter>().sharedMesh=shellMesh;
            part.GetComponent<MeshRenderer>().sharedMaterial=map.Paint(color);
        }

        Shell("Empunhadura",new(0,-.041f,-.027f),new(.058f,.134f,.068f),graphite,-14f);
        float bodyCenter=slot==1?.053f:slot==0?.09f:.084f;
        float bodyLength=slot==1?.228f:slot==0?.36f:.31f;
        Shell("Chassi",new(0,.065f,bodyCenter),new(slot==1?.072f:.103f,.092f,bodyLength),frame);
        Shell("Cobertura superior",new(0,.105f,bodyCenter),new(slot==1?.073f:.084f,.039f,bodyLength*.94f),graphite);
        if(slot==1){
            Shell("Frente VPR",new(0,.079f,.166f),new(.062f,.058f,.033f),steel);
            Shell("Painel lateral VPR",new(0,.106f,.073f),new(.077f,.016f,.119f),accent);
            Shell("Alça VPR",new(0,.129f,-.037f),new(.054f,.018f,.027f),graphite);
            Shell("Limite frontal VPR",new(0,.132f,.155f),new(.024f,.018f,.02f),accent);
            Shell("Proteção inferior VPR",new(0,.014f,.039f),new(.05f,.021f,.087f),graphite);
        }else if(slot==0){
            Shell("Blindagem frontal TRGL",new(0,.072f,.244f),new(.112f,.091f,.206f),frame);
            Shell("Ponteira TRGL",new(0,.075f,.371f),new(.064f,.057f,.076f),graphite);
            Shell("Faixa TRGL",new(0,.073f,.334f),new(.115f,.087f,.024f),accent);
            Shell("Apoio traseiro TRGL",new(0,.058f,-.208f),new(.083f,.083f,.264f),frame);
            Shell("Extremidade traseira TRGL",new(0,.039f,-.329f),new(.101f,.132f,.045f),graphite);
            Shell("Visual do carregador TRGL",new(0,-.053f,.116f),new(.078f,.14f,.103f),graphite,13f);
            Shell("Visor TRGL",new(0,.149f,.006f),new(.068f,.064f,.1f),graphite);
            Shell("Marca do visor TRGL",new(0,.147f,-.046f),new(.044f,.031f,.012f),accent);
        }else{
            Shell("Blindagem frontal VLT",new(0,.067f,.214f),new(.112f,.103f,.121f),frame);
            Shell("Ponteira VLT",new(0,.068f,.277f),new(.086f,.067f,.052f),graphite);
            Shell("Cobertura baixa VLT",new(0,.128f,.12f),new(.068f,.021f,.199f),accent);
            Shell("Apoio angular VLT",new(0,.05f,-.161f),new(.068f,.049f,.187f),steel,-13f);
            Shell("Extremidade traseira VLT",new(0,.036f,-.248f),new(.087f,.091f,.047f),graphite);
            Shell("Visual do carregador VLT",new(0,-.058f,.068f),new(.074f,.162f,.078f),graphite,-10f);
        }
        for(int side=-1;side<=1;side+=2){
            float edge=side*(slot==1?.035f:.05f);
            Shell("Inserto lateral",new(edge,.069f,slot==1?.07f:.121f),new(.012f,.032f,slot==1?.079f:.108f),inset);
            for(int i=0;i<3;i++)Shell("Friso lateral",new(edge+side*.004f,.068f,(slot==1?.048f:.089f)+i*.023f),new(.009f,.024f,.009f),i==0?accent:steel,-12f);
        }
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
