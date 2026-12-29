// 黃龍劍的金龍：跟 Standard 一樣的光照，加上
// (1) 翅膀在顯示卡上拍動、張開，尾巴左右擺（不用改模型、不用骨架）；
// (2) 金色的邊緣光；
// (3) _Fade 1 → 0 時碎成一塊一塊的金光消失。
// 翅膀的位置用「高度 = 1、腳底中心 = 原點」的座標計算，_ToModel／_FromModel 由 FxGoldDragon 設定。
Shader "AstralJourney/DragonGold"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _GlowColor ("Glow", Color) = (1,0.7,0.2,1)
        _Glow ("Glow Power", Float) = 1
        _Fade ("Fade", Range(0,1)) = 1
        _Flap ("Wing Up (rad)", Float) = 0
        _Fold ("Wing Fold (rad)", Float) = 0
        _Sway ("Tail Phase", Float) = 0
        _Hinge ("Wing Hinge x,y,z,soft", Vector) = (0.12,0.62,0,0.12)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
        LOD 200
        Cull Off

        CGPROGRAM
        #pragma surface surf Standard vertex:vert
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color, _GlowColor;
        float _Glow, _Fade, _Flap, _Fold, _Sway;
        float4 _Hinge;
        float4x4 _ToModel, _FromModel;

        struct Input
        {
            float2 uv_MainTex;
            float3 viewDir;
            float3 mp;
        };

        float2 Rot(float2 p, float a) { float s = sin(a), c = cos(a); return float2(p.x * c - p.y * s, p.x * s + p.y * c); }

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 p = mul(_ToModel, float4(v.vertex.xyz, 1)).xyz;
            float3 n = mul((float3x3)_ToModel, v.normal);
            o.mp = p;

            float side = p.x < 0 ? -1 : 1;
            float2 q = float2(abs(p.x) - _Hinge.x, p.y - _Hinge.y);
            float w = smoothstep(0, _Hinge.w, q.x);                          // 0 = 身體，1 = 翅膀
            float up = _Flap * w * (1 + max(0, q.x) * 1.2);                  // 翅膀尖端拍得比較大
            q = Rot(q, up);
            n.xy = Rot(float2(n.x * side, n.y), up); n.x *= side;
            float2 f = Rot(float2(q.x, p.z - _Hinge.z), -_Fold * w);         // 收起來時往背後摺
            p = float3((f.x + _Hinge.x) * side, q.y + _Hinge.y, f.y + _Hinge.z);

            float tail = 1 - smoothstep(0, 0.42, p.y);                       // 越靠近尾巴尖擺得越大
            p.x += sin(_Sway - p.y * 7) * 0.07 * tail;

            v.vertex.xyz = mul(_FromModel, float4(p, 1)).xyz;
            v.normal = normalize(mul((float3x3)_FromModel, n));
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            float rim = 1 - saturate(abs(dot(normalize(IN.viewDir), o.Normal)));
            float3 glow = _GlowColor.rgb * _Glow * (rim * rim * 0.9 + 0.12) + c.rgb * _Glow * 0.25;
            if (_Fade < 0.999)
            {
                float3 cell = floor(IN.mp * 46);
                float r = frac(sin(dot(cell, float3(12.99, 78.23, 37.72))) * 43758.5);
                float left = _Fade * 1.05 - (r * 0.65 + saturate(1 - IN.mp.y) * 0.35);   // 從尾巴往頭碎掉
                clip(left);
                glow += _GlowColor.rgb * saturate(1 - left / 0.12) * 2.5;               // 快要碎掉的地方最亮
            }
            o.Albedo = c.rgb;
            o.Metallic = 0;
            o.Smoothness = 0.35;
            o.Emission = glow;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
