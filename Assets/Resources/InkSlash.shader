// 手繪風的刀光（第 26 批）：圖裡存「亮度、閃電、光暈、形狀」，顏色由外面給，所以同一張圖可以是青、藍、紫、金。
// 從尾巴往刀尖一口氣畫出去，收的時候照著筆觸的紋路一絲一絲碎開。每秒只換 18 次圖案，看起來像一格一格手繪的動畫。
Shader "AstralJourney/InkSlash"
{
    Properties
    {
        [PerRendererData] _MainTex ("R 亮度、G 閃電、B 光暈、A 形狀", 2D) = "black" {}
        [PerRendererData] _Rim ("最亮的顏色", Color) = (0.92,1,1,1)
        [PerRendererData] _Body ("中間的顏色", Color) = (0.1,0.86,0.94,1)
        [PerRendererData] _Deep ("最深的顏色", Color) = (0.05,0.36,0.52,1)
        [PerRendererData] _Show ("畫到哪裡、碎掉多少、亂數、透明度", Vector) = (2,0,0,1)
        [PerRendererData] _Glow ("光暈", Float) = 0.5
        [HideInInspector] _ZTest ("ZTest", Float) = 4
    }
    SubShader
    {
        Tags { "Queue"="Transparent+50" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off ZWrite Off Lighting Off ZTest [_ZTest]
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Rim, _Body, _Deep;
            float4 _Show;
            float _Glow;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed a : COLOR; };

            float hash (float2 p) { p = frac(p * float2(0.1031, 0.1130)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.13); }
            float noise (float2 x)
            {
                float2 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1,0)), f.x), lerp(hash(i + float2(0,1)), hash(i + 1), f.x), f.y);
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.a = v.color.a;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float head = _Show.x, gone = _Show.y, seed = _Show.z * 37, beat = floor(_Time.y * 18);
                float2 uv = i.uv;
                float wave = noise(float2(uv.x * 7 - beat * 0.45 + seed, uv.y * 6 + seed)) - 0.5;
                uv += float2(wave * 0.03, wave * 0.05);                                                       // 火舌一格一格地抖
                fixed4 t = tex2D(_MainTex, uv);

                float grain = noise(float2(uv.x * 5 + seed, uv.y * 24 + seed)) * 0.65 + noise(float2(uv.x * 15 + seed, uv.y * 46)) * 0.35;   // 順著刀勢的細長紋路
                float on = smoothstep(0, 0.03, head + (grain - 0.5) * 0.10 - uv.x);
                on *= gone > 0 ? smoothstep(0, 0.05, grain * 0.55 + uv.x * 0.45 + 0.06 - gone * 1.12) : 1;     // 從尾巴開始一絲一絲碎掉

                float lit = t.r + saturate(1 - (head - uv.x) * 4) * 0.22 * (gone > 0 ? 0 : 1) - gone * 0.40;   // 刀尖剛劃過的地方最亮，收的時候變暗
                float3 col = lerp(_Deep.rgb, _Body.rgb, smoothstep(0.30, 0.44, lit) * 0.88 + saturate(lit) * 0.12);
                col = lerp(col, _Rim.rgb * 1.22, smoothstep(0.70, 0.84, lit));
                float cover = t.a * on;
                float bolt = t.g * on * step(0.30, hash(float2(beat, seed)));                                  // 閃電一閃一閃
                float3 light = lerp(col * cover, _Rim.rgb * 1.3, bolt);
                cover = max(cover, bolt);
                light += _Body.rgb * t.b * (1 - cover * 0.75) * _Glow * on * (1 - gone);                      // 外面一圈光暈，刀身也微微發亮
                float a = _Show.w * i.a;
                return fixed4(min(max(light, 0), 4) * a, saturate(cover * a));
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
