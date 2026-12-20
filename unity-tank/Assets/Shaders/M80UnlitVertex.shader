Shader "MARSZM80/UnlitVertex"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        [Toggle] _VertexColor ("Use Vertex Color", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            half _VertexColor;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed3 lit = i.color.rgb * _Color.rgb;
                fixed3 flat = fixed3(1.0, 1.0, 1.0) * _Color.rgb;
                return fixed4(saturate(lerp(flat, lit, saturate(_VertexColor))), 1.0);
            }
            ENDCG
        }
    }
}
