using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Backrooms.Entities;
using Backrooms.Needs.Water;
using Backrooms.Worldgen;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace Backrooms.Cheats;

/// <summary>
/// Dev tests of the 2026-11 feedback round's small package (headless, from the console):
/// <c>smalltest ore &lt;level&gt; [sites] [radius]</c> counts the ore blocks round some spots of a level (the borax of Level 8 and the rest, and by band the saltpeter crust,
/// and the bauxite rock, ilmenite and chromite of refractory bricks and chromium leather, with how many of those in the cave band face open air);
/// <c>smalltest sip &lt;liquid code&gt; [sips]</c> has the first straw dummy drink a bowl or jug of a vanilla liquid through the
/// game's own drinking code (with the vanilla drinks patch in place) and reports the water bar before and after.
/// </summary>
public partial class CheatSystem
{
    private void RegisterSmallTests(IChatCommand command, CommandArgumentParsers parsers)
    {
        command
            .BeginSubCommand("smalltest")
                .WithDescription("Dev test: 'ore <level> [sites] [radius]' counts ore blocks (borax, saltpeter) round some spots of a level (the first try loads chunks); 'sip <liquid code> [sips] [container]' has the first straw dummy drink a liquid from a bowl through the game's drinking code and reports its hydration")
                .WithArgs(parsers.Word("what"), parsers.OptionalWord("a"), parsers.OptionalInt("b", -1), parsers.OptionalInt("c", -1), parsers.OptionalWord("ignored"))
                .HandleWith(OnSmallTest)
            .EndSubCommand();
    }

    private TextCommandResult OnSmallTest(TextCommandCallingArgs args)
    {
        string what = ((string)args[0]).ToLowerInvariant();
        string a = (args[1] as string ?? "").Trim();
        int b = (int)args[2], c = (int)args[3];
        return what switch
        {
            "ore" => SmallOre(a, b, c),
            "sip" => SmallSip(a, b, args[4] as string),
            _ => TextCommandResult.Error("ore or sip"),
        };
    }

    private TextCommandResult SmallOre(string levelText, int sites, int radius)
    {
        if (layout == null) return TextCommandResult.Error("This is not a Backrooms world");
        int level = WorldLayout.FromDisplayName(levelText);
        if (level < 0) return TextCommandResult.Error("no such level");
        sites = Math.Clamp(sites > 0 ? sites : 4, 1, 24);
        radius = Math.Clamp(radius > 0 ? radius : 48, 8, 128);
        var spots = StairScanSites(level, sites, radius);
        IBlockAccessor ba = sapi.World.BlockAccessor;
        int probeY = geometry.FloorFor(level) + 1;
        var columns = new HashSet<(int, int)>();
        foreach (var (sx, sz) in spots)
            for (int cz = (sz - radius - 1) >> 5; cz <= (sz + radius + 1) >> 5; cz++)
                for (int cx = (sx - radius - 1) >> 5; cx <= (sx + radius + 1) >> 5; cx++) columns.Add((cx, cz));
        int notReady = 0;
        foreach (var (cx, cz) in columns)
        {
            if (ba.GetChunkAtBlockPos(cx * 32 + 1, probeY, cz * 32 + 1) != null) continue;
            sapi.WorldManager.LoadChunkColumn(cx, cz, true);
            notReady++;
        }
        if (notReady > 0) return TextCommandResult.Success($"smalltest ore: {notReady} of {columns.Count} chunk columns are loading; run it again in a moment");
        var counts = new SortedDictionary<string, int>();
        long total = 0, rock = 0;
        int saltLow = int.MaxValue, saltHigh = int.MinValue;
        // The late game's minerals (layout version 19 puts them in Level 8's caves): bauxite rock, ilmenite, chromite, by band, and their shallowest
        string[] late = { "bauxite", "ilmenite", "chromite" };
        var lateHigh = late.ToDictionary(f => f, _ => int.MinValue);
        // A hash of every block's code in order (FNV-1a over the codes, so two builds whose block ids differ still compare)
        ulong hash = 14695981039346656037UL;
        var codeHashes = new Dictionary<int, ulong>();
        var pos = new BlockPos(0);
        int ceiling = sapi.WorldManager.MapSizeY;
        foreach (var (sx, sz) in spots)
            for (int x = sx - radius; x <= sx + radius; x++)
                for (int z = sz - radius; z <= sz + radius; z++)
                    for (int y = 1; y < ceiling; y++)
                    {
                        pos.Set(x, y, z);
                        Block block = ba.GetBlock(pos);
                        if (!codeHashes.TryGetValue(block.Id, out ulong codeHash))
                        {
                            codeHash = 14695981039346656037UL;
                            foreach (char ch in block.Code?.ToString() ?? "air") codeHash = (codeHash ^ ch) * 1099511628211UL;
                            codeHashes[block.Id] = codeHash;
                        }
                        hash = (hash ^ codeHash) * 1099511628211UL;
                        if (block.Id == 0) continue;
                        string path = block.Code.Path;
                        string lateFamily = block.Code.Domain != "game" ? null
                            : path == "rock-bauxite" ? "bauxite" : path.StartsWith("ore-") && path.Contains("-ilmenite-") ? "ilmenite"
                            : path.StartsWith("ore-") && path.Contains("-chromite-") ? "chromite" : null;
                        if (lateFamily != null)
                        {
                            int rel = y - probeY + 1;
                            string band = rel > 0 ? "over the floor" : rel >= -(WorldGeometry.ShaftDepth + 41) ? "in the cave band" : "under the band";
                            counts[lateFamily] = counts.GetValueOrDefault(lateFamily) + 1;
                            counts[$"{lateFamily} {band}"] = counts.GetValueOrDefault($"{lateFamily} {band}") + 1;
                            if (band != "under the band" && FacesAir(ba, x, y, z))
                                counts[$"{lateFamily} facing a cave"] = counts.GetValueOrDefault($"{lateFamily} facing a cave") + 1;
                            lateHigh[lateFamily] = Math.Max(lateHigh[lateFamily], rel);
                            if (lateFamily == "bauxite") { rock++; continue; }
                        }
                        if (path.StartsWith("rock-")) { rock++; continue; }
                        // Saltpeter, a crust on cave rock: by where it is against the level's floor (over it, in the cave
                        // band Level 8's own generator carves, down to 41 under the lit band, or under that, vanilla's ground)
                        if (path.StartsWith("saltpeter-") && block.Code.Domain == "game")
                        {
                            int rel = y - probeY + 1;
                            string band = rel > 0 ? "saltpeter over the floor" : rel >= -(WorldGeometry.ShaftDepth + 41) ? "saltpeter in the cave band" : "saltpeter under the band";
                            counts["saltpeter"] = counts.GetValueOrDefault("saltpeter") + 1;
                            counts[band] = counts.GetValueOrDefault(band) + 1;
                            saltLow = Math.Min(saltLow, rel);
                            saltHigh = Math.Max(saltHigh, rel);
                            continue;
                        }
                        if (!path.StartsWith("ore-") && !path.StartsWith("looseores-")) continue;
                        total++;
                        // (For comparison, the copper and tin in and over the cave band)
                        if (y - probeY + 1 >= -(WorldGeometry.ShaftDepth + 41))
                        {
                            string metal = path.Contains("-nativecopper-") || path.Contains("-malachite-") ? "copper in or over the band"
                                : path.Contains("-cassiterite-") ? "tin in or over the band" : null;
                            if (metal != null) counts[metal] = counts.GetValueOrDefault(metal) + 1;
                        }
                        string family = path.StartsWith("ore-borax") ? "borax" : "other";
                        counts[family] = counts.GetValueOrDefault(family) + 1;
                        if (family == "borax") counts[path] = counts.GetValueOrDefault(path) + 1;
                    }
        counts.TryAdd("saltpeter", 0);
        foreach (string f in late)
        {
            counts.TryAdd(f, 0);
            counts.TryAdd($"{f} in the cave band", 0);
            counts.TryAdd($"{f} facing a cave", 0);
        }
        string line = $"smalltest ore: Level {levelText}, {spots.Length} sites of radius {radius}, layout version {layout.Version}: rock {rock}, ore {total}; "
            + string.Join(", ", counts.Select(k => $"{k.Key} {k.Value}"))
            + (saltHigh >= saltLow ? $" (saltpeter from {saltLow} to {saltHigh} against the floor)" : "")
            + string.Concat(late.Where(f => lateHigh[f] > int.MinValue).Select(f => $" ({f} up to {lateHigh[f]} against the floor)"))
            + $"; blocks hash {hash:x16}";
        sapi.Logger.Notification("[backrooms] " + line);
        return TextCommandResult.Success(line);
    }

    /// <summary>Whether a block has open air on any of its six sides (a cave wall, floor or roof).</summary>
    private static bool FacesAir(IBlockAccessor ba, int x, int y, int z)
    {
        var p = new BlockPos(0);
        foreach (BlockFacing face in BlockFacing.ALLFACES)
        {
            p.Set(x + face.Normali.X, y + face.Normali.Y, z + face.Normali.Z);
            if (ba.GetBlockId(p) == 0) return true;
        }
        return false;
    }

    private TextCommandResult SmallSip(string liquid, int sips, string container)
    {
        var menace = sapi.ModLoader.GetModSystem<MenaceSystem>();
        Entity dummy = menace?.LivingDummies.FirstOrDefault();
        if (dummy == null) return TextCommandResult.Error("Put a straw dummy down first (/backrooms dummy place ...)");
        if (liquid.Length == 0) return TextCommandResult.Error("Give the liquid's item code, e.g. waterportion, juiceportion-apple, milkportion");
        container = string.IsNullOrWhiteSpace(container) ? "bowl-blue-fired" : container;
        var block = sapi.World.GetBlock(new AssetLocation("game", container)) as BlockLiquidContainerBase;
        Item item = sapi.World.GetItem(new AssetLocation("game", liquid));
        if (block == null || item == null) return TextCommandResult.Error($"No such container or liquid: {container}, {liquid}");
        sips = Math.Clamp(sips, 1, 20);
        var stack = new ItemStack(block);
        block.TryPutLiquid(stack, new ItemStack(item, 100000), block.CapacityLitres);
        float litres = block.GetCurrentLitres(stack);
        var slot = new DummySlot(stack);
        EntityAgent agent = (EntityAgent)dummy;
        Backrooms.Needs.Needs.SetHydration(dummy, 0);
        var nutrition = block.GetNutritionPropertiesPerLitre(sapi.World, stack, dummy);
        MethodInfo stop = typeof(BlockLiquidContainerBase).GetMethod("tryEatStop", BindingFlags.Instance | BindingFlags.NonPublic);
        float portion = block.DrinkPortionSize;
        int done = 0;
        for (; done < sips && block.GetCurrentLitres(slot.Itemstack) > 0.0001f; done++) stop.Invoke(block, new object[] { 1f, slot, agent });
        float left = slot.Itemstack == null ? 0 : block.GetCurrentLitres(slot.Itemstack);
        float hydration = Backrooms.Needs.Needs.Hydration(dummy);
        string result = string.Create(CultureInfo.InvariantCulture,
            $"smalltest sip: {container} of {liquid} ({litres:0.##} L, drinkable {(nutrition != null ? "yes" : "no")}, sip {portion:0.###} L, table {VanillaDrinks.PerLitre(liquid)}/L): {done} sips took {litres - left:0.###} L, hydration 0 -> {hydration:0.#} of {Backrooms.Needs.Needs.MaxHydration}");
        sapi.Logger.Notification("[backrooms] " + result);
        return TextCommandResult.Success(result);
    }
}
