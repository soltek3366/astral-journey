// 城鎮零件用的材質：跟 Standard 一樣的光照，多一個 _Fade（1 = 正常，0 = 全部挖空）。
// 變淡時用 4×4 網點把部分像素挖掉，其餘照不透明方式畫，所以不會有半透明排序的問題。
// _Fade 由 TownFader 透過 MaterialPropertyBlock 逐個零件設定。
Shader "AstralJourney/TownDither"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0,1)) = 0.08
        _Fade ("Fade", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        half _Glossiness;
        half _Fade;

        struct Input
        {
            float2 uv_MainTex;
            float4 screenPos;
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            if (_Fade < 0.999)
            {
                // 螢幕上的像素位置 → 4×4 網點的門檻值
                float2 px = floor(IN.screenPos.xy / max(IN.screenPos.w, 0.0001) * _ScreenParams.xy);
                int2 m = int2(fmod(px, 4.0));
                const float4x4 bayer = float4x4( 0,  8,  2, 10,
                                                12,  4, 14,  6,
                                                 3, 11,  1,  9,
                                                15,  7, 13,  5);
                clip(_Fade - (bayer[m.y][m.x] + 0.5) / 16.0);
            }
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Metallic = 0;
            o.Smoothness = _Glossiness;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"   // 陰影照常（變淡中的零件仍會投下完整的影子）
}
