Shader "MineDemo/VFX/GrassPatch"
{
 Properties
 {
  _MainTex ("Grass Land", 2D) = "white" {}
  _Shade ("Blade shadow", Color) = (.3,.6,.3,1)
  _Tip ("Blade tip", Color) = (.55,.76,.34,1)
 }
 SubShader
 {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
   CBUFFER_START(UnityPerMaterial)
   float4 _Shade, _Tip;
   CBUFFER_END
   struct Input {float4 position:POSITION; float2 uv:TEXCOORD0; float2 patch:TEXCOORD1;};
   struct Output {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 patch:TEXCOORD1;};
   Output vert(Input v){Output o;o.pos=TransformObjectToHClip(v.position.xyz);o.uv=v.uv;o.patch=v.patch;return o;}
   half4 frag(Output i):SV_Target
   {
    half4 original=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
    // Both native grass shades have a different red channel. Keep each blade intact.
    #ifdef UNITY_COLORSPACE_GAMMA
    half tip=step(0.38,original.r);
    #else
    half tip=step(0.12,original.r);
    #endif
    float2 pixel=floor(i.patch)+0.5;
    float2 q=(pixel-float2(96,64))/float2(90,56);
    float edge=length(q)+0.10*sin(pixel.x*.077+pixel.y*.053)+0.065*sin(pixel.y*.19-pixel.x*.08);
    float mixAmount=saturate((1-edge)*3.5);
    float speck=frac(sin(dot(floor(pixel/2),float2(12.9898,78.233)))*43758.5453);
    clip(mixAmount-speck-.001);
    return half4(lerp(_Shade.rgb,_Tip.rgb,tip),1);
   }
   ENDHLSL
  }
 }
}
