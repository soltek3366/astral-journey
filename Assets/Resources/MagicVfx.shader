// 魔法特效圖用：跟一般 Sprite 一樣用頂點顏色上色，可以切換「半透明」或「疊加發光」（雷電用）。
// 不寫深度、排在其他透明物件後面畫，所以會蓋在怪物圖片上，但還是會被前面的牆、房子擋住。
Shader "AstralJourney/MagicVfx"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _SrcBlend ("Src Blend", Float) = 5
        [HideInInspector] _DstBlend ("Dst Blend", Float) = 10
        [HideInInspector] _ZTest ("ZTest", Float) = 4   // 4 = LEqual（被擋住，跟原本一樣）；8 = Always（畫在最上面）
    }
    SubShader
    {
        Tags { "Queue"="Transparent+50" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [_ZTest]
        Blend [_SrcBlend] [_DstBlend]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                // 圖片外圈淡出：有些圖的背景帶一點光暈，疊加發光時邊緣會變成方框
                float2 e = min(i.uv, 1.0 - i.uv);
                c.a *= saturate(min(e.x, e.y) / 0.12);
                return c;
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
