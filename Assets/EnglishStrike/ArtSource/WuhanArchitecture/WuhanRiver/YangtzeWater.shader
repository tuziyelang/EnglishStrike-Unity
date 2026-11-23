Shader "English Strike/Yangtze Water"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float4 positionOS : POSITION; };
            struct Surface { float4 clip : SV_POSITION; float3 world : TEXCOORD0; };
            Surface Vert(Input input)
            {
                Surface o;
                o.world = TransformObjectToWorld(input.positionOS.xyz);
                o.clip = TransformWorldToHClip(o.world);
                return o;
            }
            half4 Frag(Surface i) : SV_Target
            {
                float2 p = i.world.xz;
                float t = _Time.y;
                float drift = sin(p.x * .058 + p.y * .044) + sin(p.y * .16 - p.x * .027) * .6;
                float a = sin(dot(p, float2(.28, .74)) + t * .95 + drift * 1.6);
                float b = sin(dot(p, float2(-.62, .21)) + t * .64 + drift * .92);
                float c = sin(dot(p, float2(.25, 2.14)) + a * 1.92 + t * 1.05 + drift);
                float3 normal = normalize(float3(a * .037 + b * .018, 1, b * .04 + c * .021));
                float3 view = normalize(GetCameraPositionWS() - i.world);
                float reflecting = pow(1 - saturate(dot(view, normal)), 3.1);
                float clouds = .5 + .5 * sin(p.x * .023 + sin(p.y * .037) * 1.4);
                float3 deep = float3(.13, .19, .18);
                float3 sky = lerp(float3(.43, .48, .49), float3(.66, .69, .67), clouds);
                float foam = pow(saturate(a * .34 + b * .35 + c * .26), 7) * .015;
                return half4(lerp(deep, sky, reflecting * .82) + foam, 1);
            }
            ENDHLSL
        }
    }
}
