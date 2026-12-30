Shader "Hidden/Sea/Mist"
{
    Properties { _MainTex ("Scene", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "SeaNoise.cginc"
            sampler2D _MainTex;
            float4 _View;

            // One fading spray particle per moving cell, aligned with the wind.
            float windSpray(float2 p, float t, float speed)
            {
                float2 grid = float2(dot(p,float2(.96,.28)),dot(p,float2(-.28,.96)));
                grid.x -= speed*(t-.21*cos(t*1.14));
                grid *= float2(.39,.92);
                float2 cell = floor(grid);
                float seed = seaHash(cell);
                float life = frac(t*.64+seed);
                float2 d = frac(grid)-.5;
                d.y += .58*(seaHash(cell+7.3)-.5) + .09*sin(life*6.283);
                d /= float2(.025+.14*seed*seed,.022);
                return (1-smoothstep(.04,1,dot(d,d)))*smoothstep(.2,.8,seed)*4*life*(1-life);
            }

            float rainLayer(float2 p, float t, float speed)
            {
                float2 grid = float2(dot(p,float2(.91,.42)),dot(p,float2(.42,-.91)));
                grid.y -= speed*t;
                grid *= float2(1.7,.64);
                float2 cell = floor(grid);
                float seed = seaHash(cell);
                float2 d = frac(grid)-.5;
                d.x += .86*(seaHash(cell+4.8)-.5);
                d.y += .48*(seed-.5);
                d /= float2(.032,.09+.14*seed);
                return (1-smoothstep(.0,1,dot(d,d)))*smoothstep(.24,.94,seed);
            }

            half4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv - .5;
                float2 p = _View.xy + uv*_View.zw;
                float t = _Time.y;
                float2 drift = p*float2(.084,.15) - t*float2(.032,.016);
                float veil = seaNoise(drift);
                veil = .56*veil + .3*seaNoise(drift*2.4+veil+t*.018)
                     + .14*seaNoise(drift*6.2 + veil - t*.04);
                // Narrow banks drift across the slower, broader veil.
                float wisps = seaNoise(p*float2(.21,1.08) + veil*1.6 - t*float2(.12,.024));
                float density = smoothstep(.24,.76,veil + .22*(wisps-.5));
                float radiusSq = dot(uv,uv);
                float gust = seaGust(t);
                float edge = smoothstep(.025,.43,radiusSq*(.93+.24*gust+.26*(veil-.5)));
                float fog = (.08+.26*density) + smoothstep(.012,.29,radiusSq)*(.09+.33*density);
                half4 scene = tex2D(_MainTex,i.uv);
                float luma = dot(scene.rgb,float3(.213,.715,.072));
                float light = smoothstep(.18,.8,luma);
                float3 cold = lerp(scene.rgb,luma.xxx,.26)*float3(.58,.69,.84);
                cold = lerp(cold,scene.rgb,.65*light);
                float3 mist = lerp(float3(.038,.065,.09),float3(.16,.214,.245),density);
                cold = lerp(cold,mist,fog*(1-.45*light));
                float sunlight = saturate(.6+uv.y-.45*uv.x);
                float3 sunny = scene.rgb*float3(1.19,1.08,.84) + float3(.064,.042,.009)*sunlight;
                // Above breeze intensity, soften the warm cast without dimming the scene.
                sunny = lerp(sunny,scene.rgb*1.08+.044*sunlight,.25*smoothstep(.68,1,_Weather.w));
                cold = lerp(cold,sunny,_Weather.w);
                float night = _VoyageSky.x;
                float dawn = _VoyageSky.y;
                float dusk = _VoyageSky.z;
                float3 twilight = dawn*float3(1,.52,.21) + dusk*float3(1,.21,.105);
                float horizon = saturate(.5+uv.y+uv.x*(dusk-dawn));
                cold *= lerp(1,float3(.96,.57,.67),dawn+dusk);
                cold += twilight*(.025+.21*horizon*horizon)*(.52+.48*_Weather.w);
                // Preserve luminous windows and silver highlights in the blue shadows.
                float3 moonlit = scene.rgb*float3(.17,.28,.52)+float3(.003,.008,.024);
                moonlit += mist*fog*.17;
                moonlit = lerp(moonlit,scene.rgb,smoothstep(.47,.94,luma));
                cold = lerp(cold,moonlit,night);
                float spray = windSpray(p,t,5.4) + windSpray(p*1.55+17,t,6.1);
                cold += float3(.46,.64,.72)*spray*(.13+.34*gust)*(.6+.4*edge)*_Weather.y;
                float flash = seaLightning(t);
                float rain = rainLayer(p,t,13) + .58*rainLayer(p*1.6+23,t,16);
                cold += float3(.44,.62,.8)*rain*(.19+.23*gust+.32*flash)*_Weather.x;
                cold *= 1-edge*lerp(.58+.16*gust*_Weather.y,.18,_Weather.w*(1-night));
                if (flash > 0)
                {
                    // Distant lightning lights one bank of clouds, leaving the ship readable.
                    float source = seaHash(float2(_StrikeTime,9.2))-.5;
                    float2 delta = uv-float2(source,.56);
                    float glow = exp2(-4*dot(delta,delta));
                    cold += float3(.53,.71,1)*flash*(.055+glow*(.21+.34*density));
                }
                return half4(cold,scene.a);
            }
            ENDCG
        }
    }
}
