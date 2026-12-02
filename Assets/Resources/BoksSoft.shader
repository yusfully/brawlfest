Shader "Boks/Soft"
{
    Properties
    {
        _Color ("Renk", Color) = (1,1,1,1)
        _MainTex ("Doku", 2D) = "white" {}
        _Detail ("Doku Etkisi", Range(0,1)) = 0.2
        _Cutoff ("Kesme", Float) = -1
        _Emit ("Isima", Float) = 0
        _FrontZ ("On Kafes Siniri (z)", Float) = -999
        _Far ("Uzak Renk", Color) = (.2,.1,.32,1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Yuz", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="Geometry" }
        Cull [_Cull]
        CGPROGRAM
        #pragma surface surf Soft fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color, _Far;
        half _Detail, _Cutoff, _Emit;
        float _FrontZ, _BoksDim;
        struct Input { float2 uv_MainTex; float3 viewDir; float3 worldPos; float4 screenPos; };

        half4 LightingSoft (SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            half d = dot(s.Normal, lightDir) * .5 + .5;
            half soft = d * d * (3 - 2 * d);
            // golge tarafi griye degil sicak mora kaysin
            half3 tint = lerp(half3(.62, .38, .72), half3(1, 1, 1), soft);
            half h = saturate(dot(s.Normal, normalize(lightDir + viewDir)));
            half4 c;
            c.rgb = (s.Albedo * tint * soft + pow(h, 24) * .12) * _LightColor0.rgb * atten;
            c.a = 1;
            return c;
        }

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 t = tex2D(_MainTex, IN.uv_MainTex);
            clip(t.a - _Cutoff);
            // kameranin onundeki kafes seyreltilir, dovusculer gorunsun
            if (IN.worldPos.z < _FrontZ && IN.worldPos.y > .12)
            {
                float2 px = floor(IN.screenPos.xy / max(IN.screenPos.w, .001) * _ScreenParams.xy);
                clip(fmod(px.x + fmod(px.y, 2) * 2, 4) < .5 ? 1 : -1);
            }
            // dokunun yalnizca bulanik parlakligi kalir: gercekci leke ve cizikler kaybolur
            half3 b = tex2Dbias(_MainTex, float4(IN.uv_MainTex, 0, 4)).rgb;
            half lum = dot(b, half3(.3, .59, .11));
            half3 col = _Color.rgb * lerp(1, saturate(lum * 1.6 + .25), _Detail);
            half far = saturate((length(IN.worldPos.xz) - 14) / 42);
            half rim = 1 - saturate(dot(normalize(IN.viewDir), o.Normal));
            o.Albedo = col * (1 - far * .55);
            o.Emission = (col * (_Emit + pow(rim, 3) * .16) + _Far.rgb * far * .4) * (1 - _BoksDim);
            o.Albedo *= 1 - _BoksDim;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
