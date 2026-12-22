// The world shader: the late-90s console look.
// - Texture x vertex colour (vertex colour is the baked light).
// - Three-point texture filter: blends three texels, not four, for that hardware's smeary look.
// - Smooth fog by distance from the eye.
// - 15-bit colour with a 4x4 ordered dither, done per low-res pixel.
// Switches are floats (0 or 1) so one technique covers every combination.

float4x4 World;
float4x4 View;
float4x4 Projection;

float3 FogColour;
float FogStart;
float FogEnd;
float FogEnabled;

// Multiplies the whole mesh: the light on something that moves (a door, a body part). White for baked meshes.
float3 Tint = float3(1, 1, 1);

float2 TextureSize;
float ThreePointFilter;
float DitherEnabled;

Texture2D SurfaceTexture;
sampler2D TextureSampler = sampler_state
{
    Texture = <SurfaceTexture>;
    MinFilter = Point;
    MagFilter = Point;
    MipFilter = None;
    AddressU = Wrap;
    AddressV = Wrap;
};

struct VertexIn
{
    float4 Position : POSITION0;
    float4 Colour : COLOR0;
    float2 TexCoord : TEXCOORD0;
};

struct VertexOut
{
    float4 Position : SV_POSITION;
    float4 Colour : COLOR0;
    float2 TexCoord : TEXCOORD0;
    float3 ViewPosition : TEXCOORD1;
};

VertexOut MainVS(VertexIn input)
{
    VertexOut output;
    float4 viewPosition = mul(mul(input.Position, World), View);
    output.Position = mul(viewPosition, Projection);
    output.Colour = input.Colour;
    output.TexCoord = input.TexCoord;
    output.ViewPosition = viewPosition.xyz;
    return output;
}

// The three nearest texels form a triangle; blend across it by the position inside the texel.
float4 SampleThreePoint(float2 uv)
{
    float2 texel = 1.0 / TextureSize;
    float2 position = uv * TextureSize - 0.5;
    float2 f = frac(position);
    float2 origin = (floor(position) + 0.5) * texel;

    float4 a = tex2D(TextureSampler, origin);
    float4 b = tex2D(TextureSampler, origin + float2(texel.x, 0));
    float4 c = tex2D(TextureSampler, origin + float2(0, texel.y));
    if (f.x + f.y <= 1.0)
    {
        return a + f.x * (b - a) + f.y * (c - a);
    }

    float4 d = tex2D(TextureSampler, origin + texel);
    return d + (1.0 - f.x) * (c - d) + (1.0 - f.y) * (b - d);
}

static const float Bayer[16] =
{
     0,  8,  2, 10,
    12,  4, 14,  6,
     3, 11,  1,  9,
    15,  7, 13,  5
};

// Rounds to 5 bits per channel, nudged by the dither pattern so gradients break into a fine grid, not bands.
float3 Quantise15Bit(float3 colour, float2 pixel)
{
    uint2 cell = uint2(pixel) % 4;
    float threshold = (Bayer[cell.y * 4 + cell.x] + 0.5) / 16.0;
    return floor(colour * 31.0 + threshold) / 31.0;
}

float4 MainPS(VertexOut input) : SV_TARGET
{
    float4 texColour = ThreePointFilter > 0.5
        ? SampleThreePoint(input.TexCoord)
        : tex2D(TextureSampler, input.TexCoord);

    float3 colour = texColour.rgb * input.Colour.rgb * Tint;

    // Fog per pixel, not per vertex: a big floor's corners are all far away, and per-vertex fog would
    // wash the whole face out even where it passes right under the camera.
    float distance = length(input.ViewPosition);
    float fog = saturate((distance - FogStart) / max(FogEnd - FogStart, 0.001)) * FogEnabled;
    colour = lerp(colour, FogColour, fog);

    if (DitherEnabled > 0.5)
    {
        colour = Quantise15Bit(saturate(colour), input.Position.xy);
    }

    return float4(colour, 1.0);
}

technique World
{
    pass P0
    {
        VertexShader = compile vs_4_0 MainVS();
        PixelShader = compile ps_4_0 MainPS();
    }
}
