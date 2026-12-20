Shader "MARSZM80/Toon"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Texture", 2D) = "white" {}
        [Toggle] _VertexColor ("Use Vertex Color", Float) = 0
        _AmbientScale ("Ambient Scale", Range(0,1.5)) = 0.6
        _LightScale ("Light Scale", Range(0,1.5)) = 1.0
        _RampLow ("Ramp Low", Range(0,1)) = 0.46
        _RampSoft ("Ramp Softness", Range(0.005,0.4)) = 0.07
        _Terminator ("Terminator", Range(-0.3,0.6)) = 0.12
        _RimColor ("Rim Color", Color) = (1,1,1,1)
        _RimPower ("Rim Power", Range(0.5,8)) = 2.8
        _RimStrength ("Rim Strength", Range(0,1)) = 0.25
        _M80SpecColor ("Spec Color", Color) = (1,1,1,1)
        _SpecPower ("Spec Power", Range(2,128)) = 30
        _SpecStrength ("Spec Strength", Range(0,1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _RimColor;
            fixed4 _M80SpecColor;
            half _VertexColor, _AmbientScale, _LightScale, _RampLow, _RampSoft, _Terminator;
            half _RimPower, _RimStrength, _SpecPower, _SpecStrength;
            fixed4 _M80Ambient;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                fixed4 color : COLOR;
                UNITY_FOG_COORDS(3)
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.color = v.color;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i, fixed facing : VFACE) : SV_Target
            {
                float3 N = normalize(i.worldNormal);
                if (facing < 0.0) N = -N;
                float3 L = normalize(_WorldSpaceLightPos0.xyz);
                float3 V = normalize(_WorldSpaceCameraPos - i.worldPos);
                fixed3 lightCol = _LightColor0.rgb;
                fixed3 ambient = _M80Ambient.rgb;
                fixed4 tex = tex2D(_MainTex, i.uv);
                fixed3 vc = lerp(fixed3(1.0, 1.0, 1.0), i.color.rgb, saturate(_VertexColor));
                fixed3 base = tex.rgb * _Color.rgb * vc;

                float ndl = dot(N, L);
                fixed ramp = smoothstep(_Terminator - _RampSoft, _Terminator + _RampSoft, ndl);
                fixed3 lit = base * (ambient * _AmbientScale + lightCol * lerp(_RampLow, 1.0, ramp) * _LightScale);

                float3 H = normalize(L + V);
                fixed specRaw = pow(saturate(dot(N, H)), _SpecPower) * _SpecStrength;
                fixed spec = smoothstep(0.16, 0.24, specRaw) * step(0.001, _SpecStrength);

                fixed rimF = pow(1.0 - saturate(dot(N, V)), _RimPower);
                fixed3 rim = _RimColor.rgb * (rimF * _RimStrength * (0.35 + 0.65 * saturate(ndl * 0.5 + 0.75)));

                fixed3 col = lit + spec * _M80SpecColor.rgb * (0.55 + 0.45 * ramp) + rim * (0.5 + 0.5 * base);
                fixed4 outCol = fixed4(saturate(col), 1.0);
                UNITY_APPLY_FOG(i.fogCoord, outCol);
                return outCol;
            }
            ENDCG
        }
    }
    Fallback "Unlit/Texture"
}
