Shader "Hidden/Boks/Post"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Bloom; float4 _MainTex_TexelSize; float2 _Dir;
    half4 pre (v2f_img i) : SV_Target
    {
        half3 c = tex2D(_MainTex, i.uv).rgb;
        half b = max(c.r, max(c.g, c.b));
        return half4(c * saturate((min(b, 4) - 1.05) / max(b, .001)), 1);
    }
    half4 blur (v2f_img i) : SV_Target
    {
        float2 d = _MainTex_TexelSize.xy * _Dir;
        half3 c = tex2D(_MainTex, i.uv).rgb * .227;
        c += (tex2D(_MainTex, i.uv + d * 1.38).rgb + tex2D(_MainTex, i.uv - d * 1.38).rgb) * .316;
        c += (tex2D(_MainTex, i.uv + d * 3.23).rgb + tex2D(_MainTex, i.uv - d * 3.23).rgb) * .0703;
        return half4(c, 1);
    }
    half4 comp (v2f_img i) : SV_Target
    {
        half3 c = tex2D(_MainTex, i.uv).rgb + tex2D(_Bloom, i.uv).rgb * .5;
        c = saturate((c * (2.2 * c + .06)) / (c * (2.0 * c + .62) + .16)); // ACES benzeri ton egrisi
        half g = dot(c, half3(.3, .59, .11));
        c = lerp(half3(g, g, g), c, 1.12);
        float2 v = i.uv - .5;
        c *= 1 - smoothstep(.25, .95, dot(v, v) * 2.2) * .55;
        return half4(saturate(c), 1);
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment pre
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment blur
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment comp
            ENDCG }
    }
}
