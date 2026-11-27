Shader "Kampai/Transparent/3 Color Blend"
{
Properties
{
    _TransparencyMask ("Channel Map (RGBA)", 2D) = "gray" {}
    _colorR ("Color R", Color) = (0.0661765,0.0661765,0.0661765,1)
    _colorG ("Color G", Color) = (0.0205991,0.366995,0.933824,1)
    _colorB ("Color B", Color) = (0.522059,0.822008,1,1)
    _color_boost ("Color Boost", Float) = 1
    _NightGlow ("Night Glow", Range(0,1)) = 0
}


SubShader
{
    Tags { "Queue"="Transparent" "RenderType"="Transparent" }

    Pass
    {
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        CGPROGRAM

        #pragma vertex vert
        #pragma fragment frag
        #pragma target 2.0

        #include "UnityCG.cginc"

        sampler2D _TransparencyMask;
        float4 _TransparencyMask_ST;
        #include "KampaiNight.cginc"

        fixed4 _colorR;
        fixed4 _colorG;
        fixed4 _colorB;
        fixed _color_boost;
        half _NightGlow;

        struct appdata
        {
            float4 vertex : POSITION;
            float2 uv : TEXCOORD0;
        };

        struct v2f
        {
            float4 pos : SV_POSITION;
            float2 uv : TEXCOORD0;
        };

        v2f vert (appdata v)
        {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.uv = TRANSFORM_TEX(v.uv, _TransparencyMask);
            return o;
        }

        fixed4 frag (v2f i) : SV_Target
        {
            fixed4 mask = tex2D(_TransparencyMask, i.uv);

            fixed3 colRG = lerp(_colorR.rgb, _colorG.rgb, mask.g);
            fixed3 colRGB = lerp(colRG, _colorB.rgb, mask.b);

            fixed4 finalColor;
            finalColor.rgb = colRGB * _color_boost;
            
            finalColor.rgb = ApplyKampaiNight(finalColor.rgb, _NightGlow);
            
            finalColor.a = mask.a * step(0.5, mask.a);

            return finalColor;
        }

        ENDCG
    }
}

Fallback "Transparent/Diffuse"
}
