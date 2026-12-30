Shader "Sea/GullFlight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Flight", 2D) = "white" {}
        _Shadow ("Shadow", Float) = 0
    }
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

            sampler2D _MainTex, _SeaCoastMask, _PierMask;
            float4 _SeaCoastMap, _PierMap;
            float _Shadow;
            struct Flight
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD1;
                half opacity : COLOR;
            };
            Flight vert(appdata_full v)
            {
                Flight o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.world = mul(unity_ObjectToWorld,v.vertex).xy;
                o.opacity = v.color.a;
                return o;
            }
            half4 frag(Flight i) : SV_Target
            {
                if (_Shadow < .5) return tex2D(_MainTex,i.uv);
                float2 p = (floor(i.world * 32) + .5) / 32;
                float2 coast = (p - _SeaCoastMap.xy) * _SeaCoastMap.zw;
                float water = 1 - smoothstep(.08,.55,tex2D(_SeaCoastMask,coast).r);
                if (_Shadow > 1.5)
                    return half4(.15,.06,.025,tex2D(_MainTex,i.uv).a*.66*i.opacity*(1-water));
                float2 dock = (p - _PierMap.xy) * _PierMap.zw;
                if (all(dock > 0) && all(dock < 1))
                    water *= 1 - tex2Dlod(_PierMask,float4(dock,0,0)).a;

                // Displace along the height of the strip so adjacent poses cannot bleed in.
                float wave = sin(p.y*24 + p.x*5 - _Time.y*4);
                float2 uv = i.uv + float2(0,water * wave * .035);
                half a = tex2D(_MainTex,uv).a;
                return half4(lerp(float3(.047,.021,.044),float3(.002,.016,.034),water),
                    a * lerp(.46,.59 + .09*wave,water));
            }
            ENDCG
        }
    }
}
