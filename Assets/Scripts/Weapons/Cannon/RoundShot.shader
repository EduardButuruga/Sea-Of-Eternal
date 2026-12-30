Shader "Sea/RoundShot"
{
    Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "../../../Water/SeaNoise.cginc"
            float _Kind;
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = 2*v.texcoord.xy-1;
                o.color = v.color;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv;
                float r = length(p);
                if (_Kind < 1.5)
                {
                    if (_Kind < -.5)
                    {
                        p *= 2.25;
                        r = length(p);
                    }
                    float3 n = float3(p,sqrt(saturate(1-r*r)));
                    float light = saturate(dot(n,float3(-.48,.76,.44)));
                    float bevel = .58*pow(1-n.z,2);
                    float pit = seaNoise(p*10+_Time.y*2);
                    float glint = pow(saturate(dot(n,normalize(float3(-.4,.53,.73)))),32);
                    float3 metal = float3(.008,.011,.016) + float3(.13,.16,.19)*light*light;
                    metal *= .7+.58*pit;
                    metal += float3(.98,.85,.67)*glint + float3(.45,.65,.76)*bevel;
                    metal += float3(.42,.17,.047)*smoothstep(.72,1,-p.y);
                    if (_Kind > .5) metal += float3(1,.21,.012)*(.22+bevel+glint);
                    if (_Kind < -.5)
                    {
                        metal += float3(1,.065,.012)*(.065+.78*smoothstep(.72,.98,r));
                        return half4(metal, (1-smoothstep(.88,1.04,r))*i.color.a);
                    }
                    return half4(metal,1-smoothstep(.88,1,r));
                }
                if (_Kind < 2.5)
                {
                    float n = seaNoise(p*14+_Time.y*.64);
                    float edge = length(p*float2(1,1.72)) + .074*(n-.5);
                    float ring = 1-smoothstep(.012,.087,abs(edge-.87));
                    float inner = 1-smoothstep(.015,.13,abs(edge-.62));
                    return half4(lerp(float3(.14,.41,.49),float3(.88,.99,1),n),
                        i.color.a*(ring*(.28+n*.7)+inner*.45));
                }
                if (_Kind > 9.5)
                {
                    float2 drift = p*3 + float2(-.23,.12)*_Time.y;
                    float curl = seaNoise(drift + seaNoise(drift*1.8));
                    float veil = seaNoise(p*8+curl*3-.31*_Time.y);
                    float density = (1-smoothstep(.04,1,r+.68*(curl-.5)+.28*(veil-.5)));
                    float3 dye = lerp(float3(.21,.006,.019),float3(.72,.035,.038),veil);
                    return half4(dye,density*(.28+.72*curl)*i.color.a);
                }
                if (_Kind > 8.5)
                {
                    float grain = seaNoise(p*10+_Time.y*.64);
                    float lace = seaNoise(p*4+grain-_Time.y*.41);
                    float rim = r+.58*(lace-.5)+.46*(grain-.5);
                    float foam = (1-smoothstep(.12,1,rim))*smoothstep(.06,.68,grain);
                    return half4(float3(.71,.95,1)*(.74+.54*grain),foam*i.color.a);
                }
                if (_Kind < 3.5 || _Kind > 6)
                {
                    float edge = r + .48*(seaNoise(p*3.2+_Time.y*.55)-.5);
                    float a = 1-smoothstep(.22,1,edge);
                    return half4(lerp(float3(.19,.51,.63),float3(.98,1,1),saturate(.64-p.x*.76)),a*i.color.a);
                }
                // Split timber with a tapered end, jagged grain and a sunlit edge.
                float width = .18+.075*p.y+.083*seaNoise(p*float2(2,7));
                float a = 1-smoothstep(width-.055,width+.03,abs(p.x+.07*p.y));
                a *= 1-smoothstep(.74,1,abs(p.y)+.11*sin(p.x*48));
                float grain = seaNoise(p*float2(25,2));
                float3 wood = lerp(float3(.065,.018,.006),float3(.91,.42,.12),
                                   saturate(.13+.57*grain-1.6*p.x));
                return half4(wood,a*i.color.a);
            }
            ENDCG
        }
    }
}
