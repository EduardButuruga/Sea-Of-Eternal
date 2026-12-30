Shader "Sea/Harbor"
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
            #include "../Water/SeaNoise.cginc"
            sampler2D _MainTex;
            float _Facade;
            float4 _Lamps[6];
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
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.world = mul(unity_ObjectToWorld,v.vertex).xy;
                o.color = v.color;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float4 s = tex2D(_MainTex,i.uv);
                float t = _Time.y;
                float2 p = (floor(i.world*32)+.5)/32;
                float3 amber = float3(1,.43,.105);
                float flame = smoothstep(.68,.95,s.r)*smoothstep(.12,.48,s.r-s.b);
                if (_Facade > .5)
                {
                    float flicker = seaNoise(p*.9 + t*2);
                    s.rgb *= float3(.88,.92,1.04);
                    s.rgb += amber*flame*(.78+.48*flicker);
                }
                else
                {
                    float grain = seaNoise(p*float2(2,38));
                    float wet = seaNoise(p*float2(.92,2.1)+grain*.23);
                    float luma = dot(s.rgb,float3(.21,.72,.07));
                    float3 wood = lerp(s.rgb,luma.xxx,.14)*float3(.77,.85,1.03);
                    wood *= grain > .58 ? 1.08 : .96;
                    wood += float3(.045,.085,.12)*step(.61,wet)*step(.45,grain);
                    float light = 0;
                    [unroll] for (int k=0;k<6;k++)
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
