Shader "Custom/PortalScreen"
{
    Properties
    {
        BaseTexture ("Render Texture", 2D) = "white"
    }

    SubShader
    {
        Pass
        {
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"

            sampler2D BaseTexture;

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
            };

            v2f vert (appdata v, out float4 clipPos : SV_POSITION)
            {
                v2f o;
                clipPos = UnityObjectToClipPos(v.vertex);
                return o;
            }

            fixed4 frag (v2f i, UNITY_VPOS_TYPE pixelPos : VPOS) : SV_TARGET
            {
                float2 screenUV = pixelPos.xy / _ScreenParams.xy;
                fixed4 col = tex2D(BaseTexture, screenUV);
                return col;
            }

            ENDCG
        }
    }
    FallBack "Unlit"
}
