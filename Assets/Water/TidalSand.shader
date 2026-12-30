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
            float4 _PierMap;

            // Four poses across, three up, above a 384px strip for the village and shells.
            float4 gardenTile(float2 cell, float row, bool beacon)
            {
                float column = floor(4*seaHash(floor(cell)+row*7));
                float frame = foliageFrame(6.28*seaHash(floor(cell)+11));
                float2 origin = float2(fmod(frame,4)*512,384+floor(frame/4)*384);
                float2 tile = beacon ? float2(0,2) : float2(column,row-1);
                float2 pixel = floor(frac(cell)*128)+.5;
                return tex2D(_ShoreGarden,(origin+tile*128+pixel)/float2(2048,1536));
            }

            float3 beachCrab(float3 sand, float2 grid, float shore)
            {
                // Patrol the clear strip between successive rows of rock and palm clusters.
                float2 id = floor(grid + float2(0,.5));
                float2 local = (grid - id) * 128;
                float seed = seaHash(id + 41);
                if (abs(local.y) > 24 || shore < .78 || (id.x != -1 && seed < .67))
                    return sand;

                float cycle = frac(_Time.y * (.12 + .055*seed) + seaHash(id+17));
                float trip = frac(2*cycle);
                float progress = smoothstep(0,.76,trip);
                float side = cycle < .5 ? 1 : -1;
                float x = side * (progress*2-1);
                float2 center = float2(64 + x*(39+6*seed),
                    5*sin(x*3.14+seed*6.28) + 8*(seed-.5));
                float2 pixel = floor(local - floor(center) + float2(16,12));
                if (any(pixel < 0) || any(pixel >= float2(32,24))) return sand;

                // The walking cycle follows distance, so feet stop when the crab slows down.
                float frame = fmod(floor((x+1)*20),8);
                if (trip >= .76)
                    frame = 8 + min(3,floor((trip-.76)*(4/.24)));
                float2 uv = (float2(frame*32,328) + pixel + .5)/float2(2048,1536);
                float4 crab = tex2D(_ShoreGarden,uv);
                return lerp(sand,crab.rgb,crab.a*smoothstep(.78,.89,shore));
            }

            float3 decorate(float3 sand, float2 p, float shore)
            {
                if (_GardenActive == 0) return sand;
                float shell = floor(4*seaHash(floor(p*.25)));
                float2 shellTile = float2(14+fmod(shell,2),floor(shell/2));
                float4 shells = tex2D(_ShoreGarden,(shellTile+frac(p*.25))/float2(16,12));
                sand = lerp(sand,shells.rgb,shells.a*smoothstep(.64,.79,shore));

                // Anchor the grid just west of the gangway. Reserve the waterfront for the buildings.
                float2 local = p - _PierMap.xy - float2(7.5,4.21875);
                float2 grid = (local+float2(10.375,0))*.25;
                grid.y += .55*(seaHash(floor(grid.xx)+13)-.5);
                float2 id = floor(grid);
                if (_PierMap.z > 0 && id.x >= 0 && id.x <= 1 && abs(id.y+.5)<1.9)
                    return sand;
                sand = beachCrab(sand,grid,shore);
                float2 center = p + (.5-frac(grid))*4;
                float depth = tex2Dlod(_Coast,float4((center-_Map.xy)*_Map.zw,0,4)).r;
                float row = depth > .91 ? 1 + floor(3*seaHash(id+23)) : 1;
                // Keep a single leaning palm and a low rock garden beside the beacon.
                bool beacon = _PierMap.z > 0 && id.x == -1 && id.y == 0;
                float4 plants = gardenTile(grid,row,beacon);
                // Offset instead of mirroring so all projected shadows fall to the right.
                float4 grass = gardenTile(grid+7,1,false);
                // Paint both translucent ground shadows before either opaque layer.
                float grassAlpha = grass.a*smoothstep(.78,.93,shore);
                float plantAlpha = plants.a*step(.74,depth)*smoothstep(.66,.79,shore);
                if (plants.a < .99)
                    sand = lerp(sand,plants.rgb,plantAlpha);
                sand = lerp(sand,grass.rgb,grassAlpha);
                return lerp(sand,plants.rgb,plantAlpha*step(.99,plants.a));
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
