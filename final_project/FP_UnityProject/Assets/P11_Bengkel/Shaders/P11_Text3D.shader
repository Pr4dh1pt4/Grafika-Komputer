// Teks dunia (TextMesh) untuk URP dengan depth test.
// Shader bawaan TextMesh ("GUI/Text Shader") memakai ZTest Always sehingga tulisan selalu tampil
// di depan objek lain (mis. huruf papan neon menembus lampu gantung). Shader ini memakai ZTest
// LEqual: teks tertutup objek di depannya seperti permukaan biasa.
Shader "P11/Text3D"
{
    Properties
    {
        _MainTex ("Font Texture", 2D) = "white" {}
        _Intensity ("Intensity (HDR, >1 terkena Bloom)", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Text3D"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            Offset -1, -1          // sedikit maju agar tidak berkedip dengan permukaan panel di belakangnya

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _Intensity;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings   { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.color = i.color;                              // TextMesh.color dikirim sebagai warna vertex
                o.uv = TRANSFORM_TEX(i.uv, _MainTex);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a;   // tekstur font = Alpha8
                return half4(i.color.rgb * _Intensity, i.color.a * a);
            }
            ENDHLSL
        }
    }
}
