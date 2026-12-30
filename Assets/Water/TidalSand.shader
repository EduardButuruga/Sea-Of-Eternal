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

            float landAt(float2 p)
            {
                return tex2Dlod(_Coast,float4((p-_Map.xy)*_Map.zw,0,2)).r;
            }

            // Recover when the feet last crossed a particular print on either leg of the trip.
            float crabPrint(float2 delta, float span, float seed, float cycle, float period,
                            float outward, float inward, float shore, bool coastal)
            {
                float along = floor((delta.x+3)/6)*6;
                float u = along/span;
                if (u < 0 || u > 1) return 0;
                float y = 5*sin((2*u-1)*3.14+seed*6.28) + 8*(seed-.5);
                float2 foot = float2(delta.x-along,delta.y-y+6);
                foot.x += foot.y > 0 ? 1 : -1;
                foot.y = abs(foot.y)-3;
                // Two staggered rows of short, forked impressions.
                float2 toe = floor(foot);
                bool mark = max(abs(toe.x),abs(toe.y)) <= 1 && abs(toe.x-toe.y) < 2;
                if (!mark) return 0;

                // Inverse smoothstep gives the crossing time, including acceleration and stops.
                float crossing = .5 - sin(asin(clamp(1-2*u,-1,1))/3);
                float ageOut = frac(cycle-crossing*outward);
                float ageBack = frac(cycle-.5-(1-crossing)*inward);
                float age = min(ageOut,ageBack)*period;
                float fade = 1-smoothstep(.35,2.7,age);
                if (coastal)
                {
                    // Once the wash passes a print, it stays erased until a new step.
                    if ((cycle > outward || ageOut > cycle) && ageOut < ageBack)
                        fade *= smoothstep(.69,.82,shore);
                }
                return fade * (toe.y < 1 ? -.61 : .32);
            }

            float3 beachCrab(float3 sand, float2 p, float2 grid, float shore)
            {
                float2 id = floor(grid + float2(0,.5));
                float2 local = (grid-id)*128 - float2(64,0);
                if (shore < .43 || min(abs(local.x),abs(local.y)) > 32) return sand;

                // Sample a fixed anchor, so every pixel of a crab sees the same approaching wave.
                float2 anchor = p - local/32;
                float seed = seaHash(id+41);
                float2 gradient = float2(landAt(anchor+float2(2.4,0))-landAt(anchor-float2(2.4,0)),
                                         landAt(anchor+float2(0,2.4))-landAt(anchor-float2(0,2.4)));
                bool coastal = max(abs(gradient.x),abs(gradient.y)) > .62;
                float2 inland = float2(1,0);
                float start = -(39+6*seed);
                float finish = -start;
                float period = 1/(.12+.055*seed);
                float cycle = frac(_Time.y/period + seaHash(id+17));
                float outward = .38;
                float inward = .38;
                if (coastal)
                {
                    inland = abs(gradient.x) >= abs(gradient.y)
                        ? float2(sign(gradient.x),0) : float2(0,sign(gradient.y));
                    if (abs(dot(local,inland.yx)) > 32) return sand;
                    // Locate the waterline within the lane, including on the opposite coast.
                    float edge = 0;
                    [unroll] for (int j=0;j<4;j++)
                        edge += (landAt(anchor+inland*edge) > .5 ? -1 : 1) * (1.2/exp2(j));
                    start = max(-46, floor(edge*32)+32);
                    finish = min(46,start+76);
                    if (finish-start < 29) return sand;
                    float2 probe = anchor + inland*edge;
                    // The run-up in Surf.cginc starts before the crest; sprint then wait for drainage.
                    cycle = frac((surfPhase(probe,_Time.y)-.94-seed*.18)/6.2831853);
                    period = 6.2831853/1.72;
                    outward = .17;
                    inward = .39;
                }
                else if (abs(local.y) > 32 || (id.x != -1 && seed < .67)) return sand;

                float2 lane = float2(dot(local,inland)-start,dot(local,abs(inland.yx)));
                if (coastal) lane.y -= 9;
                float span = finish-start;
                float trip = frac(cycle*2)*.5;
                float duration = cycle < .5 ? outward : inward;
                float u = smoothstep(0,duration,trip);
                if (cycle >= .5) u = 1-u;
                float2 center = float2(span*u,5*sin((2*u-1)*3.14+seed*6.28)+8*(seed-.5));
                float impression = crabPrint(lane,span,seed,cycle,period,outward,inward,shore,coastal);
                sand *= 1 + impression*smoothstep(.53,.71,shore);

                float2 pixel = floor(lane-floor(center)+float2(16,12));
                if (any(pixel < 0) || any(pixel >= float2(32,24))) return sand;
                float frame = fmod(floor(center.x*.42),8);
                if (trip >= duration)
                    frame = 8 + min(3,floor((trip-duration)*4/(.5-duration)));
                float2 uv = (float2(frame*32,328)+pixel+.5)/float2(2048,1536);
                float4 crab = tex2D(_ShoreGarden,uv);
                return lerp(sand,crab.rgb,crab.a*smoothstep(.43,.5,shore));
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
                bool dock = _PierMap.z > 0 && id.x >= 0 && id.x <= 1;
                if (!dock || abs(floor(grid.y+.5)) >= 2)
                    sand = beachCrab(sand,p,grid,shore);
                if (dock && abs(id.y+.5)<1.9)
                    return sand;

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
