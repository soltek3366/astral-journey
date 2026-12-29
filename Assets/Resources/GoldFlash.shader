// 黃龍劍打中的敵人：金光從腳漫到頭，變成金黃色（第 14 批）。照原本貼圖的明暗，暗的地方是深金色、亮的地方是亮黃色。
// 疊在原本的材質上面，_Amount 0 = 看不到、1 = 完全金黃色；_Line 以下的地方才有，那條線附近最亮。
Shader "AstralJourney/GoldFlash"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Amount ("Amount", Range(0, 1)) = 1
        _Line ("Line", Float) = 1000
    }
    SubShader
    {
        Tags { "Queue"="Geometry+450" "IgnoreProjector"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest LEqual
        Offset -1, -1
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _Amount, _Line;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float light : TEXCOORD1; float y : TEXCOORD2; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.y = mul(unity_ObjectToWorld, v.vertex).y;
                float3 n = UnityObjectToWorldNormal(v.normal);
                o.light = 0.5 + 0.5 * dot(n, normalize(float3(-0.3, 0.8, -0.5)));
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 t = tex2D(_MainTex, i.uv);
                float k = saturate(dot(t.rgb, float3(0.3, 0.55, 0.15)) * 0.75 + i.light * 0.75 - 0.38);
                fixed3 c = k < 0.5 ? lerp(fixed3(0.58, 0.36, 0.0), fixed3(1.0, 0.82, 0.04), k * 2.0)
                                   : lerp(fixed3(1.0, 0.82, 0.04), fixed3(1.0, 1.0, 0.55), k * 2.0 - 1.0);
                float under = _Line - i.y;
                c = lerp(c, fixed3(1.0, 1.0, 0.85), saturate(1.0 - under / 0.45));
                return fixed4(c, _Amount * step(0.3, t.a) * saturate(under / 0.12));
            }
            ENDCG
        }
    }
}
