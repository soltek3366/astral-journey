// 地面上的能量陣（第 17 批）：怪物出手前的圓形、直線預兆，瞄準範圍，安全區，傳送點。
// 全部在顯示卡上算，沒有貼圖：發亮的邊線、慢慢繞的刻度、往裡面流的能量紋路、往外長滿的亮邊。
Shader "AstralJourney/ZoneFx"
{
    Properties
    {
        _Edge ("邊線的顏色", Color) = (1,0.25,0.1,1)
        _Core ("裡面能量的顏色", Color) = (1,0.6,0.2,1)
        _Zone ("0 圓 1 直線、半徑或半寬、長度、底色濃度", Vector) = (0,2,0,1)
        _State ("長滿多少、透明度、閃光、亂數", Vector) = (0,1,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off ZWrite Off Lighting Off
        Offset -1, -1
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            fixed4 _Edge, _Core;
            float4 _Zone, _State;
            static const float M = 0.45;   // 邊線外面留給光暈的寬度

            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };

            v2f vert (float4 v : POSITION)
            {
                v2f o;
                float2 p = _Zone.x < 0.5 ? v.xz * (_Zone.y + M) : float2(v.x * (_Zone.y + M), (v.z * 0.5 + 0.5) * (_Zone.z + 2 * M) - M);
                o.p = p;
                o.pos = UnityObjectToClipPos(float4(p.x, 0, p.y, 1));
                return o;
            }

            float hash (float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float noise (float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1,0)), f.x), lerp(hash(i + float2(0,1)), hash(i + float2(1,1)), f.x), f.y);
            }
            float fbm (float2 p) { return noise(p) * 0.55 + noise(p * 2.1 + 7.3) * 0.3 + noise(p * 4.3 + 3.1) * 0.15; }
            float glow (float d, float w) { return exp(-abs(d) * w); }

            fixed4 frag (v2f i) : SV_Target
            {
                float T = _Time.y + _State.w, k = saturate(_State.x), alpha = _State.y, flash = _State.z, dark = _Zone.w;
                float2 p = i.p;
                float inside, filled, rim, soft, detail, vein, front, wake;
                if (_Zone.x < 0.5)
                {
                    float R = _Zone.y, r = length(p), d = r - R, a = atan2(p.y, p.x) / 6.28318 + 0.5, rk = k * R;
                    inside = 1 - smoothstep(-0.05, 0.03, d);
                    filled = 1 - smoothstep(rk - 0.06, rk + 0.04, r);
                    rim = glow(d + 0.07, 15);
                    soft = glow(d, 3.2) * 0.4 * (1 - smoothstep(0.1, M, d));   // 到方塊邊界前就淡完
                    float n1 = floor(R * 4 + 5), n2 = floor(R * 2.2 + 3);
                    float seg = frac(a * n1 + T * 0.35);
                    detail = glow(r - (R - 0.30), 26) * smoothstep(0.24, 0.32, seg) * (1 - smoothstep(0.88, 0.96, seg));   // 裡面那圈虛線，慢慢繞
                    float f = abs(frac(a * n2 - T * 0.12) - 0.5) * 2;                                                       // 往裡面指的尖角
                    float tooth = 0.62 - 0.55 * f * 1.6;
                    detail += smoothstep(0.0, 0.05, tooth - (R - 0.36 - r)) * smoothstep(0.0, 0.05, (R - 0.36 - r)) * step(0.04, tooth) * 0.55;
                    float w = 2.4 * (1 - saturate(r / R)) + T * 0.5, c = cos(w), s = sin(w);
                    float2 q = float2(p.x * c - p.y * s, p.x * s + p.y * c);                                                // 能量像漩渦一樣往中心轉
                    vein = pow(1 - abs(2 * fbm(q * 0.85 + _State.w) - 1), 9) * inside;
                    front = glow(r - rk, 6) * inside * step(0.02, k) * step(k, 0.995);
                    wake = filled * pow(saturate(r / max(rk, 0.05)), 5) * 0.55 * step(k, 0.995);
                }
                else
                {
                    float W = _Zone.y, L = _Zone.z, ax = abs(p.x), inz = smoothstep(-0.05, 0.05, p.y) * (1 - smoothstep(L - 0.05, L + 0.05, p.y));
                    float open = smoothstep(0, 1.2, p.y);
                    inside = (1 - smoothstep(W - 0.05, W + 0.03, ax)) * inz * (0.35 + 0.65 * open);
                    float zf = p.y + ax * 0.6 - k * (L + W * 0.6);
                    filled = 1 - smoothstep(-0.05, 0.05, zf);
                    float side = min(1, W * 2.2);
                    rim = (glow(ax - W + 0.06, 15 / side) * inz + glow(p.y - L + 0.06, 15) * step(ax, W)) * open;
                    float od = max(ax - W, max(-p.y, p.y - L));
                    soft = glow(od, 4) * 0.35 * open * (1 - smoothstep(0.1, M, od));
                    float step1 = max(1.1, W * 1.3), c = frac((p.y - ax * 0.9) / step1 - T * 1.5);                          // 一個一個往前跑的箭頭
                    detail = smoothstep(0.52, 0.74, c) * (1 - smoothstep(0.90, 1.0, c)) * inside * (0.25 + 0.6 * filled);
                    vein = pow(1 - abs(2 * fbm(float2(p.x * 1.5, p.y * 0.55 - T * 1.8) + _State.w) - 1), 9) * inside;
                    front = glow(zf, 4) * inside * step(0.02, k) * step(k, 0.995);
                    wake = filled * saturate(1 + zf / 3) * inside * 0.4 * step(k, 0.995);
                }
                float hurry = 1 + 0.35 * smoothstep(0.65, 1, k) * sin(T * 26) * step(k, 0.995);                              // 快出手時閃得更急
                float3 light = _Edge.rgb * (rim * 1.25 + soft + detail * 0.95) * hurry
                             + _Core.rgb * (vein * (0.16 + 0.55 * filled) + front * 1.0 + wake * 0.8)
                             + (rim * rim * 0.16 + front * front * 0.35)
                             + (_Edge.rgb + _Core.rgb) * flash * inside * 0.45;
                float cover = inside * (0.34 + 0.24 * filled) * dark;
                float3 col = _Edge.rgb * 0.62 * cover + light;
                return fixed4(col * alpha, saturate(cover * alpha));
            }
            ENDCG
        }
    }
    Fallback Off
}
