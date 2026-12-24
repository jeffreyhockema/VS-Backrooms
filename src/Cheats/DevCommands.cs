using System;
using Vintagestory.API.Common;

namespace Backrooms.Cheats;

/// <summary>
/// The commands that exist for the test tools (<c>/backrooms rig</c>, <c>smalltest</c>, <c>bal</c>, <c>stash</c>, <c>growtree</c>) are in every
/// copy of the mod, so that what is tested is what is released, but they refuse to run unless the server was started with
/// the environment variable <see cref="Switch"/> set to 1: some of them destroy what is held or what stands about. The
/// tools set it for the servers they start.
/// </summary>
public static class DevCommands
{
    public const string Switch = "BACKROOMS_DEV";

    public static readonly bool On = Environment.GetEnvironmentVariable(Switch) == "1";

    /// <summary>The handler, or a refusal when the switch is off.</summary>
    public static OnCommandDelegate Only(OnCommandDelegate handler) =>
        On ? handler : _ => TextCommandResult.Error($"This is a command for the mod's test tools. It is off: it can destroy items and blocks. To use it, start the game or server with the environment variable {Switch}=1.");
}
