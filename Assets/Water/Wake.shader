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
            };
            Varyings vert(Particle v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = 2*v.uv-1;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float r = dot(i.uv,i.uv);
                i.color.a *= (1-smoothstep(.16,1,r))*(.44+.56*smoothstep(.04,.32,r));
                return i.color;
            }
            ENDCG
        }
    }
}
