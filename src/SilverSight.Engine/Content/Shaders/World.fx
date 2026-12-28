// The world shader: the late-90s console look.
// - Texture x vertex colour (vertex colour is the baked light).
// - Three-point texture filter: blends three texels, not four, for that hardware's smeary look.
// - Up to four moving or flashing lights per mesh, per pixel, on top of the baked light.
// - Mipmaps chosen per pixel, so distant floors don't shimmer; texels with no alpha are holes.
// - Smooth fog by distance from the eye.
// - Night vision goggles: the dark lifted, green, with grain; anything bright burns out (R44).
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

// Slides the texture across the mesh, in repeats: water that runs. Zero for everything that stays put.
float2 TexScroll = float2(0, 0);

// Lights that move or flash, worked out per pixel and added to the baked light (D-53). Up to four for each
// mesh drawn, all in view space. Position.w is the range in metres. Direction.w is the cosine of half the
// cone; -4 makes a point light that shines every way. A black colour switches a light off.
#define MAX_LIGHTS 4
float4 LightPositions[MAX_LIGHTS];
float4 LightDirections[MAX_LIGHTS];
float4 LightColours[MAX_LIGHTS];
// How much of the way from a cone's edge to its middle the beam takes to reach full strength.
float LightEdge = 0.35;

// For a body part: the direction most of the room's light comes from (view space), and how much that
// matters. 0 leaves the mesh evenly lit, which is right for baked rooms.
float3 FacingLight = float3(0, 1, 0);
float FacingAmount = 0;

float2 TextureSize;
// How many sizes the texture comes in (1 = just the full one), and a nudge to the choice between them:
// below 0 keeps distant surfaces sharper, above 0 softer.
float MipLevels = 1;
float MipBias = -0.5;
float ThreePointFilter;
float DitherEnabled;

// Goggles: 0 off, 1 over the eyes; and a number that changes every redraw, for their grain.
float NightVision = 0;
float NightGrain = 0;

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
    output.TexCoord = input.TexCoord + TexScroll;
    output.ViewPosition = viewPosition.xyz;
    return output;
}

// Which smaller copy of the texture (mipmap) suits this pixel: 0 up close, higher as texels shrink on screen.
// Worked out by hand, because the filter below samples at texel centres and the hardware's own choice would
// be thrown off by that.
float MipLevel(float2 uv)
{
    float2 dx = ddx(uv * TextureSize);
    float2 dy = ddy(uv * TextureSize);
    float texelsPerPixel = max(dot(dx, dx), dot(dy, dy));
    return clamp(floor(0.5 * log2(max(texelsPerPixel, 1e-8)) + MipBias), 0.0, MipLevels - 1.0);
}

// The three nearest texels form a triangle; blend across it by the position inside the texel.
float4 SampleThreePoint(float2 uv, float lod)
{
    float2 size = max(floor(TextureSize / exp2(lod)), 1.0);
    float2 texel = 1.0 / size;
    float2 position = uv * size - 0.5;
    float2 f = frac(position);
    float2 origin = (floor(position) + 0.5) * texel;

    float4 a = tex2Dlod(TextureSampler, float4(origin, 0, lod));
    float4 b = tex2Dlod(TextureSampler, float4(origin + float2(texel.x, 0), 0, lod));
    float4 c = tex2Dlod(TextureSampler, float4(origin + float2(0, texel.y), 0, lod));
    if (f.x + f.y <= 1.0)
    {
        return a + f.x * (b - a) + f.y * (c - a);
    }

    float4 d = tex2Dlod(TextureSampler, float4(origin + texel, 0, lod));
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

// A different number from 0 to 1 for every pixel and redraw.
float Noise(float2 pixel)
{
    return frac(sin(dot(pixel + NightGrain * 61.7, float2(12.9898, 78.233))) * 43758.5453);
}

// What the goggles show: how bright a thing is and nothing of its colour, whatever little light there is
// made more of, a light of their own that falls off from the eye, and white where it is too much.
float3 ThroughGoggles(float3 surface, float3 light, float3 normal, float3 viewPosition, float2 pixel)
{
    float distance = length(viewPosition);
    float facing = saturate(dot(normal, -viewPosition / max(distance, 0.001)));
    float own = 0.5 * (0.45 + 0.55 * facing) * saturate(1.15 - distance / 46.0);
    // A body stands out from the furniture: warm things show. Not the gun in hand, which is nearer than this.
    own += 0.9 * FacingAmount * saturate((distance - 1.2) * 2.0) * saturate(1.3 - distance / 60.0);
    float grey = dot(surface * (light * 1.7 + own), float3(0.35, 0.5, 0.15));
    grey *= 0.86 + 0.28 * Noise(floor(pixel));
    grey += 0.012;
    return float3(0.16, 1.0, 0.30) * grey * 1.35 + saturate(grey - 0.55) * float3(1.0, 0.5, 1.0);
}

float4 MainPS(VertexOut input) : SV_TARGET
{
    float lod = MipLevel(input.TexCoord);
    float4 texColour = ThreePointFilter > 0.5
        ? SampleThreePoint(input.TexCoord, lod)
        : tex2Dlod(TextureSampler, float4(input.TexCoord, 0, lod));

    // Holes: rails, ladders and gratings are cut out, never blended.
    clip(texColour.a - 0.5);

    // The surface's own facing, from how its position changes across the screen: flat per triangle, which
    // suits blocky geometry and means meshes carry no normals. Turned to face the eye, which is at the origin.
    float3 normal = normalize(cross(ddx(input.ViewPosition), ddy(input.ViewPosition)));
    if (dot(normal, input.ViewPosition) > 0.0)
    {
        normal = -normal;
    }

    float3 light = input.Colour.rgb * Tint;
    light *= lerp(1.0, 0.45 + 0.55 * saturate(dot(normal, FacingLight)), FacingAmount);

    for (int i = 0; i < MAX_LIGHTS; i++)
    {
        float3 toLight = LightPositions[i].xyz - input.ViewPosition;
        float range = max(LightPositions[i].w, 0.001);
        float distanceToLight = max(length(toLight), 0.001);
        float3 towards = toLight / distanceToLight;
        float fade = saturate(1.0 - distanceToLight / range);
        float coneEdge = LightDirections[i].w;
        float cone = smoothstep(coneEdge, lerp(coneEdge, 1.0, LightEdge), dot(-towards, LightDirections[i].xyz));
        light += LightColours[i].rgb * (saturate(dot(normal, towards)) * fade * fade * cone);
    }

    float3 colour = texColour.rgb * light;

    // Fog per pixel, not per vertex: a big floor's corners are all far away, and per-vertex fog would
    // wash the whole face out even where it passes right under the camera.
    float distance = length(input.ViewPosition);
    float fog = saturate((distance - FogStart) / max(FogEnd - FogStart, 0.001)) * FogEnabled;
    colour = lerp(colour, FogColour, fog);

    if (NightVision > 0.0)
    {
        colour = lerp(colour, ThroughGoggles(texColour.rgb, light, normal, input.ViewPosition, input.Position.xy), NightVision);
    }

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
