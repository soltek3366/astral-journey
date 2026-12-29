// 2D 角色專用：畫面位置跟一般 Sprite 完全一樣，只改「誰在前面」的判斷。
// 角色圖會跟著鏡頭往後仰，頭在 3D 空間裡會插進後面的牆；
// 這裡把深度改成「直直站在腳的位置」的平面，靠近牆時頭就不會被切掉。
Shader "AstralJourney/SpriteUpright"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        _Foot ("Foot world position", Vector) = (0,0,0,0)
        _Bias ("Toward camera (m)", Float) = 0.35
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" "DisableBatching"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex UprightVert
            #pragma fragment SpriteFrag
            #pragma target 2.0
            #pragma multi_compile_local _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            float4 _Foot;
            float _Bias;

            v2f UprightVert(appdata_t IN)
            {
                v2f OUT = SpriteVert(IN);

                float3 world = mul(unity_ObjectToWorld, UnityFlipSprite(IN.vertex.xyz, _Flip)).xyz;
                float3 cam = _WorldSpaceCameraPos;
                float3 fwd = -UNITY_MATRIX_V[2].xyz;                 // 鏡頭方向
                float3 n = normalize(float3(fwd.x, 0, fwd.z) + float3(0, 0, 1e-5));
                float3 foot = _Foot.xyz - n * _Bias;                  // 稍微往鏡頭靠，側身才不會切到牆

                // 從鏡頭看向這個頂點的視線，跟直立平面的交點 → 拿它的深度
                float denom = dot(n, world - cam);
                if (denom > 0.01)
                {
                    float3 hit = cam + (world - cam) * (dot(n, foot - cam) / denom);
                    float4 clip = mul(UNITY_MATRIX_VP, float4(hit, 1));
                    if (clip.w > 0.01) OUT.vertex.z = clip.z / clip.w * OUT.vertex.w;
                }
                return OUT;
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
