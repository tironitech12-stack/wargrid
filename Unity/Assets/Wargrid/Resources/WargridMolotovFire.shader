Shader "Wargrid/Molotov Fire" {
    Properties {
        _Color ("Tint", Color) = (1,1,1,1)
        _FireAge ("Fire Age", Float) = 0
        _FireSeed ("Seed", Float) = 0
        _Pool ("Ground Layer", Float) = 0
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct Output {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };
            float4 _Color;
            float _FireAge, _FireSeed, _Pool;

            Output Vert(Input v) {
                Output o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            float Hash(float2 p) {
                float3 h = frac(p.xyx * .1031);
                h += dot(h, h.yzx + 33.33);
                return frac((h.x + h.y) * h.z);
            }
            float Noise(float2 p) {
                float2 i = floor(p), f = frac(p);
                f = f*f*(3.-2.*f);
                return lerp(lerp(Hash(i), Hash(i+float2(1,0)), f.x),
                            lerp(Hash(i+float2(0,1)), Hash(i+float2(1,1)), f.x), f.y);
            }
            float Turbulence(float2 p) {
                return Noise(p)*.55 + Noise(p*2.08+17.3)*.28 + Noise(p*4.21+36.7)*.12 + Noise(p*8.29+7.1)*.05;
            }

            float4 Frag(Output i) : SV_Target {
                float2 uv = i.uv;
                float2 centered = uv*2.-1.;
                float alpha, heat;
                if (_Pool > .5) {
                    float2 world = i.world.xz;
                    float2 motion = float2(.83,.39)*_FireAge;
                    float2 warp = float2(Noise(world*1.37+motion*.24), Noise(world*1.76-motion*.19));
                    float field = Turbulence(world*3.05+warp*1.35-motion);
                    float fine = Noise(world*10.+motion*1.9);
                    float edge = length(centered) + (field-.5)*.36 + (fine-.5)*.11;
                    alpha = (1.-smoothstep(.68,1.02,edge))*lerp(.9,1.,field);
                    heat = saturate(.46 + field*.8 + fine*.15 - smoothstep(.49,1.,edge)*.43);
                } else {
                    float2 flow = float2(centered.x*2.55 + _FireSeed, uv.y*3.6 - _FireAge*3.65);
                    float curl = Noise(flow*.58 + 9.4) - .5;
                    float field = Turbulence(flow+float2(curl*1.48,0));
                    float fine = Noise(flow*7.1 + float2(3.1,-_FireAge*1.2));
                    float width = lerp(.94,.075,pow(uv.y,.73));
                    float body = width - abs(centered.x + curl*uv.y*.79) + (field-.48)*(.48+uv.y*.72);
                    float breakup = smoothstep(.19,.59,field + (1.-uv.y)*.18);
                    alpha = smoothstep(-.065,.24,body)*breakup*smoothstep(0.,.09,uv.y)*(1.-smoothstep(.73,1.,uv.y));
                    heat = saturate((1.-uv.y)*.43 + field*.78 + fine*.18 + body*.13);
                }
                float3 red = float3(.82,.045,.001);
                float3 orange = float3(1.,.34,.004);
                float3 gold = float3(1.,.82,.067);
                float3 hot = float3(1.16,1.04,.63);
                float3 rgb = lerp(red, orange, smoothstep(.18,.54,heat));
                rgb = lerp(rgb, gold, smoothstep(.44,.86,heat));
                rgb = lerp(rgb, hot, smoothstep(.73,1.,heat));
                float4 c = float4(rgb * _Color.rgb, saturate(alpha * _Color.a));
                UNITY_APPLY_FOG(i.fogCoord, c);
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
