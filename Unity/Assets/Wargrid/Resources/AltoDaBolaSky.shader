Shader "Wargrid/AltoDaBolaSky" {
    Properties {
        _Horizon ("Horizon", Color) = (0.76, 0.83, 0.87, 1)
        _Night ("Moonlight", Float) = 0
        _Zenith ("Zenith", Color) = (0.185, 0.39, 0.625, 1)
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
            float _CloudSeconds, _Night;
            float4 _Solar;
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
            float stars(float2 uv) {
                float2 cell=floor(uv);
                float seed=hash(cell);
                float2 offset=0.15+0.7*float2(hash(cell+7.9),hash(cell-29.1));
                float r=length(frac(uv)-offset);
                float size=0.045+0.085*seed;
                return smoothstep(.89,1.,seed)*(1.-smoothstep(0.,size,r))*(.8+.2*sin(seed*172.+_CloudSeconds*1.4));
            }
            float3 moonlit(float3 d,float2 wind) {
                float h=saturate(d.y);
                float3 sky=lerp(float3(.155,.221,.345),float3(.015,.032,.104),pow(h,.44));
                float2 uv=d.xz/(1.+h);
                float3 axis=normalize(_Solar.xyz);
                float3 east=normalize(cross(float3(0,1,0),axis));
                float2 disk=float2(dot(d,east),dot(d,cross(axis,east)))/.048;
                float r=length(d-axis)/.048;
                float sparkle=stars(uv*95.)+.48*stars(uv*158.+3.1);
                sky+=float3(.72,.85,1.)*sparkle*smoothstep(.065,.38,h);
                float halo=exp(-r*.33);
                sky+=float3(.23,.35,.51)*halo+float3(.2,.24,.28)*exp(-abs(r-1.)*3.);
                if(r<1.04){
                    float terrain=clouds(disk*2.4+19.7);
                    float maria=smoothstep(.42,.65,terrain);
                    float limb=sqrt(saturate(1.-dot(disk,disk)));
                    float3 moon=float3(.97,.985,1.)*(1.-maria*.29)*(.76+.24*limb);
                    sky=lerp(sky,moon,1.-smoothstep(.964,1.022,r));
                }
                float2 p=d.xz/(h+.22)*float2(2.2,4.2)-wind*.24;
                float n=clouds(p);
                float veil=smoothstep(.46,.71,n)*smoothstep(.02,.18,h);
                sky=lerp(sky,float3(.14,.19,.30)+halo*.34,veil*.72*smoothstep(1.,3.,r));
                #ifndef UNITY_COLORSPACE_GAMMA
                    sky=GammaToLinearSpace(sky);
                #endif
                return sky;
            }
            fixed4 frag(Varyings i) : SV_Target {
                float3 d = normalize(i.direction);
                if(_Night>.5)return fixed4(moonlit(d,_Wind.xy*_CloudSeconds),1);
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
                float alignment=saturate(dot(d, _Solar.xyz));
                float gold=pow(alignment,8.0);
                cloud=lerp(cloud*float3(1.0,0.94,0.91),float3(1.0,0.78,0.55),gold*0.66);
                float3 result=lerp(sky,cloud,cover);
                result+=float3(0.28,0.155,0.052)*gold+float3(0.6,0.39,0.18)*pow(alignment,180.0);
                result=lerp(result,float3(1,0.98,0.84),smoothstep(0.99962,0.99975,alignment)*(1.0-cover*0.72));
                return fixed4(result,1);
            }
            ENDCG
        }
    }
    Fallback Off
}
