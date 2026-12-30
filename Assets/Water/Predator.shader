Shader "Sea/Predator"
{
    Properties { _MainTex ("Predators", 2D) = "white" {} }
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
            #include "SeaNoise.cginc"
            sampler2D _MainTex;
            float4 _Region, _Stroke, _Tint;
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD1;
                float2 local : TEXCOORD2;
                float depth : TEXCOORD3;
            };

            Varyings vert(appdata_img v)
            {
                Varyings o;
                float t = _Stroke.x;
                float orca = step(1.5,_Stroke.z);
                float flip = _Stroke.y;
                float u = v.texcoord.x;
                float h = (v.texcoord.y-.5)*_Region.w/_Region.z;
                // Integrate the tangent along the spine to keep each section's length
                // during a stroke. Fish yaw the tail, cetaceans pitch their flukes.
                float reach = max(0,.72-u);
                float2 spine = float2(max(u,.72)-.5,0);
                float angle = 0;
                [unroll] for (int j=0; j<6; j++)
                {
                    float d = reach*(j+.5)/6;
                    angle = .76*d*sin(t-6.1*d);
                    spine -= float2(cos(angle),sin(angle))*(reach/6);
                }
                float2 axis = lerp(float2(.55,.835),float2(.96,-.28),orca);
                float3 p = float3(spine.x-h*sin(angle)*axis.x,spine.y*axis);
                p.y += h*cos(angle*axis.x);
                p.z -= .04*saturate(1-10*h*h)*sin(UNITY_PI*u);
                float jaw = smoothstep(.82,.99,u)*(1-smoothstep(.22,.44,v.texcoord.y));
                p.y -= jaw*(.008+.009*sin(t*.71));
                p.y = flip*(p.y+.009*sin(t*.47+u*3));
                o.depth = p.z;
                o.local = v.texcoord;
                o.uv = _Region.xy + v.texcoord*_Region.zw;
                o.position = UnityObjectToClipPos(float4(p,1));
                o.world = mul(unity_ObjectToWorld,float4(p,1)).xy;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 c = tex2D(_MainTex,i.uv)*_Tint;
                float edge = min(min(i.local.x,1-i.local.x),min(i.local.y,1-i.local.y));
                c.a *= smoothstep(0,.013,edge);
                clip(c.a-.012);
                float t = _Time.y;
                float2 p = i.world;
                float swell = sin(.62*p.x+1.19*p.y-1.65*t+.54*sin(.83*p.x-.47*p.y+.46*t));
                float chop = seaNoise(p*float2(5,11)+float2(.68,-.91)*t);
                float height = i.local.y+.074*swell+.14*(chop-.5)-i.depth;
                float submerged = 1-smoothstep(.12,.47,height);
                float sheen = 1-smoothstep(.008,.045,abs(chop-.52));
                c.rgb = lerp(c.rgb*1.08,c.rgb*float3(.27,.56,.67)+float3(.014,.059,.082),submerged);
                c.rgb += float3(.15,.43,.57)*sheen*(.045+.15*submerged);
                c.a *= 1-.48*submerged;
                return c;
            }
            ENDCG
        }
    }
}
