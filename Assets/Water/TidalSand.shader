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
            sampler2D _MainTex, _Garden;
            float4 _PierMap;

            // Four rows of 128px tiles, from shells on the bottom to palms at the top.
            float4 gardenTile(float2 cell, float row)
            {
                float column = floor(4*seaHash(floor(cell)+row*7));
                return tex2D(_Garden,(float2(column,row)+frac(cell))*.25);
            }

            float3 decorate(float3 sand, float2 p, float shore)
            {
                float4 shells = gardenTile(p*.25,0);
                sand = lerp(sand,shells.rgb,shells.a*smoothstep(.64,.79,shore));

                // Anchor the grid just west of the gangway. Reserve the waterfront for the buildings.
                float2 local = p - _PierMap.xy - float2(7.5,4.21875);
                float2 grid = (local+float2(10.375,0))*.25;
                grid.y += .55*(seaHash(floor(grid.xx)+13)-.5);
                float2 id = floor(grid);
                if (_PierMap.z > 0 && id.x >= 0 && id.x <= 1 && abs(id.y+.5)<1.9)
                    return sand;
                float2 center = p + (.5-frac(grid))*4;
                float depth = tex2Dlod(_Coast,float4((center-_Map.xy)*_Map.zw,0,4)).r;
                float row = depth > .91 ? 1 + floor(3*seaHash(id+23)) : 1;
                float4 plants = gardenTile(grid,row);
                // Keep a single leaning palm and a low rock garden beside the beacon.
                if (_PierMap.z > 0 && id.x == -1 && id.y == 0)
                    plants = tex2D(_Garden,(float2(0,3)+frac(grid))*.25);
                float4 grass = gardenTile(float2(-grid.x,grid.y)+7,1);
                sand = lerp(sand,grass.rgb,grass.a*smoothstep(.78,.93,shore));
                return lerp(sand,plants.rgb,plants.a*step(.74,depth)*smoothstep(.66,.79,shore));
            }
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
                float band = floor(5*saturate(.7*dune+.3*detail+.045*ridges))/5;
                float3 sand = lerp(float3(.46,.20,.09),float3(1,.76,.39),band);
                sand *= grain > .87 ? 1.19 : (grain < .13 ? .78 : 1);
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
                sand = decorate(sand,p,shore);
                return half4(breakingSurf(sand,p,shore,_Time.y),alpha);
            }
            ENDCG
        }
    }
}
