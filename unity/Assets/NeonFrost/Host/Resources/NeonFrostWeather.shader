// Rechnet Schnee, Regen, Nebel und Sturm einer Ansicht auf einer einzigen Fläche aus, Formeln und Maße wie in der Vorlage
// (docs/vorlage/bereich_grafik.md). Jede Flocke hat einen festen Platz in der Welt; das Licht vor Ort tönt sie.
Shader "NeonFrost/Weather"
{
    Properties
    {
        // Nur Vorgaben: WeatherView setzt sie je Bild. Weltpixel, y nach unten.
        [HideInInspector] _MainTex ("Bild", 2D) = "white" {}
        _Seen ("Mitte und Größe des Ausschnitts", Vector) = (0,0,1,1)
        _Fall ("Schnee, Regen, Sturm, Fallphase", Vector) = (0,0,0,0)
        _Drift ("Driftphase, Neigung, Maßstab, Nebel", Vector) = (0,0,1,0)
        _Ambient ("Umgebungslicht", Color) = (0,0,0,1)
        _Brothers ("Orte der Brüder", Vector) = (0,0,0,0)

        // Aus tuning/scene.json, Abschnitt sky.
        _Fog ("Nebel: dünnste, Zuschlag, dichteste, Rest nah", Vector) = (0,0,0,1)
        _Veils ("Sturmschleier, Verwehung, Regendunst, freie Sicht", Vector) = (0,0,0,1)
        _Wet ("Aufschlag, Glanz, Nebelzug", Vector) = (0,0,0,0)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }

        // Die Farbe kommt mit ihrer Deckung malgenommen: Nebel und Schleier verdecken, Regen und Glanz (Deckung 0) hellen nur auf.
        Blend One OneMinusSrcAlpha, Zero One
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode"="Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightVariables.hlsl"
            #include "NeonFrostLight.hlsl"

            #define TILE_HEIGHT 1152.0
            #define TWO_PI_PX 6.283

            CBUFFER_START(UnityPerMaterial)
                float4 _Seen;
                float4 _Fall;
                float4 _Drift;
                float4 _Ambient;
                float4 _Brothers;
                float4 _Fog;
                float4 _Veils;
                float4 _Wet;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 fromCenter : TEXCOORD0;
                float2 lightingUV : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS);
                o.fromCenter = float2(input.uv.x - 0.5, 0.5 - input.uv.y) * _Seen.zw;
                o.lightingUV = (float2(o.positionCS.x, o.positionCS.y * _ProjectionParams.x) + o.positionCS.w) * 0.5 / o.positionCS.w;
                return o;
            }

            float2 Hash2(float2 p)
            {
                float3 p3 = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.xx + p3.yz) * p3.zy);
            }

            float Hash1(float2 p)
            {
                float3 p3 = frac(p.xyx * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            // Rest einer Teilung, auch links und oberhalb des Nullpunkts positiv.
            float Wrap(float value, float size)
            {
                return value - size * floor(value / size);
            }

            // Punkt in der Welt: Niederschlag hängt fest am Ort und gleitet nicht mit, wenn die Brüder laufen.
            float2 LayerPoint(float2 fromCenter)
            {
                return (_Seen.xy + fromCenter) * _Drift.z;
            }

            float SnowLayer(float2 p, float2 cell, float speed, float size, float seed, float density, float swayPx)
            {
                float time = _Fall.w;
                float fall = time * speed;
                float drift = _Drift.x * speed * 1.4;
                float2 q = p - float2(drift, fall);
                float2 home0 = float2(floor(q.x / cell.x), floor(Wrap(q.y, TILE_HEIGHT) / cell.y));
                float slot = home0.y;
                float sum = 0.0;

                // Eine Flocke ragt nie aus ihrer Reihe und höchstens ein Stück in die nähere Nachbarspalte: Ihr Platz hält 15 %
                // Abstand vom Spaltenrand und 20 % vom Reihenrand. Mehr Zellen zu fragen kostet nur Zeit.
                float nearer = frac(q.x / cell.x) < 0.5 ? -1.0 : 1.0;
                for (int i = 0; i < 2; i++)
                {
                    float column = home0.x + i * nearer;
                    float2 id = float2(column, slot) + seed * 17.13;
                    float2 h = Hash2(id);
                    float2 h2 = Hash2(id.yx + seed * 5.71 + 9.2);
                    float2 home = float2(column + 0.15 + 0.70 * h.x, slot + 0.20 + 0.60 * h.y) * cell;
                    float sway = sin(time * (0.6 + 0.7 * h2.y) + h.x * TWO_PI_PX) * swayPx
                        + sin(time * 0.37 + h.y * TWO_PI_PX) * swayPx * 0.5;
                    float dx = p.x - (home.x + drift + sway);
                    float dy = Wrap(p.y - home.y - fall + TILE_HEIGHT * 0.5, TILE_HEIGHT) - TILE_HEIGHT * 0.5;
                    float radius = size * (0.60 + 0.80 * h2.y) * (1.0 + 0.12 * sin(time * (1.0 + h.x) + h.y * TWO_PI_PX));
                    float inside = 1.0 - smoothstep(radius * 0.25, radius, length(float2(dx, dy)));
                    sum += step(h2.x, density) * inside * (0.50 + 0.50 * h.y);
                }

                return sum;
            }

            float RainLayer(float2 p, float2 cell, float speed, float width, float seed, float density)
            {
                float x = (p.x - p.y * _Drift.y) / cell.x;
                float column = floor(x);
                float y = (p.y - _Fall.w * speed) / cell.y + Hash1(float2(column, seed * 13.7)) * 17.0;
                float2 h = Hash2(float2(column, floor(y)) + seed * 31.1);
                float dx = abs(frac(x) - (0.2 + 0.6 * h.y)) * cell.x;
                float streak = 0.13 + 0.18 * h.y;
                return step(h.x, density) * (1.0 - smoothstep(0.0, width, dx)) * smoothstep(1.0 - streak, 1.0, frac(y));
            }

            float SnowAt(float2 at)
            {
                float dense = _Fall.x * (1.0 + 0.7 * _Fall.z);
                float sum = SnowLayer(LayerPoint(at), float2(36, 48), 40, 1.35, 1, min(0.95, 0.50 * dense), 3) * 0.50;
                sum += SnowLayer(LayerPoint(at), float2(56, 72), 65, 2.1, 2, min(0.95, 0.42 * dense), 5) * 0.65;
                sum += SnowLayer(LayerPoint(at), float2(104, 128), 100, 3.0, 3, min(0.95, 0.30 * dense), 9) * 0.32;
                return saturate(sum) * 0.85;
            }

            float RainAt(float2 at)
            {
                float dense = _Fall.y * (1.0 + 0.5 * _Fall.z);
                float sum = RainLayer(LayerPoint(at), float2(13, 170), 950, 0.9, 1, min(0.95, 0.44 * dense)) * 0.22;
                sum += RainLayer(LayerPoint(at), float2(21, 250), 1400, 1.2, 2, min(0.95, 0.40 * dense)) * 0.20;
                sum += RainLayer(LayerPoint(at), float2(38, 370), 1900, 1.8, 3, min(0.95, 0.36 * dense)) * 0.16;
                return sum;
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash1(cell), Hash1(cell + float2(1, 0)), f.x),
                    lerp(Hash1(cell + float2(0, 1)), Hash1(cell + float2(1, 1)), f.x), f.y);
            }

            float Cloudy(float2 p)
            {
                return Noise(p) * 0.533 + Noise(p * 2.03 + 17.1) * 0.267 + Noise(p * 4.01 + 5.7) * 0.2;
            }

            // Nahe an den Brüdern bleibt die Sicht frei: 0 bei ihnen, 1 ab dem eingestellten Abstand.
            float FarFromBrothers(float2 at)
            {
                float2 pos = _Seen.xy + at;
                return smoothstep(_Veils.w * 0.25, _Veils.w, min(distance(pos, _Brothers.xy), distance(pos, _Brothers.zw)));
            }

            // Schnelle, flache Nebelbänder; wo sie dicht sind, nehmen sie einen Teil der Sicht.
            float MistAt(float2 at)
            {
                float2 p = LayerPoint(at);
                float mist = Noise(float2(p.x / 420.0 - _Drift.x, p.y / 85.0 + _Drift.x * 0.13))
                    * Noise(float2(p.x / 1100.0 - _Drift.x * 0.45, p.y / 260.0 + 4.0));
                return smoothstep(0.10, 0.60, mist) * _Fall.z;
            }

            // Schmale Schneefahnen, die der Sturm dicht über den Boden treibt.
            float DriftAt(float2 at)
            {
                float2 p = LayerPoint(at);
                p.y += sin(p.x / 210.0) * 14.0;
                float thin = Noise(float2(p.x / 190.0 - _Drift.x * 3.1, p.y / 9.0))
                    * Noise(float2(p.x / 520.0 - _Drift.x * 1.7, p.y / 46.0 + 9.0));
                return smoothstep(0.30, 0.72, thin) * _Fall.z * _Fall.x;
            }

            // Ringe, wo Tropfen aufschlagen: je Rasterfeld einer, der wächst und vergeht.
            float SplashAt(float2 at)
            {
                float2 p = (_Seen.xy + at) * _Drift.z / 26.0;
                float2 id = floor(p);
                float2 h = Hash2(id + 3.7);
                float time = _Fall.w * (1.3 + h.x) + h.y * 7.0;
                float age = frac(time);
                float falls = step(1.0 - _Fall.y * 0.75, Hash2(id + floor(time) * 1.7 + 0.3).x);
                float2 middle = 0.5 + 0.4 * (Hash2(id.yx + floor(time) * 2.3) - 0.5);
                float away = length((frac(p) - middle) * 26.0 * float2(1.0, 1.6));
                return falls * smoothstep(1.4, 0.0, abs(away - age * 7.5)) * (1.0 - age);
            }

            // Legt eine Farbe mit Deckung über das, was schon da ist.
            float4 Over(float4 below, float3 color, float cover)
            {
                return float4(lerp(below.rgb, color, cover), 1.0 - (1.0 - below.a) * (1.0 - cover));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 light = NeonFrostLight(input.lightingUV);
                float3 lamps = max(light - _Ambient.rgb, 0.0);
                float bright = clamp(dot(light, float3(0.299, 0.587, 0.114)), 0.0, 1.3);
                float open = FarFromBrothers(input.fromCenter);
                float4 sum = 0.0;
                if (_Fall.y > 0.001)
                {
                    sum.rgb += lamps * _Wet.y * _Fall.y;
                    sum.rgb += SplashAt(input.fromCenter) * float3(0.7, 0.8, 1.0) * (0.20 + 0.5 * bright) * _Wet.x * _Fall.y;
                }

                if (_Drift.w > 0.001)
                {
                    float2 p = (_Seen.xy + input.fromCenter - float2(_Drift.x * _Wet.z, 0.0)) * _Drift.z / 300.0;
                    float fog = min(_Drift.w * (_Fog.x + _Fog.y * Cloudy(p + 11.0)), _Fog.z) * lerp(_Fog.w, 1.0, open);
                    sum = Over(sum, _Ambient.rgb * 1.15 + 0.06 + lamps * 0.35, fog);
                }

                if (_Fall.z > 0.001)
                {
                    float3 mist = lerp(_Ambient.rgb * 1.3 + 0.08, float3(0.75, 0.82, 0.95), 0.30 + 0.45 * _Fall.x)
                        * (0.35 + 0.6 * min(bright, 1.2));
                    sum = Over(sum, mist, MistAt(input.fromCenter) * _Veils.x * lerp(_Fog.w, 1.0, open));
                    sum = Over(sum, float3(0.80, 0.87, 0.98) * (0.45 + 0.5 * bright), DriftAt(input.fromCenter) * _Veils.y);
                }

                if (_Fall.y > 0.001)
                {
                    sum.rgb += RainAt(input.fromCenter) * float3(0.62, 0.72, 0.88) * (0.42 + 0.50 * bright);
                    sum = Over(sum, _Ambient.rgb * 1.1 + 0.05, smoothstep(0.5, 1.0, _Fall.y) * _Veils.z);
                }

                if (_Fall.x > 0.001)
                {
                    // Weniger Deckung als Farbe: Vor weißem Schnee verschwindet eine Flocke, statt als grauer Punkt aufzufallen.
                    float snow = SnowAt(input.fromCenter);
                    float3 flake = float3(0.81, 0.86, 0.96) * (0.44 + 0.50 * bright) + light * 0.10;
                    sum = float4(sum.rgb * (1.0 - snow * 0.5) + flake * snow * 0.85, 1.0 - (1.0 - sum.a) * (1.0 - snow * 0.5));
                }

                return half4(sum);
            }
            ENDHLSL
        }
    }
}
