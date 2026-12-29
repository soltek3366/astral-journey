// 專屬武器一直纏在上面的特效（第 33 批）：一張網格裡放很多片，uv.z 決定畫哪一種
// 0 雷電  1 風、水的帶子  2 火焰  3 四角星光  4 柔光  5 刻度的光環  6 彎月  7 銀河
Shader "AstralJourney/WeaponFx"
{
    SubShader
    {
        Tags { "Queue"="Transparent+45" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off ZWrite Off Lighting Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };
            float hash (float2 p) { p = frac(p * float2(0.1031, 0.1130)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 17.0); }
            float noise (float2 x) { float2 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(lerp(hash(i), hash(i + float2(1,0)), f.x), lerp(hash(i + float2(0,1)), hash(i + 1), f.x), f.y); }
            float fbm (float2 p) { return noise(p) * 0.55 + noise(p * 2.07 + 5.1) * 0.30 + noise(p * 4.2 + 9.7) * 0.15; }
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.color = v.color; o.uv = v.uv; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float mode = floor(i.uv.z + 0.5), seed = i.uv.w, T = _Time.y;
                float2 uv = i.uv.xy, p = uv * 2 - 1;
                float3 c = i.color.rgb, hot = lerp(c, 1, 0.75), light = 0; float cover = 0, r = length(p);
                if (mode < 0.5)
                {
                    float d = abs(p.y), core = smoothstep(0.24, 0.06, d), glow = pow(saturate(1 - d), 2.6);
                    light = c * glow * 1.1 + hot * core * 1.7; cover = core * 0.55 + glow * 0.18;
                }
                else if (mode < 1.5)
                {
                    float n = noise(float2(uv.x * 5 - T * 2.6 + seed, uv.y * 9 + seed)), m = noise(float2(uv.x * 2.2 - T * 1.5, uv.y * 4 + seed * 3));
                    float shape = saturate(1 - p.y * p.y), strand = smoothstep(0.35, 0.95, n * 0.65 + m * 0.5);
                    float rim = exp(-pow((p.y - 0.62) * 5.5, 2));
                    light = c * (strand * 1.0 + 0.22) * shape + hot * rim * (0.35 + 0.65 * m); cover = shape * (0.18 + strand * 0.35) + rim * 0.3;
                }
                else if (mode < 2.5)
                {
                    float n = fbm(float2(p.x * 2.3 + seed, uv.y * 3.6 - T * 2.7)), n2 = noise(float2(p.x * 1.4 - seed, uv.y * 2.0 - T * 1.7));
                    float x = abs(p.x + (n2 - 0.5) * 0.7 * uv.y);
                    float lick = n * 1.15 + (1 - x * 1.35) * 0.95 - uv.y * uv.y * 1.05 - 0.55;
                    float body = smoothstep(0.02, 0.30, lick) * smoothstep(0, 0.10, uv.y) * smoothstep(1.0, 0.75, x);
                    light = lerp(c * float3(0.95, 0.55, 0.5), lerp(c, float3(1, 0.93, 0.66), 0.8) * 1.25, smoothstep(0.18, 0.78, lick)) * body; cover = body * 0.40;
                }
                else if (mode < 3.5)
                {
                    float ray = saturate(1 - abs(p.x) - abs(p.y) * 11) + saturate(1 - abs(p.y) - abs(p.x) * 11), core = pow(saturate(1 - r * 1.6), 3);
                    light = hot * (ray * 1.3 + core * 1.6) + c * pow(saturate(1 - r), 3) * 0.7; cover = saturate(ray + core) * 0.5;
                }
                else if (mode < 4.5) { float g = pow(saturate(1 - r), 2.4); light = c * g; cover = g * 0.15; }
                else if (mode < 5.5)
                {
                    float line1 = exp(-pow((p.y - 0.55) * 9, 2)), line2 = exp(-pow((p.y + 0.6) * 12, 2)) * 0.6, tick = smoothstep(0.42, 0.49, abs(frac(uv.x * 24) - 0.5)) * step(-0.6, p.y) * step(p.y, 0.5);
                    float run = 0.45 + 0.55 * pow(0.5 + 0.5 * sin(uv.x * 6.2832 * 2 - T * 3 + seed), 3);
                    light = hot * line1 * run * 1.3 + c * (line2 + tick * 0.8) * (0.5 + run * 0.5); cover = saturate(line1 + line2 + tick * 0.5) * 0.35;
                }
                else if (mode < 6.5)
                {
                    float outer = smoothstep(0.80, 0.74, r), cut = smoothstep(0.60, 0.68, length(p - float2(0.30, 0.06))), moon = outer * cut;
                    light = lerp(c, 1, 0.45 * saturate(1.1 - r)) * moon * 1.05 + c * pow(saturate(1 - r), 2) * 0.45; cover = moon * 0.45;
                }
                else
                {
                    float a = atan2(p.y, p.x), arm = pow(0.5 + 0.5 * cos(2 * a + 8.5 * r - T * 2.2), 2.2) * (0.55 + 0.9 * fbm(p * 5 + seed));
                    float fade = smoothstep(1.0, 0.45, r), core = exp(-r * r * 26), dust = smoothstep(0.86, 0.97, noise(p * 26 + T * 0.25));
                    light = (c * arm * 1.35 + lerp(c, float3(0.55, 0.85, 1), 0.6) * dust * 1.2 + c * 0.10) * fade + float3(1, 0.96, 0.9) * core * 1.5; cover = saturate(arm * fade * 0.4 + core * 0.6);
                }
                light = min(max(light, 0), 6);
                return fixed4(light * i.color.a, saturate(cover * i.color.a));
            }
            ENDCG
        }
    }
    Fallback Off
}
