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

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 surface : TEXCOORD1;
                float cloth : TEXCOORD2;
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
                float t = _Time.y;
                float ripple = sin(9*u+3*h-5.3*t) + .43*sin(16*u-5*h-7.4*t);
                // Pressure bows the center out of the picture plane. Smaller folds travel towards the clew.
                float billow = sin(UNITY_PI*saturate(h)) * sin(UNITY_PI*saturate(u));
                float3 p = float3(v.vertex.xy*_Size.xy,0);
                p.z = -(.16+.075*_Pressure)*billow - cloth*.024*ripple;
                p.x += _Mirror*cloth*(.065*_Pressure + .013*ripple + .019*sin(4*t-5*h));
                p.y += cloth*(.026*_Pressure + .022*ripple*saturate(h));
                o.surface = p;
                o.cloth = cloth;
                o.position = UnityObjectToClipPos(float4(p,1));
                o.uv = uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 color = tex2D(_MainTex,i.uv)*_Tint;
                float3 n = normalize(cross(ddx(i.surface),ddy(i.surface)));
                n *= sign(n.z);
                float light = dot(n,float3(-.48,.61,.63))-.63;
                color.rgb *= 1 + .52*i.cloth*light;
                return color;
            }
            ENDCG
        }
    }
}
