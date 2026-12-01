// Makky tien pre SpriteShadow.cs: cierna silueta spritu, pri nohach ostra a tmava,
// smerom k hlave rozmazanejsia a svetlejsia (ako skutocny tien - cim dalej od zeme, tym makkejsi).
// Je v Resources, aby sa dostal aj do buildu (SpriteShadow ho hlada cez Shader.Find).
Shader "Hidden/Baa-ricade/SpriteShadowSoft"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            // Nastavuje SpriteShadow.cs cez MaterialPropertyBlock.
            float4 _ShadowRect;  // UV obdlznik spritu v texture: xy = min, zw = max
            float4 _ShadowTexel; // xy = jeden pixel spritu v UV, z = UV vyska linie noh
            float4 _ShadowSoft;  // x = rozmazanie pri nohach (px), y = pri hlave (px), z = tmavost pri hlave (0..1)

            Varyings Vert(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half SampleAlpha(float2 uv)
            {
                // Nikdy nesiahnut mimo spritu (v texture mozu byt vedla dalsie snimky).
                uv = clamp(uv, _ShadowRect.xy, _ShadowRect.zw);
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                // 0 pri nohach, 1 pri hlave
                float t = saturate((uv.y - _ShadowTexel.z) / max(_ShadowRect.w - _ShadowTexel.z, 1e-5));
                float radius = lerp(_ShadowSoft.x, _ShadowSoft.y, t);
                float2 d = _ShadowTexel.xy * radius;

                // 13 vzoriek: stred, 8 na kruhu, 4 v polovici
                half a = SampleAlpha(uv) * 2.0;
                a += SampleAlpha(uv + d * float2( 1.0,  0.0));
                a += SampleAlpha(uv + d * float2(-1.0,  0.0));
                a += SampleAlpha(uv + d * float2( 0.0,  1.0));
                a += SampleAlpha(uv + d * float2( 0.0, -1.0));
                a += SampleAlpha(uv + d * float2( 0.7,  0.7));
                a += SampleAlpha(uv + d * float2(-0.7,  0.7));
                a += SampleAlpha(uv + d * float2( 0.7, -0.7));
                a += SampleAlpha(uv + d * float2(-0.7, -0.7));
                a += SampleAlpha(uv + d * float2( 0.5,  0.0));
                a += SampleAlpha(uv + d * float2(-0.5,  0.0));
                a += SampleAlpha(uv + d * float2( 0.0,  0.5));
                a += SampleAlpha(uv + d * float2( 0.0, -0.5));
                a /= 14.0;

                a *= lerp(1.0, _ShadowSoft.z, t);
                return half4(input.color.rgb, a * input.color.a);
            }
            ENDHLSL
        }
    }
}
