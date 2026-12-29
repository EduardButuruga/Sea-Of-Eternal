Shader "Sea/TidalSand"
{
    Properties { [PerRendererData] _MainTex ("Beach", 2D) = "white" {} }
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
            #include "Surf.cginc"
            sampler2D _MainTex;
            struct Varyings { float4 position : SV_POSITION; float2 world : TEXCOORD0; float2 uv : TEXCOORD1; };
            Varyings vert(appdata_img v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld,v.vertex).xy;
                o.uv = v.texcoord;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float alpha = tex2D(_MainTex,i.uv).a;
                float2 p = i.world;
                float shore = coastField(p);
                // Small gaps between beach tiles must not behave like open water.
                float2 uv = (p-_Map.xy)*_Map.zw;
                float2 dx = float2(1.05*_Map.z,0);
                float2 dy = float2(0,1.05*_Map.w);
                float nearSea = min(min(tex2Dlod(_Coast,float4(uv+dx,0,2)).r,
                                        tex2Dlod(_Coast,float4(uv-dx,0,2)).r),
                                    min(tex2Dlod(_Coast,float4(uv+dy,0,2)).r,
                                        tex2Dlod(_Coast,float4(uv-dy,0,2)).r));
                shore = lerp(shore,1,smoothstep(.12,.48,nearSea));
                float dune = seaNoise(p*.54);
                float detail = seaNoise(p*3.1 + dune*2);
                float grain = seaNoise(p*23);
                float ridges = sin(dot(p,float2(8,21))+dune*17+detail*2);
                float3 sand = lerp(float3(.38,.194,.073),float3(.93,.615,.29),.64*dune+.36*detail);
                sand *= .85+.3*grain+.055*ridges;
                // Scattered pebbles with a sunlit rim and a short contact shadow.
                float2 cell = p*3.1;
                float2 id = floor(cell);
                float seed = seaHash(id);
                float2 q = frac(cell)-.25-.5*float2(seaHash(id+5),seaHash(id-3));
                float radius = (.075+.15*seaHash(id+12))*step(.80,seed);
                q.y *= 1.38;
                float stone = 1-smoothstep(radius,radius+.036,length(q));
                sand *= 1-.38*(1-smoothstep(radius,radius+.08,length(q+float2(-.04,.07))))*step(.01,radius);
                sand = lerp(sand,lerp(float3(.105,.078,.054),float3(.62,.5,.36),saturate(.49+q.y*3-q.x)),stone*step(.01,radius));
                float wet = 1-smoothstep(.58,.88,shore+.046*(detail-.5));
                sand = lerp(sand,sand*.42+float3(.014,.032,.04),wet);
                return half4(breakingSurf(sand,p,shore,_Time.y),alpha);
            }
            ENDCG
        }
    }
}
