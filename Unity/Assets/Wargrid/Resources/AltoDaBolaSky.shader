Shader "Wargrid/AltoDaBolaSky" {
    Properties {
        _Horizon ("Horizon", Color) = (0.76, 0.83, 0.87, 1)
        _Zenith ("Zenith", Color) = (0.25, 0.52, 0.74, 1)
        _Wind ("Wind", Vector) = (0.108, 0.032, 0, 0)
        [HideInInspector] _CloudSeconds ("Cloud time", Float) = 0
    }
    SubShader {
Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _Horizon, _Zenith, _Wind;
            float _CloudSeconds;
            struct Varyings { float4 pos : SV_POSITION; float3 direction : TEXCOORD0; };
Varyings vert(appdata_base v) {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.direction = v.vertex.xyz;
                return o;
            }
            float hash(float2 p) {
                float3 q = frac(float3(p.xyx) * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }
            float noise(float2 p) {
                float2 i = floor(p), f = frac(p);
                f = f*f*(3.0-2.0*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1.0),f.x),f.y);
            }
            float clouds(float2 p) {
                float n = 0.0, strength = 0.53;
                [unroll] for (int i=0; i<5; i++) {
                    n += strength * noise(p);
                    p = mul(float2x2(1.64, -1.16, 1.16, 1.64), p) + 15.7;
                    strength *= 0.49;
                }
                return n;
            }
            fixed4 frag(Varyings i) : SV_Target {
                float3 d = normalize(i.direction);
                float y = d.y;
                float3 sky = lerp(_Horizon.rgb, _Zenith.rgb, pow(saturate(y), 0.52));
                sky = lerp(sky, _Horizon.rgb * 0.83, smoothstep(0.0, 0.64, -y));
                float2 wind = _Wind.xy * _CloudSeconds;
                float2 p = d.xz / (max(0.0, y) + 0.28);
float veil = clouds(p * float2(0.93, 2.1) + 17.0 - wind * 0.48);
                sky = lerp(sky, _Horizon.rgb * 1.13, smoothstep(0.40, 0.72, veil) * smoothstep(0.003, 0.18, y) * 0.67);
                float2 lower = p * float2(1.82, 2.6) - wind + float2(4.9, -8.2);
                float n = clouds(lower);
                float lit = saturate(0.53 + (n - clouds(lower + float2(-0.18, 0.16))) * 3.3);
                float3 cloud = lerp(_Horizon.rgb * 0.81, float3(0.99,0.98,0.95), lit);
                float cover = smoothstep(0.39, 0.58, n) * smoothstep(0.012, 0.115, y);
return fixed4(lerp(sky, cloud, cover), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
