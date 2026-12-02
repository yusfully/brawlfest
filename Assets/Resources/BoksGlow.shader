Shader "Boks/Glow"
{
    Properties { [HDR] _Color ("Renk", Color) = (1,1,1,1) _Power ("Guc", Float) = 1.5 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Color; half _Power;
            float4 vert (appdata_base v) : SV_POSITION { return UnityObjectToClipPos(v.vertex); }
            half4 frag () : SV_Target { return half4(_Color.rgb * _Power, 1); }
            ENDCG
        }
    }
}
