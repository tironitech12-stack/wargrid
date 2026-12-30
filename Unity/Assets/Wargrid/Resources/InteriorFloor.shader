Shader "Wargrid/InteriorFloor" {
 Properties {
    _MainTex ("Contact shadows", 2D) = "white" {}
    _DetailTex ("Floor finish", 2D) = "gray" {}
 }
 SubShader {
    Tags { "RenderType"="Opaque" }
    CGPROGRAM
    #pragma surface surf Lambert noforwardadd nolightmap
    sampler2D _MainTex, _DetailTex;
    struct Input { float2 uv_MainTex; float2 uv2_DetailTex; };
    void surf(Input i, inout SurfaceOutput o){
        o.Albedo=tex2D(_MainTex,i.uv_MainTex).rgb*tex2D(_DetailTex,i.uv2_DetailTex).rgb*2;
        o.Alpha=1;
    }
    ENDCG
 }
 Fallback "Diffuse"
}
