// Procedural space background: periodic fbm nebula + two star layers, seamlessly tiling and endlessly scrolling down.
// Drawn as a full-screen quad (vertex positions are generated in clip space, so the quad's transform/size do not matter).
// Rendered in the opaque pass so the black hole lens can bend it through _CameraOpaqueTexture.
Shader "Radial/SpaceBackground"
{
    Properties
    {
        _Deep ("Deep Space", Color) = (0.015, 0.01, 0.05, 1)
        _NebulaA ("Nebula A", Color) = (0.45, 0.12, 0.6, 1)
        _NebulaB ("Nebula B", Color) = (0.08, 0.2, 0.6, 1)
        _NebulaIntensity ("Nebula Intensity", Range(0, 2)) = 0.9
        _NebulaCells ("Nebula Cells per Tile (integer)", Float) = 3
        _StarCells ("Star Cells per Tile (integer)", Float) = 40
        _StarSize ("Star Size", Range(0.01, 0.4)) = 0.12
        _TileSize ("Tile Size (screen heights)", Float) = 1.5
        _ScrollSpeed ("Scroll Speed (tiles/sec, down)", Float) = 0.02
        _CameraParallax ("Camera Parallax (tiles/world unit)", Float) = 0.01
        _Seed ("Nebula Seed", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Background" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            ZWrite Off
            ZTest Always
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Deep, _NebulaA, _NebulaB;
                float _NebulaIntensity, _NebulaCells, _StarCells, _StarSize, _TileSize, _ScrollSpeed, _CameraParallax, _Seed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 tile : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                // Full screen regardless of the quad's size or distance.
                float2 ndc = v.uv * 2.0 - 1.0;
                o.positionCS = float4(ndc.x, ndc.y * _ProjectionParams.x, UNITY_RAW_FAR_CLIP_VALUE, 1.0);

                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 screen = (v.uv - 0.5) * float2(aspect, 1.0);
                float scroll = _Time.y * _ScrollSpeed + _WorldSpaceCameraPos.y * _CameraParallax;
                o.tile = screen / _TileSize + float2(0.0, scroll);
                return o;
            }

            // Hash on small inputs only (cells are wrapped), so it is stable on every GPU.
            float hash12(float2 p)
            {
                float3 p3 = frac(p.xyx * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float2 wrap(float2 cell, float period) { return cell - period * floor(cell / period); }

            // Value noise that repeats every `period` cells.
            float periodicNoise(float2 p, float period)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float2 i0 = wrap(i, period), i1 = wrap(i + 1.0, period);
                float a = hash12(i0);
                float b = hash12(float2(i1.x, i0.y));
                float c = hash12(float2(i0.x, i1.y));
                float d = hash12(i1);
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // Every octave doubles both frequency and period, so the sum tiles with period 1 in tile space.
            float fbm(float2 t, float cells, float seed)
            {
                float v = 0.0, amp = 0.5, period = cells;
                [unroll] for (int k = 0; k < 4; k++)
                {
                    v += amp * periodicNoise(t * period + seed * 7.0, period);
                    period *= 2.0;
                    amp *= 0.5;
                }
                return v / 0.9375;
            }

            float stars(float2 t, float cells, float size, float seed)
            {
                float2 p = t * cells;
                float2 cell = wrap(floor(p), cells);
                float2 f = frac(p);
                float h = hash12(cell + seed);
                float2 pos = 0.2 + 0.6 * float2(hash12(cell + seed + 17.0), hash12(cell + seed + 41.0));
                float d = length(f - pos);
                float present = step(0.7, h);
                float twinkle = 0.65 + 0.35 * sin(_Time.y * (1.5 + 3.0 * h) + h * 40.0);
                return present * twinkle * smoothstep(size * (0.5 + h), 0.0, d);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 t = i.tile;
                float n1 = fbm(t, _NebulaCells, _Seed);
                float n2 = fbm(t, _NebulaCells, _Seed + 5.0);
                float cloudA = smoothstep(0.4, 0.8, n1);
                float cloudB = smoothstep(0.45, 0.85, n2);

                half3 col = _Deep.rgb;
                col += _NebulaA.rgb * cloudA * _NebulaIntensity;
                col += _NebulaB.rgb * cloudB * (1.0 - cloudA * 0.5) * _NebulaIntensity;

                float s = stars(t, _StarCells, _StarSize, 0.0)
                        + stars(t, _StarCells * 2.0, _StarSize * 0.8, 3.0) * 0.6;
                col += s * lerp(half3(0.8, 0.85, 1.0), half3(1.0, 0.9, 0.75), n2);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
