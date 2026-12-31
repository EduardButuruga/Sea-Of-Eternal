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
            half4 playerShot(float2 uv, bool rail, bool burning)
            {
                float2 p = (burning || rail) ? uv*4 - float2(2,0) : uv;
                float r = length(p);
                float edge = rail ? max(abs(p.y) - .56 * saturate((1.94-p.x)/2.05), -p.x-1.42) : r-1;
                if (rail && p.x >= 1.94) edge = 1;
                if (edge > 0)
                {
                    if (!burning || p.x > 1.35 || abs(p.y)>1.9) return 0;
                    float t = _Time.y;
                    float tail = saturate(-p.x*.18);
                    float2 flow = p*float2(.85,1.9) + float2(t*9,0);
                    float n = seaNoise(flow) * .68 + seaNoise(flow*2.35) * .32;
                    float curl = (seaNoise(float2(p.x*1.7+t*11,t*3))-.5)*tail*1.8;
                    float heat = 1.15 - length(float2(p.x*.2+.22, (p.y+curl)*.72)) + (n-.5)*.88;
                    heat *= 1-smoothstep(.35,1.35,p.x);
                    float3 fire = lerp(float3(1,.08,.008),float3(1,.59,.02),smoothstep(.19,.62,heat));
                    fire = lerp(fire,float3(1,1,.65),smoothstep(.6,.95,heat));
                    return half4(fire, smoothstep(.08,.33,heat)*(1-smoothstep(5,6,-p.x)));
                }
                float grain = seaNoise(p * 21);
                float3 iron;
                if (rail)
                {
                    float ridge = saturate(1-abs(p.y)*10);
                    iron = lerp(float3(.04,.06,.085),float3(.42,.52,.62),step(0,p.y));
                    iron += .53*ridge + .24*step(.96,p.x);
                    if (abs(p.x+.98)<.15) iron = float3(.97,.64,.19);
                }
                else
                {
                    float3 normal = float3(p, sqrt(saturate(1-r*r)));
                    float highlight = saturate(dot(normal,normalize(float3(-.44,.55,.72))));
                    iron = float3(.019,.024,.033) + float3(.18,.21,.24)*pow(highlight,4);
                    iron += float3(.68,.72,.74)*pow(highlight,48);
                    iron += float3(.2,.26,.3)*smoothstep(.75,.95,r)*saturate(-p.y+.15);
                    iron *= 1-smoothstep(.94,1,r);
                }
                iron += (grain-.5)*.065;
                if (burning) iron += float3(1,.36,.025)*smoothstep(-.32,0,edge);
                return half4(iron,1);
            }

            half4 waterEffect(float2 uv, bool blast, float alpha)
            {
                float2 p = (floor(uv*86)+.5)/86;
                float d = length(p);
                if (d>=1) return 0;
                float a = atan2(p.y,p.x);
                float t = _Time.y;
                float noise = seaNoise(p*16+t*2);
                if (blast)
                {
                    float front = d + .044*(noise-.5) + .015*sin(23*a+8*t);
                    float crest = 1-smoothstep(.006,.046,abs(front-.88));
                    float inner = 1-smoothstep(.01,.13,abs(front-.78));
                    float spokes = pow(saturate(cos(31*a+noise*4)),6)*smoothstep(.2,.8,d);
                    float3 color = lerp(float3(1,.27,.025),float3(1,.97,.72),crest);
                    return half4(color,alpha*saturate(crest+inner*.63+spokes*.55));
                }
                float swirl = a + 5.7*d + t*2.9;
                float2 flow = float2(cos(swirl),sin(swirl))*d;
                float foam = seaNoise(flow*8)*.58 + seaNoise(flow*19)*.42;
                float bands = sin(swirl*5 + foam*3);
                float rim = d + .06*bands + .075*(noise-.5);
                float lines = smoothstep(.56,.96,bands)*smoothstep(.12,.48,d);
                float3 water = lerp(float3(.012,.025,.095),float3(.01,.47,.59),d);
                water += float3(.07,.34,.38)*lines;
                water = lerp(water,float3(.73,1,1),smoothstep(.68,.9,foam+.24*lines)*smoothstep(.1,.45,d));
                water *= .48+.52*smoothstep(.06,.32,d+.035*bands);
                return half4(water,alpha*(1-smoothstep(.76,.97,rim))*(.92-.3*d+.26*lines));
            }
            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv;
                if (_Kind > 19.5) return playerShot(p,true,_Kind > 20.5);
                if (_Kind > 17.5) return waterEffect(p,_Kind > 18.5,i.color.a);
                if (_Kind >= 0 && _Kind < 1.5) return playerShot(p,false,_Kind > .5);
                float r = length(p);
                if (_Kind > 14.5)
                {
                    float2 cell = floor(p * 18) / 18;
                    float dist = length(cell);
                    if (_Kind > 16.5)
                    {
                        float2 flow = cell * float2(3.2,4.7) - float2(.32,.85) * _Time.y;
                        float heat = .67 * seaNoise(flow) + .33 * seaNoise(flow * 2.8);
                        float edge = dist + .56 * (.5 - heat);
                        float veins = 1 - smoothstep(.012,.065,abs(heat-.54));
                        if (i.color.g > i.color.r + .2)
                        {
                            float3 venom = lerp(float3(.025,.25,.12), float3(.46,1,.05), heat);
                            venom += float3(.22,.32,.025) * veins;
                            return half4(venom, i.color.a * (.56 + .32 * veins) * (1-smoothstep(.57,.98,edge)));
                        }
                        float3 lava = lerp(float3(.4,.04,.025), float3(1,.28,.015), heat);
                        lava = lerp(lava, float3(1,.78,.13), veins);
                        return half4(lava, i.color.a * (.38 + .47 * veins) * (1-smoothstep(.61,.96,edge)));
                    }
                    if (_Kind > 15.5)
                        return half4(i.color.rgb, i.color.a * saturate(1-abs(dist-.87)*9));
                    float core = saturate(1 - dist * 1.65);
                    return half4(lerp(i.color.rgb, float3(1,.98,.78), core), i.color.a * (1-smoothstep(.42,.94,dist)));
                }
                if (_Kind < 1.5)
                {
                    // Enemy sprites have extra transparent padding. Keep the original radius.
                    p *= 2.25;
                    float2 cell = floor(p * 8) + .5;
                    float d = dot(cell, cell);
                    if (d > 64) return 0;

                    // Ink silhouette around a bright one-pixel band, all inside the shot.
                    float3 ink = float3(.027,.039,.082);
                    float3 rim = float3(1,.125,.065);
                    float3 shine = float3(1,.63,.36);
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
                            metal += rim * .16;

                            // Stepped specular crescent and a single reflected spark.
                            if (abs(cell.x + 2) <= 1 && abs(cell.y - 2) <= 1)
                                metal = shine;
                            if (cell.x == -.5 && cell.y == 3.5) metal = rim;
                            if (cell.x == 2.5 && cell.y == -2.5) metal = shine;
                        }
                    }
                    return half4(metal, i.color.a);
                }
                if (_Kind < 2.5)
                {
                    float2 tile = (floor(p*40)+.5)/40;
                    float n = seaNoise(tile*14+_Time.y*.64);
                    float edge = length(tile*float2(1,1.72)) + .074*(n-.5);
                    float crest = abs(edge-.87);
                    float inner = abs(edge-.62);
                    float band = crest < .025 ? .88 : (crest < .055 ? .47 : 0);
                    if (inner < .036) band = .38;
                    float3 foam = n > .57 ? float3(.92,1,1) :
                        (n > .36 ? float3(.48,.86,.92) : float3(.16,.51,.63));
                    return half4(foam,i.color.a*band*(.32+.68*n));
                }
                if (_Kind > 11.5)
                {
                    float3 gold = float3(1,.71,.025);
                    float3 light = float3(1,1,.62);
                    if (_Kind < 12.5)
                    {
                        float radius = length((floor(p*80)+.5)/80);
                        float edge = abs(radius-.82);
                        float rim = 1-smoothstep(.008,.025,edge);
                        float halo = .6*(1-smoothstep(0,.15,edge));
                        float glow = .52*(1-smoothstep(.16,.85,radius));
                        return half4(lerp(gold,light,rim),i.color.a*saturate(rim+halo+glow));
                    }
                    float2 cell = abs(floor(p*8)+.5)/8;
                    float core = _Kind > 13.5 ? length(p) : sqrt(cell.x)+sqrt(cell.y);
                    float star = 1-smoothstep(.98,1.12,core);
                    float shine = 1-smoothstep(.46,.93,core);
                    return half4(lerp(gold,light,shine),i.color.a*max(star,.5*(1-saturate(r))));
                }
                if (_Kind > 10.5)
                {
                    float2 pixel = floor(p*3)+.5;
                    clip(8-dot(pixel,pixel));
                    return half4(pixel.y > .5 ? float3(1,.09,.04) : float3(.62,.012,.025), i.color.a);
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
                    // Coarse beads and longer streaks carried by the existing stretch renderer.
                    float grid = _Kind > 6 ? 7 : 4;
                    float2 tile = (floor(p*grid)+.5)/grid;
                    float edge = length(tile) + .48*(seaNoise(tile*3.2+_Time.y*.55)-.5);
                    float light = .72 - tile.x*.68 + tile.y*.25 - edge*.26;
                    float3 water = light > .72 ? float3(.96,1,1) :
                        (light > .43 ? float3(.60,.90,.98) :
                        (light > .17 ? float3(.24,.66,.82) : float3(.09,.36,.53)));
                    return half4(water,i.color.a*(edge < .55 ? 1 : (edge < .82 ? .58 : 0)));
                }
                if (i.color.g < .01)
                {
                    // Split oak: stepped fracture, dark bark and exposed amber grain.
                    float2 chip = floor(p*8)+.5;
                    float x = chip.x + floor(chip.y*.16+.5);
                    float width = chip.y > 1 ? 2 : (chip.y > -4 ? 1.5 : 1);
                    if (abs(x) > width || chip.y > 7 || chip.y < -7 ||
                        (chip.y > 4 && x == .5) || (chip.y < -5 && x > 0)) return 0;
                    float3 oak = x < -1 ? float3(.27,.105,.07) :
                        (x < 0 ? float3(.68,.32,.13) : float3(.93,.59,.25));
                    if (x > 1 || chip.y > 5) oak = float3(1,.83,.49);
                    return half4(oak,i.color.a);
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
