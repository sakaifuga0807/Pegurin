Shader "UI/TitleButtonRecolor"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _TopColor ("Top", Color) = (0.55, 1, 0.35, 1)
        _BottomColor ("Bottom", Color) = (0.05, 0.75, 0.55, 1)
        _Blend ("Blend", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            sampler2D _MainTex;
            float4 _TopColor, _BottomColor;
            float _Blend;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            float3 ToHsv (float3 c)
            {
                float maxC = max(c.r, max(c.g, c.b));
                float d = maxC - min(c.r, min(c.g, c.b));
                float h = 0;
                if (d > 0.0001)
                {
                    if (maxC == c.r) h = (c.g - c.b) / d;
                    else if (maxC == c.g) h = (c.b - c.r) / d + 2;
                    else h = (c.r - c.g) / d + 4;
                }
                return float3(frac(h / 6), maxC > 0 ? d / maxC : 0, maxC);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float4 col = tex2D(_MainTex, i.uv);
                float3 rgb = col.rgb;
                float3 top = _TopColor.rgb, bottom = _BottomColor.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb = LinearToGammaSpace(rgb);
                top = LinearToGammaSpace(top);
                bottom = LinearToGammaSpace(bottom);
                #endif

                // ‡‚Ì•”•ª‚¾‚¯‚ğ‘ÎÛ‚É‚·‚é(”’‚¢•¶š‚Æ”Z‚¢‰æ‚è‚Íc‚·)
                float3 hsv = ToHsv(rgb);
                float mask = step(0.65, hsv.x) * step(hsv.x, 0.9)
                           * smoothstep(0.1, 0.25, hsv.y) * smoothstep(0.25, 0.4, hsv.z);

                float3 target = lerp(bottom, top, i.uv.y);
                float3 painted = lerp(float3(1, 1, 1), target, saturate(hsv.y / 0.45)) * saturate(hsv.z * 1.1);
                rgb = lerp(rgb, painted, mask * _Blend);

                #ifndef UNITY_COLORSPACE_GAMMA
                rgb = GammaToLinearSpace(rgb);
                #endif
                return float4(rgb, col.a) * i.color;
            }
            ENDCG
        }
    }
}