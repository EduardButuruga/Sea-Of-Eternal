Shader "Sea/Wake"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "SeaNoise.cginc"
            struct Particle
            {
                float4 vertex : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD1;
            };
            Varyings vert(Particle v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld,v.vertex).xy;
                o.color = v.color;
                o.uv = 2*v.uv-1;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float r = dot(i.uv,i.uv);
                float2 p = i.world;
                float grain = seaNoise(p*32 + _Time.y*.65);
                float lace = seaNoise(p*float2(12,17) + grain*.85 - _Time.y*.36);
                float rim = r + .62*(lace-.5) + .38*(grain-.5);
                i.color.a *= (1-smoothstep(.04,.98,rim))*(.3+.7*smoothstep(.2,.8,grain));
                i.color.rgb *= .78+.5*grain;
                return i.color;
            }
            ENDCG
        }
    }
}
