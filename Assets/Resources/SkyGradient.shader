// 漸層天空（Skybox）：地平線是暖灰色霧氣、往上漸漸變藍；太陽方向有一團光暈；_Night = 1 時變成深藍夜空。
// 地平線顏色跟霧色一樣，遠景和天空接得起來。
Shader "AstralJourney/SkyGradient"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (0.42, 0.58, 0.80, 1)
        _Horizon ("Horizon", Color) = (0.86, 0.80, 0.68, 1)
        _NightZenith ("Night zenith", Color) = (0.05, 0.07, 0.16, 1)
        _NightHorizon ("Night horizon", Color) = (0.18, 0.22, 0.32, 1)
        _SunDir ("Direction to sun", Vector) = (0, 0.5, 0.8, 0)
        _SunColor ("Sun glow", Color) = (1, 0.85, 0.6, 1)
        _Night ("Night", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Zenith, _Horizon, _NightZenith, _NightHorizon, _SunDir, _SunColor;
            float _Night;

            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float t = pow(saturate(d.y), 0.45);
                float3 day = lerp(_Horizon.rgb, _Zenith.rgb, t);
                float3 night = lerp(_NightHorizon.rgb, _NightZenith.rgb, t);
                float3 col = lerp(day, night, _Night);
                float s = saturate(dot(d, normalize(_SunDir.xyz)));
                col += _SunColor.rgb * (pow(s, 8) * 0.25 + pow(s, 64) * 0.6) * (1 - _Night);
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
