// Light that adds to what is behind it: sparks, flashes, lightning, and the blue hologram.
Shader "Iron/Glow"
{
    Properties { [HDR] _Color("Color", Color) = (1,1,1,1) _Rim("Hologram", Float) = 0 _Soft("Round", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color; float _Rim, _Soft;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct O { float4 cs : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; float4 c : COLOR; float2 uv : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            O Vert(A v) { O o = (O)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.wp = TransformObjectToWorld(v.p.xyz); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(v.n); o.c = v.c; o.uv = v.uv; return o; }
            float4 Frag(O i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (_Rim > .5)
                {
                    float f = 1 - abs(dot(normalize(i.n), GetWorldSpaceNormalizeViewDir(i.wp))); float lines = .75 + .25 * sin(i.wp.y * 420 - _Time.y * 5);
                    return float4(_Color.rgb * (.10 + 1.1 * f * f * f) * lines, 1);
                }
                float s = _Soft > .5 ? saturate(1 - length(i.uv * 2 - 1)) : 1; return float4(_Color.rgb * i.c.rgb * i.c.a * _Color.a * s * (_Soft > .5 ? s * 2 : 1), 1);
            }
            ENDHLSL
        }
    }
}
