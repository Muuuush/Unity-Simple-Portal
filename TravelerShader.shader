Shader "Custom/TravelerShader"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _SpecularColor ("Specular Color", Color) = (1,1,1,1)
        _Gloss ("Gloss", Range(1, 256)) = 32

        CustomClipPlane("Custom Clip Plane", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags {"RenderType" = "Geometry" "RenderPipeline" = "UniversalPipeline"}

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "UnityLightingCommon.cginc" // 包含内置光照变量，如_LightColor0

            struct a2v {
                float4 pos : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                float2 uv : TEXCOORD0;
            };

            float4 CustomClipPlane;
            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Color;
            float4 _SpecularColor;
            float _Gloss;

            v2f vert(a2v i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.pos);
                o.uv = TRANSFORM_TEX(i.uv, _MainTex);
                o.worldNormal = UnityObjectToWorldNormal(i.normal);
                o.worldPos = mul(unity_ObjectToWorld, i.pos).xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_TARGET
            {
                if (length(CustomClipPlane.xyz) > 0)
                    clip(dot(i.worldPos - CustomClipPlane.w * CustomClipPlane.xyz, CustomClipPlane.xyz));

                // 采样纹理
                fixed4 col = tex2D(_MainTex, i.uv) * _Color;

                // 归一化法线向量和光照方向
                float3 normal = normalize(i.worldNormal);
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz); // 主平行光方向

                // 1. 环境光
                fixed3 ambient = UNITY_LIGHTMODEL_AMBIENT.rgb;

                // 2. 漫反射 (Lambert)
                float diff = (dot(normal, lightDir) * 0.5 + 0.5);
                fixed3 diffuse = _LightColor0.rgb * diff; // 乘上光源颜色和强度

                // 3. 高光反射 (Blinn-Phong)
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos); // 计算视线方向
                float3 halfDir = normalize(lightDir + viewDir); // 计算半角向量
                float spec = pow(max(dot(normal, halfDir), 0.0), _Gloss); // 计算高光强度
                fixed3 specular = _SpecularColor.rgb * spec * _LightColor0.rgb;

                // 最终颜色 = 环境光 + 漫反射 + 高光
                fixed3 finalColor = (ambient + diffuse + specular) * col.rgb;
                return fixed4(finalColor, col.a);
            }

            ENDCG
        }


        //Pass
        //{
        //    Tags{ "LightMode" = "ShadowCaster" }
        //    
        //    CGPROGRAM
        //    #pragma vertex vert
        //    #pragma fragment frag
        //    #pragma multi_compile_shadowcaster
        //    #include "UnityCG.cginc"
        //
        //    struct v2f {
        //        float3 worldPos : TEXCOORD1;
        //        V2F_SHADOW_CASTER;
        //    };
        //
        //    float4 CustomClipPlane;
        //
        //    v2f vert(appdata_base v)
        //    {
        //        v2f o;
        //        o.pos = UnityObjectToClipPos(v.vertex);
        //        o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
        //        TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
        //        return o;
        //    }
        //
        //    fixed4 frag(v2f i) : SV_TARGET
        //    {
        //        // if (length(CustomClipPlane.xyz) > 0)
        //        //     clip(dot(dot(i.worldPos - CustomClipPlane.w * CustomClipPlane.xyz, CustomClipPlane.xyz),  CustomClipPlane.xyz));
        //
        //        SHADOW_CASTER_FRAGMENT(i)
        //    }
        //
        //    ENDCG
        //}
    }
    FallBack "Lit"
}
