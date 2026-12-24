#pragma once

float2 clipToPixel(float4 clip)
{
    // Anything that was behind the camera ends up far off screen, rather than mirrored back onto it.
    float2 ndc = clip.xy / max(clip.w, 0.00001f);
    return ((ndc * float2(0.5f, -0.5f)) + 0.5f) * DispatchRaysDimensions().xy;
}

// How far to go, in pixels, from where something is now to where it was last frame.
float2 motionVector(float4 clip, float4 previousClip)
{
    // Keep it finite in a 16-bit float.
    return clamp(clipToPixel(previousClip) - clipToPixel(clip), -65504.0f, 65504.0f);
}
