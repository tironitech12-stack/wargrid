Shader "Wargrid/AltoDaBolaHills" {
    Properties {
        _Horizon ("Horizon", Color) = (0.76, 0.83, 0.87, 1)
        _Center ("Landscape center", Vector) = (0, 0, 0, 0)
        _LandmarkRock ("Granite cliff", Range(0,1)) = 0
    }
    SubShader {
Tags { "RenderType"="Opaque" }
        Pass {
            CGPROGRAM
            float _WargridNight;
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _Horizon, _Center;
            float _LandmarkRock;
            struct Varyings { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };
Varyings vert(appdata_base v) {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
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
            fixed4 frag(Varyings i) : SV_Target {
                float3 n = normalize(i.normal);
                float3 p = i.world - _Center.xyz;
                float2 uv = p.xz + p.y * float2(0.64, 0.29);
                float patches = noise(uv * 0.076) * 0.60 + noise(uv * 0.27) * 0.40;
                float canopy = noise(uv * 0.67) * 0.67 + noise(uv * 1.4) * 0.33;
                float slope = 1.0 - saturate(n.y);
                float clearing = noise(uv * 0.032 + 8.0) * 0.72 + patches * 0.28;
                float rock = smoothstep(0.47, 0.79, slope) * smoothstep(0.48, 0.73, clearing);
                rock = max(rock, _LandmarkRock * smoothstep(0.34, 0.76, slope) * smoothstep(16.0, 65.0, p.y + (patches-0.55)*21.0));
                float streak = noise(float2(uv.x + uv.y * 0.53, p.y * 0.30 + uv.y * 0.27) * 0.85);
float3 green = lerp(float3(0.082,0.19,0.11), float3(0.30,0.43,0.21), saturate(patches * 0.68 + canopy * 0.41));
                float3 stone = lerp(float3(0.31,0.29,0.25), float3(0.52,0.47,0.40), streak);
float light = 0.64 + 0.42 * saturate(dot(n, normalize(float3(0.69,0.375,-0.62))));
                stone*=0.90+0.16*noise(float2(uv.x*2.8,p.y*0.21+uv.y*0.6));
                float3 color = lerp(green, stone, rock) * light * lerp(float3(.85,.92,1.06),float3(1.10,.98,.81),saturate((light-.64)*2.38));
                float mist = noise(p.xz * 0.034 - _Time.y * float2(0.031,0.013));
                mist = smoothstep(0.42, 0.84, mist) * smoothstep(24.0, 59.0, p.y) * 0.46;
                color = lerp(color, _Horizon.rgb * 1.04, mist);
                float range = distance(i.world, _WorldSpaceCameraPos);
                float haze = 0.17 + 0.83 * max(smoothstep(90.0, 283.0, range), smoothstep(228.0, 283.0, length(p.xz)));
                float3 dir = normalize(i.world - _WorldSpaceCameraPos);
                float3 horizon = lerp(_Horizon.rgb, _Horizon.rgb * 0.83, smoothstep(0.0, 0.64, -dir.y));
                color=lerp(color,color*float3(.09,.15,.27),_WargridNight);
                horizon=lerp(horizon,unity_FogColor.rgb,_WargridNight);
                return fixed4(lerp(color, horizon, haze), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
