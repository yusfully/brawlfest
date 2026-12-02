Shader "Boks/Beam"
{
    Properties { _Color ("Renk", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend One One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 v : TEXCOORD1; float h : TEXCOORD2; };
            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.n = UnityObjectToWorldNormal(v.normal);
                o.v = _WorldSpaceCameraPos - w;
                o.h = v.texcoord.y;
                return o;
            }
            half4 frag (v2f i) : SV_Target
            {
                half f = abs(dot(normalize(i.n), normalize(i.v)));
                return half4(_Color.rgb * pow(f, 2.2) * i.h * i.h * .35, 1);
            }
            ENDCG
        }
    }
}
