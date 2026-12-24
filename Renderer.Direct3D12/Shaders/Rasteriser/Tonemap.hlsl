struct TonemapRootParameters
{
    uint LinearHDRTextureIndex;
    
    float Exposure;
};

ConstantBuffer<TonemapRootParameters> Parameters : register(b0);

struct VSOut
{
    float4 Position : SV_Position;
};

float2 pos(uint vertexId, uint instanceId)
{
    if (vertexId == 0)
        return float4(-1, -1, 0.5, 1);
    if (vertexId == 1)
        return float4(1, 1, 0.5, 1);
    if (instanceId == 0)
        return float4(1, -1, 0.5, 1);
    return float4(-1, 1, 0.5, 1);
}

[shader("vertex")]
VSOut FullscreenQuad(uint vertexId : SV_VertexID, uint instanceId : SV_InstanceID)
{
    VSOut result;
    result.Position = float4(pos(vertexId, instanceId), 0.5, 1);
    return result;
}

[shader("pixel")]
float4 RasterPixel(float4 position: SV_Position) : SV_Target
{
    RWTexture2D<float4> input = ResourceDescriptorHeap[Parameters.LinearHDRTextureIndex];
    
    float3 exposed = input[position.xy - float2(0.5, 0.5)].rgb * Parameters.Exposure;
    return float4(exposed / (1 + exposed), 1);
}
