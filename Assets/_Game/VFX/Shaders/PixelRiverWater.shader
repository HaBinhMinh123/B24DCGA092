Shader "MineDemo/VFX/Pixel River Water"
{
    Properties
    {
        _WaterTex ("Water ripple texture", 2D) = "white" {}
        [Enum(Surface,0,Pond,1,River,2)] _Shape ("Water shape", Float) = 0
        _Tint ("Water tint", Color) = (1,1,1,1)
        _FoamColor ("Shore foam", Color) = (0.76,0.96,1,1)
        _FoamWidth ("Foam width", Range(0.001,0.08)) = 0.025
        _RiverHalfWidth ("River half width", Range(0.05,0.45)) = 0.30
        _RiverCurve ("River bend", Range(0,0.18)) = 0.11
        _TileWorldSize ("Ripple tile size in world units", Float) = 4
        _PixelsPerUnit ("Pixel grid per world unit", Float) = 32
        _ShapePixels ("Shape pixel grid XY", Vector) = (128,128,0,0)
        _Flow ("Ripple drift amplitude XY", Vector) = (0.08,0.06,0,0)
        _CycleSeconds ("Seamless loop duration", Float) = 4
        _FramesPerSecond ("Animation FPS", Range(1,24)) = 8
        [HideInInspector] _PreviewTime ("Preview time override", Float) = -1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            Name "PixelWater"
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_WaterTex);
            SAMPLER(sampler_WaterTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint, _FoamColor, _ShapePixels, _Flow;
                float _Shape, _FoamWidth, _RiverHalfWidth, _RiverCurve;
                float _TileWorldSize, _PixelsPerUnit, _FramesPerSecond, _PreviewTime, _CycleSeconds;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 world : TEXCOORD1; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(world);
                output.world = world.xy;
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float fps = max(1, _FramesPerSecond);
                float clock = _PreviewTime >= 0 ? _PreviewTime : _Time.y;
                float time = floor(clock * fps) / fps;
                float angle = time / max(0.1, _CycleSeconds) * 6.2831853;
                float2 grid = max(_ShapePixels.xy, float2(8,8));
                float2 uv = (floor(input.uv * grid) + 0.5) / grid;
                float distanceInside = 1;
                if (_Shape > 0.5 && _Shape < 1.5)
                    distanceInside = (1 - length((uv - 0.5) / float2(0.47,0.43))) * 0.3;
                else if (_Shape >= 1.5)
                {
                    // Matching width/center/tangent at y=0 and y=1 allows sections to join.
                    float center = 0.5 + sin(uv.y * 6.2831853) * _RiverCurve;
                    distanceInside = _RiverHalfWidth - abs(uv.x - center);
                }
                clip(distanceInside);
                float ppu = max(1, _PixelsPerUnit);
                float2 world = floor(input.world * ppu) / ppu;
                float2 drift = float2(sin(angle), cos(angle) - 1) * _Flow.xy;
                float2 flow = floor(drift * ppu + 0.5) / ppu;
                float2 waterUV = (world + flow) / max(0.01, _TileWorldSize);
                half3 water = SAMPLE_TEXTURE2D(_WaterTex, sampler_WaterTex, waterUV).rgb * _Tint.rgb;
                float pulse = sin(uv.x * 91 + uv.y * 67 + angle);
                float edge = _FoamWidth * (0.76 + 0.24 * pulse);
                float foam = step(distanceInside, edge);
                float shallow = step(distanceInside, edge * 2.5) * (1 - foam);
                water = lerp(water, half3(0.32,0.79,0.95), shallow * 0.45);
                water = lerp(water, _FoamColor.rgb, foam * _FoamColor.a);
                return half4(water, _Tint.a);
            }
            ENDHLSL
        }
    }
}
