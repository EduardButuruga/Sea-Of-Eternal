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
                    // Enemy sprites have extra transparent padding. Keep the original radius.
                    bool hostile = _Kind < -.5;
                    if (hostile) p *= 2.25;
                    float2 cell = floor(p * 8) + .5;
                    float d = dot(cell, cell);
                    if (d > 64) return 0;

                    // Ink silhouette around a bright one-pixel band, all inside the shot.
                    float3 ink = float3(.027,.039,.082);
                    float3 rim = hostile ? float3(1,.125,.065) :
                        (_Kind > .5 ? float3(1,.62,.09) : float3(.49,.91,1));
                    float3 shine = hostile ? float3(1,.63,.36) :
                        (_Kind > .5 ? float3(1,.94,.56) : float3(.94,1,1));
                    float facing = cell.y - cell.x;
                    float3 metal = ink;
                    if (d < 49)
                    {
                        metal = facing > 2 ? shine : rim;
                        if (d < 30)
                        {
                            float pit = seaNoise(cell * 1.25 + _Time.y * 2);
                            float light = facing + step(.66,pit);
                            metal = light > 4 ? float3(.39,.55,.69) :
                                (light > 1 ? float3(.19,.28,.41) :
                                (light > -3 ? float3(.093,.14,.24) : ink));
                            if (d > 16 && cell.y < -1) metal = rim * .55;
                            if (_Kind > .5 || hostile) metal += rim * .16;

                            // Stepped specular crescent and a single reflected spark.
                            if (abs(cell.x + 2) <= 1 && abs(cell.y - 2) <= 1)
                                metal = shine;
                            if (cell.x == -.5 && cell.y == 3.5) metal = rim;
                            if (cell.x == 2.5 && cell.y == -2.5) metal = shine;
                        }
                    }
                    return half4(metal, hostile ? i.color.a : 1);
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
