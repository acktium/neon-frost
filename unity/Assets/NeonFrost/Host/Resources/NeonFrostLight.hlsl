// Licht an einer Bildstelle: Umgebungslicht und alle Lampen zusammen, weich begrenzt wie softL der Vorlage. Zwischen zwei Lampen
// steigt die Summe weit über 1; ohne die Grenze stünde heller Boden dort als weiße Fläche.
// Vorher nötig: LightingUtility.hlsl und ShapeLightVariables.hlsl. Die erste verträgt kein zweites Einbinden.
#ifndef NEON_FROST_LIGHT
#define NEON_FROST_LIGHT

half3 NeonFrostLight(float2 lightingUV)
{
#if USE_SHAPE_LIGHT_TYPE_0
    half3 light = SAMPLE_SHAPE_LIGHT_TEXTURE(0, lightingUV).rgb * _ShapeLightBlendFactors0.x * _HDREmulationScale;
#else
    half3 light = 1.0;
#endif
    half3 above = max(light - 1.0, 0.0);
    return min(light, 1.0) + 0.7 * (1.0 - exp(-above / 0.7));
}

#endif
