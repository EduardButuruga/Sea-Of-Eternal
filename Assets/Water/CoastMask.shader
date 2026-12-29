Shader "Hidden/Sea/CoastMask"
{
    Properties { [PerRendererData] _MainTex ("Beach", 2D) = "white" {} }
    SubShader
    {
        Pass
        {
            Cull Off ZTest Always ZWrite Off
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Map;
            v2f_img vert(appdata_img v)
            {
                v2f_img o;
                float2 uv = (mul(unity_ObjectToWorld,v.vertex).xy - _Map.xy)*_Map.zw;
                o.pos = float4(uv*2-1,0,1);
                #if UNITY_UV_STARTS_AT_TOP
                o.pos.y *= -1;
                #endif
                o.uv = v.texcoord;
                return o;
            }
            half4 frag(v2f_img i) : SV_Target { return tex2D(_MainTex,i.uv).aaaa; }
            ENDCG
        }
    }
}
