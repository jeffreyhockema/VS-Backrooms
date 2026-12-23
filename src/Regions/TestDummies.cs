using Backrooms.Entities;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;

namespace Backrooms.Regions;

/// <summary>
/// Whether this world has had a straw dummy standing in for a player (headless tests, the cheat menu). Some levels look
/// for them every few seconds, which means going through every loaded entity: not worth doing in a world where nobody
/// ever put one down.
/// </summary>
public class TestDummies : ModSystem
{
    /// <summary>A dummy has been put down, or loaded from the save, since the server started.</summary>
    public static bool Any { get; private set; }

    private ICoreServerAPI sapi;

    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Server;

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        Any = false;
        api.Event.OnEntitySpawn += Notice;
        api.Event.OnEntityLoaded += Notice;
    }

    public override void Dispose()
    {
        if (sapi != null)
        {
            sapi.Event.OnEntitySpawn -= Notice;
            sapi.Event.OnEntityLoaded -= Notice;
        }
        Any = false;
        base.Dispose();
    }

    private static void Notice(Entity entity)
    {
        if (!Any && Senses.IsTestTarget(entity)) Any = true;
    }
}
