Shader "Sea/PowderBlast"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ PIXEL_MUZZLE
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "../../../Water/SeaNoise.cginc"
            float _Fire;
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
                #if defined(PIXEL_MUZZLE)
                // Sample on each rotating particle's own grid so the pixels follow its motion.
                if (i.color.b < .5)
                {
                    float2 cell = abs(floor(p * 3.5) + .5);
                    float coverage = step(cell.x + cell.y, 3.1);
                    float a = coverage * i.color.a;
                    float3 ember = cell.x + cell.y < 1.5 ? float3(1,.96,.58) :
                        (cell.x + cell.y < 2.5 ? float3(1,.58,.08) : float3(.96,.18,.025));
                    return half4(ember * a * 1.55, a);
                }
                bool pixelArt = true;
                #else
                bool pixelArt = i.color.g < .01;
                #endif
                float grid = _Fire > .5 ? 7 : 10;
                if (pixelArt) p = (floor(p * grid) + .5) / grid;
                float r = dot(p,p);
                float t = _Time.y;
                float billow = seaNoise(p*2.7 + float2(t*.31,-t*.58));
                float curl = seaNoise(p*6.3 + billow*2.4 - t*.66);
                float fine = seaNoise(p*15 + curl*2 + t*.4);
                float turbulence = .56*billow + .29*curl + .15*fine;
                float density = 1-smoothstep(.03,.94,r+.83*(turbulence-.5));
                density *= 1-smoothstep(.67,1,r);
                if (pixelArt && _Fire > .5)
                {
                    float heat = density * (.55 + .72*i.color.a);
                    float3 flame = heat > .90 ? float3(1,.96,.71) :
                        (heat > .65 ? float3(1,.72,.16) :
                        (heat > .39 ? float3(1,.32,.045) : float3(.86,.085,.025)));
                    float band = floor(density * 5 + .5) / 5;
                    // The broad, faint flash should taper sooner than the incandescent jets.
                    float falloff = lerp(band * band, .44 + .56*band, smoothstep(.19,.62,i.color.a));
                    float a = i.color.a * step(.13,density) * falloff;
                    return half4(flame * a * 1.13, a * .95);
                }
                if (pixelArt)
                {
                    // Cool shadow, slate midtone and silver edges on the powder clouds.
                    float light = .64*billow - .24*curl - .33*p.y;
                    float3 ash = light < .07 ? float3(.13,.16,.23) :
                        (light < .24 ? float3(.32,.37,.45) :
                        (light < .39 ? float3(.52,.58,.63) : float3(.77,.79,.78)));
                    float a = i.color.a * (density > .68 ? .92 : (density > .32 ? .64 : .34)) * step(.12,density);
                    return half4(ash * a,a);
                }
                if (_Fire > .5)
                {
                    float core = density*density*i.color.a;
                    float3 heat = lerp(float3(1,.085,.006),float3(1,.86,.37),core*core);
                    return half4(heat*core*2.4 + float3(.28,.067,.006)*exp2(-5*r)*i.color.a,0);
                }
                float opacity = i.color.a*density*(.48+.65*curl);
                float3 smoke = lerp(float3(.105,.124,.14),float3(.65,.66,.63),
                                    saturate(.27-.33*p.y+.64*billow-.24*curl));
                return half4(smoke*i.color.rgb*opacity,opacity);
            }
            ENDCG
        }
    }
}
