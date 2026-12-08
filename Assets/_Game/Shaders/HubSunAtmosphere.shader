Shader "MineDemo/Hub Sun Atmosphere"
{
    Properties
    {
        [PerRendererData] _MainTex("Quad",2D)="white"{}
        _Sun("Sun UV and strength",Vector)=(.05,1.15,1,1)
        _SunColor("Sun color",Color)=(1,.83,.55,1)
        _Glow("Glow",Range(0,.15))=.035
        _Rays("Rays",Range(0,.1))=.025
    }
    SubShader
    {
        Tags{"Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
        Blend SrcAlpha One
        Cull Off
        ZWrite Off
        Pass
        {
            Tags{"LightMode"="Universal2D"}
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #pragma vertex Vertex
            #pragma fragment Fragment
            struct Attributes{float3 positionOS:POSITION;float2 uv:TEXCOORD0;};
            struct Varyings{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;};
            CBUFFER_START(UnityPerMaterial)
                float4 _Sun,_SunColor;
                float _Glow,_Rays;
            CBUFFER_END
            Varyings Vertex(Attributes input){Varyings o;o.positionCS=TransformObjectToHClip(input.positionOS);o.uv=input.uv;return o;}
            half4 Fragment(Varyings input):SV_Target
            {
                float2 d=input.uv-_Sun.xy;d.x*=_Sun.w;
                float distance=length(d),angle=atan2(d.y,d.x);
                float beam=pow(saturate(.5+.5*cos(angle*17)),14);
                float glow=exp(-distance*distance*3.8)*_Glow;
                float ray=beam*exp(-distance*1.8)*_Rays*smoothstep(.05,.3,distance);
                return half4(_SunColor.rgb,(glow+ray)*_Sun.z);
            }
            ENDHLSL
        }
    }
}
