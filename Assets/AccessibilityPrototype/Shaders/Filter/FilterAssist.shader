// CVD correction implementation based on:
// Melillo et al. (2017), "Wearable Improved Vision System
// for Color Vision Deficiency Correction"
// DOI: 10.1109/JTEHM.2017.2679746
//
// Unity-specific adaptations:
// - URP fullscreen post-processing.
// - Project configured with Linear Color Space.
// - RGB values are processed in the normalized [0,1] range.
// - _Intensity blends between the original image and the
//   full corrected output (0 = original, 1 = full correction).

Shader "Filter/FilterAssist"
{
    Properties
    {
        _Intensity ("Intensity", Range(0,1)) = 1

        [Enum(Off,0,Protanopia,1,Deuteranopia,2,Tritanopia,3)]
        _Mode ("Mode", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend One Zero

        Pass
        {
            Name "FilterAssistPass"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _Intensity;
            float _Mode;

            float3 RGBToLMS(float3 c)
            {
                return float3(
                    17.8824 * c.r + 43.5161 * c.g + 4.11935 * c.b,
                    3.45565 * c.r + 27.1554 * c.g + 3.86714 * c.b,
                    0.0299566 * c.r + 0.184309 * c.g + 1.46709 * c.b
                );
            }

            float3 LMSToRGB(float3 c)
            {
                return float3(
                    0.0809444479 * c.r + -0.130504409 * c.g + 0.116721066 * c.b,
                    -0.0102485335 * c.r + 0.0540193266 * c.g + -0.113614708 * c.b,
                    -0.000365296938 * c.r + -0.00412161469 * c.g + 0.693511405 * c.b
                );
            }

            float3 SimulateCVD(float3 colorLinear, int mode)
            {
                float3 lms = RGBToLMS(colorLinear);

                float L = lms.r;
                float M = lms.g;
                float S = lms.b;

                float3 simulatedLMS;

                if (mode == 1) // Protanopia
                {
                    simulatedLMS = float3(
                        2.02344 * M - 2.52581 * S,
                        M,
                        S
                    );
                }
                else if (mode == 2) // Deuteranopia
                {
                    simulatedLMS = float3(
                        1.42319 * L - 0.88995 * M + 1.77557 * S,
                        0.67558 * L - 0.42203 * M + 2.82788 * S,
                        0.00267 * L - 0.00504 * M + 0.99914 * S
                    );
                }
                else if (mode == 3) // Tritanopia
                {
                    simulatedLMS = float3(
                        0.95451 * L - 0.04719 * M + 2.74872 * S,
                        -0.00447 * L + 0.96543 * M + 0.88835 * S,
                        -0.01251 * L + 0.07312 * M - 0.01161 * S
                    );
                }
                else
                {
                    return colorLinear;
                }

                return LMSToRGB(simulatedLMS);
            }

            float3 ComputeShift(float3 error, int mode)
            {
                float eR = error.r;
                float eG = error.g;
                float eB = error.b;

                if (mode == 1) // Protanopia
                {
                    return float3(
                        0.0,
                        0.5 * eR + eG,
                        0.5 * eR + eB
                    );
                }
                else if (mode == 2) // Deuteranopia
                {
                    return float3(
                        eR + 0.5 * eG,
                        0.0,
                        0.5 * eG + eB
                    );
                }
                else if (mode == 3) // Tritanopia
                {
                    return float3(
                        eR + 0.7 * eB,
                        eG + 0.7 * eB,
                        0.0
                    );
                }

                return float3(0.0, 0.0, 0.0);
            }
            
            float3 Daltonize(float3 colorLinear, int mode)
            {
                float3 simulated = SimulateCVD(colorLinear, mode);

                // Melillo et al. (2017): simulated color minus original color.
                float3 error = simulated - colorLinear;

                // Mode-specific shift defined for each dichromacy.
                float3 shift = ComputeShift(error, mode);

                // Full corrected output according to Melillo et al. (2017).
                float3 corrected = saturate(simulated + shift);

                // Prototype adaptation: blend between original and full correction.
                float intensity = saturate(_Intensity);

                return lerp(colorLinear, corrected, intensity);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float4 color =
                    SAMPLE_TEXTURE2D_X(
                        _BlitTexture,
                        sampler_LinearClamp,
                        input.texcoord
                    );

                int mode = (int)round(_Mode);

                if (mode < 1 || mode > 3)
                    return color;

                float3 outputColor = Daltonize(color.rgb, mode);

                return float4(outputColor, color.a);
            }

            ENDHLSL
        }
    }
}
