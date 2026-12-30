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
                float spray = windSpray(p,t,5.4) + windSpray(p*1.55+17,t,6.1);
                cold += float3(.46,.64,.72)*spray*(.13+.34*gust)*(.6+.4*edge);
                cold *= 1-edge*(.58+.16*gust);
                return half4(cold,scene.a);
            }
            ENDCG
        }
    }
}
