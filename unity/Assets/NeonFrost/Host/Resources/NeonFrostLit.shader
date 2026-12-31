// Zeichnet jedes Bild der Welt: beleuchtet, unbeleuchtet, leuchtend oder als weiße Silhouette; das Material wählt. Ein Shader und
// eine Mischung für alle: Sonst müsste Unity bei jeder Figur mehrmals umschalten, und das kostet mehr als das Zeichnen selbst.
// Beleuchtete helle Flächen brennen nicht aus: Schnee zwischen zwei Lampen behält seine Zeichnung. Die Kurve ist die der Vorlage
// (docs/vorlage/bereich_grafik.md, Lichtformel).
Shader "NeonFrost/Lit"
{
    Properties
    {
        _MainTex ("Bild", 2D) = "white" {}
        [HideInInspector] _Color ("Farbe", Color) = (1,1,1,1)
        _Lit ("Beleuchtet", Range(0,1)) = 1
        _White ("Weiße Silhouette", Range(0,1)) = 0
        _Cover ("Verdeckt den Untergrund", Range(0,1)) = 1
        _Boost ("Helligkeit", Float) = 1
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }

        // Die Farbe kommt schon mit der Deckung malgenommen. Mit Deckung 0 (_Cover) wird daraus reines Aufhellen.
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode"="Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            #pragma multi_compile_instancing

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"
            #include "NeonFrostLight.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Lit;
                half _White;
                half _Cover;
                half _Boost;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonLitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half3 Shine(half3 color, float2 lightingUV)
            {
                color *= NeonFrostLight(lightingUV);
                half brightest = max(color.r, max(color.g, color.b));
                half above = max(brightest - 0.66, 0.0);
                return color * (above > 0.0 ? (0.66 + above / (1.0 + 2.4 * above)) / brightest : 1.0);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Ohne Maske und Normalen: Die Bilder haben keine, und jede Abfrage kostete an jedem Bildpunkt.
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                c.rgb = lerp(c.rgb, 1.0, _White);
                c *= input.color;
                c.rgb = lerp(c.rgb, Shine(c.rgb, input.lightingUV), _Lit);
                return half4(c.rgb * c.a * _Boost, c.a * _Cover);
            }
            ENDHLSL
        }
    }
}
