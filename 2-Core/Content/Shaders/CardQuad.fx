//////////////////////////////////////////////////////////////////////
// CardQuad.fx: draws one card face (or its shadow) on a quad.      //
//                                                                  //
// Shared by every game on the card framework (CardEngine.Fx).  //
// Written to compile on OpenGL (Desktop, Android, iOS) and DirectX, //
// with the OPENGL profile switch below.                             //
//                                                                  //
// The quad's positions arrive already in clip space with the        //
// perspective in w (see CardMotion.Project), so the vertex shader   //
// only passes them through. The face texture is premultiplied.      //
//////////////////////////////////////////////////////////////////////

#if OPENGL
    #define SV_POSITION POSITION
    #define VS_SHADERMODEL vs_3_0
    #define PS_SHADERMODEL ps_3_0
#else
    #define VS_SHADERMODEL vs_4_0_level_9_1
    #define PS_SHADERMODEL ps_4_0_level_9_1
#endif

texture2D FaceTexture;
sampler2D FaceSampler = sampler_state
{
    Texture = <FaceTexture>;
    MinFilter = linear;
    MagFilter = linear;
    MipFilter = linear;
    AddressU = clamp;
    AddressV = clamp;
};

texture2D NoiseTexture;
sampler2D NoiseSampler = sampler_state
{
    Texture = <NoiseTexture>;
    MinFilter = linear;
    MagFilter = linear;
    MipFilter = linear;
    AddressU = wrap;
    AddressV = wrap;
};

// Multiplies the face (premultiplied rgba). White is unchanged; dim cards use grey; a shadow uses black with alpha.
float4 Tint = float4(1, 1, 1, 1);

// Lighting from the lean: the side that tips up brightens, the other dims. Light is -1..1 per axis.
float2 Light = float2(0, 0);
float LightAmount = 0;

// Foil: a diagonal sheen band whose position follows the lean. Off when FoilStrength is 0.
float4 FoilColor = float4(1, 0.95, 0.8, 1);
float FoilStrength = 0;
float2 FoilDir = float2(0.7, 0.7);
float FoilOffset = 0;

// Burn: eats the card from its edges inward. Off when Burn is 0; 1 or more burns it all away.
float Burn = 0;
float4 BurnColor = float4(1, 0.45, 0.1, 1);
float BurnWidth = 0.12;

struct VertexShaderInput
{
    float4 Position : POSITION0;
    float4 Color : COLOR0;
    float2 UV : TEXCOORD0;
};

struct VertexShaderOutput
{
    float4 Position : SV_POSITION;
    float4 Color : COLOR0;
    float2 UV : TEXCOORD0;
};

VertexShaderOutput MainVS(VertexShaderInput input)
{
    VertexShaderOutput output;
    output.Position = input.Position;
    output.Color = input.Color;
    output.UV = input.UV;
    return output;
}

float4 MainPS(VertexShaderOutput input) : COLOR0
{
    float4 c = tex2D(FaceSampler, input.UV);

    // Lean lighting.
    float shade = 1.0 + LightAmount * dot(input.UV - 0.5, Light);
    c.rgb *= shade;

    // Foil sheen: a soft band across the card that slides as the card leans.
    if (FoilStrength > 0.001)
    {
        float along = dot(input.UV - 0.5, FoilDir) + FoilOffset;
        float band = saturate(1.0 - abs(along) * 3.2);
        band = band * band;
        c.rgb += FoilStrength * band * FoilColor.rgb * c.a;
    }

    // Burn from the outer edges inward, ragged by noise, with a glowing front.
    if (Burn > 0.001)
    {
        float2 edgeDistance = min(input.UV, 1.0 - input.UV);
        float e = min(edgeDistance.x, edgeDistance.y) * 2.0;      // 0 at the border, 1 at the centre
        float n = tex2D(NoiseSampler, input.UV * 1.6).r;
        float t = e + (n - 0.5) * 0.35;
        float front = Burn * 1.15 - 0.15;                         // where the fire has reached, in the same units as t
        float alive = step(front, t);                             // 1 where the card has not burnt yet
        float glow = saturate(1.0 - (t - front) / BurnWidth);     // 1 at the front, fading inward
        c.rgb = lerp(c.rgb, BurnColor.rgb * c.a, glow * glow * 0.9);
        c *= alive;
    }

    return c * Tint * input.Color;
}

technique CardTechnique
{
    pass P0
    {
        VertexShader = compile VS_SHADERMODEL MainVS();
        PixelShader = compile PS_SHADERMODEL MainPS();
    }
}
