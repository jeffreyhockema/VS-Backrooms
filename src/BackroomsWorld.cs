using Backrooms.Worldgen;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Server;

namespace Backrooms;

public static class BackroomsWorld
{
    public const string WorldTypeCode = "backrooms";

    /// <summary>Set as "worldClimate" in worldconfig.json. Unlike the world type, it is visible to clients.</summary>
    public const string ClimateCode = "backrooms";

    public static bool IsBackroomsClimate(ITreeAttribute worldConfig) => worldConfig?.GetString("worldClimate") == ClimateCode;

    /// <summary>World config key (synced to clients) holding the layout version the world was made with.</summary>
    public const string LayoutVersionKey = "backroomsLayoutVersion";

    /// <summary>
    /// World config key (synced to clients) holding the food multiplier the world's crops are thinned by at worldgen
    /// (see <see cref="WorldgenFoodScale"/>).
    /// </summary>
    public const string WorldgenFoodKey = "backroomsWorldgenFood";

    /// <summary>
    /// The world setting "Level size" (worldconfig.json), chosen when the world is made: how wide the levels' rings are,
    /// in percent of the usual ("50" to "200"; see <see cref="LevelSizes"/>). Only its value at creation counts (see
    /// <see cref="RingScale"/>).
    /// </summary>
    public const string LevelSizeCode = "backroomsLevelSize";

    /// <summary>
    /// World config key (synced to clients) holding the Level size the world was made with, in percent (see
    /// <see cref="RingScale"/>).
    /// </summary>
    public const string LayoutLevelSizeKey = "backroomsLayoutLevelSize";

    /// <summary>
    /// World config keys (synced to clients) holding the middle of the layout, the macro cell the spawn lies in (see
    /// <see cref="LayoutCentre"/>).
    /// </summary>
    public const string LayoutCentreXKey = "backroomsLayoutCentreX", LayoutCentreZKey = "backroomsLayoutCentreZ";

    /// <summary>The Level size setting's choices, in percent of the usual ring widths.</summary>
    public static readonly int[] LevelSizes = { 50, 75, 100, 150, 200 };

    /// <summary>One shared layout and the arguments it was built from, so a changed config (a client still waiting for it) builds a fresh one.</summary>
    private sealed class SharedLayout
    {
        public readonly (long Seed, int MacroX, int MacroZ, int Version, double Food, double Rings) Args;
        public readonly WorldLayout Layout;
        public SharedLayout((long, int, int, int, double, double) args, WorldLayout layout) { Args = args; Layout = layout; }
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IWorldAccessor, SharedLayout> sharedLayouts = new();

    /// <summary>
    /// The layout of this world. It is stateless and derived from the seed, its middle, the layout version, the worldgen
    /// food scale and the ring scale alone (all but the seed in the world config, which clients are sent), so the server and every
    /// client can each build their own and always agree. Every system of one world (server or client side) is handed the
    /// same instance, so its cell and plan caches are filled once, not once per system; its caches are thread-safe and
    /// callers only read it. A new instance is built only if one of those arguments changed since it was made.
    /// </summary>
    public static WorldLayout CreateLayout(IWorldAccessor world)
    {
        (int centreX, int centreZ) = LayoutCentre(world);
        var args = (world.Seed, centreX, centreZ, LayoutVersion(world), WorldgenFoodScale(world), RingScale(world));
        lock (sharedLayouts)
        {
            if (sharedLayouts.TryGetValue(world, out SharedLayout shared) && shared.Args.Equals(args)) return shared.Layout;
            var layout = new WorldLayout(world.Seed, args.Item2, args.Item3, args.Item4, args.Item5, args.Item6);
            sharedLayouts.AddOrUpdate(world, new SharedLayout(args, layout));
            return layout;
        }
    }

    /// <summary>
    /// The macro cell in the middle of this world's layout: the middle of the map (not the spawn point, so that moving the
    /// spawn can never change the layout of chunks that are not generated yet). Like the layout version it is fixed for
    /// good: the server writes it into the world config the first time it is asked, and both sides read it there.
    /// Asking the game for the map's size each time is not enough: while a new world starts, up to and including
    /// ModsAndConfigReady, the game still answers with the server's default size (1,024,000), and takes the World width and
    /// length chosen for the world only after that. The chunks were then laid out round one middle and everything else
    /// (the creatures, the notes, the level's name on the screen) round another, which made the spawn Level 10.
    /// </summary>
    public static (int X, int Z) LayoutCentre(IWorldAccessor world)
    {
        IBlockAccessor blockAccessor = world.BlockAccessor;
        (int X, int Z) map = (WorldLayout.MacroOf(blockAccessor.MapSizeX / 2), WorldLayout.MacroOf(blockAccessor.MapSizeZ / 2));
        ITreeAttribute config = world.Config;
        if (config == null) return map;
        if (world.Api is ICoreServerAPI sapi && sapi.WorldManager.SaveGame.WorldType == WorldTypeCode
            && !(config.HasAttribute(LayoutCentreXKey) && config.HasAttribute(LayoutCentreZKey)))
        {
            bool isNew = sapi.WorldManager.SaveGame.IsNew;
            (int X, int Z) centre = isNew
                ? (WorldLayout.MacroOf(ChosenSize(config, "worldWidth", blockAccessor.MapSizeX) / 2), WorldLayout.MacroOf(ChosenSize(config, "worldLength", blockAccessor.MapSizeZ) / 2))
                : FirstSessionCentre(sapi, map) ?? map;
            config.SetInt(LayoutCentreXKey, centre.X);
            config.SetInt(LayoutCentreZKey, centre.Z);
            sapi.Logger.Notification("[backrooms] layout centre {0}, {1} ({2} world{3})", centre.X, centre.Z, isNew ? "new" : "existing",
                isNew || centre == map ? "" : ": the one its first chunks were laid out round, not the middle of the map");
        }
        return (config.GetInt(LayoutCentreXKey, map.X), config.GetInt(LayoutCentreZKey, map.Z));
    }

    /// <summary>The World width or length chosen for a new world, as the game itself will read it a moment later (SaveGame.SetNewWorldConfig).</summary>
    private static int ChosenSize(ITreeAttribute config, string key, int serverDefault)
    {
        string value = config[key]?.GetValue()?.ToString();
        return int.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int size) && size > 0
            ? System.Math.Min(size, 67108864) : serverDefault; // (the game's own upper limit)
    }

    /// <summary>
    /// For a world made with a World width or length of its own before the centre was kept: the middle its first session
    /// was laid out round (the default size's), if its spawn still lies there and nobody has since travelled by a layout
    /// round the map's own middle; else null. In such a world the spawn and all that was built near it only fit this one.
    /// </summary>
    private static (int X, int Z)? FirstSessionCentre(ICoreServerAPI sapi, (int X, int Z) map)
    {
        const int DefaultCentre = 1024000 / 2 / WorldLayout.MacroSize;
        (int X, int Z) first = (DefaultCentre, DefaultCentre);
        if (map == first || sapi.WorldManager.SaveGame.DefaultSpawn is not { } spawn) return null;
        if (spawn.x >= sapi.WorldManager.MapSizeX || spawn.z >= sapi.WorldManager.MapSizeZ) return null; // (past the edge: nothing was ever built there)
        if (System.Math.Abs(WorldLayout.MacroOf(spawn.x) - first.X) > 1 || System.Math.Abs(WorldLayout.MacroOf(spawn.z) - first.Z) > 1) return null;
        // (Where the way out of a level leads lies round the middle of the layout that chose it)
        foreach ((double x, double z) in Thresholds.ThresholdNetwork.SavedDestinations(sapi.WorldManager.SaveGame.GetData(Thresholds.ThresholdSystem.SaveKey)))
        {
            double mx = x / WorldLayout.MacroSize, mz = z / WorldLayout.MacroSize;
            if (Square(mx - map.X) + Square(mz - map.Z) < Square(mx - first.X) + Square(mz - first.Z)) return null;
        }
        return first;

        static double Square(double d) => d * d;
    }

    /// <summary>
    /// How wide this world's rings are against the usual (WorldLayout.RingScale): its Level size setting as it was when
    /// the world was made. Like the layout version it is fixed for good, since chunks are generated as they are first
    /// reached and must go on matching the ones already there: the server writes it into the world config (as a percent,
    /// <see cref="LayoutLevelSizeKey"/>) the first time it is asked, the setting's value in a new world and 100 in a
    /// world made before the setting (or before this was kept), so changing the setting afterwards changes nothing.
    /// </summary>
    public static double RingScale(IWorldAccessor world)
    {
        ITreeAttribute config = world.Config;
        if (config == null) return 1;
        if (world.Api is ICoreServerAPI sapi && sapi.WorldManager.SaveGame.WorldType == WorldTypeCode && !config.HasAttribute(LayoutLevelSizeKey))
        {
            bool isNew = sapi.WorldManager.SaveGame.IsNew;
            int percent = isNew ? LevelSizeSetting(config) : 100;
            config.SetInt(LayoutLevelSizeKey, percent);
            sapi.Logger.Notification("[backrooms] level size {0}% ({1} world)", percent, isNew ? "new" : "existing");
        }
        return config.GetInt(LayoutLevelSizeKey, 100) / 100.0;
    }

    /// <summary>The Level size setting as it stands, in percent: one of <see cref="LevelSizes"/>, 100 if it is unset or anything else.</summary>
    public static int LevelSizeSetting(ITreeAttribute config)
    {
        string value = config?[LevelSizeCode]?.GetValue()?.ToString();
        return int.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int percent)
            && System.Array.IndexOf(LevelSizes, percent) >= 0 ? percent : 100;
    }

    /// <summary>
    /// The layout version this world was made with (see <see cref="WorldLayout.CurrentVersion"/>). The server writes it
    /// into the world config the first time it is asked: a new world gets the current version, a world made before
    /// versions were kept gets 1. The config is saved with the world and sent to clients, so both sides agree.
    /// </summary>
    public static int LayoutVersion(IWorldAccessor world)
    {
        ITreeAttribute config = world.Config;
        if (config == null) return 1;
        if (world.Api is ICoreServerAPI sapi && sapi.WorldManager.SaveGame.WorldType == WorldTypeCode && !config.HasAttribute(LayoutVersionKey))
        {
            int version = sapi.WorldManager.SaveGame.IsNew ? WorldLayout.CurrentVersion : 1;
            config.SetInt(LayoutVersionKey, version);
            sapi.Logger.Notification("[backrooms] layout version {0} ({1} world)", version, version == 1 ? "existing" : "new");
        }
        // GetAsInt, not GetInt: the same number whatever kind of attribute holds it (the server writes an int, so no world changes;
        // a number set from a start-up config, as tools/aitest/smalltest.py --layout does, may arrive as a long)
        return config.GetAsInt(LayoutVersionKey, 1);
    }

    /// <summary>
    /// The food multiplier this world's layout thins Level 9 and 10's crops by (WorldLayout.FoodScale, from layout
    /// version 7). Unlike the live Backrooms scarcity, which goes on scaling drops, dispensers and livestock, it is fixed
    /// so that chunks generated after the setting is changed match the ones already there: the server writes the world's
    /// scarcity multiplier into the world config the first time it is asked (in a new world, or in a version 7 world made
    /// before it was kept, where the setting it has now is the best guess). Worlds before version 7 never thin: they get
    /// 1, and nothing is written.
    /// </summary>
    public static double WorldgenFoodScale(IWorldAccessor world)
    {
        ITreeAttribute config = world.Config;
        if (config == null || LayoutVersion(world) < 7) return 1;
        if (world.Api is ICoreServerAPI sapi && sapi.WorldManager.SaveGame.WorldType == WorldTypeCode && !config.HasAttribute(WorldgenFoodKey))
        {
            config.SetFloat(WorldgenFoodKey, Salvage.ScarcitySystem.FoodScale(config));
            sapi.Logger.Notification("[backrooms] worldgen food scale {0} recorded ({1} world)", config.GetFloat(WorldgenFoodKey),
                sapi.WorldManager.SaveGame.IsNew ? "new" : "existing");
        }
        return config.GetFloat(WorldgenFoodKey, Salvage.ScarcitySystem.FoodScale(config));
    }

    public static WorldGeometry CreateGeometry(IWorldAccessor world) => new WorldGeometry(world.BlockAccessor.MapSizeY);
}
