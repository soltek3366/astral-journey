// 立體的能量特效（第 17 批），用 _Mode 切換：
// 0 能量球（表面會翻騰的火球、魔法彈）  1 火焰和氣場（一圈往上燒）  2 六角形護罩和結界  3 發光的結晶（冰刺、晶石、星星）
Shader "AstralJourney/EnergyFx"
{
    Properties
    {
        _Color ("外面的顏色", Color) = (1,0.45,0.1,1)
        _Core ("裡面的顏色", Color) = (1,0.95,0.7,1)
        _Mode ("Mode", Float) = 0
        _State ("透明度、燒掉多少、速度、亂數", Vector) = (1,0,1,0)
        _Tile ("圖案大小", Vector) = (1,1,0,0)
        [HideInInspector] _ZW ("ZWrite", Float) = 0
        [HideInInspector] _CullMode ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+40" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull [_CullMode] ZWrite [_ZW] Lighting Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            fixed4 _Color, _Core;
            float _Mode;
            float4 _State, _Tile;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 op : TEXCOORD1; float3 n : TEXCOORD2; float3 wp : TEXCOORD3; };

            float hash (float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float noise (float3 x)
            {
                float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(hash(i), hash(i + float3(1,0,0)), f.x), lerp(hash(i + float3(0,1,0)), hash(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(hash(i + float3(0,0,1)), hash(i + float3(1,0,1)), f.x), lerp(hash(i + float3(0,1,1)), hash(i + 1), f.x), f.y), f.z);
            }
            float fbm (float3 p) { return noise(p) * 0.55 + noise(p * 2.07 + 5.1) * 0.3 + noise(p * 4.2 + 9.7) * 0.15; }

            v2f vert (appdata v)
            {
                v2f o;
                float T = _Time.y * _State.z + _State.w;
                float3 p = v.vertex.xyz;
                if (_Mode < 0.5) p += v.normal * (noise(p * 5 + float3(0, -T * 3, T)) - 0.42) * 0.42;   // 球的表面像火一樣翻騰
                o.pos = UnityObjectToClipPos(float4(p, 1));
                o.uv = v.uv;
                o.op = p;
                o.n = UnityObjectToWorldNormal(v.normal);
                o.wp = mul(unity_ObjectToWorld, float4(p, 1)).xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float T = _Time.y * _State.z + _State.w, alpha = _State.x, gone = _State.y;
                float3 V = normalize(_WorldSpaceCameraPos - i.wp), N = normalize(i.n);
                float ndv = saturate(abs(dot(N, V))), fres = 1 - ndv;   // 正對鏡頭時 ndv 會比 1 大一點點，下面 pow(負數) 會變成無效的數字
                float3 light = 0; float cover = 0;
                if (_Mode < 0.5)
                {
                    float n = fbm(i.op * 4 + float3(0, -T * 2.4, T * 0.6));
                    float heat = saturate(ndv * 1.25 - (1 - n) * 0.75 + 0.25);
                    float edge = smoothstep(0.02, 0.35, ndv + n * 0.35 - 0.2) * smoothstep(0, 0.12, n + 0.62 - gone);
                    light = lerp(_Color.rgb * float3(0.95, 0.80, 0.80), _Core.rgb * 1.15, heat * heat * heat) * edge;
                    cover = edge * 0.75;
                }
                else if (_Mode < 1.5)
                {
                    float a = i.uv.x * 6.28318, y = i.uv.y;
                    float n = fbm(float3(cos(a) * _Tile.x, sin(a) * _Tile.x, 0) + float3(0, 0, y * _Tile.y - T * 2.2) + float3(T * 0.3, 0, 0));
                    float lick = n * 1.25 - y * 0.95 - gone * 1.1 + 0.12;                                         // 越上面越稀，慢慢燒光
                    float body = smoothstep(0.0, 0.30, lick) * smoothstep(0.0, 0.05, y + 0.02);
                    light = lerp(_Color.rgb * _Color.rgb, _Core.rgb, smoothstep(0.30, 1.0, lick)) * body * (0.42 + 0.5 * n);
                    cover = body * 0.30;
                }
                else if (_Mode < 2.5)
                {
                    float2 p = i.uv * _Tile.xy + 200, r = float2(1, 1.7320508), h = r * 0.5;
                    float2 a = fmod(p, r) - h, b = fmod(p + h, r) - h, g = dot(a, a) < dot(b, b) ? a : b, id = p - g;
                    float2 q = abs(g);
                    float hex = max(dot(q, float2(0.5, 0.8660254)), q.x);                                         // 0 = 格子中間，0.5 = 邊
                    float lineK = smoothstep(0.40, 0.49, hex), cell = noise(float3(id * 3.7, T * 1.3));
                    float sweep = exp(-abs(frac(i.uv.y * _Tile.z - T * 0.25) - 0.5) * 14);                         // 一道光慢慢掃過去
                    float tall = _Tile.w > 0.5 ? pow(1 - saturate(i.uv.y * _Tile.y / _Tile.w), 1.3) : 1;           // 牆：越上面越淡
                    float rim = _Tile.w > 0.5 ? exp(-i.uv.y * _Tile.y * 2.2) : fres * fres;
                    light = _Color.rgb * (lineK * (0.25 + 0.55 * cell) + smoothstep(0.62, 0.95, cell) * 0.35 + 0.07) * tall
                          + lerp(_Color.rgb, _Core.rgb, 0.35) * (rim * 0.42 + sweep * lineK * 0.8 * tall + sweep * 0.06 * tall);
                    light *= smoothstep(0, 0.15, cell + 1.05 - gone * 1.2);
                    cover = saturate(0.10 * tall + rim * 0.25);
                }
                else
                {
                    float facet = saturate(dot(N, normalize(float3(-0.45, 0.8, -0.4))) * 0.6 + 0.4);
                    float inner = pow(saturate(1 - abs(2 * fbm(i.op * 3.1 + V * 0.35 + _State.w) - 1)), 6);                  // 裡面的裂紋，跟著視角動
                    light = lerp(_Color.rgb * 0.42, _Core.rgb, facet * facet) * 0.85 + _Core.rgb * (pow(fres, 2.5) * 0.7 + inner * 0.30);
                    cover = 0.86;
                    light *= cover;
                    float far = saturate(distance(_WorldSpaceCameraPos, i.wp) * unity_FogParams.z + unity_FogParams.w);   // 遠處跟著霧淡掉
                    if (unity_FogParams.z != 0) light = lerp(unity_FogColor.rgb * cover, light, far);
                }
                light = min(max(light, 0), 8);   // 無效或太大的數字會被光暈放大成一顆白球（第 21 批）
                return fixed4(light * alpha, saturate(cover * alpha));
            }
            ENDCG
        }
    }
    Fallback Off
}
