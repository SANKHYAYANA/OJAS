#ifndef OJAS_COLOR_RESTORE_INCLUDED
#define OJAS_COLOR_RESTORE_INCLUDED

// Global grayscale-to-color data (GDD 5.8), set by ColorRestoreController. Shared by every world shader.
// Inside a restore circle the world shows its true colors; outside it is grayscale.
#define OJAS_MAX_RESTORE_CIRCLES 16

float4 _OjasRestoreCircles[OJAS_MAX_RESTORE_CIRCLES]; // xy = world center, z = current radius
float  _OjasRestoreCount;                              // circles in use
float  _OjasRestoreEdge;                               // soft edge width, world units
float  _OjasRestoreAll;                                // 0..1, forces full color (after the Great Diya)

half3 OjasApplyColorRestore(half3 color, float2 positionWS)
{
    half gray = dot(color, half3(0.299h, 0.587h, 0.114h));
    float amount = _OjasRestoreAll;
    int count = (int)_OjasRestoreCount;
    float invEdge = 1.0 / max(_OjasRestoreEdge, 0.001);

    [loop]
    for (int i = 0; i < OJAS_MAX_RESTORE_CIRCLES; i++)
    {
        if (i >= count) break;
        float4 c = _OjasRestoreCircles[i];
        float d = distance(positionWS, c.xy);
        // Smoothstep over a wide band: no visible line between colour and grey.
        amount = max(amount, smoothstep(0.0, 1.0, saturate((c.z - d) * invEdge)));
    }
    return lerp(gray.xxx, color, (half)amount);
}

#endif
