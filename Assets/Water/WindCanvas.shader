Shader "Sea/WindCanvas"
{
    Properties { _MainTex ("Ship", 2D) = "white" {} }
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
            sampler2D _MainTex;
            float4 _Yard, _Foot, _Size, _Tint;
            float _Pressure, _Mirror;
            float _Fleet, _Livery;
            float4 _Sinking;
            float4 _VoyageSky, _LampsUV;
            float4 _Region, _MainTex_TexelSize;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 surface : TEXCOORD1;
                float cloth : TEXCOORD2;
                float2 world : TEXCOORD3;
                float2 deck : TEXCOORD4;
            };

            Varyings vert(appdata_img v)
            {
                Varyings o;
                float2 uv = v.texcoord;
                float x = .5 + (uv.x-.5)*_Mirror;
                float u = (x-_Yard.x)/(_Yard.z-_Yard.x);
                float top = lerp(_Yard.y,_Yard.w,saturate(u));
                float bottom = lerp(_Foot.x,_Foot.y,saturate(u));
                float h = (1-uv.y-top)/(bottom-top);
                float falloff = smoothstep(0,.27,h)*(1-smoothstep(.86,1.14,h));
                float panel = smoothstep(-.075,.13,u)*(1-smoothstep(.97,1.22,u));
                float cloth = falloff*panel;
                if (_Fleet > 1.5 && _Size.x > 3)
                {
                    float aft = smoothstep(.06,.14,x)*(1-smoothstep(.22,.29,x));
                    cloth += aft*smoothstep(.29,.44,1-uv.y)*(1-smoothstep(.51,.61,1-uv.y));
                }
                float t = _Time.y;
                float ripple = sin(9*u+3*h-5.3*t) + .43*sin(16*u-5*h-7.4*t);
                // Pressure bows the center out of the picture plane. Smaller folds travel towards the clew.
                float billow = sin(UNITY_PI*saturate(h)) * sin(UNITY_PI*saturate(u));
                float3 p = float3(v.vertex.xy*_Size.xy,0);
                p.z = -(.16+.075*_Pressure)*billow - cloth*.024*ripple;
                p.x += _Mirror*cloth*(.065*_Pressure + .013*ripple + .019*sin(4*t-5*h));
                p.y += cloth*(.026*_Pressure + .022*ripple*saturate(h));
                o.surface = p;
                o.world = mul(unity_ObjectToWorld,float4(p,1)).xy;
                o.cloth = cloth;
                o.deck = float2(x,1-uv.y);
                o.position = UnityObjectToClipPos(float4(p,1));
                o.uv = _Fleet > .5 ? (_Region.xy+float2(x,uv.y)*_Region.zw)*_MainTex_TexelSize.xy : uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 color = tex2D(_MainTex,i.uv);
                if (_Fleet > .5)
                {
                    color.a = smoothstep(.31,.82,color.a);
                    float navy = smoothstep(.001,.019,color.b-color.r);
                    float gold = smoothstep(.18,.65,color.r)*saturate((color.r-color.b)*3);
                    if (_Livery > 1.5)
                    {
                        color.rgb = lerp(color.rgb, color.b*float3(2.45,.24,.14), navy);
                        color.rgb += float3(.65,.085,.005)*gold;
                    }
                    else if (_Livery > .5)
                    {
                        float value = dot(color.rgb,float3(.31,.55,.14));
                        color.rgb = value*float3(.45,1.56,1.36) + float3(.04,.9,.65)*gold;
                        color.rgb += navy*float3(.004,.064,.04);
                    }
                    else color.rgb *= float3(1.13,1.17,1.22);
                }
                color *= _Tint;
                float3 n = normalize(cross(ddx(i.surface),ddy(i.surface)));
                n *= sign(n.z);
                float light = dot(n,float3(-.48,.61,.63))-.63;
                color.rgb *= 1 + .52*i.cloth*light;
                if (_VoyageSky.x > 0)
                {
                    float2 a = (i.deck-_LampsUV.xy)*_Size.xy;
                    float2 b = (i.deck-_LampsUV.zw)*_Size.xy;
                    float r2 = min(dot(a,a),dot(b,b));
                    float flame = .94+.06*sin(_Time.y*6+i.world.x*3);
                    float lamp = _VoyageSky.x*flame*(1-saturate(_Sinking.x*3));
                    float glow = exp2(-25*r2);
                    float core = exp2(-360*r2);
                    color.rgb += float3(1,.45,.095)*lamp*(.65*glow+2.6*core);
                    color.a = max(color.a, lamp*(.28*glow+.72*core));
                }
                if (_Sinking.x > 0)
                {
                    float wave = .046*sin(5*i.world.x+3*_Time.y)+.023*sin(14*i.world.x-4*_Time.y);
                    float height = i.world.y - _Sinking.y + wave;
                    float wet = 1-smoothstep(-.16,.11,height);
                    color.rgb *= 1-.52*saturate(_Sinking.x*2);
                    color.rgb += float3(1,.24,.025)*_Sinking.z*saturate(1-height*.48);
                    color.rgb = lerp(color.rgb,float3(.038,.16,.19),wet*.76);
                    color.a *= smoothstep(-.37,.055,height);
                }
                return color;
            }
            ENDCG
        }
    }
}
