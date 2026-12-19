// Adapted from https://github.com/ysm6666/Sky-Rendering/tree/eda313c7ef3fb187aeaa02cebb53d4738095743f/Assets/SkySystem/Shaders
// AtmosphereTest.shader and skybox.shader. Copyright (c) 2026 ysm6666.
// MIT license in SkyRendering.LICENSE.txt. Parameters use local course units.
#ifndef SAPPORO_SKY_RENDERING
#define SAPPORO_SKY_RENDERING
static const float2 CourseDensityHeights=float2(8100,840);

float2 CourseDensityAtHeight(float h)
{
    h = max(h, 0.0);
    return exp(-(h.xx / CourseDensityHeights));
}

float2 SegmentDensityIntegral(float h0, float h1, float L)
{
    float fAbove;
    if (h0 >= 0 && h1 >= 0) fAbove = 1.0;
    else if (h0 < 0 && h1 < 0) fAbove = 0.0;
    else fAbove = max(h0, h1) / (max(h0, h1) - min(h0, h1));

    float hAbove0 = max(h0, 0.0);
    float hAbove1 = max(h1, 0.0);
    float LAbove = L * fAbove;

    float2 k = (hAbove1 - hAbove0).xx / CourseDensityHeights;
    float2 f;
    f.x = abs(k.x) < 1e-4 ? 1.0 - 0.5 * k.x : (1.0 - exp(-k.x)) / k.x;
    f.y = abs(k.y) < 1e-4 ? 1.0 - 0.5 * k.y : (1.0 - exp(-k.y)) / k.y;
    return LAbove * CourseDensityAtHeight(hAbove0) * f + (L - LAbove);
}

float2 CoursePhase(float VdotL, float anisotropy)
{
    float phaseR = (3.0 / (16.0 * UNITY_PI)) * (1 + (VdotL * VdotL));
    float g2 = anisotropy * anisotropy;
    float phaseM = (1.0 / (4.0 * UNITY_PI)) * ((3.0 * (1.0 - g2)) / (2.0 * (2.0 + g2))) * ((1 + VdotL * VdotL) / (pow((1 + g2 - 2 * anisotropy * VdotL), 3.0 / 2.0)));
    return float2(phaseR, phaseM);
}

float2 CourseMoonUV(float3 dir,float3 moonDir,float radius)
{
    float3 up = abs(moonDir.y) < 0.999 ? float3(0,1,0) : float3(1,0,0);
    float3 right = normalize(cross(up, moonDir));
    up = normalize(cross(moonDir, right));

    float2 moonUV = float2(dot(dir, right), dot(dir, up)) / radius;
    return moonUV;
}
#endif
