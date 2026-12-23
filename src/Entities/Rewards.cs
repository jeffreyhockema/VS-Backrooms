using System;
using System.Collections.Generic;
using System.Linq;
using Backrooms.Worldgen;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Backrooms.Entities;

/// <summary>
/// What the deeper levels pay for their danger (see <see cref="Danger"/>):
/// <list type="bullet">
/// <item>A bounty on what you kill: rusty gears, the wanderers' currency, more of them the deeper the level and the
/// worse the thing. A Skin-Stealer also drops what it took from the last person it wore, and a Wretch what it carried
/// when it was a wanderer. Nothing for Facelings.</item>
/// <item>Fuller caches: a box, crate, cupboard or fridge broken open in a deep level may give its contents twice, and
/// may hold something extra besides, better the deeper you are (metal, medicine, rusty gears, very rarely a
/// temporal gear). In Level 7, deeper means down the sea too: a cache on the bottom of the midnight zone pays as one
/// in the city does.</item>
/// <item>Schematics from other mods (BetterRuins' blueprints, say), which the ruins that would hold them never generate
/// here: the game's ruin loot list is read at startup, and a cache from Level 4 down may hold one, the rarer kinds only
/// from Level 7. With no such mod nothing changes.</item>
/// <item>Modern Arsenal's rusted guns, parts, brass and corroded rounds, from Level 4 down, when that mod is installed and
/// answers the bridge (<see cref="ArsenalBridge"/>).</item>
/// </list>
/// </summary>
public class Rewards : ModSystem
{
    private const string Gear = "game:gear-rusty";

    /// <summary>Rusty gears a kill is worth, as (at no danger, extra per unit of danger), by entity code path.</summary>
    private static readonly Dictionary<string, (double Base, double PerDanger)> Bounties = new()
    {
        ["hound"] = (0.25, 1.0),
        ["deathrat"] = (0.05, 0.25),
        ["skinstealer"] = (1.0, 2.5),
        ["duller"] = (0.5, 2.0),
        ["clump"] = (0.5, 2.0),
        ["deathmoth-female"] = (0.05, 0.2),
        ["wretch"] = (0.3, 0.8),
        ["bacteria"] = (1.0, 2.0),
        ["neighborhoodwatch"] = (1.0, 2.5),
        ["giantspider"] = (1.0, 2.5),
        ["partygoer"] = (1.0, 2.5),
        ["partygoer-intern"] = (1.0, 2.5),
    };

    /// <summary>What a Skin-Stealer was carrying: the belongings of someone it wore.</summary>
    private static readonly string[] Belongings =
    {
        "game:bandage-clean", "backrooms:almondwater", "game:candle", "backrooms:crackers", "game:flint", "backrooms:cannedbeans",
        "game:flaxtwine", "game:knife-generic-flint", "backrooms:chalk",
    };

    /// <summary>The extra a deep cache may hold, by how deep: (code, min, max, chance weight).</summary>
    private static readonly (string Code, int Min, int Max, double Weight)[][] Bonus =
    {
        // Levels 1 to 3
        new[] { ("game:bandage-clean", 1, 1, 1.0), ("game:candle", 1, 2, 1.0), ("backrooms:crackers", 1, 2, 1.0), ("game:flaxtwine", 1, 3, 0.8), (Gear, 1, 1, 0.6) },
        // Levels 4 to 6
        new[] { (Gear, 1, 2, 1.2), ("game:metalbit-copper", 2, 4, 1.0), ("game:poultice-linen-horsetail", 1, 1, 0.8), ("backrooms:almondwater", 1, 2, 1.0), ("backrooms:almondwaterblue", 1, 1, 0.3), ("backrooms:almondwatergreen", 1, 1, 0.3), ("backrooms:firesalt", 1, 2, 0.6) },
        // Level 7 down
        new[] { (Gear, 2, 3, 1.2), ("game:metalbit-tinbronze", 2, 4, 1.0), ("game:bandage-clean", 2, 3, 0.8), ("game:metalbit-iron", 1, 3, 0.5), ("game:gear-temporal", 1, 1, 0.06) },
    };

    /// <summary>The share of a Level 1 to 5 cache's extra that is a temporal gear (the deepest caches keep their own 6 % in <see cref="Bonus"/>).</summary>
    private const double EarlyGearChance = 0.12;

    /// <summary>The ruin loot list that other mods add their schematics to (vanilla's stack randomizer, its gear variant).</summary>
    private const string RuinLoot = "game:stackrandomizer-gear";
    /// <summary>The danger from which a cache may hold a common schematic (Level 4 down), and the rarer ones (Level 7 down).</summary>
    private const double SchematicDanger = 0.4, DeepSchematicDanger = 0.66;
    /// <summary>The chance a cache broken at least that deep holds a schematic, on top of its other extras: below the deep line, and from it.</summary>
    private const double SchematicChance = 0.04, DeepSchematicChance = 0.06;

    /// <summary>A schematic another mod puts in the ruin loot: its code, how common (the ruin list's chance) and whether it is one of the rarer half.</summary>
    private record Schematic(string Code, double Weight, bool Deep);

    private static ICoreServerAPI sapi;
    private readonly List<Schematic> schematics = new();
    private MenaceSystem director;
    private ArsenalBridge arsenal;
    private readonly HashSet<int> caches = new();
    /// <summary>The shared floor's height: Level 7's water surface, for how deep a cache on its seabed lay.</summary>
    private int floorY = int.MinValue;

    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Server;

    public override double ExecuteOrder() => 1.3;

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        api.Event.ServerRunPhase(EnumServerRunPhase.RunGame, () =>
        {
            if (api.WorldManager.SaveGame.WorldType != BackroomsWorld.WorldTypeCode) return;
            director = api.ModLoader.GetModSystem<MenaceSystem>();
            arsenal = api.ModLoader.GetModSystem<ArsenalBridge>();
            floorY = BackroomsWorld.CreateGeometry(api.World).FloorY;
            foreach (Block block in api.World.Blocks)
            {
                if (block?.Code?.Domain == "backrooms" && block.Drops != null && Array.Exists(block.Drops, IsLoot)) caches.Add(block.BlockId);
            }
            api.Logger.Notification("[backrooms] {0} kinds of cache pay more in deeper levels", caches.Count);
            FindSchematics();
            api.Event.BreakBlock += OnBreakingBlock;
            api.Event.DidBreakBlock += OnBrokeBlock;
        });
        api.ChatCommands.Get("backrooms")?
            .BeginSubCommand("schematics")
                .WithDescription("Dev test: lists the schematics from other mods that deep caches may hold, with their weights and whether they are among the rarer ones (Level 7 down only)")
                .HandleWith(_ => TextCommandResult.Success(schematics.Count == 0
                    ? "No schematics from other mods are loaded."
                    : string.Join("\n", schematics.Select(s => $"{s.Code}  weight {s.Weight:0.##}{(s.Deep ? "  deep" : "")}"))))
            .EndSubCommand();
    }

    /// <summary>
    /// Takes the schematics other mods add to the ruin loot list: a code from neither the game nor this mod, with
    /// "schematic" or "blueprint" in its name, that is a real item or block. The ones rarer than the median are "deep".
    /// </summary>
    private void FindSchematics()
    {
        schematics.Clear();
        JsonObject[] stacks = sapi.World.GetItem(new AssetLocation(RuinLoot))?.Attributes?["stacks"]?.AsArray();
        var found = new List<(string Code, double Weight)>();
        if (stacks != null)
        {
            foreach (JsonObject entry in stacks)
            {
                string code = entry["code"]?.AsString();
                if (code == null) continue;
                var loc = new AssetLocation(code);
                if (loc.Domain is "game" or "backrooms") continue;
                if (loc.Path.IndexOf("schematic", StringComparison.OrdinalIgnoreCase) < 0 && loc.Path.IndexOf("blueprint", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (Make(loc.ToString(), 1) == null) continue;
                found.Add((loc.ToString(), entry["chance"].AsDouble(1)));
            }
        }
        if (found.Count > 0)
        {
            var sorted = found.Select(f => f.Weight).OrderBy(w => w).ToList();
            double median = sorted.Count % 2 == 1 ? sorted[sorted.Count / 2] : (sorted[sorted.Count / 2 - 1] + sorted[sorted.Count / 2]) / 2;
            foreach (var (code, weight) in found) schematics.Add(new Schematic(code, weight, weight < median));
        }
        sapi.Logger.Notification("[backrooms] {0}", schematics.Count == 0
            ? "no schematics from other mods to turn up in deep caches"
            : $"{schematics.Count} schematics from other mods can turn up in deep caches: {string.Join(", ", schematics.Select(s => s.Code))}");
    }

    public override void Dispose()
    {
        // (The static would otherwise keep a dead world's server for Bounty to use in the next one opened in this process)
        if (sapi != null)
        {
            sapi.Event.BreakBlock -= OnBreakingBlock;
            sapi.Event.DidBreakBlock -= OnBrokeBlock;
        }
        sapi = null;
        base.Dispose();
    }

    /// <summary>Whether a drop is something worth finding (food, medicine, metal, gears), as opposed to the material the thing was made of.</summary>
    private static bool IsLoot(BlockDropItemStack drop)
    {
        AssetLocation code = drop?.Code;
        if (code == null) return false;
        string p = code.Path;
        if (code.Domain == "backrooms")
            return p is "almondwater" or "almondwaterblue" or "almondwatergreen" or "emptybottle" or "crackers" or "cannedbeans" or "chips" or "candybar" or "soda" or "waterbottle" or "cashewwater" or "firesalt" or "seedpacket"
                || p.StartsWith("bottledwater", StringComparison.Ordinal);
        return p.StartsWith("gear-", StringComparison.Ordinal) || p.StartsWith("metalbit-", StringComparison.Ordinal) || p.StartsWith("bandage", StringComparison.Ordinal) || p.StartsWith("poultice", StringComparison.Ordinal) || p.StartsWith("fruit-", StringComparison.Ordinal)
            || p.StartsWith("cheese-", StringComparison.Ordinal) || p.StartsWith("candle", StringComparison.Ordinal) || p.StartsWith("seeds-", StringComparison.Ordinal);
    }

    /// <summary>Where the block now being broken comes away whole, if it does: asked before the break, as a saw on its last use is gone after it.</summary>
    private BlockPos takenWhole;

    private void OnBreakingBlock(IServerPlayer byPlayer, BlockSelection blockSel, ref float dropMultiplier, ref EnumHandling handling)
    {
        if (blockSel?.Position == null) return;
        Breaking(sapi.World.BlockAccessor.GetBlock(blockSel.Position), byPlayer?.InventoryManager?.ActiveHotbarSlot, blockSel.Position);
    }

    /// <summary>A block is about to be broken with what is in <paramref name="slot"/> (also the headless tests').</summary>
    internal void Breaking(Block block, ItemSlot slot, BlockPos pos) =>
        takenWhole = block?.GetBehavior<Salvage.BlockBehaviorDismantle>()?.TakesWhole(slot) == true ? pos.Copy() : null;

    private void OnBrokeBlock(IServerPlayer byPlayer, int oldblockId, BlockSelection blockSel)
    {
        if (blockSel?.Position == null) return;
        Vec3d at = blockSel.Position.ToVec3d().Add(0.5, 0.5, 0.5);
        PayBreak(byPlayer, oldblockId, blockSel.Position, (stack, _) => sapi.World.SpawnItemEntity(stack, at));
    }

    /// <summary>What breaking the cache at <paramref name="pos"/> pays besides its drops, each stack handed to <paramref name="give"/> (the headless tests count them).</summary>
    internal void PayBreak(IServerPlayer byPlayer, int oldblockId, BlockPos pos, Action<ItemStack, bool> give)
    {
        bool whole = takenWhole != null && takenWhole.Equals(pos);
        takenWhole = null;
        if (byPlayer?.WorldData.CurrentGameMode != EnumGameMode.Survival || !caches.Contains(oldblockId) || director?.Layout == null) return;
        Block old = sapi.World.GetBlock(oldblockId);
        // Taken apart whole, the piece itself is all there is: "its contents again" would be a second piece, and the extra
        // would be had again each time it is set down and sawn
        if (whole || old.GetBehavior<Salvage.BlockBehaviorDismantle>()?.TakesWhole(byPlayer.InventoryManager?.ActiveHotbarSlot) == true) return;
        // A popper has nothing inside, however it is opened
        if (old is Regions.BlockFunGift && old.FirstCodePart(1) == "gift" && Regions.BlockFunGift.IsPopper(pos)) return;
        // A prop that has been searched already paid its extras then (SearchSystem)
        if (sapi.ModLoader.GetModSystem<Salvage.SearchSystem>()?.BrokeSearched(pos, oldblockId) == true) return;
        int level = director.Layout.LevelAt(WorldLayout.MacroOf(pos.X), WorldLayout.MacroOf(pos.Z));
        RollCache(byPlayer, level, pos, old, give);
    }

    /// <summary>Searching a prop (SearchSystem): what a cache of that kind pays at <paramref name="pos"/> besides its drops, as <see cref="RollCache"/> rolls it. Nothing for a block that is not a cache.</summary>
    internal void SearchBonus(IServerPlayer byPlayer, BlockPos pos, Block block, Action<ItemStack, bool> give)
    {
        if (director?.Layout == null || !caches.Contains(block.BlockId)) return;
        int level = director.Layout.LevelAt(WorldLayout.MacroOf(pos.X), WorldLayout.MacroOf(pos.Z));
        RollCache(byPlayer, level, pos, block, give);
    }

    /// <summary>
    /// What a cache broken at <paramref name="pos"/> in <paramref name="level"/> gives besides its drops: its contents again, an extra
    /// from the level's pool, a schematic, Modern Arsenal's loot. Each is handed to <paramref name="give"/> (with whether it is the pool's extra); also the rig's
    /// (balance tests, /backrooms rig bal), which counts them instead of spawning them.
    /// </summary>
    internal void RollCache(IServerPlayer byPlayer, int level, BlockPos pos, Block block, Action<ItemStack, bool> give)
    {
        double d = Danger.OfLevel(level);
        if (d <= 0) return;
        // The Hospital's danger 0.7 is its Hunter's strength; its caches pay as the Level 4-6 ones do, not the deepest pool (balance fixes 2026-11)
        if (level == WorldLayout.Level14) d = Math.Min(d, 0.5);
        // Level 7's caches pay more the deeper they lie: on the bottom of the midnight zone, as much as the city's
        if (level == 7 && pos.Y < floorY) d = Math.Min(1, d + 0.3 * Math.Clamp((floorY - pos.Y) / (double)WorldLayout.AbyssDepth, 0, 1));
        Random rand = sapi.World.Rand;

        // Less picked over than it looks: its contents again
        if (rand.NextDouble() < 0.7 * d)
        {
            ItemStack[] again = block.GetDrops(sapi.World, pos, byPlayer);
            if (again != null) foreach (ItemStack stack in again) if (stack != null) give(stack, false);
        }

        // And something extra
        if (rand.NextDouble() < 0.15 + 0.35 * d)
        {
            var pool = Bonus[d < 0.4 ? 0 : d < 0.7 ? 1 : 2];
            var (code, min, max, _) = Pick(pool, rand);
            // Levels 1 to 5: about one extra in eight is a temporal gear, for the ward at the end of the climb (deeper pools carry their own)
            if (level is >= 1 and <= 5 && rand.NextDouble() < EarlyGearChance) (code, min, max) = ("game:gear-temporal", 1, 1);
            ItemStack stack = Make(code, min + rand.Next(max - min + 1));
            if (stack != null) give(stack, true);
        }
        // And, deep enough, a schematic another mod would have put in a ruin (the rarer kinds only in the deepest levels)
        if (schematics.Count > 0 && d >= SchematicDanger && rand.NextDouble() < (d >= DeepSchematicDanger ? DeepSchematicChance : SchematicChance))
        {
            var allowed = schematics.Where(s => !s.Deep || d >= DeepSchematicDanger).ToList();
            double r = rand.NextDouble() * allowed.Sum(s => s.Weight);
            Schematic pick = allowed[^1];
            foreach (Schematic s in allowed)
            {
                r -= s.Weight;
                if (r <= 0) { pick = s; break; }
            }
            if (Make(pick.Code, 1) is { } schematic) give(schematic, true);
        }
        // And, with Modern Arsenal, now and then a rusted gun or what goes with one (nothing without it)
        arsenal?.RollCache(byPlayer, level, d, rand, give);
    }

    private static (string, int, int, double) Pick((string Code, int Min, int Max, double Weight)[] pool, Random rand)
    {
        double total = 0;
        foreach (var e in pool) total += e.Weight;
        double r = rand.NextDouble() * total;
        foreach (var e in pool)
        {
            r -= e.Weight;
            if (r <= 0) return e;
        }
        return pool[^1];
    }

    /// <summary>A stack of an item or block by code, or null if the game has no such thing.</summary>
    private static ItemStack Make(string code, int size)
    {
        var loc = new AssetLocation(code);
        if (sapi.World.GetItem(loc) is { } item) return new ItemStack(item, size);
        if (sapi.World.GetBlock(loc) is { } block && block.Id != 0) return new ItemStack(block, size);
        return null;
    }

    /// <summary>The bounty on something a player has killed: rusty gears by its kind and how deep it was, and a Skin-Stealer's belongings.</summary>
    public static void Bounty(Entity dead, EntityPlayer killer)
    {
        if (sapi == null || !Bounties.TryGetValue(dead.Code.Path, out var bounty)) return;
        // Level !'s horde is endless: killing one of it is worth nothing
        if (dead.Attributes.GetBool(Regions.RunSystem.HordeKey)) return;
        Random rand = dead.World.Rand;
        double d = Danger.Of(dead);
        double expected = bounty.Base + bounty.PerDanger * d;
        // An old Hound is worth twice as much
        if (dead.Code.Path == "hound" && dead.WatchedAttributes.GetInt("textureIndex") == 2) expected *= 2;
        int gears = (int)Math.Floor(expected) + (rand.NextDouble() < expected - Math.Floor(expected) ? 1 : 0);
        Vec3d at = dead.Pos.XYZ.Add(0, 0.4, 0);
        if (gears > 0 && Make(Gear, gears) is { } stack) dead.World.SpawnItemEntity(stack, at);
        // What it carried when it was a wanderer, or what it took from the last one it wore
        if (dead.Code.Path is "skinstealer" or "wretch")
        {
            int things = 1 + rand.Next(2);
            for (int i = 0; i < things; i++)
                if (Make(Belongings[rand.Next(Belongings.Length)], 1) is { } thing) dead.World.SpawnItemEntity(thing, at);
        }
        Strike.Log(dead, "bounty for {0}: {1} rusty gears (danger {2:0.00})", killer.Player?.PlayerName, gears, d);
    }
}
