Shader "Boks/Toon"
{
    Properties
    {
        _Color ("Renk", Color) = (1,1,1,1)
        _MainTex ("Doku", 2D) = "white" {}
        _Gloss ("Parlaklik", Range(0,1)) = 0.3
        _Rim ("Kenar Isigi", Range(0,1)) = 0.35
        _Flash ("Parlama", Range(0,1)) = 0
        _Outline ("Kontur (m)", Float) = 0.025
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }

        Pass
        {
            Name "OUTLINE"
            Cull Front
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Outline;
            float4 vert (appdata_full v) : SV_POSITION
            {
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                // köşeli (low-poly) ağlarda kontur çatlamasın: yumuşak normal uv4'te gelir
                float3 sn = v.texcoord3.xyz;
                float3 n = dot(sn, sn) > .01 ? sn : v.normal;
                w += UnityObjectToWorldNormal(n) * _Outline;
                return mul(UNITY_MATRIX_VP, float4(w, 1));
            }
            fixed4 frag () : SV_Target { return fixed4(.02, .015, .03, 1); }
            ENDCG
        }

        CGPROGRAM
        #pragma surface surf Toon fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color;
        half _Gloss, _Rim, _Flash;
        struct Input { float2 uv_MainTex; float3 viewDir; };

        half4 LightingToon (SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            half d = dot(s.Normal, lightDir) * .5 + .5;
            #ifdef USING_DIRECTIONAL_LIGHT
            // üç basamaklı rampa: köşeli yüzeyler ton ton ayrışır
            half dd = d * lerp(.75, 1, atten);
            half ramp = lerp(.3, 1, smoothstep(.34, .42, dd) * .45 + smoothstep(.52, .6, dd) * .35 + smoothstep(.74, .82, dd) * .2);
            half fall = lerp(.45, 1, atten);
            #else
            half ramp = smoothstep(.38, .56, d);
            half fall = atten; // spot ve nokta isiklar mesafeyle sonsun
            #endif
            half h = saturate(dot(s.Normal, normalize(lightDir + viewDir)));
            half sp = smoothstep(.5, .56, pow(h, lerp(12, 90, _Gloss))) * _Gloss * atten;
            half4 c;
            c.rgb = (s.Albedo * ramp + sp * .6) * _LightColor0.rgb * fall;
            c.a = 1;
            return c;
        }

        void surf (Input IN, inout SurfaceOutput o)
        {
            o.Albedo = tex2D(_MainTex, IN.uv_MainTex).rgb * _Color.rgb;
            half rim = 1 - saturate(dot(normalize(IN.viewDir), o.Normal));
            o.Emission = o.Albedo * smoothstep(.6, .85, rim) * _Rim + _Flash.xxx;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
