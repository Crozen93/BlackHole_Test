// Obstacles, balls and the ship: glowing crystals with neon edges. The glow itself comes from Bloom.
// Vertex colour alpha: 1 - lit by the main light, 0 - glows.
// Drawn after the black hole lens (Transparent+10), so the lens bends only the sky behind it.
Shader "Black Hole Game/Neon"
{
    Properties
    {
        [KeywordEnum(None, Crystal, Spike, Belt)] _Pattern ("Front Pattern", Float) = 0
        _PatternSize ("Triangle Size or Crystal Size", Vector) = (0.9, 0.9, 0, 0)
        [HDR] _NeonColor ("Veins and Rim", Color) = (1.9, 0.35, 1.1, 1)
        _Glow ("Edge Brightness", Range(0, 6)) = 2
        _Flicker ("Edge Flicker", Range(0, 1)) = 0.35

        _ShadowColor ("Shadow Color", Color) = (0.35, 0.25, 0.45, 1)
        _Gloss ("Glint", Range(0, 1)) = 0.28
        _Rim ("Neon Rim", Range(0, 1)) = 0

        [Header(Cut)]
        [HDR] _CutColor ("Cut Color", Color) = (1.7, 0.75, 0.17, 1)
        _CellSize ("Piece Size", Float) = 0.25
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Transparent+15" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local_fragment _PATTERN_NONE _PATTERN_CRYSTAL _PATTERN_SPIKE _PATTERN_BELT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _PatternSize;
                half4 _NeonColor, _ShadowColor, _CutColor;
                half _Glow, _Flicker, _Gloss, _Rim;
                float _CellSize;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalOS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float2 place : TEXCOORD2; // position on the whole obstacle
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            // Set by Fragment. Zero means that this is the whole obstacle.
            float2 GetPiecePlace()
            {
                uint value = unity_RendererUserValue;
                return value == 0 ? 0 : float2(value & 0xFFF, (value >> 12) & 0xFFF) / 256.0 - 8.0;
            }

            half HasFlag(uint bit)
            {
                return (unity_RendererUserValue >> bit) & 1;
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalOS = v.normalOS;
                o.place = v.positionOS.xy + GetPiecePlace();
                o.color = v.color;
                return o;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(0.1031, 0.1030));
                p += dot(p, p.yx + 33.33);
                return frac((p.x + p.y) * p.x * 7.13);
            }

            // Mostly steady light with short dips, like a bad neon tube.
            half Blink(float seed, float speed)
            {
                float time = _Time.y * speed + seed * 37.0;
                float dip = step(0.88, Hash(float2(floor(time), seed * 91.0)));
                return 1.0 - dip * step(0.5, frac(time * 3.0));
            }

            // Chaotic crystals with thin glowing veins between them.
            void Crystal(float2 p, inout float3 normal, inout half3 color, inout half3 light)
            {
                float2 q = p / _PatternSize.xy + 50.0;
                float nearest = 9.0;
                float second = 9.0;
                float2 id = 0;
                float2 seed = 0;
                float2 nextSeed = 0;
                for (int y = -1; y <= 1; y++)
                {
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 cell = floor(q) + float2(x, y);
                        float2 other = cell + float2(Hash(cell), Hash(cell + 9.0));
                        float d = distance(other, q);
                        if (d < nearest)
                        {
                            second = nearest;
                            nextSeed = seed;
                            nearest = d;
                            seed = other;
                            id = cell;
                        }
                        else if (d < second)
                        {
                            second = d;
                            nextSeed = other;
                        }
                    }
                }
                float3 tilt = normalize(float3(Hash(id + 1.0) - 0.5, Hash(id + 2.0) - 0.5, -0.75));
                normal = normalize(normal + tilt * 1.2);
                light += color * 0.25 * Hash(id + 3.0) * (0.8 + 0.2 * sin(_Time.y * 1.5 + Hash(id) * 6.0));
                float toBorder = (second * second - nearest * nearest) * 0.5 / distance(seed, nextSeed);
                light += _NeonColor.rgb * 0.45 * (1.0 - smoothstep(0.005, 0.03, toBorder));
                color *= 0.75 + 0.6 * Hash(id + 5.0);
            }

            // Cut gem: three slopes and a flat top. The triangle points to the right.
            void Spike(float2 p, inout float3 normal, inout half3 light)
            {
                float2 size = _PatternSize.xy;
                float2 slope = normalize(float2(size.y * 0.5, size.x));
                float left = p.x + size.x * 0.5;
                float top = dot(float2(size.x * 0.5, 0) - p, slope);
                float bottom = dot(float2(size.x * 0.5, 0) - p, float2(slope.x, -slope.y));
                float nearest = min(left, min(top, bottom));
                float middle = left + top + bottom - nearest - max(left, max(top, bottom));

                float2 side = nearest == left ? float2(-1, 0) : (nearest == top ? slope : float2(slope.x, -slope.y));
                float isTop = smoothstep(0.205, 0.215, nearest);
                normal = lerp(float3(side * 0.95, -1), float3(0, 0, -1), isTop);

                float ridge = (1.0 - smoothstep(0.0, 0.025, middle - nearest)) * (1.0 - isTop);
                ridge = max(ridge, 1.0 - smoothstep(0.0, 0.016, abs(nearest - 0.21)));
                light += _NeonColor.rgb * (0.35 * ridge + 0.25 * isTop * (0.8 + 0.2 * sin(_Time.y * 4.0)));
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 normal = normalize(i.normalOS);
                half3 color = i.color.rgb;
                half3 light = 0;

                if (normal.z < -0.95)
                {
                    #if defined(_PATTERN_CRYSTAL)
                        Crystal(i.place, normal, color, light);
                    #elif defined(_PATTERN_SPIKE)
                        Spike(i.place, normal, light);
                    #endif
                }
                #if defined(_PATTERN_BELT)
                    light += _NeonColor.rgb * (1.0 - smoothstep(0.06, 0.08, abs(i.place.y))) * i.color.a;
                #endif

                normal = normalize(TransformObjectToWorldNormal(normal, false));
                float3 viewDir = normalize(GetWorldSpaceViewDir(i.positionWS));
                Light sun = GetMainLight();

                half lit = smoothstep(0.2h, 0.95h, dot(normal, sun.direction) * 0.5h + 0.5h);
                half3 shaded = color * lerp(_ShadowColor.rgb, 1.25h, lit) + light;
                shaded += pow(saturate(dot(normal, normalize(sun.direction + viewDir))), 40.0h) * _Gloss * (color * 4.0h + 0.1h);
                half rim = 1.0h - saturate(dot(normal, viewDir));
                shaded += _NeonColor.rgb * rim * rim * _Rim;

                float2 segment = floor(i.place / 2.0) + 50.0;
                half tube = lerp(1.0h, Blink(Hash(segment), 1.5), _Flicker);
                half3 result = lerp(color * _Glow * tube, shaded, i.color.a);

                #if !defined(_PATTERN_BELT)
                // Bright line along the sides where the next piece is already gone.
                float2 inCell = frac(i.place / _CellSize) * _CellSize;
                float2 toEnd = _CellSize - inCell;
                float4 sides = 1.0 - smoothstep(0.035, 0.05, float4(inCell.x, toEnd.x, inCell.y, toEnd.y));
                half cut = max(max(sides.x * HasFlag(24), sides.y * HasFlag(25)), max(sides.z * HasFlag(26), sides.w * HasFlag(27)));
                result = lerp(result, _CutColor.rgb, cut * step(i.normalOS.z, -0.5));
                #endif

                // A torn off piece is hot all over.
                half3 hot = _CutColor.rgb * (0.25h + 0.65h * lit);
                result = lerp(result, hot, HasFlag(28));
                return half4(result, 1);
            }
            ENDHLSL
        }
    }
}
