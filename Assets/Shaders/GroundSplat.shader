// 地面混合：用控制圖（R=草、G=泥土、B=石板、A=明暗）混合三張可重複的地面貼圖。
// 給「Art/Environment/ground_*.png」外部素材使用。
// 泥土可以降低飽和度＋調色；石板區會疊上磚縫圖案（_Tiles），讓廣場看起來是鋪石地。
Shader "AstralJourney/GroundSplat"
{
    Properties
    {
        _Control ("Control (R草 G土 B石 A明暗)", 2D) = "red" {}
        _Grass ("Grass", 2D) = "white" {}
        _Dirt ("Dirt", 2D) = "white" {}
        _Stone ("Stone", 2D) = "white" {}
        _Tiling ("Tiling", Float) = 36
        _DirtTint ("Dirt Tint", Color) = (1,1,1,1)
        _DirtDesat ("Dirt Desaturate", Range(0,1)) = 0
        _StoneTint ("Stone Tint", Color) = (1,1,1,1)
        _Tiles ("Plaza Tiles (gray = brightness)", 2D) = "white" {}
        _TileTiling ("Tile Tiling", Float) = 32
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Lambert
        #pragma target 3.0

        sampler2D _Control, _Grass, _Dirt, _Stone, _Tiles;
        float _Tiling, _TileTiling, _DirtDesat;
        fixed4 _DirtTint, _StoneTint;

        struct Input
        {
            float2 uv_Control;
        };

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 w = tex2D(_Control, IN.uv_Control);
            float2 uv = IN.uv_Control * _Tiling;

            fixed3 dirt = tex2D(_Dirt, uv).rgb;
            float l = dot(dirt, float3(0.299, 0.587, 0.114));
            dirt = lerp(dirt, l.xxx, _DirtDesat) * _DirtTint.rgb;

            fixed3 stone = tex2D(_Stone, uv).rgb * _StoneTint.rgb;
            stone *= tex2D(_Tiles, IN.uv_Control * _TileTiling).r * 1.25;

            fixed3 c = tex2D(_Grass, uv).rgb * w.r + dirt * w.g + stone * w.b;
            c /= max(0.001, w.r + w.g + w.b);
            o.Albedo = c * (w.a * 2.0);
        }
        ENDCG
    }
    Fallback "Diffuse"
}
