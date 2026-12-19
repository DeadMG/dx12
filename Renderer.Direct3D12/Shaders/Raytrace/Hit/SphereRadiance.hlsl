#include "SphereHitGroup.hlsl"
#include "../Structured.hlsl"
#include "../Ray.hlsl"
#include "../GBuffer.hlsl"

ConstantBuffer<SphereHitGroupParameters> Sphere : register(b0);
 
[shader("closesthit")]
void SphereRadiance(inout RadiancePayload payload, SphereAttributes attrib)
{
    if (GetDepth(payload) == 1)
    {
        RWTexture2D<float4> albedoTexture = ResourceDescriptorHeap[Sphere.AlbedoTextureIndex];
        albedoTexture[DispatchRaysIndex().xy] = float4(Sphere.Colour, 1);
        
        RWTexture2D<uint2> DepthNormalTexture = ResourceDescriptorHeap[Sphere.DepthNormalDataTextureIndex];
        DepthNormalData depthNormal;
        depthNormal.Normal = zeroDirection();
        depthNormal.Depth = 0;
        DepthNormalTexture[DispatchRaysIndex().xy] = packDepthNormal(depthNormal);
        
        RWTexture2D<float4> outputTexture = ResourceDescriptorHeap[Sphere.OutputTextureIndex];
        outputTexture[DispatchRaysIndex().xy] = float4(Sphere.Colour, 1);
    }
    else
    {
        Return(payload, float4(Sphere.EmissionStrength * Sphere.EmissionColour, 1));
    }
}
