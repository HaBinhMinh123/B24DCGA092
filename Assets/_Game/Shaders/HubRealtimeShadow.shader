// Uses URP's ShadowCaster2D mesh and shadow buffer. Only the Hub sun gets finite 2.5D extrusion.
Shader "Hidden/MineDemo/Hub Realtime Shadow"
{
    Properties { [HideInInspector] _ShadowColorMask("__ShadowColorMask", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" }
        Cull Off
        BlendOp Max
        Blend One One, One One
        ZWrite Off
        ZTest Always
        Stencil { Ref 1 Comp NotEqual Pass Keep }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShadowProjectVertex.hlsl"
        TEXTURE2D(_FalloffLookup);
        SAMPLER(sampler_FalloffLookup);
        half _ShadowSoftnessFalloffIntensity;
        float _HubSunLength;
        struct HubVaryings
        {
            float4 vertex : SV_POSITION;
            float2 shadow : TEXCOORD0;
            float travel : TEXCOORD1;
        };
        HubVaryings vert(Attributes v)
        {
            HubVaryings o;
            Varyings standard=ProjectShadow(v);
            o.vertex=standard.vertex;o.shadow=standard.shadow;o.travel=0;
            // Decorative point lights retain the standard URP projection.
            if(_ShadowRadius>80 && _HubSunLength>0)
            {
                float3 start=float3(v.vertex.xy*_ShadowModelScale.xy,0);
                float3 other=float3(v.packed0.zw*_ShadowModelScale.xy,0);
                float3 lightOS=mul(_ShadowModelInvMatrix,float4(_LightPos,1)).xyz;
                lightOS.z=0;
                float3 direction=normalize(start-lightOS);
                float type=v.packed0.x;
                float extruded=type>=0?1.0:0.0;
                if(type>=1)direction=SoftShadowDir(direction,start,other,type-2,_SoftShadowAngle);
                float length=max(.15,_ShadowModelScale.z*_HubSunLength);
                float3 position=start+direction*length*extruded;
                o.vertex=mul(GetWorldToHClipMatrix(),mul(_ShadowModelMatrix,float4(position,1)));
                o.travel=extruded;
            }
            return o;
        }
        half4 frag(HubVaryings i) : SV_Target
        {
            float value=1-saturate(abs(i.shadow.x)/max(i.shadow.y,MIN_SHADOW_Y));
            value=SAMPLE_TEXTURE2D(_FalloffLookup,sampler_FalloffLookup,float2(value,_ShadowSoftnessFalloffIntensity)).r;
            value*=1-smoothstep(.55,1,i.travel);
            return value.xxxx;
        }
        ENDHLSL
        Pass
        {
            Name "Hub Native Projected Shadow"
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }
        Pass
        {
            Name "Hub Native Projected Unshadow"
            ColorMask G
            Stencil { Ref 1 Comp Equal Pass Keep }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }
    }
}
