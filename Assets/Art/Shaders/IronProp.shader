// Everything that isn't flesh: metal, wood, concrete. Uses the painted colors from Blender, a player-picked tint, and heat.
Shader "Iron/Prop"
{
    Properties
    {
        _BaseColor("Color", Color) = (1,1,1,1)
        _Color2("Second color", Color) = (1,1,1,1)
        _Split("Uses second color", Float) = 0
        _Metallic("Metallic", Range(0,1)) = 0
        _Smooth("Smoothness", Range(0,1)) = .5
        _Bump("Bump", Float) = .0004
        _BumpScale("Bump scale", Float) = 90
        _Grain("Color variation", Range(0,1)) = .15
        _Stretch("Grain stretch", Vector) = (1,1,1,0)
        _Wear("Worn paint", Range(0,1)) = 0
        _Heat("Heat", Range(0,1)) = 0
        [HDR] _Glow("Glow", Color) = (0,0,0,0)
        _Weave("Fabric, threads per metre", Float) = 0
        _World("Use world position", Float) = 0
        _Off("Lies under things on the ground", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "IronNoise.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _Color2, _Stretch, _Glow; float _Metallic, _Smooth, _Bump, _BumpScale, _Grain, _Wear, _Heat, _World, _Split, _Weave;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct O { float4 cs : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; float3 o : TEXCOORD2; float4 c : COLOR; float fog : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
        O Vert(A v) { O o = (O)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.wp = TransformObjectToWorld(v.p.xyz); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(v.n); o.o = _World > .5 ? o.wp : v.p.xyz; o.c = v.c; o.fog = ComputeFogFactor(o.cs.z); return o; }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } Offset [_Off], [_Off]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            float4 Frag(O i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 q = i.o * _BumpScale * _Stretch.xyz; float a = Noise3(q), b = Noise3(q * .13 + 7); float n = a * .55 + b * .45;
                float3 base = _BaseColor.rgb; float metal = _Metallic;
                if (_Split > .5) { float e = max(fwidth(i.c.a), .002); base = lerp(_Color2.rgb, base, saturate((i.c.a - .75) / e + .5)); float z = saturate((.25 - i.c.a) / e + .5); base = lerp(base, float3(.50, .51, .53), z); metal = lerp(metal, 1, z); } // painted borders sit at .75, bare metal under .25
                float3 c = i.c.rgb * base * (1 + (n - .5) * 2 * _Grain); float m = metal, s = _Smooth * (1 - .35 * _Grain * 2 * a);
                float w = smoothstep(.62, .70, b * .7 + a * .3 + _Wear * .22 - .1) * step(.01, _Wear); c = lerp(c, .42, w); m = lerp(m, 1, w); s = lerp(s, .45, w);
                float weave = 0;
                if (_Weave > 0)   // small six-sided scales, like woven armor; it fades out before it gets too fine to see
                {
                    float3 an = abs(normalize(cross(ddx(i.o), ddy(i.o)) + 1e-12)); float2 h2 = (an.x > an.y && an.x > an.z ? i.o.zy : an.y > an.z ? i.o.xz : i.o.xy) * _Weave; float2 g = float2(1, 1.7320508); float2 ha = h2 - g * round(h2 / g), hb = h2 - g * .5 - g * round((h2 - g * .5) / g); float2 hx = abs(dot(ha, ha) < dot(hb, hb) ? ha : hb);
                    float hex = .5 - max(hx.x, dot(hx, float2(.5, .8660254))); float fade = saturate(1.6 - max(length(ddx(h2)), length(ddy(h2))) * 2.2); weave = smoothstep(.0, .16, hex) * fade; c *= lerp(1, .50 + .62 * weave, fade); s = lerp(s * .9, s, weave); n += 0;
                }
                float3 N = BumpNormal(normalize(i.n), i.wp, n, _Bump); if (_Weave > 0) N = BumpNormal(N, i.wp, weave, .00035);
                float3 v = GetWorldSpaceNormalizeViewDir(i.wp);
                InputData d = (InputData)0; d.positionWS = i.wp; d.normalWS = N; d.viewDirectionWS = v; d.shadowCoord = TransformWorldToShadowCoord(i.wp); d.bakedGI = SampleSH(N); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs); d.shadowMask = 1;
                SurfaceData u = (SurfaceData)0; u.albedo = c; u.metallic = m; u.smoothness = s; u.occlusion = 1; u.alpha = 1;
                float h = _Heat * (.75 + .5 * n); u.emission = _Glow.rgb + float3(2.6, .62 * h, .10 * h * h) * h * h * 1.6;
                float4 o = UniversalFragmentPBR(d, u); return float4(MixFog(o.rgb, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex VertS
            #pragma fragment FragS
            #pragma multi_compile_instancing
            float3 _LightDirection;
            float4 VertS(A v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); float3 w = TransformObjectToWorld(v.p.xyz); return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w, TransformObjectToWorldNormal(v.n), _LightDirection))); }
            float4 FragS() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R Offset [_Off], [_Off]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragD
            #pragma multi_compile_instancing
            float FragD(O i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
    }
}
