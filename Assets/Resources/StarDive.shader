// 噬星魔龍的「星墜俯衝」（第 23 批），用 _Mode 切換：
// 0 地上被劃開的星空裂縫  1 包住魔龍的彗星火焰  2 裂縫兩邊掀起來的星火浪  3 天上打開的星門
Shader "AstralJourney/StarDive"
{
    Properties
    {
        _Color ("外面的顏色", Color) = (1,0.36,0.78,1)
        _Core ("最亮的顏色", Color) = (1,0.9,0.65,1)
        _Edge ("尾巴的顏色", Color) = (0.5,0.25,1,1)
        _Mode ("Mode", Float) = 0
        _State ("過了幾秒、每秒跑幾公尺、透明度、亂數", Vector) = (0,60,1,0)
        _Size ("半寬、長度、高度、留多少餘光", Vector) = (2.7,44,3,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "IgnoreProjector"="True" "RenderType"="Transparent" }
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

            fixed4 _Color, _Core, _Edge;
            float _Mode;
            float4 _State, _Size;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 wp : TEXCOORD2; };

            float hash (float2 p) { p = frac(p * float2(0.1031, 0.1130)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.77); }
            float noise (float2 x)
            {
                float2 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1,0)), f.x), lerp(hash(i + float2(0,1)), hash(i + 1), f.x), f.y);
            }
            float fbm (float2 p) { return noise(p) * 0.55 + noise(p * 2.07 + 5.1) * 0.3 + noise(p * 4.2 + 9.7) * 0.15; }
            // 裂開的地面：離兩塊石板的邊界多遠
            float slab (float2 p)
            {
                float2 i = floor(p), f = frac(p); float a = 8, b = 8;
                for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
                {
                    float2 g = float2(x, y), o = float2(hash(i + g), hash(i + g + 19.7)), r = g + o - f;
                    float d = dot(r, r);
                    if (d < a) { b = a; a = d; } else if (d < b) b = d;
                }
                return sqrt(b) - sqrt(a);
            }

            v2f vert (appdata v)
            {
                v2f o;
                float3 p = v.vertex.xyz;
                if (_Mode > 1.5 && _Mode < 2.5)   // 星火浪：從裂縫往外、往上翻出去
                {
                    float age = _State.x - v.uv.x / _State.y;
                    float up = age <= 0 ? 0 : 1 - exp(-age * 7);
                    float side = v.normal.x, y = v.uv.y;
                    p.x = side * (0.35 + y * y * _Size.x * up + 0.5 * y * (noise(float2(v.uv.x * 0.7, _State.w + _State.x * 2)) - 0.5));
                    p.y = y * _Size.z * up * (0.75 + 0.5 * noise(float2(v.uv.x * 0.45, _State.w)));
                }
                else if (_Mode > 0.5 && _Mode < 1.5) p.xy *= 1 + 0.10 * (noise(float2(v.uv.x * 9, v.uv.y * 5 - _State.x * 9)) - 0.5) * v.uv.y * 4;
                o.pos = UnityObjectToClipPos(float4(p, 1));
                o.uv = v.uv;
                o.n = UnityObjectToWorldNormal(v.normal);
                o.wp = mul(unity_ObjectToWorld, float4(p, 1)).xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float T = _State.x, alpha = _State.z, seed = _State.w;
                float3 light = 0; float cover = 0;
                if (_Mode < 0.5)
                {
                    float z = i.uv.x, x = i.uv.y, age = T - z / _State.y;
                    clip(age);
                    float ends = smoothstep(0, 5, z) * smoothstep(0, 5, _Size.y - z);
                    float cx = (noise(float2(z * 0.30, seed)) - 0.5) * 1.5 + (noise(float2(z * 1.15, seed + 7)) - 0.5) * 0.9 + (noise(float2(z * 3.4, seed + 3)) - 0.5) * 0.25;
                    float heat = max(exp(-age * 1.1), _Size.w * (0.8 + 0.2 * sin(T * 5 + z)));
                    float w = (0.30 + 0.95 * noise(float2(z * 0.8, seed + 11))) * ends * (1 - exp(-age * 16));
                    float d = abs(x - cx), n = fbm(float2(x, z) * 0.9 + seed);
                    float near = saturate(1 - d / (_Size.x * (0.65 + 0.75 * n))) * ends;                        // 旁邊被震碎的地
                    float2 wp = float2(x, z) * 0.62 + float2(noise(float2(x, z) * 1.7 + seed), noise(float2(z, x) * 1.7 + seed + 4)) * 0.75;   // 推歪一點，裂痕才自然
                    float gap = slab(wp + seed), lines = (1 - smoothstep(0.0, 0.02 + 0.10 * near * near, gap)) * smoothstep(0.10, 0.75, near) * smoothstep(0.28, 0.62, noise(float2(x, z) * 0.8 + seed + 21));
                    float hole = 1 - smoothstep(w - 0.07, w + 0.03, d);
                    float rim = exp(-max(0, d - w) * 4.2) * (1 - hole);
                    float2 sp = float2(x, z) * 5; float star = smoothstep(0.93, 1, hash(floor(sp) + 3)) * saturate(1 - length(frac(sp) - 0.5) * 3.2);
                    float deep = saturate(1 - d / max(w, 0.01));
                    float hot = smoothstep(0.45, 0.95, heat);   // 剛裂開是金白色的火，冷掉以後剩下紫色的星空
                    light = hole * (lerp(_Edge.rgb * (0.30 + 0.45 * (1 - deep)), _Core.rgb * 1.35, hot * (1.15 - deep * 0.4)) + _Color.rgb * heat * 0.30 + star * 1.8);
                    light += rim * lerp(lerp(_Edge.rgb, _Color.rgb, heat), _Core.rgb, hot) * heat * 1.25;
                    light += lines * lerp(_Edge.rgb, _Core.rgb, hot * near) * heat * 1.3;
                    cover = saturate(hole * 0.92 + near * (0.40 + 0.35 * n) + lines * 0.5);
                }
                else if (_Mode < 1.5)
                {
                    float a = i.uv.x * 6.28318, y = i.uv.y;
                    float3 V = normalize(_WorldSpaceCameraPos - i.wp);
                    float fres = pow(1 - saturate(abs(dot(normalize(i.n), V))), 1.5);
                    float n = fbm(float2(cos(a) * 3.1 + sin(a) * 1.7 + 9 + seed, y * 2.6 - T * 7)) , streak = smoothstep(0.42, 0.80, noise(float2(i.uv.x * 26, y * 1.5 - T * 9)) * 0.6 + n * 0.5);
                    float tail = 1 - smoothstep(0.15, 1.0, y + (n - 0.5) * 0.7);
                    float3 c = lerp(_Core.rgb, _Color.rgb, saturate(y * 3.0)); c = lerp(c, _Edge.rgb, saturate(y * 1.9 - 0.7));
                    float body = (fres * 0.85 + streak * 0.55) * tail;
                    body *= smoothstep(0.0, 0.10, y); light = c * body * 1.05;
                    cover = body * 0.22;
                }
                else if (_Mode < 2.5)
                {
                    float z = i.uv.x, y = i.uv.y, age = T - z / _State.y;
                    clip(age);
                    float ends = smoothstep(0, 5, z) * smoothstep(0, 5, _Size.y - z);
                    float h = smoothstep(0, 0.10, age) * exp(-age * 2.4) * (0.55 + 0.45 * ends);
                    float n = fbm(float2(z * 0.85 + seed, y * 1.7 - T * 2.8)), lick = n * 1.25 + h * 1.0 - y * 1.05 - 0.78;
                    float body = smoothstep(0.0, 0.22, lick) * ends * smoothstep(0, 0.06, y + 0.03);
                    float hot = smoothstep(0.12, 0.62, lick) * h * 1.3;
                    light = lerp(lerp(_Edge.rgb, _Color.rgb, saturate(h * 1.5)), _Core.rgb, saturate(hot * 0.8)) * body * (0.25 + 0.60 * h);
                    cover = body * 0.42;
                }
                else
                {
                    float2 p = i.uv * 2 - 1; float r = length(p), k = r * 5 - T * 2.6, s = sin(k), c = cos(k);
                    clip(1 - r);
                    float2 q = float2(p.x * c - p.y * s, p.x * s + p.y * c);
                    float n = fbm(q * 3.2 + seed), rag = 0.74 + (n - 0.5) * 0.20;
                    float hole = 1 - smoothstep(rag - 0.05, rag + 0.02, r), rim = exp(-abs(r - rag) * 13);
                    float2 sp = p * 15; float star = smoothstep(0.90, 1, hash(floor(sp) + 8)) * saturate(1 - length(frac(sp) - 0.5) * 3);
                    light = hole * (_Edge.rgb * n * n * 1.1 + _Color.rgb * pow(saturate(1 - r * 1.25), 2) * 0.9 + star * 1.5) + rim * lerp(_Color.rgb, _Core.rgb, rim) * 1.35 * (0.55 + n);
                    float fade = 1 - smoothstep(0.86, 1, r);
                    light *= fade;
                    cover = (hole * 0.94 + rim * 0.4) * fade;
                }
                light = min(max(light, 0), 8);
                return fixed4(light * alpha, saturate(cover) * alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
