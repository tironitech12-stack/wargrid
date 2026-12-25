Shader "Wargrid/Street Sign" {
    Properties { _MainTex ("Font Atlas", 2D) = "white" {} }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZTest LEqual
        ZWrite Off
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Vertex { float4 position : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            Varyings vert(Vertex input) {
                Varyings o;
                o.position=UnityObjectToClipPos(input.position);
                o.uv=input.uv;
                o.color=input.color;
                return o;
            }
            fixed4 frag(Varyings input) : SV_Target {
                return fixed4(input.color.rgb,input.color.a*tex2D(_MainTex,input.uv).a);
            }
            ENDCG
        }
    }
    FallBack Off
}
