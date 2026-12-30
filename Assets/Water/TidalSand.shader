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
                float2 p = seaPixel(i.world);
                float shore = coastField(p);
                float dune = seaNoise(p*.54);
                float detail = seaNoise(p*3.1 + dune*2);
                float grain = seaNoise(p*14);
                float ridges = sin(dot(p,float2(8,21))+dune*17+detail*2);
                float band = floor(6*saturate(.64*dune+.36*detail+.06*ridges))/6;
                float3 sand = lerp(float3(.34,.155,.078),float3(.94,.65,.32),band);
                sand *= grain > .84 ? 1.18 : (grain < .16 ? .78 : 1);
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
                float film = swashFront(p,_Time.y-.52);
                float wet = 1-smoothstep(.52,.87,shore+.046*(detail-.5)-.24*(film-.55));
                alpha *= smoothstep(.39,.62,shore);
                sand = lerp(sand,sand*.42+float3(.014,.032,.04),floor(wet*5+.5)/5);
                return half4(breakingSurf(sand,p,shore,_Time.y),alpha);
            }
            ENDCG
        }
    }
}
