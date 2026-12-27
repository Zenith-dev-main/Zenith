// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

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
        float4 _ZenithPresetArt;
        float _ZenithArtMotion;
        float4x4 _ZenithInverseViewProjection;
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
        float Hatch(float coordinate)
        {
            float width = max(fwidth(coordinate),0.015);
            float distance = abs(frac(coordinate)-0.5);
            return 1.0-smoothstep(0.08-width,0.08+width,distance);
        }
        float InkDot(float2 pixel, float coverage, float2 rotation)
        {
            float2 cell = float2(dot(pixel,rotation),dot(pixel,float2(-rotation.y,rotation.x)));
            float distance = length(frac(cell)-0.5);
            float width = max(fwidth(distance),0.015);
            float radius = sqrt(saturate(coverage))*0.71;
            return smoothstep(0.005,0.025,coverage)*(1.0-smoothstep(radius-width,radius+width,distance));
        }
        float Hash(float2 p)
        {
            float3 value = frac(float3(p.xyx)*0.1031);
            value += dot(value,value.yzx+33.33);
            return frac((value.x+value.y)*value.z);
        }
        float2 Cell(float2 p, out float seam)
        {
            float2 baseCell = floor(p), nearest = 0;
            float first = 100, second = 100;
            [unroll] for (int y = -1; y <= 1; y++)
            [unroll] for (int x = -1; x <= 1; x++)
            {
                float2 key = baseCell+float2(x,y);
                float2 seed = key+0.2+0.6*float2(Hash(key),Hash(key+17.37));
                float distance = dot(seed-p,seed-p);
                if (distance < first) { second = first; first = distance; nearest = seed; }
                else second = min(second,distance);
            }
            seam = sqrt(second)-sqrt(first);
            return nearest;
        }
        float3 Spectrum(float phase)
        {
            return 0.5+0.5*cos(6.283185*(phase+float3(0,0.3333,0.6667)));
        }
        float3 WorldPosition(float2 uv)
        {
            float depth = tex2Dlod(_ZenithDepthTexture,float4(saturate(uv),0,0)).r;
            #if !defined(UNITY_REVERSED_Z)
            depth = lerp(UNITY_NEAR_CLIP_VALUE,1.0,depth);
            #endif
            float4 clip = float4(uv*2.0-1.0,depth,1);
            #if UNITY_UV_STARTS_AT_TOP
            clip.y = -clip.y;
            #endif
            float4 world = mul(_ZenithInverseViewProjection,clip);
            return world.xyz/(abs(world.w) > 0.00001 ? world.w : 0.00001);
        }
        float3 Watercolor(float3 color, float2 uv, bool detail)
        {
            float3 center = Source(uv), sum = center;
            float weightSum = 1;
            int samples = _ZenithSamples < 10 ? 4 : 8;
            float radius = 2.0*_ZenithPresetArt.z;
            [unroll] for (int i = 0; i < 8; i++)
            {
                if (i >= samples) break;
                float angle = i*6.283185/samples;
                float3 neighbor = Source(uv+float2(cos(angle),sin(angle))*_ZenithTexelSize.xy*radius);
                float weight = exp2(-abs(Luma(neighbor)-Luma(center))*16.0);
                sum += neighbor*weight;
                weightSum += weight;
            }
            float3 wash = sum/weightSum;
            if (_ZenithLinearColor > 0.5) wash = LinearToGammaSpace(max(wash,0));
            wash = lerp(color,wash,0.6);
            wash = lerp(wash,floor(saturate(wash)*10.0+0.5)/10.0,0.45);
            float paper = detail ? Hash(floor(uv*_ZenithTexelSize.zw/_ZenithPresetArt.z))*0.035 : 0;
            return lerp(wash,float3(0.97,0.94,0.86),0.12)+paper;
        }
        float3 Art(float3 color, float2 uv, float edge)
        {
            int style = (int)_ZenithPresetArt.x;
            float shade = saturate(Luma(color));
            float2 pixel = uv*_ZenithTexelSize.zw;
            float2 pattern = pixel/(8.0*_ZenithPresetArt.z);
            bool detail = _ZenithPresetArt.w > 0.5;
            float motion = _Time.y*_ZenithArtMotion;
            float3 result = color;
            if (style == 1)
            {
                float ink = 1.0-shade;
                float hatch = 0;
                if (detail)
                {
                    hatch = Hatch((pattern.x+pattern.y)*0.7071)*smoothstep(0.12,0.7,ink);
                    hatch = max(hatch,Hatch((pattern.x-pattern.y)*0.7071)*smoothstep(0.5,0.95,ink));
                }
                float graphite = saturate(0.3+shade*0.68-hatch*0.45-edge*0.65);
                result = lerp(float3(0.12,0.11,0.10),float3(0.96,0.94,0.87),graphite);
            }
            else if (style == 2)
            {
                float3 ink = 1.0-saturate(color);
                float black = min(ink.r,min(ink.g,ink.b));
                ink = saturate((ink-black)/max(1.0-black,0.001));
                if (detail)
                {
                    ink = float3(InkDot(pattern,ink.r,float2(0.966,0.259)),InkDot(pattern,ink.g,float2(0.259,0.966)),InkDot(pattern,ink.b,float2(1,0)));
                    black = InkDot(pattern,black,float2(0.7071,0.7071));
                }
                result = float3(0.98,0.95,0.88)*(1.0-ink)*(1.0-black*0.92);
            }
            else if (style == 3)
            {
                if (detail) shade = saturate(shade+Bayer(floor(pixel/max(_ZenithPresetRetro.w,1.0)))/3.0);
                result = shade < 0.25 ? float3(0.06,0.15,0.12) : shade < 0.5 ? float3(0.19,0.38,0.25) : shade < 0.75 ? float3(0.55,0.67,0.34) : float3(0.85,0.9,0.64);
            }
            else if (style == 4)
            {
                float3 paper = shade < 0.25 ? float3(0.19,0.22,0.30) : shade < 0.45 ? float3(0.38,0.40,0.46) : shade < 0.65 ? float3(0.66,0.58,0.48) : shade < 0.82 ? float3(0.85,0.76,0.59) : float3(0.98,0.91,0.76);
                result = paper*(1.0-edge*0.35);
            }
            else if (style == 5)
            {
                float phase = shade*0.8+uv.y*0.25;
                float3 prism = 0.5+0.5*cos(6.283185*(phase+float3(0,0.3333,0.6667)));
                result = lerp(color,prism*0.85+0.15,saturate(edge*0.85));
            }
            else if (style == 6)
            {
                float bands = detail ? 0.82+0.18*cos(pattern.y*6.283185) : 1.0;
                result = (float3(0.015,0.12,0.18)+float3(0.12,0.7,0.9)*shade+float3(0.25,0.8,1.0)*edge*0.5)*bands;
            }
            else if (style == 7)
            {
                float seam;
                float2 seed = Cell(pattern/(detail ? 8.0 : 20.0),seam);
                float width = max(fwidth(seam),0.002);
                float crack = 1.0-smoothstep(0.025-width,0.025+width,seam);
                float3 facet = lerp(float3(0.65,0.8,1.05),float3(1.1,0.75,1.0),Hash(seed));
                result = color*facet+crack*float3(0.3,0.85,1.0)*0.6;
            }
            else if (style == 8)
            {
                float3 fluorescent = pow(saturate(color),1.3)*float3(0.8,1.15,1.3);
                result = float3(0.045,0.008,0.11)+fluorescent*0.8+smoothstep(0.65,1.0,shade)*float3(0.4,0.32,0.6);
            }
            else if (style == 9)
            {
                result = lerp(float3(0.06,0.004,0.012),float3(1.0,0.3,0.015),smoothstep(0.08,0.65,shade));
                result = lerp(result,float3(1.0,0.96,0.62),smoothstep(0.55,1.0,shade));
                result += edge*float3(0.3,0.06,0.005);
            }
            else if (style == 10)
            {
                float2 borderUV = abs(uv*2.0-1.0);
                float border = smoothstep(0.55,1.0,max(borderUV.x,borderUV.y));
                float frost = detail ? Hatch((pattern.x+pattern.y)*0.4)*Hatch((pattern.x-pattern.y)*0.4) : 0;
                result = lerp(color,shade*float3(0.62,0.85,1.0)+0.08,0.6);
                result = lerp(result,float3(0.76,0.9,1.0),saturate(border*(0.18+frost*0.55)));
            }
            else if (style == 11)
            {
                float band = 0.5+0.5*sin(shade*18.0+sin(uv.y*8.0+motion)*2.0+motion);
                float metal = lerp(0.08,0.85,smoothstep(0.2,0.8,band));
                result = metal*float3(0.75,0.88,1.0)+pow(saturate(band),12.0)*0.35+edge*0.15;
            }
            else if (style == 12)
            {
                float2 stars = pixel/(detail ? 32.0 : 80.0)/_ZenithPresetArt.z;
                float2 key = floor(stars), local = frac(stars)-0.5;
                float star = (1.0-smoothstep(0.01,0.09,length(local)))*step(0.93,Hash(key));
                float cloud = 0.5+0.5*sin(uv.x*8.0+sin(uv.y*5.0)*2.0);
                float3 space = lerp(float3(0.015,0.02,0.08),float3(0.16,0.045,0.22),cloud)+star*float3(0.65,0.8,1.0);
                result = lerp(color,space,0.85*(1.0-smoothstep(0.1,0.7,shade)));
            }
            else if (style == 13)
            {
                float3 shift = Spectrum(shade*0.65+motion*0.12);
                result = color*lerp(float3(0.65,0.65,0.65),shift*1.2+0.25,0.75)+edge*shift*0.3;
            }
            else if (style == 14)
            {
                float light = smoothstep(0.25,0.95,shade);
                float3 halo = tex2D(_ZenithBloomTexture,uv).rgb;
                if (_ZenithLinearColor > 0.5) halo = LinearToGammaSpace(max(halo,0));
                result = float3(0.005,0.008,0.035)+color*light*0.8+halo*float3(0.65,0.25,0.85)*0.6;
                result += pow(shade,5.0)*float3(1.0,0.85,0.5);
            }
            else if (style == 15)
            {
                float polish = pow(shade,6.0);
                result = float3(0.015,0.02,0.03)+color*0.12+polish*float3(0.45,0.52,0.62)+edge*float3(0.45,0.55,0.7);
            }
            else if (style == 16)
            {
                float3 pastel = lerp(float3(0.68,0.62,0.85),float3(1.0,0.8,0.66),saturate(uv.y*0.7+shade*0.3));
                result = lerp(color,pastel,0.3)+smoothstep(0.55,1.0,shade)*0.12;
            }
            else if (style == 17)
            {
                float3 electric = lerp(float3(0.15,0.8,1.0),float3(0.75,0.15,1.0),shade);
                result = shade*float3(0.055,0.075,0.1)+electric*edge*0.9;
            }
            else if (style == 18)
            {
                result = Spectrum(shade*1.4+motion*0.1)*(0.25+0.75*shade);
            }
            else if (style == 19 && _ZenithUseDepth > 0.5)
            {
                float depth = Depth(uv);
                if (depth > 0.05 && depth < 500.0)
                {
                    float height = WorldPosition(uv).y/(0.4*_ZenithPresetArt.z);
                    float distance = abs(frac(height)-0.5);
                    float width = max(fwidth(height),0.01);
                    float contourLine = 1.0-smoothstep(0.035,0.035+width,distance);
                    result = lerp(color*0.55,float3(0.25,0.95,0.75),contourLine*0.75);
                }
            }
            else if (style == 20)
            {
                float band = floor(shade*6.0+0.5)/6.0;
                result = lerp(float3(0.08,0.13,0.2),float3(0.95,0.84,0.64),band)+edge*0.1;
            }
            else if (style == 21)
            {
                result = Watercolor(color,uv,detail)*(1.0-edge*0.12);
            }
            else if (style == 22)
            {
                float foliage = saturate((color.g-max(color.r,color.b))*5.0);
                result = lerp(color*float3(0.9,0.8,1.1),float3(1.0,0.55,0.73)*(0.45+shade*0.55),foliage);
                result += smoothstep(0.75,1.0,shade)*float3(0.08,0.05,0.05);
            }
            else if (style == 23)
            {
                float inverted = 1.0-shade;
                result = lerp(inverted*float3(0.72,0.85,1.0),color,0.22)*(1.0-edge*0.2);
            }
            else if (style == 24)
            {
                if (detail)
                {
                    float seam;
                    float2 seed = Cell(pattern/2.5,seam);
                    float2 tileUV = seed*2.5*8.0*_ZenithPresetArt.z*_ZenithTexelSize.xy;
                    float3 tile = Source(tileUV);
                    if (_ZenithLinearColor > 0.5) tile = LinearToGammaSpace(max(tile,0));
                    float width = max(fwidth(seam),0.005);
                    float glass = smoothstep(0.025,0.025+width,seam);
                    result = lerp(float3(0.035,0.035,0.05),tile,glass);
                }
                else result = lerp(color,floor(saturate(color)*8.0+0.5)/8.0,0.4);
            }
            else if (style == 25)
            {
                result = pow(max(color,0),1.35)*float3(0.65,0.6,1.05);
                result += smoothstep(0.5,1.0,shade)*float3(0.2,0.07,0.15);
            }
            else if (style == 26)
            {
                result = lerp(float3(0.23,0.35,0.55),float3(0.98,0.94,0.84),smoothstep(0.05,0.85,shade));
                result -= edge*float3(0.15,0.12,0.04);
                result += pow(shade,10.0)*0.15;
            }
            else if (style == 27)
            {
                float signal = shade;
                if (_ZenithUseDepth > 0.5) signal = saturate(1.0-log2(1.0+max(Depth(uv),0.0))/7.0);
                float bands = floor(signal*8.0+0.5)/8.0;
                float scan = detail ? 0.9+0.1*cos(pattern.y*6.283185) : 1.0;
                result = (float3(0.005,0.025,0.09)+float3(0.02,0.3,0.65)*bands+edge*float3(0.2,0.65,1.0))*scan;
            }
            else if (style == 28)
            {
                result = color*0.12+pow(shade,7.0)*float3(1.0,0.72,0.35)+edge*smoothstep(0.15,0.65,shade)*float3(0.65,0.25,0.05);
            }
            return lerp(color,result,_ZenithPresetArt.y);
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
            if (_ZenithPresetFX.x > 0.0 || _ZenithPresetFX.z > 0.0 || _ZenithPresetSpecial.y > 0.0 || _ZenithPresetArt.x == 1.0 || _ZenithPresetArt.x >= 4.0) edge = Edge(uv);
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
            if (_ZenithPresetArt.x > 0.0) c = Art(c,uv,edge);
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
