Shader "Sea/Harbor"
{
    Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "../Water/SeaNoise.cginc"
            sampler2D _MainTex;
            float _Facade;
            float _Smoke;
            float4 _Panel;
            float _Wind;
            float4 _Lamps[3];
            float _ShadowHeight;
            float _Waterfront;
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD1;
                half4 color : COLOR;
            };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                if (_ShadowHeight > 0)
                {
                    float height = v.vertex.y + _ShadowHeight;
                    float reach = height * min(1, 1.1 / _ShadowHeight);
                    v.vertex.x += reach * .29;
                    v.vertex.y = -.82 * _ShadowHeight - height * .15;
                }
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.world = mul(unity_ObjectToWorld,v.vertex).xy;
                o.color = v.color;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                if (_ShadowHeight > 0)
                    return half4(.026,.015,.048,.58 * tex2D(_MainTex,i.uv).a);
                float t = _Time.y;
                float2 p = (floor(i.world*32)+.5)/32;
                if (_Smoke > .5)
                {
                    float2 uv = floor(i.uv*32)/32;
                    float plume = 0;
                    [unroll] for (int j=0; j<4; j++)
                    {
                        float h = frac(t*.39 + j*.25 + _Smoke);
                        float drift = h*(.28+.11*sin(t*2+h*6+_Smoke));
                        float2 d = uv - float2(.33+drift,h);
                        float r = .065+.145*h;
                        plume += (1-smoothstep(.55*r,r,length(d)))*(1-h)*smoothstep(0,.1,h);
                    }
                    return half4(.64,.59,.53,.42*saturate(plume));
                }
                float2 uv = i.uv;
                if (_Panel.z > 0)
                {
                    float2 panel = (uv-_Panel.xy)/_Panel.zw;
                    if (_Wind == 0)
                    {
                        if (all(panel >= 0) && all(panel < 1)) discard;
                    }
                    else
                    {
                        // Keep the mast or top rail fixed and ease into the static fabric at the edges.
                        float edge = saturate(8*min(panel.x,1-panel.x))*saturate(6*min(panel.y,1-panel.y));
                        float weight = _Wind > 0 ? panel.x : 1-panel.y;
                        uv.y += _Panel.w*edge*weight*abs(_Wind)*sin(5*t-7*panel.x+panel.y);
                    }
                }
                float4 s = tex2D(_MainTex,uv);
                if (_Waterfront > 0 && _GardenActive > 0)
                {
                    // The three slices share full-image UVs and one pose across both seams.
                    float2 pixel = floor(uv*float2(144,288))+.5;
                    pixel.x += 144*foliageFrame(1.7);
                    s = tex2D(_ShoreGarden,pixel/float2(2048,1536));
                }
                float3 amber = float3(1,.43,.105);
                float flame = smoothstep(.68,.95,s.r)*smoothstep(.12,.48,s.r-s.b);
                if (_Facade > .5)
                {
                    float flicker = seaNoise(p*.9 + t*2);
                    s.rgb *= float3(.88,.92,1.04);
                    s.rgb += amber*flame*(.38+.31*flicker+.12*sin(t*3+p.x*2));
                }
                else
                {
                    float grain = seaNoise(p*float2(2,38));
                    float wet = seaNoise(p*float2(.92,2.1)+grain*.23);
                    float luma = dot(s.rgb,float3(.21,.72,.07));
                    float3 wood = lerp(s.rgb,luma.xxx,.08)*float3(.91,.91,1.02);
                    wood *= grain > .58 ? 1.08 : .96;
                    wood += float3(.045,.085,.12)*step(.61,wet)*step(.45,grain);
                    float light = 0;
                    [unroll] for (int k=0;k<3;k++)
                    {
                        float2 d = (p-_Lamps[k].xy)*float2(.87,1.22);
                        float f = .94+.06*sin(t*4.3+k*13)+.04*sin(t*8.7+k);
                        light += f*exp2(-2.45*dot(d,d));
                    }
                    s.rgb = wood + amber*(light*(.15+.72*luma)+flame*.28);
                }
                return s*i.color;
            }
            ENDCG
        }
    }
}
