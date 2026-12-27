// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

Shader "Hidden/Zenith/PackTemplate"
{
    Properties { _ZenithPackVersion ("Zenith Pack API", Float) = 1 }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _BlitTexture, _ZenithBloomTexture, _ZenithDepthTexture;
            float4 _BlitScaleBias, _ZenithTexelSize, _ZenithPresetTone, _ZenithLightTint;
            float _ZenithBloom, _ZenithLinearColor;
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(uint vertexID : SV_VertexID)
            {
                Varyings output;
                float2 uv = float2((vertexID << 1) & 2,vertexID & 2);
                output.position = float4(uv*2-1,0,1);
                #if UNITY_UV_STARTS_AT_TOP
                uv.y = 1-uv.y;
                #endif
                output.uv = uv*_BlitScaleBias.xy+_BlitScaleBias.zw;
                return output;
            }
            float4 Frag(Varyings input) : SV_Target
            {
                float3 source = tex2D(_BlitTexture,input.uv).rgb;
                float3 c = _ZenithLinearColor > 0.5 ? LinearToGammaSpace(source) : source;
                float lum = dot(c,float3(.2126,.7152,.0722));
                float3 low = float3(.08,.28,.65), high = float3(.35,1,.65);
                float3 aurora = lerp(low,high,saturate(lum));
                c = c*.65+aurora*lum*.55;
                c += tex2D(_ZenithBloomTexture,input.uv).rgb*_ZenithBloom*.4;
                c = saturate((c-.32)*_ZenithPresetTone.y+.32);
                c = _ZenithLinearColor > 0.5 ? GammaToLinearSpace(c) : c;
                return float4(lerp(source,c,saturate(_ZenithPresetTone.w)),1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
