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
                float r = dot(p,p);
                float t = _Time.y;
                float billow = seaNoise(p*2.7 + float2(t*.31,-t*.58));
                float curl = seaNoise(p*6.3 + billow*2.4 - t*.66);
                float fine = seaNoise(p*15 + curl*2 + t*.4);
                float turbulence = .56*billow + .29*curl + .15*fine;
                float density = 1-smoothstep(.03,.94,r+.83*(turbulence-.5));
                density *= 1-smoothstep(.67,1,r);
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
