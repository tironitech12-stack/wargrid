Shader "Wargrid/DistrictLamp" {
 Properties { _Mode("Mode",Float)=0 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Blend One One
  Cull Off ZWrite Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float _Mode;
   struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float fade:TEXCOORD1;};
   V vert(appdata_base v){
    V o;
    float3 center=UnityObjectToViewPos(float3(0,0,0));
    o.pos=UnityObjectToClipPos(v.vertex);
    if(_Mode>.5 && _Mode<1.5){
     center.xy+=v.vertex.xy*2.6;
     o.pos=mul(UNITY_MATRIX_P,float4(center,1));
    }
    o.uv=v.texcoord.xy*2-1;
    o.fade=1-smoothstep(48.,135.,length(center));
    return o;
   }
   fixed4 frag(V i):SV_Target{
    float r=length(i.uv);
    float3 c=float3(1,.69,.32);
    if(_Mode<.5)c=float3(1,.94,.68);
    else if(_Mode<1.5)c*=pow(saturate(1-r),4.)*.68;
    else c*=pow(saturate(1.-r*r),3.)*.082;
    return fixed4(c*i.fade,1);
   }
   ENDCG
  }
 }
}
