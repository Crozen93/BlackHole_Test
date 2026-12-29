// Black hole on a quad around the hole: bends the sky behind it (sampled from _CameraOpaqueTexture;
// obstacles and the ship are drawn later and stay undistorted),
// adds a swirling accretion glow, a thin photon ring and an event horizon. _Velocity (set from code)
// makes the glow trail behind the hole when it moves.
// Requires "Opaque Texture" enabled in the URP asset.
Shader "Radial/BlackHoleLens"
{
    Properties
    {
        _Horizon ("Horizon Radius (0..1 of quad)", Range(0.05, 0.8)) = 0.3
        _Lens ("Lens Strength", Range(0, 3)) = 1.6
        _Twist ("Twist (radians)", Range(-6, 6)) = 3.0
        _GlowA ("Rim Glow", Color) = (1.0, 0.78, 0.4, 1)
        _GlowB ("Streaks", Color) = (0.6, 0.75, 1.0, 1)
        _GlowIntensity ("Streak Intensity", Range(0, 6)) = 0.6
        _GlowWidth ("Streak Reach", Range(0.02, 0.8)) = 0.35
        _Spin ("Swirl Speed", Float) = 2.5
        _TailStrength ("Motion Tail", Range(0, 3)) = 1.2
        _Stretch ("Horizon Stretch at Speed", Range(0, 1)) = 0.35
        _Inflow ("Rings Moving Inwards", Float) = 5
        _Wobble ("Horizon Wobble", Range(0, 0.15)) = 0.04
        _Velocity ("Velocity (set by code)", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Horizon, _Lens, _Twist, _GlowIntensity, _GlowWidth, _Spin, _TailStrength, _Stretch, _Wobble, _Inflow;
                half4 _GlowA, _GlowB;
                float4 _Velocity;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 local : TEXCOORD0;      // -1..1 across the quad
                float4 screen : TEXCOORD1;     // this pixel
                float4 centerScreen : TEXCOORD2; // hole centre
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.local = v.uv * 2.0 - 1.0;
                o.screen = ComputeScreenPos(o.positionCS);
                o.centerScreen = ComputeScreenPos(TransformObjectToHClip(float3(0, 0, 0)));
                return o;
            }

            float hash12(float2 p)
            {
                float3 p3 = frac(p.xyx * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            // Value noise that repeats every `period` cells along X: X is the angle, so there is no seam at +-180 degrees.
            float angularNoise(float2 p, float period)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float x0 = i.x - period * floor(i.x / period);
                float x1 = (i.x + 1.0) - period * floor((i.x + 1.0) / period);
                float a = hash12(float2(x0, i.y)), b = hash12(float2(x1, i.y));
                float c = hash12(float2(x0, i.y + 1.0)), d = hash12(float2(x1, i.y + 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float2 rotate(float2 v, float a) { float s, c; sincos(a, s, c); return float2(c * v.x - s * v.y, s * v.x + c * v.y); }

            half4 frag(Varyings i) : SV_Target
            {
                float r = length(i.local);
                clip(1.0 - r);

                // Moving hole: the horizon (and everything shaped by it) stretches into an ellipse along the motion,
                // squashed across it to keep its area, plus a slow organic wobble.
                float speed = length(_Velocity.xy);
                float2 velDir = speed > 1e-3 ? _Velocity.xy / speed : float2(1, 0);
                float stretch = 1.0 + _Stretch * saturate(speed * 0.06);
                float2 q = float2(dot(i.local, velDir), dot(i.local, float2(-velDir.y, velDir.x)));
                q = float2(q.x / stretch, q.y * sqrt(stretch));
                float ang = atan2(q.y, q.x);
                float wobble = 1.0 + _Wobble * (sin(3.0 * ang + _Time.y * 2.3) * 0.6 + sin(5.0 * ang - _Time.y * 3.1) * 0.4);
                float rs = length(q) / wobble; // "shape space" radius used for horizon, ring and lens
                float2 dir = i.local / max(r, 1e-4);

                // Gravitational lens: a pixel at radius r shows the scene from a smaller radius (Einstein ring at the horizon).
                float h = _Horizon;
                float edgeFade = smoothstep(1.0, 0.55, r);
                float k = saturate(_Lens * h * h / max(rs * rs, 1e-4)) * edgeFade;
                float2 uv = i.screen.xy / i.screen.w;
                float2 center = i.centerScreen.xy / i.centerScreen.w;
                float2 offset = (uv - center) * (1.0 - k);
                offset = rotate(offset * float2(_ScreenParams.x / _ScreenParams.y, 1.0), _Twist * k) / float2(_ScreenParams.x / _ScreenParams.y, 1.0);
                half3 col = SampleSceneColor(center + offset);

                // Glow is drawn in lensed coordinates, so it bends and twists together with the space around it.
                float2 lq = rotate(i.local * (1.0 - k * 0.6), _Twist * k);
                float lr = max(length(lq), 1e-3);
                float2 ldir = lq / lr;
                float turn = atan2(ldir.y, ldir.x) / TWO_PI + 0.5; // 0..1 around the hole
                float tail = saturate(dot(dir, -velDir)) * saturate(speed * 0.08) * _TailStrength;
                float outside = max(rs - h, 0.0);

                // Thin spiral streaks (log-spiral arms) inside a soft envelope; faint, bluish-white.
                float spiral = turn * 6.0 + log(lr) * 1.6 - _Time.y * _Spin * 0.15;
                float streak = angularNoise(float2(spiral, lr * 26.0 + _Time.y * _Inflow), 6.0);
                streak = streak * streak * streak * 2.5;
                float arms = angularNoise(float2(turn * 2.0 + log(lr) * 0.9 - _Time.y * 0.12, 0.5), 2.0);
                float envelope = exp(-outside / _GlowWidth) * edgeFade;
                col += _GlowB.rgb * streak * (0.35 + arms) * envelope * _GlowIntensity * (1.0 + tail);

                // Warm rim right outside the horizon and a bright thin photon ring.
                col += _GlowA.rgb * exp(-outside / 0.05) * 0.9;
                col += _GlowA.rgb * exp(-pow((rs - h * 1.03) / 0.012, 2.0)) * 2.0;
                col *= smoothstep(h * 0.97, h * 1.02, rs);

                float alpha = smoothstep(1.0, 0.8, r);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
