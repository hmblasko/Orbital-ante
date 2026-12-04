// Heat shimmer: the view bent a few pixels by the air the engines heat over the ground, at a lift-off, a landing
// or a hover where there is air. Drawn for the cameras that fill the screen, as the first see-through thing, from
// URP's copies of the scene's colour and depth (the cameras ask for them only while it shows). The mesh is a round
// column about the hot spot drawn from inside (its far faces), so every pixel whose line of sight passes through the
// hot air is reached, wherever the camera is. The sums are Launch/HeatShimmer.cs's, step for step: change the two
// together (rule tests HeatShimmerTests).
Shader "OrbitalAnte/Shimmer"
{
    Properties
    {
        _ShimSpot ("Hot spot (xyz) and strength (w), set by code", Vector) = (0, 0, 0, 0)
        _ShimUp ("Up at the spot (xyz) and the bells' height (w), set by code", Vector) = (0, 1, 0, 0)
        _ShimShape ("1/spread^2, 1/layer, 1/core^2, core heat, set by code", Vector) = (0.004, 0.25, 0.3, 2.5)
        _ShimBound ("Bound radius, bound height, cabin reach^2, 1/hot path, set by code", Vector) = (42, 28, 8.41, 0.25)
        _ShimCabin ("Cabin middle from the spot (xyz), most angle (w), set by code", Vector) = (0, 6.6, 0, 0.008)
        _ShimFlow ("1/eddy, 1/fine eddy, rise, fine rise, set by code", Vector) = (0.83, 2.2, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-499" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            // Every pixel it keeps is the scene's own colour taken from a little way off: nothing to blend.
            Blend Off
            ZWrite Off
            ZTest Always
            Cull Front

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ShimSpot;
                float4 _ShimUp;
                float4 _ShimShape;
                float4 _ShimBound;
                float4 _ShimCabin;
                float4 _ShimFlow;
            CBUFFER_END

            #include "Assets/OrbitalAnte/Resources/Shaders/OA_Look.hlsl"

            // The same numbers as HeatShimmer.cs.
            #define OA_SHIM_STEPS 6
            #define OA_SHIM_CORE_STEPS 4
            #define OA_SHIM_CORE_REACH 2.0
            #define OA_SHIM_CORE_FAR 9.0
            #define OA_SHIM_NEAR 12.0
            #define OA_SHIM_SECOND 17.3
            #define OA_SHIM_FINE_AT 41.7
            #define OA_SHIM_FINE_X 0.3
            #define OA_SHIM_FINE_Y 0.7
            #define OA_SHIM_LEAK_SHARE 0.85
            #define OA_SHIM_LEAK_METRES 0.3
            #define OA_SHIM_FAINTEST 0.002

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                return output;
            }

            // The game's noise on a turned grid (the turn of the Celestial effects' OA_FxTurned), so ripples rising
            // along an axis never cross the grid's cells everywhere at once.
            float OA_ShimTurned(float3 p)
            {
                return OA_Noise(float3(dot(p, float3(0.0, 0.80, 0.60)), dot(p, float3(-0.80, 0.36, -0.48)), dot(p, float3(-0.60, -0.48, 0.64))));
            }

            // The layer of hot air over the ground, thickest under the engines, thinning across the ground and with height.
            float OA_ShimLayer(float3 p, float3 up)
            {
                float h = dot(p, up);
                float r2 = max(dot(p, p) - h * h, 0.0);
                return exp(-(r2 * _ShimShape.x + h * _ShimShape.y));
            }

            // The column of exhaust between the engine bells and the ground: narrow and hotter than the layer.
            float OA_ShimCore(float3 p, float3 up)
            {
                float h = dot(p, up);
                float r2 = max(dot(p, p) - h * h, 0.0);
                return _ShimShape.w * exp(-r2 * _ShimShape.z) * saturate(_ShimUp.w - h);
            }

            // How much the hot air this far along a line counts toward where its ripples are read: never what the pixel
            // shows, so rows of ground running quickly away read their ripples in the same air and swim together.
            float OA_ShimNear(float t)
            {
                float k = t * (1.0 / OA_SHIM_NEAR);
                float d = 1.0 + k * k;
                return 1.0 / (d * d);
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Too faint to bend anything anywhere (the warm-up's frames before the first lift-off): no work at all.
                if (_ShimSpot.w < OA_SHIM_FAINTEST) discard;
                float3 eye = _WorldSpaceCameraPos.xyz;
                float3 dir = normalize(input.positionWS - eye);
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float depth = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float3 forward = -UNITY_MATRIX_V[2].xyz;
                float seen = depth / max(dot(dir, forward), 1e-3);

                // The stretch of the line of sight inside the bound (a round column about the spot, from the ground
                // up), beyond the near plane and short of whatever the pixel shows. From inside the cabin, nothing
                // nearer than its wall: the hot air is all outside. That is asked first, because from the seat most of
                // the view is the cabin, and those pixels go no further.
                float3 up = _ShimUp.xyz;
                float3 rel = eye - _ShimSpot.xyz;
                float t0 = _ProjectionParams.y;
                float t1 = seen;
                float3 fromCabin = rel - _ShimCabin.xyz;
                float cb = dot(fromCabin, dir);
                float cc = dot(fromCabin, fromCabin) - _ShimBound.z;
                if (cc < 0.0)
                {
                    t0 = max(t0, -cb + sqrt(cb * cb - cc));
                    if (t1 <= t0) discard;
                }
                float h0 = dot(rel, up);
                float hd = dot(dir, up);
                float3 relFlat = rel - up * h0;
                float3 dirFlat = dir - up * hd;
                float a = dot(dirFlat, dirFlat);
                float b = dot(relFlat, dirFlat);
                float c = dot(relFlat, relFlat) - _ShimBound.x * _ShimBound.x;
                if (a > 1e-6)
                {
                    float disc = b * b - a * c;
                    if (disc <= 0.0) discard;
                    float root = sqrt(disc);
                    t0 = max(t0, (-b - root) / a);
                    t1 = min(t1, (-b + root) / a);
                }
                else if (c > 0.0) discard;
                if (abs(hd) > 1e-6)
                {
                    float ta = -h0 / hd;
                    float tb = (_ShimBound.y - h0) / hd;
                    t0 = max(t0, min(ta, tb));
                    t1 = min(t1, max(ta, tb));
                }
                else if (h0 < 0.0 || h0 > _ShimBound.y) discard;
                if (t1 <= t0) discard;

                // The hot air along it, each step weighed by the lever: air near the eye throws the line further. The
                // layer over the ground is broad, so six steps along the whole stretch add it up.
                float stride = (t1 - t0) / OA_SHIM_STEPS;
                float hot = 0.0;
                float moment = 0.0;
                float weight = 0.0;
                [unroll] for (int i = 0; i < OA_SHIM_STEPS; i++)
                {
                    float t = t0 + (i + 0.5) * stride;
                    float lever = 1.0 - t / seen;
                    float w = OA_ShimLayer(rel + dir * t, up) * lever * lever * stride;
                    float near = OA_ShimNear(t);
                    hot += w;
                    moment += w * near * t;
                    weight += w * near;
                }
                // The column of exhaust is under two metres across: steps metres apart would hit it on one pixel and miss
                // it on the next, so it is stepped across only where the line passes it, within two of its widths either
                // side of where it comes nearest its middle, below the bells.
                float c0 = t0;
                float c1 = t1;
                float nearest2 = dot(relFlat, relFlat);
                if (a > 1e-4)
                {
                    float mid = -b / a;
                    float reach = OA_SHIM_CORE_REACH * rsqrt(_ShimShape.z * a);
                    c0 = max(c0, mid - reach);
                    c1 = min(c1, mid + reach);
                    nearest2 = max(0.0, nearest2 - b * b / a);
                }
                if (abs(hd) > 1e-6)
                {
                    float tb = (_ShimUp.w - h0) / hd;
                    if (hd > 0.0) c1 = min(c1, tb);
                    else c0 = max(c0, tb);
                }
                else if (h0 >= _ShimUp.w) c1 = c0;
                [branch] if (nearest2 * _ShimShape.z <= OA_SHIM_CORE_FAR && c1 > c0)
                {
                    float across = (c1 - c0) / OA_SHIM_CORE_STEPS;
                    [unroll] for (int j = 0; j < OA_SHIM_CORE_STEPS; j++)
                    {
                        float t = c0 + (j + 0.5) * across;
                        float lever = 1.0 - t / seen;
                        float w = OA_ShimCore(rel + dir * t, up) * lever * lever * across;
                        float near = OA_ShimNear(t);
                        hot += w;
                        moment += w * near * t;
                        weight += w * near;
                    }
                }
                float strength = _ShimSpot.w * (1.0 - exp(-sqrt(max(hot, 0.0) * _ShimBound.w)));
                if (strength < OA_SHIM_FAINTEST) discard;

                // Which way: rising ripples read where the hot air on this line mostly is, near the eye.
                float3 q = rel + dir * (moment / max(weight, 1e-9));
                float3 m = (q - up * _ShimFlow.z) * _ShimFlow.x;
                float3 f = (q - up * _ShimFlow.w) * _ShimFlow.y;
                float fine = OA_ShimTurned(f + OA_SHIM_FINE_AT) * 2.0 - 1.0;
                float2 v = float2(OA_ShimTurned(m) * 2.0 - 1.0 + fine * OA_SHIM_FINE_X,
                                  OA_ShimTurned(m + OA_SHIM_SECOND) * 2.0 - 1.0 + fine * OA_SHIM_FINE_Y);
                v /= max(1.0, length(v));

                // Radians to the picture: the projection's own scale, either way up.
                float2 shift = v * (strength * _ShimCabin.w) * abs(float2(UNITY_MATRIX_P[0][0], UNITY_MATRIX_P[1][1])) * 0.5;
                float2 there = uv + shift;
                // Never take a colour from something nearer than this pixel's surface: a near edge would smear over what is behind it.
                float depthThere = LinearEyeDepth(SampleSceneDepth(there), _ZBufferParams);
                if (depthThere < depth * OA_SHIM_LEAK_SHARE - OA_SHIM_LEAK_METRES) there = uv;
                return half4(SampleSceneColor(there), 1.0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
