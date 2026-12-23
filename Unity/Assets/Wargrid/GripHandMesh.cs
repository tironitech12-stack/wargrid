using System.Collections.Generic;
using UnityEngine;

namespace Wargrid {
internal static class GripHandMesh {
    const string PoseName="Wargrid Armed Grip";
    static readonly Dictionary<Mesh,Mesh> PosedMeshes=new();

    public static int Install(SkinnedMeshRenderer skin,Transform rightHand,Transform leftHand,Transform character){
        var source=skin.sharedMesh;
        if(!source||!source.isReadable)return -1;
        if(!PosedMeshes.TryGetValue(source,out var posed)||!posed){
            var bones=skin.bones;
            int right=System.Array.IndexOf(bones,rightHand),left=System.Array.IndexOf(bones,leftHand);
            if(right<0||left<0)return -1;
            var meshSpace=skin.transform;
            var vertices=source.vertices;
            var normals=source.normals;
            var weights=source.boneWeights;
            var bind=source.bindposes;
            if(weights.Length!=vertices.Length||normals.Length!=vertices.Length)return -1;
            var delta=new Vector3[vertices.Length];
            var deltaNormals=new Vector3[vertices.Length];
            var down=meshSpace.InverseTransformDirection(-character.up);
            var rightAxis=meshSpace.InverseTransformDirection(character.right);
            var rightOrigin=bind[right].inverse.MultiplyPoint3x4(Vector3.zero);
            var leftOrigin=bind[left].inverse.MultiplyPoint3x4(Vector3.zero);
            for(int i=0;i<vertices.Length;i++){
                var w=weights[i];
                bool r=w.boneIndex0==right;
                if((!r&&w.boneIndex0!=left)||w.weight0<.5f)continue;
                var axis=r?rightAxis:-rightAxis;
                var origin=r?rightOrigin:leftOrigin;
                var local=vertices[i]-origin;
                float along=Vector3.Dot(local,axis);
                // Mantém punho e palma; curva a parte distal em arco na direção da palma.
                float hinge=r?.052f:.047f;
                float length=along-hinge;
                if(length<=0)continue;
                float radius=r?.039f:.041f;
                float angle=length/radius;
                float vertical=Vector3.Dot(local,down);
                var across=local-axis*along-down*vertical;
                float thumb=Vector3.Dot(across,Vector3.Cross(down,axis));
                // A borda do polegar não deve acompanhar toda a flexão dos outros dedos.
                float curl=Mathf.Lerp(1f,.49f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.026f,.047f,thumb)));
                angle*=curl;
                radius/=curl;
                var bent=origin+across+axis*(hinge+(radius-vertical)*Mathf.Sin(angle))+down*(radius-(radius-vertical)*Mathf.Cos(angle));
                float influence=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.5f,.92f,w.weight0));
                delta[i]=(bent-vertices[i])*influence;
                deltaNormals[i]=(Quaternion.AngleAxis(angle*Mathf.Rad2Deg,Vector3.Cross(axis,down))*normals[i]-normals[i])*influence;
            }
            posed=Object.Instantiate(source);
            posed.name=source.name+" (Armed Grip)";
            posed.hideFlags=HideFlags.DontSave;
            posed.AddBlendShapeFrame(PoseName,100,delta,deltaNormals,null);
            PosedMeshes[source]=posed;
        }
        skin.sharedMesh=posed;
        return posed.GetBlendShapeIndex(PoseName);
    }
}
}
