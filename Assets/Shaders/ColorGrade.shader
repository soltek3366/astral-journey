// 畫面後製：暖色調、飽和度、對比、輕微暗角。讓整體色調更像手繪 MMO。
Shader "Hidden/AstralJourney/ColorGrade"
{
    Properties
    {
        _MainTex ("", 2D) = "white" {}
        _Saturation ("Saturation", Float) = 1.12
        _Contrast ("Contrast", Float) = 1.08
        _Brightness ("Brightness", Float) = 1.02
        _Tint ("Tint", Color) = (1.04, 1.0, 0.93, 1)
        _Vignette ("Vignette", Float) = 0.45
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Saturation, _Contrast, _Brightness, _Vignette;
            float4 _Tint;

            fixed4 frag (v2f_img i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                float3 col = c.rgb * _Tint.rgb * _Brightness;
                float l = dot(col, float3(0.299, 0.587, 0.114));
                col = lerp(l.xxx, col, _Saturation);
                col = (col - 0.5) * _Contrast + 0.5;
                float2 d = i.uv - 0.5;
                col *= saturate(1.0 - dot(d, d) * _Vignette * 2.0);
                return fixed4(saturate(col), c.a);
            }
            ENDCG
        }
    }
}
