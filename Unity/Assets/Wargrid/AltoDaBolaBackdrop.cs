using UnityEngine;
using UnityEngine.Rendering;

namespace Wargrid {
[DisallowMultipleComponent]
public sealed class AltoDaBolaBackdrop:MonoBehaviour {
    [SerializeField] Shader skyShader,hillsShader;
    Material skyMaterial,hillsMaterial;
    Mesh landscape;
    Skybox cameraSky;
    Material previousSkyMaterial;
    bool ownsCameraSky;

    // Azimuth, radial position, summit height, and the angular/radial spread of each massif.
    static readonly Vector4[] Peaks={
        new(12,164,70,.25f),new(37,180,50,.26f),new(66,211,77,.22f),
        new(80,196,79,.16f),new(108,230,28,.28f),new(144,237,35,.28f),
        new(168,203,43,.24f),new(207,193,79,.28f),new(225,179,66,.19f),
new(256,157,38,.25f),new(284,210,80,.28f),new(321,174,95,.30f),new(346,175,39,.23f)
    };

    internal void Build(Camera camera,Color horizon){
        if(landscape||!camera||!skyShader||!hillsShader)return;
        cameraSky=camera.GetComponent<Skybox>();
        ownsCameraSky=!cameraSky;
        if(ownsCameraSky)cameraSky=camera.gameObject.AddComponent<Skybox>();
        previousSkyMaterial=cameraSky.material;
        skyMaterial=new Material(skyShader){name="Céu com nuvens em movimento"};
        skyMaterial.SetColor("_Horizon",horizon);
        if(RenderSettings.sun)skyMaterial.SetVector("_Solar",-RenderSettings.sun.transform.forward);
        cameraSky.material=skyMaterial;

        var hills=new GameObject("Morros do horizonte");
        hills.transform.SetParent(transform,false);
        landscape=BuildLandscape();
        hills.AddComponent<MeshFilter>().sharedMesh=landscape;
        hillsMaterial=new Material(hillsShader){name="Mata, pedra e névoa nos cumes"};
        hillsMaterial.SetColor("_Horizon",horizon);
        hillsMaterial.SetVector("_Center",hills.transform.position);
        var renderer=hills.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=hillsMaterial;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.lightProbeUsage=LightProbeUsage.Off;
        renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        var forest=new GameObject("Mata Atlântica — copas nas encostas");
        forest.transform.SetParent(hills.transform,false);
        forestMesh=BuildForest(landscape);
        forest.AddComponent<MeshFilter>().sharedMesh=forestMesh;
        var canopy=forest.AddComponent<MeshRenderer>();
        canopy.sharedMaterial=hillsMaterial;canopy.shadowCastingMode=ShadowCastingMode.Off;
        canopy.receiveShadows=false;canopy.lightProbeUsage=LightProbeUsage.Off;
        var landmark=new GameObject("Rio de Janeiro — Pão de Açúcar e Bondinho");
landmark.transform.SetParent(transform,false);
        landmark.AddComponent<RioCableway>().Build(hillsMaterial,horizon);
        skyStart=Time.unscaledTime;
    }

    static readonly int CloudSeconds=Shader.PropertyToID("_CloudSeconds");
    float skyStart;
    internal void SetSky(bool night,Color horizon){
        Shader.SetGlobalFloat("_WargridNight",night?1:0);
        if(!skyMaterial)return;
        skyMaterial.SetFloat("_Night",night?1:0);
        skyMaterial.SetColor("_Zenith",new Color(.14f,.39f,.71f));
        skyMaterial.SetColor("_Horizon",horizon);
        if(RenderSettings.sun)skyMaterial.SetVector("_Solar",-RenderSettings.sun.transform.forward);
        if(hillsMaterial)hillsMaterial.SetColor("_Horizon",horizon);
    }
    void Update(){
        if(skyMaterial)skyMaterial.SetFloat(CloudSeconds,Time.unscaledTime-skyStart);
    }

    static Mesh BuildLandscape(){
const int sectors=256,rings=45;
        var vertices=new Vector3[sectors*(rings+1)];
        var triangles=new int[sectors*rings*6];
        int face=0;
        for(int a=0;a<sectors;a++){
            float angle=360f*a/sectors, radians=angle*Mathf.Deg2Rad;
            float x=Mathf.Cos(radians),z=Mathf.Sin(radians);
            float inner=1/Mathf.Max(Mathf.Abs(x)/85,Mathf.Abs(z)/81);
            int next=(a+1)%sectors;
            for(int ring=0;ring<=rings;ring++){
                float radius=Mathf.Lerp(inner,310,ring/(float)rings);
                float px=x*radius,pz=z*radius;
                float broad=Mathf.PerlinNoise(px*.021f+18.1f,pz*.021f+4.7f);
                float detail=Mathf.PerlinNoise(px*.084f+2.8f,pz*.084f+11.3f);
                float ridge=0;
                foreach(var peak in Peaks){
                    float da=Mathf.DeltaAngle(angle,peak.x)*Mathf.Deg2Rad/peak.w;
                    float dr=(radius-peak.y)/(radius<peak.y?38:52);
                    float mound=peak.z*Mathf.Exp(-1.60f*da*da-1.48f*dr*dr);
                    ridge=Mathf.Max(ridge,mound);
                }
                float inland=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,56,radius-inner));
                float height=-3.3f+inland*(ridge*(.77f+.43f*broad)+broad*9+detail*4);
                vertices[a*(rings+1)+ring]=new Vector3(px,height,pz);
                if(ring==rings)continue;
                int i=a*(rings+1)+ring,j=next*(rings+1)+ring;
                triangles[face++]=i;triangles[face++]=j;triangles[face++]=i+1;
                triangles[face++]=i+1;triangles[face++]=j;triangles[face++]=j+1;
            }
        }
        var mesh=new Mesh{name="Relevo de fundo em 360 graus"};
        mesh.vertices=vertices;mesh.triangles=triangles;
        mesh.RecalculateNormals();mesh.RecalculateBounds();
        return mesh;
    }

    Mesh forestMesh;
    static Mesh BuildForest(Mesh terrain){
        var points=terrain.vertices;
        var normals=terrain.normals;
        var vertices=new System.Collections.Generic.List<Vector3>();
        var triangles=new System.Collections.Generic.List<int>();
        var random=new System.Random(4827);
        for(int i=0;i<points.Length;i++){
            var p=points[i];
            if(p.y<3||p.y>68||p.sqrMagnitude>238*238||normals[i].y<.49f)continue;
            float grove=Mathf.PerlinNoise(p.x*.056f+40,p.z*.056f+20);
            if(random.NextDouble()>grove*grove*.54f)continue;
            float r=1.0f+(float)random.NextDouble()*1.35f,h=r*(1.18f+(float)random.NextDouble()*.55f);
            int offset=vertices.Count;
            vertices.Add(p+Vector3.up*h*1.45f);
            for(int j=0;j<6;j++){
                float a=j*Mathf.PI/3;
                vertices.Add(p+new Vector3(r*Mathf.Cos(a),h*.47f+.21f*Mathf.Sin(a*2),r*Mathf.Sin(a)));
            }
            vertices.Add(p-Vector3.up*(r*.38f));
            for(int j=0;j<6;j++){
                int a=offset+1+j,b=offset+1+(j+1)%6;
                triangles.Add(offset);triangles.Add(b);triangles.Add(a);
                triangles.Add(offset+7);triangles.Add(a);triangles.Add(b);
            }
        }
        var mesh=new Mesh{name="Copas agrupadas da Mata Atlântica"};
        mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();
        return mesh;
    }

    void OnDestroy(){
        if(forestMesh)Destroy(forestMesh);
        if(cameraSky&&cameraSky.material==skyMaterial){
            cameraSky.material=previousSkyMaterial;
            if(ownsCameraSky)Destroy(cameraSky);
        }
        if(landscape)Destroy(landscape);
        if(hillsMaterial)Destroy(hillsMaterial);
        if(skyMaterial)Destroy(skyMaterial);
    }
}
}
