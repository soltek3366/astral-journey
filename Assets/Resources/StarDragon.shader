// 噬星魔龍（第 21 批）：用模型原本的貼圖，再加上會閃的星星、寶石和眼睛發光、邊緣一圈光。
// 模型沒有骨架，所以頭、翅膀、手指都在這裡彎：先換成「高 = 1、底部中心 = 原點」的位置，照位置決定要轉多少。
// _Mode 0 = 龍（頭、胸口、翅膀）；1 = 爪子。切口的地方散成星光，看不到平平的一刀。
// _Head：x、y、z = 頭往下、往右、歪幾弧度（爪子的 x = 手指往下彎）。_Wing：x = 抬高、y = 往前、z = 放大、w = 呼吸
// _Veil：1 = 只剩黑影和發亮的眼睛。_DragonGlow：發怒變亮。_DragonFade：1 → 0 碎成星光消失
Shader "AstralJourney/StarDragon"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _Mode ("Mode", Float) = 0
        _Veil ("Veil", Float) = 0
        _Cut ("Cut", Float) = 0
        _Head ("Head", Vector) = (0,0,0,0)
        _Wing ("Wing", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
        LOD 200
        Cull Off

        CGPROGRAM
        #pragma surface surf Standard vertex:vert addshadow
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        float _Mode, _Veil, _Cut, _DragonGlow, _DragonFade;
        float4 _Head, _Wing;
        float4x4 _ToUnit, _FromUnit;

        struct Input
        {
            float2 uv_MainTex;
            float3 viewDir;
            float3 mp;
            float face : VFACE;
        };

        float hash (float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
        float hash3 (float3 p) { return frac(sin(dot(p, float3(12.99, 78.23, 37.72))) * 43758.5); }
        float noise (float3 p)   // 平滑的雜訊
        {
            float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
            float4 a = float4(hash3(i), hash3(i + float3(1,0,0)), hash3(i + float3(0,1,0)), hash3(i + float3(1,1,0)));
            float4 b = float4(hash3(i + float3(0,0,1)), hash3(i + float3(1,0,1)), hash3(i + float3(0,1,1)), hash3(i + float3(1,1,1)));
            a = lerp(a, b, f.z); a.xy = lerp(a.xz, a.yw, f.x);
            return lerp(a.x, a.y, f.y);
        }
        float2 turn (float2 a, float r) { float s, c; sincos(r, s, c); return float2(a.x * c - a.y * s, a.x * s + a.y * c); }

        // 一格一格裡隨機放一顆會閃的小星星
        float Stars (float2 p, float many)
        {
            float2 id = floor(p), f = frac(p) - 0.5;
            float h = hash(id), on = step(1 - many, h);
            float2 d = f - (float2(hash(id + 3.7), hash(id + 9.1)) - 0.5) * 0.5;
            float r = length(d), ray = max(0, 1 - abs(d.x * d.y) * 900) * smoothstep(0.30, 0, r);
            float tw = 0.45 + 0.55 * sin(_Time.y * (1.5 + h * 3) + h * 60);
            return on * tw * (smoothstep(0.10, 0.02, r) + ray * 0.5);
        }

        float WingPart (float3 p) { return smoothstep(0.19, 0.36, abs(p.x)) * smoothstep(-0.03, -0.14, p.z); }

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 p = mul(_ToUnit, float4(v.vertex.xyz, 1)).xyz, n = mul((float3x3)_ToUnit, v.normal);
            o.mp = p;
            if (_Mode < 0.5)
            {
                float w = WingPart(p), h = smoothstep(0.28, 0.46, p.y) * (1 - w), side = p.x < 0 ? -1 : 1;
                float3 root = float3(side * 0.15, 0.40, -0.20), q = (p - root) * (1 + w * _Wing.z);
                q.xy = turn(q.xy, side * _Wing.x * w); n.xy = turn(n.xy, side * _Wing.x * w);
                q.zx = turn(q.zx, -side * _Wing.y * w); n.zx = turn(n.zx, -side * _Wing.y * w);
                p = root + q;
                p.xz *= 1 + _Wing.w * smoothstep(0.02, 0.14, o.mp.y) * smoothstep(0.36, 0.22, o.mp.y) * (1 - w);
                float3 neck = float3(0, 0.36, -0.02);
                q = p - neck;
                q.xy = turn(q.xy, _Head.z * h); n.xy = turn(n.xy, _Head.z * h);
                q.yz = turn(q.yz, _Head.x * h); n.yz = turn(n.yz, _Head.x * h);
                q.zx = turn(q.zx, _Head.y * h); n.zx = turn(n.zx, _Head.y * h);
                p = neck + q;
            }
            else
            {
                float k = smoothstep(0.06, 0.40, p.z) * _Head.x;
                float3 q = p - float3(0, 0.26, 0.08);
                q.yz = turn(q.yz, k); n.yz = turn(n.yz, k);
                p = float3(0, 0.26, 0.08) + q;
            }
            v.vertex.xyz = mul(_FromUnit, float4(p, 1)).xyz;
            v.normal = normalize(mul((float3x3)_FromUnit, n));
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            o.Normal = float3(0, 0, IN.face > 0 ? 1 : -1);
            float3 c = tex2D(_MainTex, IN.uv_MainTex).rgb, mp = IN.mp;
            float wing = _Mode < 0.5 ? WingPart(mp) : 0;
            float gold = smoothstep(0.10, 0.28, min(c.r, c.g) - c.b);
            float gem = smoothstep(0.22, 0.42, min(c.r, c.b) - c.g) * smoothstep(0.55, 0.80, c.r) * (1 - wing);           // 眼睛、額頭和胸口的寶石
            float skin = (1 - gold) * (1 - gem);

            // 鱗片在黑夜裡要看得清楚：暗的地方往藍紫色提亮
            float lum = dot(c, float3(0.30, 0.59, 0.11));
            float3 col = lerp(c, c * 0.92 + float3(0.022, 0.012, 0.050) * smoothstep(0.35, 0.05, lum), skin * (1 - wing));
            col *= 1 - wing * 0.30;
            float3 glow = col * (0.04 + gold * 0.10 + wing * 0.10);
            float beat = 0.75 + 0.25 * sin(_Time.y * 3.2);
            float3 eyes = gem * c * (1.5 + 1.6 * _DragonGlow) * beat;
            float3 star = Stars(IN.uv_MainTex * 44, 0.10) * skin * (1 - wing * 0.6) * float3(1.0, 0.90, 0.80) * 0.8;

            float rim = 1 - saturate(dot(normalize(IN.viewDir), o.Normal)); rim = rim * rim * rim;
            glow += lerp(float3(0.62, 0.30, 1.0), float3(1.0, 0.32, 0.62), 0.35 + 0.65 * _DragonGlow) * rim * (0.55 + 0.7 * _DragonGlow) * (1 - wing * 0.6);
            glow += wing * c * _DragonGlow * 0.5;

            // 切口散成星光：龍的底部、爪子的手肘
            float r = noise(mp * 13 + _Time.y * float3(0, 0.5, 0)) * 0.7 + noise(mp * 34) * 0.3;
            float cut = _Mode < 0.5 ? lerp(1, mp.y - 0.02 - r * 0.16, _Cut) : 0.94 - r * 0.26 - dot(mp, float3(0, 0.83, -0.56));
            clip(cut);
            glow += (float3(0.62, 0.20, 0.85) * saturate(1 - cut / 0.10) + float3(1.0, 0.70, 0.50) * saturate(1 - cut / 0.025)) * 0.8;
            if (_DragonFade < 0.999)
            {
                float left = _DragonFade * 1.10 - (noise(mp * 15 + 5) * 0.7 + noise(mp * 40) * 0.3);
                clip(left);
                glow += float3(1.0, 0.85, 0.55) * saturate(1 - left / 0.14) * 2.2;
            }
            float show = 1 - _Veil;
            o.Albedo = col * _Color.rgb * show;
            o.Metallic = 0;
            o.Smoothness = lerp(0.30, 0.62, gold) * show;
            o.Emission = glow * show + eyes * (1 + _Veil * 0.8) + star * (0.6 + _Veil * 0.6) + rim * _Veil * float3(0.55, 0.16, 0.75) * 0.8;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
