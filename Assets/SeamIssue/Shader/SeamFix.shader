Shader "Custom/SeamFix"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _BaseSize ("Base Size (Pixels)", Vector) = (512, 512, 0, 0)
        _NeighborMask ("Neighbor Mask", Int) = 0
    }
    SubShader
    {
        Tags
        {
            "RenderType"="Opaque" "Queue"="Geometry"
        }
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
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _MainTex_TexelSize;
            float2 _BaseSize;

            int _NeighborMask;
            inline float2 FixUV(float2 _uv)
            {
                // 解析掩码 (1=左, 2=右, 4=上, 8=下)
                float padLeft = (_NeighborMask & 1) ? 1.0 : 0.0;
                //float padRight = (_NeighborMask & 2) ? 1.0 : 0.0;
                //float padUp = (_NeighborMask & 4) ? 1.0 : 0.0;
                float padDown = (_NeighborMask & 8) ? 1.0 : 0.0;
                float actualWidth = _MainTex_TexelSize.z;
                float actualHeight = _MainTex_TexelSize.w;
                float pixelX = padLeft + (_uv.x * _BaseSize.x);
                float pixelY = padDown + (_uv.y * _BaseSize.y);
                float2 uv = float2(pixelX / actualWidth, pixelY / actualHeight);
                return uv;
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = FixUV(v.uv);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // 采样贴图
                fixed4 col = tex2D(_MainTex, i.uv);
                return col;
            }
            ENDCG
        }
    }
}