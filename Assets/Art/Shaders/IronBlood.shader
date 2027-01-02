// Wet blood on floors and walls, and drops in the air. The shape comes from noise, so every splat differs.
Shader "Iron/Blood"
{
    Properties { _Drop("Is a drop", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off Offset -1, -1
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "IronNoise.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Drop;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct O { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 wp : TEXCOORD1; float3 n : TEXCOORD2; float seed : TEXCOORD3; float4 c : COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            O V(A v) { O o = (O)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.wp = TransformObjectToWorld(v.p.xyz); o.cs = TransformWorldToHClip(o.wp); o.uv = v.uv * 2 - 1; o.c = v.c;
                float3 at = TransformObjectToWorld(float3(0,0,0)); o.seed = frac(dot(at, float3(3.17, 7.31, 5.73))) * 50; o.n = TransformObjectToWorldNormal(float3(0,0,-1)); return o; }
            float Shape(float2 u, float s)
            {
                float r = length(u); float a = atan2(u.y, u.x); float2 dir = u / max(r, 1e-4);
                float blob = .48 + .22 * (Noise3(float3(dir * 1.6, s)) - .5) * 2 + .22 * pow(Noise3(float3(dir * 5.5, s + 9)), 3) * 2 - r;
                float drops = (Noise3(float3(u * 9, s)) - .74) * 1.2 * saturate((1 - r) * 4);
                return max(blob, drops);
            }
            float4 F(O i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float h = _Drop > .5 ? .8 - length(i.uv) : Shape(i.uv, i.seed); clip(h);
                float e = saturate(h / .10); float3 up = normalize(i.n); up = dot(up, GetWorldSpaceViewDir(i.wp)) < 0 ? -up : up; float3 N = BumpNormal(up, i.wp, e, .004); if (_Drop > .5) { float3 vv = GetWorldSpaceNormalizeViewDir(i.wp), rr = normalize(cross(float3(0, 1, 0), vv)), uu = cross(vv, rr); N = normalize(vv * sqrt(saturate(1 - dot(i.uv, i.uv) * .9)) + rr * i.uv.x * .9 + uu * i.uv.y * .9); }
                Light l = GetMainLight(); float3 v = GetWorldSpaceNormalizeViewDir(i.wp); float3 H = normalize(l.direction + v);
                float3 c = lerp(float3(.15, .003, .003), _Drop > .5 ? float3(.11, .002, .002) : float3(.040, .001, .001), e); c = c * (SampleSH(N) + l.color * saturate(dot(N, l.direction)) * .9 + .15) * 1.3 + l.color * pow(saturate(dot(N, H)), 140) * .9 + pow(saturate(dot(N, normalize(float3(.25, 1, .15) + v * .9))), 180) * .35;
                float3 o = MixFog(c, ComputeFogFactor(i.cs.z)); return float4(o, saturate(h / .03) * .97 * i.c.a);
            }
            ENDHLSL
        }
    }
}
