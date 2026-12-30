Shader "Wargrid/Bairro" {
 Properties { _Motion ("Wind",Float)=1 }
 SubShader {
 Tags {"RenderType"="Opaque"}
 Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "UnityCG.cginc"
 float _Motion;
 struct Output {float4 pos:SV_POSITION; fixed4 tint:COLOR; UNITY_FOG_COORDS(0)};
 Output vert(appdata_full v){
    Output o;
    float3 p=v.vertex.xyz;
    float t=_Time.y;
    float phase=p.x*.52+p.z*.37;
    if(v.texcoord.y>1.5){
        p.y+=sin(t*7+phase)*v.texcoord.x;
        float a=t*.13+v.texcoord.z;
        p.xz+=float2(sin(a),cos(a))*24;
    }else{
        float gust=sin(phase+t*2.3)+.34*sin(t*5.2+phase*3);
        p.xz+=float2(.43,1)*v.texcoord.x*gust*_Motion;
    }
    o.pos=UnityObjectToClipPos(float4(p,1));
    o.tint=v.color;
    UNITY_TRANSFER_FOG(o,o.pos);
    return o;
 }
 fixed4 frag(Output i):SV_Target{
    fixed4 c=i.tint;
    UNITY_APPLY_FOG(i.fogCoord,c);
    return c;
 }
 ENDCG
 }
 }
}
