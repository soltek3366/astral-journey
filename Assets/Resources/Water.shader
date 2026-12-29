// 會動的水面（不需要貼圖，全部用程式算）：
//   三道長波＋兩層流動的小漣漪（只改法線，水面本身是平的）、淺水到深水的顏色、
//   岸邊白色水花、淺水處的光紋、天空倒影（自己算，不靠反射探針）。
// _Shape 0 = 圓形水池（_Center = 中心 x,z、_Radius = 半徑）；1 = 湖岸是一條東西向的線（_ShoreZ 以北是水）。
Shader "AstralJourney/Water"
{
    Properties
    {
        _Shallow ("Shallow", Color) = (0.42,0.68,0.70,1)
        _Deep ("Deep", Color) = (0.14,0.36,0.48,1)
        _Foam ("Foam", Color) = (0.92,0.96,0.95,1)
        _SkyTop ("Sky zenith", Color) = (0.45,0.62,0.80,1)
        _SkyHorizon ("Sky horizon", Color) = (0.78,0.86,0.88,1)
        _Shape ("Shape 0=pool 1=shore line", Float) = 0
        _Center ("Pool center (x,z)", Vector) = (0,0,0,0)
        _Radius ("Pool radius", Float) = 5
        _ShoreZ ("Shore z", Float) = 0
        _DepthRange ("Shallow to deep (m)", Float) = 3
        _FoamWidth ("Foam width (m)", Float) = 0.45
        _WaveScale ("Wave size", Float) = 1
        _Bands ("Color bands (0 = smooth)", Float) = 0
        _FoamLine ("Second foam line (0 = off)", Float) = 0
        _SkyStrength ("Sky reflection strength", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        fixed4 _Shallow, _Deep, _Foam, _SkyTop, _SkyHorizon;
        float _Shape, _Radius, _ShoreZ, _DepthRange, _FoamWidth, _WaveScale, _Bands, _FoamLine, _SkyStrength;
        float4 _Center;

        struct Input
        {
            float3 worldPos;
            float3 viewDir;
        };

        float Hash21(float2 p)
        {
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }

        float Noise(float2 p)
        {
            float2 i = floor(p), f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            float a = Hash21(i), b = Hash21(i + float2(1, 0)), c = Hash21(i + float2(0, 1)), d = Hash21(i + float2(1, 1));
            return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
        }

        float Ripple(float2 q, float2 r) { return Noise(q) * 0.6 + Noise(r) * 0.4; }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float t = _Time.y;
            float2 p = IN.worldPos.xz / _WaveScale;

            // 三道不同方向、速度的長波（斜率）
            float2 d1 = float2(0.94, 0.33), d2 = float2(-0.51, 0.86), d3 = float2(0.20, -0.98);
            float2 g = d1 * (0.9 * 0.06) * cos(dot(d1, p) * 0.9 + t * 1.1)
                     + d2 * (1.7 * 0.035) * cos(dot(d2, p) * 1.7 + t * 1.6)
                     + d3 * (2.9 * 0.018) * cos(dot(d3, p) * 2.9 + t * 2.3);
            // 兩層往不同方向流動的小漣漪（用雜訊的差分算斜率）
            float2 q = p * 2.2 + float2(t * 0.35, t * 0.22);
            float2 r = p * 4.1 + float2(-t * 0.28, t * 0.40);
            const float e = 0.05;
            float n0 = Ripple(q, r);
            g += float2(Ripple(q + float2(e, 0), r + float2(e, 0)) - n0, Ripple(q + float2(0, e), r + float2(0, e)) - n0) / e * 0.04;
            o.Normal = normalize(float3(-g.x, -g.y, 1.0));

            // 離岸多遠：靠岸淺、中間深
            float edge = _Shape < 0.5 ? _Radius - distance(IN.worldPos.xz, _Center.xy) : IN.worldPos.z - _ShoreZ;
            float depth = saturate(edge / _DepthRange);
            // 手繪感：深淺分成 _Bands 層色帶，層與層之間稍微柔邊；交界用大塊雜訊弄得彎彎曲曲，不是一條直線（0 = 原本的平滑變化）
            if (_Bands > 0.5)
            {
                float bd = saturate(depth + (Noise(IN.worldPos.xz * 0.12) - 0.5) * 0.18);
                depth = (floor(bd * _Bands) + smoothstep(0.35, 0.65, frac(bd * _Bands))) / _Bands;
            }
            float3 col = lerp(_Shallow.rgb, _Deep.rgb, depth);
            // 淺水處慢慢流動的光紋
            float caustic = Noise(p * 3.0 + t * 0.30) * Noise(p * 3.7 - t * 0.25);
            col += (1.0 - depth) * caustic * 0.14;   // 淺水光紋淡一點（原本 0.22，岸邊整片亮青色）

            // 岸邊不規則、輕微起伏的白色水花
            float band = 1.0 - saturate(edge / _FoamWidth);
            float fn = Noise(IN.worldPos.xz * 1.6 + t * 0.4);
            float foam = smoothstep(0.45, 0.62, band + (fn - 0.5) * 0.6 + sin(t * 1.5 + edge * 6.0) * 0.08);
            // 離岸一點的第二道白浪線：約 8 秒一次從 2.6 倍水花寬度的地方往岸邊推，越靠岸越淡；
            // 線沿著岸邊彎彎曲曲，粗細約 0.35 倍水花寬度，雜訊讓它一段一段（不是整條直線）
            float wave = frac(t * 0.12);
            float lineAt = _FoamWidth * (2.6 - wave * 1.4 + sin(IN.worldPos.x * 0.35 + t * 0.5) * 0.25);
            float foamLine = smoothstep(_FoamWidth * 0.35, _FoamWidth * 0.1, abs(edge - lineAt));
            foam = max(foam, foamLine * smoothstep(0.3, 0.55, Noise(IN.worldPos.xz * 0.5 + t * 0.2)) * (1.0 - wave) * _FoamLine);

            // 天空倒影：越斜著看越亮
            float3 v = normalize(IN.viewDir);
            float fres = pow(1.0 - saturate(dot(v, o.Normal)), 4.0);
            float3 sky = lerp(_SkyHorizon.rgb, _SkyTop.rgb, saturate(v.z * 1.2));

            o.Albedo = lerp(col, _Foam.rgb, foam);
            o.Emission = sky * (0.10 + 0.55 * fres) * (1.0 - foam) * _SkyStrength;
            o.Metallic = 0;
            o.Smoothness = lerp(0.92, 0.35, foam);
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
