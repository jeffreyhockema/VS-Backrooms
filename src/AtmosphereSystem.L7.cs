using Vintagestory.API.Client;

namespace Backrooms;

/// <summary>
/// Level 7's light on the client (layout version 9 on). The light of the high sea comes "from nowhere", but the game knows
/// only one light out of doors, the sun's: under a ceiling that lets light through, it shaded everything by where the sun
/// stood, and laid a golden glint on the water at dawn and dusk, whenever the sun could be seen past the end of the
/// ceiling at the view distance (a player's report: "sometimes the sun shines through Level 7's ceiling"). Here the
/// light falls straight down, the same at every hour, with no shadow and no glint. The sun's own disc is hidden by the
/// sky sphere (<see cref="L10Sky"/>); the daylit clouds that showed below the ceiling are off (<see cref="HighSea"/>).
/// </summary>
public partial class AtmosphereSystem
{
    /// <summary>Whether the player is on (or in) Level 7's high sea, from the last tick.</summary>
    private bool onHighSea;
    private SunlessRenderer sunlessShadow, sunlessSky;

    private void L7LightStart()
    {
        // (The game sets the shadows' strength at the start of a frame, "Before" 0, and the light's direction and the sun's
        // glint with the sky, "Opaque" 0.3; the world's blocks are drawn from 0.37 on)
        sunlessShadow = new SunlessRenderer(this, 0.05);
        sunlessSky = new SunlessRenderer(this, 0.31);
        capi.Event.RegisterRenderer(sunlessShadow, EnumRenderStage.Before, "backrooms-sunless-shadow");
        capi.Event.RegisterRenderer(sunlessSky, EnumRenderStage.Opaque, "backrooms-sunless-sky");
    }

    private void L7LightStop()
    {
        if (sunlessShadow == null) return;
        capi.Event.UnregisterRenderer(sunlessShadow, EnumRenderStage.Before);
        capi.Event.UnregisterRenderer(sunlessSky, EnumRenderStage.Opaque);
        sunlessShadow = sunlessSky = null;
    }

    /// <summary>Takes the sun out of a frame drawn on the high sea. Nothing to put back: the game sets all three anew every frame.</summary>
    private sealed class SunlessRenderer : IRenderer
    {
        private readonly AtmosphereSystem system;

        public SunlessRenderer(AtmosphereSystem system, double order)
        {
            this.system = system;
            RenderOrder = order;
        }

        public double RenderOrder { get; }
        public int RenderRange => 0;

        public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
        {
            if (!system.onHighSea) return;
            DefaultShaderUniforms uniforms = system.capi.Render.ShaderUniforms;
            uniforms.DropShadowIntensity = 0;
            if (stage != EnumRenderStage.Opaque) return;
            uniforms.SunSpecularIntensity = 0;
            uniforms.LightPosition3D?.Set(0, 1, 0);
        }

        public void Dispose()
        {
        }
    }
}
