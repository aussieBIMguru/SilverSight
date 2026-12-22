// Proof shader for R1 P1: shows that a custom effect compiles through the content builder and draws.
// Vertex colours, tinted by a parameter so that setting effect parameters is proven too.

float4x4 WorldViewProjection;
float4 Tint;

struct VertexIn
{
    float4 Position : POSITION0;
    float4 Colour : COLOR0;
};

struct VertexOut
{
    float4 Position : SV_POSITION;
    float4 Colour : COLOR0;
};

VertexOut MainVS(VertexIn input)
{
    VertexOut output;
    output.Position = mul(input.Position, WorldViewProjection);
    output.Colour = input.Colour * Tint;
    return output;
}

float4 MainPS(VertexOut input) : SV_TARGET
{
    return input.Colour;
}

technique Proof
{
    pass P0
    {
        VertexShader = compile vs_4_0 MainVS();
        PixelShader = compile ps_4_0 MainPS();
    }
}
