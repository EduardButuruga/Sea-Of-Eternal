Shader "Voyage/Card Burn"
{
    Properties { [PerRendererData] _MainTex ("Graphic", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 _TextureSampleAdd;
            float2 _Band;
            float _Progress;
            struct Varyings
            {
                float4 vertex : SV_POSITION;
                float4 screen : TEXCOORD0;
                float2 uv : TEXCOORD1;
                fixed4 color : COLOR;
            };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.screen = ComputeScreenPos(o.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }
            fixed4 frag(Varyings i) : SV_Target
            {
                // A shared screen-space edge cuts through the paper, lettering and icon together.
                float2 pos = i.screen.xy / i.screen.w;
                float2 p = floor(pos * _ScreenParams.xy / 3);
                float noise = frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
                float edge = (pos.y - _Band.x) / _Band.y + .5;
                edge += .052 * sin(p.x * .27 + p.y * .12) + .032 * sin(p.x * .75) + noise * .055;
                float d = edge - lerp(-.24, 1.24, _Progress);
                fixed4 color = (tex2D(_MainTex, i.uv) + _TextureSampleAdd) * i.color;
                if (d < 0 && d > -.14 && noise > .946)
                    return fixed4(1, .52, .05, color.a);
                clip(d);
                float3 ember = lerp(float3(1,.95,.25), float3(1,.18,.01), saturate(d * 27));
                color.rgb = lerp(lerp(ember, float3(.12,.025,.01), smoothstep(.034,.074,d)),
                    color.rgb, smoothstep(.075,.145,d));
                return color;
            }
            ENDCG
        }
    }
}
