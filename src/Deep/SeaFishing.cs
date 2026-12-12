using System;
using System.Collections.Generic;
using System.Linq;
using Backrooms.Worldgen;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace Backrooms.Deep;

/// <summary>
/// Fishing in Level 7's sea. A bobber gets a bite two ways: a fish swims to it and takes the bait, or, with none about, it
/// rolls a catch out of the region's fish maps (<c>EntityBobber.getRandomFishEntityProperties</c>: the animal maps
/// fish1 to fish9, the climate, the pond's size, the fish whose water the bobber floats in). The Backrooms make their own
/// regions and fill no animal maps, and the sea is fresh water while its fish are the salt-water kinds, so in Level 7
/// that roll never found a fish and a line came up with nothing but junk. There it now rolls from the sea's own fish:
/// the salt-water and reef fish warm enough for the level that take the bait on the hook, with the game's own fishing-out
/// of a spot (<see cref="ModSystemFishDepletion"/>), a bite every ten seconds or so. Everywhere else the game's own roll
/// stands. Server side only (the bobber's catch is the server's).
/// </summary>
public class SeaFishingSystem : ModSystem
{
    private const string HarmonyId = "backroomsss.seafishing";
    /// <summary>The sea's abundance, as vanilla's (0.2 to 1 before fishing-out): a bite after 5/this seconds, and a young fish one time in two.</summary>
    public const float Abundance = 0.5f;

    private static readonly object patchLock = new();
    private static int patchUsers;
    private bool patched;

    // The server's world (static, for the patch); null outside a Backrooms world
    private static volatile WorldLayout layout;
    private static ICoreServerAPI sapi;
    private static EntityProperties[] seaFish;

    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Server;

    public override void StartServerSide(ICoreServerAPI api)
    {
        api.Event.ServerRunPhase(EnumServerRunPhase.RunGame, () =>
        {
            if (api.WorldManager.SaveGame.WorldType != BackroomsWorld.WorldTypeCode) return;
            sapi = api;
            seaFish = api.World.EntityTypes.Where(t => t.Code.Domain == "game"
                && (t.Code.Path.StartsWith("fish-saltwater-", StringComparison.Ordinal) || t.Code.Path.StartsWith("fish-reef-", StringComparison.Ordinal))
                && t.Attributes?["baitTags"].Exists == true && t.Drops?.Length > 0).ToArray();
            layout = BackroomsWorld.CreateLayout(api.World);
            api.Logger.Notification("[backrooms] Level 7 fishing: {0} kinds of sea fish to catch", seaFish.Length);
        });
        lock (patchLock)
        {
            patched = true;
            if (patchUsers++ > 0) return;
            var harmony = new Harmony(HarmonyId);
            harmony.UnpatchAll(HarmonyId);
            harmony.Patch(AccessTools.Method(typeof(EntityBobber), "getRandomFishEntityProperties"),
                prefix: new HarmonyMethod(typeof(SeaFishingSystem), nameof(CatchPrefix)));
        }
    }

    /// <summary>Whether a position is in Level 7 (never outside a Backrooms world).</summary>
    public static bool InSea(double x, double z) =>
        layout is { } l && l.LevelAt(WorldLayout.MacroOf((int)Math.Floor(x)), WorldLayout.MacroOf((int)Math.Floor(z))) == 7;

    private static bool CatchPrefix(EntityBobber __instance, ref float abundanceValue, ref EntityProperties __result)
    {
        if (sapi == null || seaFish == null || __instance?.Pos == null || !InSea(__instance.Pos.X, __instance.Pos.Z)) return true;
        __result = Catch(__instance, out abundanceValue);
        return false;
    }

    /// <summary>What a bobber in Level 7 could catch now (one of the sea's fish that takes its bait), and how many fish are about.</summary>
    public static EntityProperties Catch(EntityBobber bobber, out float abundance)
    {
        abundance = 0f;
        IBlockAccessor ba = bobber.World.BlockAccessor;
        BlockPos at = bobber.Pos.AsBlockPos;
        if (!ba.GetBlock(at, BlockLayersAccess.Fluid).IsLiquid()) return null;
        float harvested = sapi.ModLoader.GetModSystem<ModSystemFishDepletion>()?.GetHarvestAmount(at) ?? 0f;
        abundance = Abundance * (1f - GameMath.Clamp(harvested / (ModSystemFishDepletion.MaxHarvestablePerLocation * 0.8f) - 0.2f, 0f, 1f));
        string bait = bobber.BaitStack?.Collectible?.Attributes?["baitTag"].AsString() ?? "nobait";
        float temperature = ba.GetClimateAt(at, EnumGetClimateMode.WorldGenValues)?.Temperature ?? 15f;
        List<EntityProperties> biting = seaFish.Where(f => f.Attributes["baitTags"].AsArray<string>(null, "game")?.Contains(bait) == true).ToList();
        // (Those the sea is warm enough for; if it is too cold for all of them, any)
        List<EntityProperties> warm = biting.Where(f => f.Server?.SpawnConditions?.Climate is not { } c || c.MinTemp <= temperature && temperature <= c.MaxTemp).ToList();
        if (warm.Count > 0) biting = warm;
        return biting.Count == 0 ? null : biting[bobber.World.Rand.Next(biting.Count)];
    }

    public override void Dispose()
    {
        layout = null;
        sapi = null;
        seaFish = null;
        lock (patchLock)
        {
            if (patched && --patchUsers == 0) new Harmony(HarmonyId).UnpatchAll(HarmonyId);
            patched = false;
        }
        base.Dispose();
    }
}
