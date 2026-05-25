Shader "Custom/MaterialPropertyTestShader"
{
    Properties
    {
        _Color ("Base Color", Color) = (1,1,1,1)
        _MainTex ("Texture", 2D) = "white" {}
        [HDR] _GlowColor ("Glow Color", Color) = (0, 1, 0, 1)
        _GlowIntensity ("Glow Intensity", Float) = 1.0
        _WaveOffset ("Wave Offset", Vector) = (0,0,0,0)
        _WaveFrequency ("Wave Frequency", Float) = 1.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                float3 worldPos : TEXCOORD1;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Color;
            float4 _GlowColor;
            float _GlowIntensity;
            float4 _WaveOffset;
            float _WaveFrequency;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv) * _Color;
                // Dunya pozisyonuna ve offset vektore bagli dalga parlama efekti (glow)
                float wave = sin(i.worldPos.y * _WaveFrequency + _WaveOffset.x) * 0.5 + 0.5;
                fixed3 glow = _GlowColor.rgb * _GlowIntensity * wave;
                return fixed4(col.rgb + glow, col.a);
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
