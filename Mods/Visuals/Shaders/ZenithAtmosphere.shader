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
        Texture2DArray<float4> _ZenithArrayTexture;
        float _ZenithEyeSlice;
        float4 _ZenithTexelSize;
        float4 _BlitScaleBias;
        float4 _ZenithBlurAxis;
        float4 _ZenithSunPosition;
        float _ZenithStrength, _ZenithBloom, _ZenithStyle, _ZenithSamples, _ZenithDebug, _ZenithLinearColor, _ZenithUseDepth;
        float _ZenithPresetEnabled;
        float4 _ZenithPresetTone, _ZenithPresetFX, _ZenithPresetRetro, _ZenithPresetAtmosphere;
        float4 _ZenithShadowTint, _ZenithLightTint, _ZenithHazeTint;
        float4 _ZenithPresetSpecial;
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
        float4 Copy2D(Varyings input) : SV_Target { return tex2D(_BlitTexture, saturate(input.uv)); }
        float4 CopyArray(Varyings input) : SV_Target
        {
            uint width, height, slices;
            _ZenithArrayTexture.GetDimensions(width, height, slices);
            int2 pixel = clamp(int2(input.uv * float2(width,height)), int2(0,0), int2(width-1,height-1));
            return _ZenithArrayTexture.Load(int4(pixel, (int)_ZenithEyeSlice, 0));
        }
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
        float Edge(float2 uv)
        {
            float2 p = _ZenithTexelSize.xy * 1.25;
            float l = Luma(Source(uv - float2(p.x,0))), r = Luma(Source(uv + float2(p.x,0)));
            float u = Luma(Source(uv - float2(0,p.y))), d = Luma(Source(uv + float2(0,p.y)));
            float edge = smoothstep(0.04, 0.24, abs(l-r) + abs(u-d));
            if (_ZenithUseDepth > 0.5)
            {
                float center = max(Depth(uv),0.1);
                float delta = abs(Depth(uv + float2(p.x,0))-center) + abs(Depth(uv + float2(0,p.y))-center);
                edge = max(edge,smoothstep(0.015,0.10,delta/center));
            }
            return edge;
        }
        float Bayer(float2 pixel)
        {
            uint x = (uint)pixel.x & 3, y = (uint)pixel.y & 3;
            uint low = ((x & 1) ^ (y & 1)) * 2 + (y & 1);
            uint high = (((x >> 1) & 1) ^ ((y >> 1) & 1)) * 2 + ((y >> 1) & 1);
            return (low * 4 + high + 0.5) / 16.0 - 0.5;
        }
        float4 PresetComposite(float2 uv) : SV_Target
        {
            float2 originalUV = uv;
            float strength = _ZenithPresetTone.w;
            float pixel = _ZenithPresetRetro.w;
            if (pixel > 1.0) uv = (floor(uv * _ZenithTexelSize.zw / pixel) + 0.5) * pixel * _ZenithTexelSize.xy;
            float3 color = Source(uv);
            float chromatic = _ZenithPresetRetro.x;
            if (chromatic > 0.0)
            {
                float drift = (1.0 + sin(_Time.y * 1.7 + uv.y * 8.0) * 0.3) * chromatic;
                float2 shift = float2(_ZenithTexelSize.x * drift,0);
                color = float3(Source(uv + shift).r,color.g,Source(uv - shift).b);
            }
            color *= exp2(_ZenithPresetTone.x * strength);
            float luminance = Luma(color);
            color *= lerp(_ZenithShadowTint.rgb,_ZenithLightTint.rgb,smoothstep(0.05,0.85,luminance));
            if (_ZenithPresetAtmosphere.x > 0.0) color *= lerp(1.0,Occlusion(uv),saturate(_ZenithPresetAtmosphere.x));
            color += tex2D(_ZenithBloomTexture,uv).rgb * _ZenithBloom;
            if (_ZenithUseDepth > 0.5)
            {
                float depth = Depth(uv);
                float haze = min(0.65,1.0-exp(-depth * 0.008 * _ZenithPresetAtmosphere.y * strength));
                color = lerp(color,_ZenithHazeTint.rgb,haze);
                if (_ZenithSunPosition.z > 0.0 && _ZenithPresetAtmosphere.z > 0.0)
                {
                    float2 stepUV = (_ZenithSunPosition.xy-uv)/8.0;
                    float rays = 0;
                    [unroll] for (int i=1;i<=8;i++) rays += step(80.0,Depth(uv+stepUV*i)) * pow(0.84,i);
                    color += _ZenithLightTint.rgb * rays * 0.018 * _ZenithPresetAtmosphere.z * strength * saturate(depth/20.0);
                }
            }
            float edge = 0;
            if (_ZenithPresetFX.x > 0.0 || _ZenithPresetFX.z > 0.0 || _ZenithPresetSpecial.y > 0.0) edge = Edge(uv);
            if (_ZenithPresetFX.z > 0.0)
            {
                float silver = Luma(color);
                float3 chrome = silver * float3(0.7,0.85,1.1) + pow(saturate(silver*1.5),6.0)*0.35 + edge*0.4;
                color = lerp(color,chrome,_ZenithPresetFX.z);
            }
            color = lerp(max(color,0),Filmic(max(color,0)*1.08),0.35);
            float3 c = _ZenithLinearColor > 0.5 ? LinearToGammaSpace(color) : color;
            float grey = Luma(c);
            c = lerp(grey.xxx,c,max(0,1.0+(_ZenithPresetTone.z-1.0)*strength));
            c = (c-0.32) * max(0.1,1.0+(_ZenithPresetTone.y-1.0)*strength)+0.32;
            float steps = _ZenithPresetFX.y;
            if (steps > 1.0)
            {
                float brightness = max(Luma(max(c,0)),0.001);
                c *= (floor(brightness*steps+0.5)/steps)/brightness;
                c *= saturate(1.0-edge*_ZenithPresetFX.x*strength);
            }
            else if (_ZenithPresetFX.x > 0.0) c += edge * _ZenithLightTint.rgb * _ZenithPresetFX.x * 0.45 * strength;
            if (_ZenithPresetSpecial.x > 0.0)
            {
                float signal = saturate(Luma(Source(uv))*.85 + (_ZenithUseDepth > 0.5 ? (1.0-saturate(Depth(uv)/50.0))*.15 : 0.0));
                float3 heat = saturate(1.5-abs(signal*4.0-float3(3,2,1)));
                c = lerp(c,heat,_ZenithPresetSpecial.x);
            }
            if (_ZenithPresetSpecial.y > 0.0)
            {
                float2 grid = frac(uv*_ZenithTexelSize.zw/48.0);
                float gridLine = max(step(grid.x,.025),step(grid.y,.025));
                float3 blueprint = float3(.015,.06,.16)+edge*float3(.3,.75,1.0)+gridLine*float3(.02,.055,.08);
                c = lerp(c,blueprint,_ZenithPresetSpecial.y);
            }
            if (_ZenithPresetSpecial.z > 0.0)
            {
                float phosphor = pow(saturate(Luma(max(c,0))),.65);
                c = lerp(c,float3(.12,1,.28)*phosphor+float3(0,.04,0),_ZenithPresetSpecial.z);
            }
            float palette = _ZenithPresetAtmosphere.w;
            if (palette > 1.0) c = floor(saturate(c+Bayer(floor(uv*_ZenithTexelSize.zw))/palette)*palette+0.5)/palette;
            float grain = frac(sin(dot(floor(originalUV*_ZenithTexelSize.zw)+floor(_Time.y*24.0),float2(12.9898,78.233)))*43758.5453)-0.5;
            c += grain * _ZenithPresetRetro.y;
            c *= 1.0-_ZenithPresetRetro.z*(0.5+0.5*sin(originalUV.y*_ZenithTexelSize.w*3.14159));
            float2 centered = originalUV*2.0-1.0;
            c *= 1.0-saturate(dot(centered,centered)*0.5)*_ZenithPresetFX.w;
            c = saturate(c);
            color = _ZenithLinearColor > 0.5 ? GammaToLinearSpace(c) : c;
            return float4(lerp(Source(originalUV),color,saturate(strength)),1);
        }
        float4 Composite(Varyings input) : SV_Target
        {
            if (_ZenithPresetEnabled > 0.5) return PresetComposite(input.uv);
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
        Pass
        {
            Name "Zenith Copy 2D"
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Copy2D
            ENDHLSL
        }
        Pass
        {
            Name "Zenith Copy Array Slice"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment CopyArray
            ENDHLSL
        }
    }
    Fallback Off
}
