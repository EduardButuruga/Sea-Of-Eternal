Shader "Sea/LanternLight"
{
    Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend One One ColorMask RGB
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "../Water/SeaNoise.cginc"
            float _Reflection;
            float _Beacon;
            v2f_img vert(appdata_img v)
            {
                v2f_img o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                return o;
            }
            half4 frag(v2f_img i) : SV_Target
            {
                float2 p = i.uv*2-1;
                float t = _Time.y;
                float phase = unity_ObjectToWorld._m03*7;
                float intensity = .92+.11*sin(t*3.4+phase)+.055*sin(t*9-phase);
                if (_Beacon > .5) intensity *= .52+1.6*pow(saturate(cos(t*1.6)),8);
                if (_Reflection > .5)
                {
                    float y = (floor((1-i.uv.y)*96)+.5)/96;
                    p.x = (floor(p.x*28)+.5)/28;
                    float warp = seaNoise(float2(y*23-t,phase+t*.43));
                    float glint = seaNoise(float2(p.x*3+phase,y*45-t*2.7));
                    float x = p.x+(warp-.5)*(.24+.43*y);
                    intensity *= .76*exp2(-x*x*10-y*4)*smoothstep(.37,.84,glint)*smoothstep(0,.1,y)*(1-y);
                }
                else
                {
                    float d = dot(p,p);
                    intensity *= .36*exp2(-8*d)+1.4*exp2(-92*d);
                }
                return half4(float3(1,.39,.066)*intensity,0);
            }
            ENDCG
        }
    }
}
