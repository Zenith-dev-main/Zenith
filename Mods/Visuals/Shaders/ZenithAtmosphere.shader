// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

Shader "Hidden/Zenith/Atmosphere"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off ZWrite Off ZTest Always
        HLSLINCLUDE
        #include "UnityCG.cginc"
        sampler2D _BlitTexture;
        sampler2D _ZenithBloomTexture;
        sampler2D _ZenithDepthTexture;
        float4 _ZenithTexelSize;
        float4 _BlitScaleBias;
        float4 _ZenithBlurAxis;
        float4 _ZenithSunPosition;
        float _ZenithStrength, _ZenithBloom, _ZenithStyle, _ZenithSamples, _ZenithDebug, _ZenithLinearColor, _ZenithUseDepth;
        struct Attributes { uint vertexID : SV_VertexID; };
        struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
        Varyings Vert(Attributes input)
        {
            Varyings output;
            float2 uv = float2((input.vertexID << 1) & 2, input.vertexID & 2);
            output.position = float4(uv * 2.0 - 1.0, 0, 1);
            #if UNITY_UV_STARTS_AT_TOP
            uv.y = 1.0 - uv.y;
            #endif
            output.uv = uv * _BlitScaleBias.xy + _BlitScaleBias.zw;
            return output;
        }
        float3 Source(float2 uv) { return tex2D(_BlitTexture, saturate(uv)).rgb; }
        float Depth(float2 uv)
        {
            if (_ZenithUseDepth < 0.5) return 0;
            return LinearEyeDepth(tex2Dlod(_ZenithDepthTexture, float4(saturate(uv), 0, 0)).r);
        }
        float Luma(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }
        float4 Bright(Varyings input) : SV_Target
        {
            float2 p = _ZenithTexelSize.xy;
            float3 c = (Source(input.uv + p) + Source(input.uv - p) + Source(input.uv + float2(p.x,-p.y)) + Source(input.uv + float2(-p.x,p.y))) * 0.25;
            float brightness = max(c.r, max(c.g, c.b));
            return float4(c * max(brightness - 0.68, 0) / max(brightness, 0.001), 1);
        }
        float4 Blur(Varyings input) : SV_Target
        {
            float2 stepUV = _ZenithBlurAxis.xy * _ZenithTexelSize.xy * 1.6;
            float3 c = Source(input.uv) * 0.227027;
            c += (Source(input.uv + stepUV * 1.384615) + Source(input.uv - stepUV * 1.384615)) * 0.316216;
            c += (Source(input.uv + stepUV * 3.230769) + Source(input.uv - stepUV * 3.230769)) * 0.070270;
            return float4(c, 1);
        }
        float Occlusion(float2 uv)
        {
            if (_ZenithUseDepth < 0.5) return 1;
            float center = Depth(uv);
            float2 slope = float2(ddx(center), ddy(center));
            if (center > 100.0 || center < 0.15) return 1;
            float2 pixel = _ZenithTexelSize.xy;
            float radius = clamp(45.0 / max(center, 0.5), 2.0, 22.0);
            float sum = 0;
            int samples = (int)_ZenithSamples;
            [loop] for (int i = 0; i < samples; i++)
            {
                float angle = i * 2.399963;
                float2 offsetPixels = float2(cos(angle),sin(angle)) * radius * (0.45 + 0.55 * (i + 1.0) / samples);
                float sampled = Depth(uv + offsetPixels * pixel);
                float delta = center + dot(slope, offsetPixels) - sampled;
                sum += smoothstep(0.035, 0.16, delta) * (1.0 - smoothstep(0.4, 1.2, abs(center - sampled)));
            }
            return saturate(1.0 - sum / max(samples, 1) * 0.65 * _ZenithStrength);
        }
        float3 Filmic(float3 c)
        {
            return saturate((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14));
        }
        float4 Composite(Varyings input) : SV_Target
        {
            float3 color = Source(input.uv);
            if (_ZenithDebug > 0.5 && _ZenithDebug < 1.5) return float4(color, 1);
            if (_ZenithDebug > 1.5 && _ZenithDebug < 2.5) return float4(Filmic(color * 1.1), 1);
            if (_ZenithDebug > 2.5 && _ZenithDebug < 3.5) return float4(color * Occlusion(input.uv), 1);
            if (_ZenithDebug > 3.5) return float4(color + tex2D(_ZenithBloomTexture, input.uv).rgb * _ZenithBloom, 1);
            float luminance = Luma(color);
            float3 shadowTint = float3(0.92, 0.97, 1.08);
            float3 lightTint = _ZenithStyle < 0.5 ? float3(1.10, 1.025, 0.91) : float3(1.03, 1.02, 0.98);
            color *= lerp(shadowTint, lightTint, smoothstep(0.06, 0.85, luminance));
            color *= Occlusion(input.uv);
            float3 bloom = tex2D(_ZenithBloomTexture, input.uv).rgb;
            color += bloom * _ZenithBloom;
            float eyeDepth = Depth(input.uv);
            if (_ZenithStyle < 1.5)
            {
                float3 haze = _ZenithStyle < 0.5 ? float3(0.62,0.49,0.32) : float3(0.44,0.59,0.75);
                float distanceHaze = saturate(1.0 - exp(-eyeDepth * 0.0025 * _ZenithStrength));
                color = lerp(color, haze, min(distanceHaze,0.38));
                if (_ZenithSunPosition.z > 0.0)
                {
                    float2 stepUV = (_ZenithSunPosition.xy - input.uv) / 8.0;
                    float scattering = 0;
                    [unroll] for (int i = 1; i <= 8; i++)
                    {
                        float2 uv = input.uv + stepUV * i;
                        scattering += step(80.0,Depth(uv)) * pow(0.84,i);
                    }
                    color += haze * scattering * 0.018 * _ZenithStrength * saturate(eyeDepth / 20.0);
                }
            }
            float grade = saturate(0.6 * _ZenithStrength);
            color = lerp(max(color,0), Filmic(max(color,0) * 1.08), grade);
            float3 perceptual = _ZenithLinearColor > 0.5 ? LinearToGammaSpace(color) : color;
            float grey = Luma(perceptual);
            perceptual = lerp(grey.xxx, perceptual, lerp(1.0,1.08,grade));
            perceptual = (perceptual - 0.32) * lerp(1.0,1.06,grade) + 0.32;
            perceptual += 0.008 * (1.0-saturate(grey*3.0));
            perceptual = saturate(perceptual);
            color = _ZenithLinearColor > 0.5 ? GammaToLinearSpace(perceptual) : perceptual;
            return float4(color, 1);
        }
        ENDHLSL
        Pass
        {
            Name "Bloom Extract"
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Bright
            ENDHLSL
        }
        Pass
        {
            Name "Bloom Blur"
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Blur
            ENDHLSL
        }
        Pass
        {
            Name "Atmosphere Composite"
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Composite
            ENDHLSL
        }
    }
    Fallback Off
}
