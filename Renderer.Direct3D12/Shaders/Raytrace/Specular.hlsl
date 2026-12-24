#pragma once

// Every material is purely diffuse, so nothing is reflected and there are no specular rays.
static const float3 noSpecularAlbedo = float3(0, 0, 0);

// The largest 16-bit float, which is what DLSS expects for a pixel with nothing to hit.
static const float noSpecularHitDistance = 65504.0f;
