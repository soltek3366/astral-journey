// 畫面後製：移軸景深（上下模糊、中間清楚）＋時段色調（乘法）＋自然色系調色＋bloom 溢光＋暗角。
// Pass 0 縮小、Pass 1 高斯模糊、Pass 2 抽出亮處、Pass 3 合成。由 ScreenGrade.cs 依序呼叫。
Shader "Hidden/AstralJourney/PostFx"
{
    Properties
    {
        _MainTex ("", 2D) = "white" {}
    }
    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex, _BlurTex, _BloomTex;
    float4 _MainTex_TexelSize;
    float4 _Dir;
    float _Threshold, _Tilt, _FocusY, _FocusHalf, _FocusFade, _BloomIntensity;
    float _Saturation, _Contrast, _Brightness, _Vignette;
    float4 _TimeTint, _Grade;

    // 0：縮小（四點平均，每點本身是雙線性取樣）
    fixed4 fragDown (v2f_img i) : SV_Target
    {
        float2 o = _MainTex_TexelSize.xy;
        return (tex2D(_MainTex, i.uv + o * float2(-1, -1)) + tex2D(_MainTex, i.uv + o * float2(1, -1))
              + tex2D(_MainTex, i.uv + o * float2(-1, 1)) + tex2D(_MainTex, i.uv + o * float2(1, 1))) * 0.25;
    }

    // 1：高斯模糊（_Dir = 方向 × 間距）
    fixed4 fragBlur (v2f_img i) : SV_Target
    {
        float2 d = _MainTex_TexelSize.xy * _Dir.xy;
        fixed4 c = tex2D(_MainTex, i.uv) * 0.227;
        c += (tex2D(_MainTex, i.uv + d * 1.385) + tex2D(_MainTex, i.uv - d * 1.385)) * 0.316;
        c += (tex2D(_MainTex, i.uv + d * 3.231) + tex2D(_MainTex, i.uv - d * 3.231)) * 0.070;
        return c;
    }

    // 2：抽出亮處（同時縮小）
    fixed4 fragBright (v2f_img i) : SV_Target
    {
        fixed4 c = fragDown(i);
        float l = max(c.r, max(c.g, c.b));
        float k = saturate((l - _Threshold) / max(0.001, 1.0 - _Threshold));
        return fixed4(c.rgb * k * k, 1);
    }

    // 3：合成
    fixed4 fragComp (v2f_img i) : SV_Target
    {
        fixed4 src = tex2D(_MainTex, i.uv);
        float3 col = src.rgb;

        // 移軸景深：中間一條清楚，往上下漸漸換成模糊層
        float dy = abs(i.uv.y - _FocusY);
        float m = smoothstep(_FocusHalf, _FocusHalf + _FocusFade, dy) * _Tilt;
        col = lerp(col, tex2D(_BlurTex, i.uv).rgb, m);

        // 時段色調（乘法）：很亮的地方（燈光、光暈）少乘一點，夜晚的燈才會亮
        float lum = dot(col, float3(0.299, 0.587, 0.114));
        col *= lerp(_TimeTint.rgb, float3(1, 1, 1), smoothstep(0.7, 1.0, lum));

        // 自然色系調色
        col *= _Grade.rgb * _Brightness;
        float l = dot(col, float3(0.299, 0.587, 0.114));
        col = lerp(float3(l, l, l), col, _Saturation);
        col = (col - 0.5) * _Contrast + 0.5;

        // bloom：亮處溢光（加法）
        col += tex2D(_BloomTex, i.uv).rgb * _BloomIntensity;

        // 暗角
        float2 v = i.uv - 0.5;
        col *= saturate(1.0 - dot(v, v) * _Vignette * 2.0);
        return fixed4(saturate(col), src.a);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
               #pragma vertex vert_img
               #pragma fragment fragDown
               ENDCG }
        Pass { CGPROGRAM
               #pragma vertex vert_img
               #pragma fragment fragBlur
               ENDCG }
        Pass { CGPROGRAM
               #pragma vertex vert_img
               #pragma fragment fragBright
               ENDCG }
        Pass { CGPROGRAM
               #pragma vertex vert_img
               #pragma fragment fragComp
               ENDCG }
    }
}
