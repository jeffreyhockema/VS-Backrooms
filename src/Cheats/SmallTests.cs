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
using Vintagestory.Server;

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
                .WithDescription("Dev test: 'ore <level> [sites] [radius]' counts ore blocks (borax, saltpeter) round some spots of a level (the first try loads chunks); 'placed set|check [x z y]' pours water of different classes into barrels and set-down buckets and bowls and takes it out into bowls ('set' sets them down by a dummy, prints where and leaves two full for 'check', which after a restart reads their classes back); 'pour' pours water between a bucket, jug and bowls and fills one bowl of a stack of bowls, and checks which water class (stack attribute backrooms:waterclass) each ends up with; 'sip <liquid code> [sips] [container]' has the first straw dummy drink a liquid from a bowl through the game's drinking code and reports its hydration; 'rain <level> [sites] [days]' samples the game's rain amount on a level, with and without the no-rain patch; 'turn' counts the block types that turn to face whoever sets them down; 'roof <level> [sites] [radius]' counts the ore and rock in a level's roof and how much of each cannot be broken; 'kittyspawn' sets your spawn point where you stand (as Kitty's bed did before 0.707.3); 'fish [bait item code]' casts a bobber onto the nearest open water as your fishing pole would; 'fishcheck' says how it is doing and reels it in; 'widegallery' sets every wide prop and two-block bed down whole in rows north of you, as you would by hand; 'widelook <row>' stands you before a row of it; 'search set|check [x z y]' searches props as a straw dummy would (the fridge, a prop with no emptied block, a full inventory, breaking before and after) and leaves a searched dresser for 'check' to read back after a restart; 'fixes' checks what sawing a full or searched prop pays, a stripped prop set down, a popper gift searched, and drinking from a stack of filled bowls")
                .WithArgs(parsers.Word("what"), parsers.OptionalWord("a"), parsers.OptionalInt("b", -1), parsers.OptionalInt("c", -1), parsers.OptionalWord("ignored"))
                .HandleWith(DevCommands.Only(OnSmallTest))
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
            "pour" => SmallPour(),
            "placed" => SmallPlaced(a, b, c, args[4] as string),
            "rain" => SmallRain(a, b, c),
            "turn" => SmallTurn(),
            "forms" => SmallForms(),
            "roof" => SmallRoof(a, b, c),
            "kittyspawn" => SmallKittySpawn(args.Caller.Player as IServerPlayer),
            "fish" => SmallFish(args.Caller.Player as IServerPlayer, a),
            "fishcheck" => SmallFishCheck(args.Caller.Player as IServerPlayer),
            "widegallery" => SmallWideGallery(args.Caller.Player as IServerPlayer),
            "widelook" => SmallWideLook(args.Caller.Player as IServerPlayer, int.TryParse(a, out int row) ? row : 0),
            "search" => SmallSearch(a, b, c, args[4] as string),
            "fixes" => SmallFixes(),
            _ => TextCommandResult.Error("ore, sip, pour, placed, rain, turn, forms, roof, kittyspawn, fish, fishcheck, widegallery, widelook, search or fixes"),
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

    /// <summary>
    /// The game's rain amount (what a fire, a barrel or another mod asks) at a level's floor, sampled at some spots every
    /// hour for some days from now: how often and how hard it rains with the no-rain patch, and as the game alone would have it.
    /// </summary>
    private TextCommandResult SmallRain(string levelText, int sites, int days)
    {
        if (layout == null) return TextCommandResult.Error("This is not a Backrooms world");
        int level = WorldLayout.FromDisplayName(levelText);
        if (level < 0) return TextCommandResult.Error("no such level");
        sites = Math.Clamp(sites > 0 ? sites : 8, 1, 24);
        days = Math.Clamp(days > 0 ? days : 30, 1, 365);
        var weather = sapi.ModLoader.GetModSystem<WeatherSystemServer>();
        if (weather == null) return TextCommandResult.Error("no weather system");
        var spots = StairScanSites(level, sites, 16);
        int y = geometry.FloorFor(level) + 1;
        double now = sapi.World.Calendar.TotalDays;
        string Sample(bool dry)
        {
            bool was = NoRainSystem.ServerDry;
            NoRainSystem.ServerDry = dry;
            try
            {
                int samples = 0, raining = 0;
                float most = 0, sum = 0;
                foreach (var (x, z) in spots)
                    for (int h = 0; h < days * 24; h++)
                    {
                        float p = weather.GetPrecipitation(x + 0.5, y, z + 0.5, now + h / 24.0);
                        samples++;
                        if (p > 0.04f) raining++;
                        most = Math.Max(most, p);
                        sum += p;
                    }
                return string.Create(CultureInfo.InvariantCulture, $"raining {raining} of {samples} hours ({100.0 * raining / samples:0.#}%), most {most:0.###}, mean {sum / samples:0.####}");
            }
            finally { NoRainSystem.ServerDry = was; }
        }
        string line = $"smalltest rain: Level {levelText}, {spots.Length} sites, {days} days: with the patch {Sample(true)}; the game alone {Sample(false)}";
        sapi.Logger.Notification("[backrooms] " + line);
        return TextCommandResult.Success(line);
    }

    /// <summary>How many of this mod's block types turn to face whoever sets them down, and how many turned forms of them a placer can reach.</summary>
    /// <summary>
    /// <c>smalltest roof</c>: the ore and the rock in a level's roof (from <see cref="Salvage.Protection.RoofFrom"/> up to
    /// the mantle) round some spots, and how many of each the game's own tool-tier check calls unbreakable. Ore should
    /// never be (0.707.3); the rock still is, wherever it is solid up to the mantle.
    /// </summary>
    private TextCommandResult SmallRoof(string levelText, int sites, int radius)
    {
        if (layout == null) return TextCommandResult.Error("This is not a Backrooms world");
        int level = WorldLayout.FromDisplayName(levelText);
        if (level < 0) return TextCommandResult.Error("no such level");
        sites = Math.Clamp(sites > 0 ? sites : 4, 1, 24);
        radius = Math.Clamp(radius > 0 ? radius : 32, 8, 128);
        int roof = Salvage.Protection.RoofFrom(level);
        if (roof == int.MaxValue) return TextCommandResult.Error("that level has no roof");
        var spots = StairScanSites(level, sites, radius);
        IBlockAccessor ba = sapi.World.BlockAccessor;
        int floor = geometry.FloorFor(level);
        int notReady = 0, columns = 0;
        var seen = new HashSet<(int, int)>();
        foreach (var (sx, sz) in spots)
            for (int cz = (sz - radius) >> 5; cz <= (sz + radius) >> 5; cz++)
                for (int cx = (sx - radius) >> 5; cx <= (sx + radius) >> 5; cx++)
                {
                    if (!seen.Add((cx, cz))) continue;
                    columns++;
                    if (ba.GetChunkAtBlockPos(cx * 32 + 1, floor + 1, cz * 32 + 1) != null) continue;
                    sapi.WorldManager.LoadChunkColumn(cx, cz, true);
                    notReady++;
                }
        if (notReady > 0) return TextCommandResult.Success($"smalltest roof: {notReady} of {columns} chunk columns are loading; run it again in a moment");
        long ore = 0, oreFixed = 0, rock = 0, rockFixed = 0;
        var pos = new BlockPos(0);
        foreach (var (sx, sz) in spots)
            for (int x = sx - radius; x <= sx + radius; x++)
                for (int z = sz - radius; z <= sz + radius; z++)
                {
                    if (layout.LevelAt(WorldLayout.MacroOf(x), WorldLayout.MacroOf(z)) != level) continue;
                    for (int y = floor + roof; y < geometry.CapY; y++)
                    {
                        pos.Set(x, y, z);
                        Block block = ba.GetBlock(pos);
                        if (block.Id == 0 || block.Code.Domain != "game") continue;
                        bool isOre = block.Code.Path.StartsWith("ore-"), isRock = block.Code.Path.StartsWith("rock-");
                        if (!isOre && !isRock) continue;
                        bool unbreakable = block.GetRequiredMiningTier(sapi.World, pos) >= Salvage.Protection.UnbreakableTier;
                        if (isOre) { ore++; if (unbreakable) oreFixed++; }
                        else { rock++; if (unbreakable) rockFixed++; }
                    }
                }
        string line = $"smalltest roof: Level {levelText}, {spots.Length} sites of radius {radius}, roof from rel {roof}: ore {ore} (unbreakable {oreFixed}), rock {rock} (unbreakable {rockFixed})";
        sapi.Logger.Notification(line);
        return TextCommandResult.Success(line);
    }

    /// <summary><c>smalltest kittyspawn</c>: sets the caller's spawn point where they stand, as a bed would.</summary>
    private TextCommandResult SmallKittySpawn(IServerPlayer player)
    {
        if (layout == null) return TextCommandResult.Error("This is not a Backrooms world");
        if (player?.Entity == null) return TextCommandResult.Error("run it as a player");
        var p = player.Entity.Pos;
        player.SetSpawnPosition(new PlayerSpawnPos((int)Math.Floor(p.X), (int)Math.Floor(p.Y), (int)Math.Floor(p.Z)));
        int level = layout.LevelAt(WorldLayout.MacroOf((int)Math.Floor(p.X)), WorldLayout.MacroOf((int)Math.Floor(p.Z)));
        string line = $"smalltest kittyspawn: spawn point set at {(int)p.X} {(int)p.Y} {(int)p.Z}, Level {WorldLayout.DisplayNumber(level)}";
        sapi.Logger.Notification(line);
        return TextCommandResult.Success(line);
    }

    private long testBobberId;

    /// <summary>
    /// <c>smalltest fish [bait]</c>: a bobber on the nearest open water's surface within 24 blocks, tied to the caller as a
    /// cast one is, with the bait item given (none: unbaited). Then <c>fishcheck</c> a while later.
    /// </summary>
    private TextCommandResult SmallFish(IServerPlayer player, string bait)
    {
        if (player?.Entity == null) return TextCommandResult.Error("run it as a player");
        IBlockAccessor ba = sapi.World.BlockAccessor;
        BlockPos at = player.Entity.Pos.AsBlockPos, found = null;
        var p = new BlockPos(0);
        for (int r = 1; r <= 24 && found == null; r++)
            for (int dx = -r; dx <= r && found == null; dx++)
                for (int dz = -r; dz <= r && found == null; dz++)
                    for (int dy = 3; dy >= -12; dy--)
                    {
                        p.Set(at.X + dx, at.Y + dy, at.Z + dz);
                        if (!ba.GetBlock(p, BlockLayersAccess.Fluid).IsLiquid() || ba.GetBlock(p, BlockLayersAccess.Solid).Id != 0) continue;
                        if (ba.GetBlock(p.UpCopy()).Id != 0) continue;
                        found = p.Copy();
                        break;
                    }
        if (found == null)
        {
            var column = new List<string>();
            for (int dy = 3; dy >= -12; dy--)
            {
                p.Set(at.X, at.Y + dy, at.Z);
                column.Add($"{dy}:{ba.GetBlock(p).Code?.ToShortString()}/{ba.GetBlock(p, BlockLayersAccess.Fluid).Code?.ToShortString()}");
            }
            var seen = new Dictionary<string, int>();
            for (int dx = -8; dx <= 8; dx++)
                for (int dz = -8; dz <= 8; dz++)
                    for (int dy = 0; dy >= -3; dy--)
                    {
                        p.Set(at.X + dx, at.Y + dy, at.Z + dz);
                        string key = $"{dy}:{ba.GetBlock(p).Code?.ToShortString()}/{ba.GetBlock(p, BlockLayersAccess.Fluid).Code?.ToShortString()}";
                        seen[key] = seen.GetValueOrDefault(key) + 1;
                    }
            return TextCommandResult.Error($"smalltest fish: no open water surface within 24 blocks of {at.X} {at.Y} {at.Z} (floor y {geometry.FloorY}); round you: {string.Join(" ", seen.OrderByDescending(kv => kv.Value).Take(12).Select(kv => $"{kv.Key} x{kv.Value}"))}");
        }
        EntityProperties type = sapi.World.GetEntityType(new AssetLocation("game:bobber-normal"));
        if (type == null) return TextCommandResult.Error("smalltest fish: no bobber entity type");
        var bobber = (EntityBobber)sapi.World.ClassRegistry.CreateEntity(type);
        bobber.AttachedToEntityId = player.Entity.EntityId;
        if (!string.IsNullOrEmpty(bait))
        {
            Item item = sapi.World.GetItem(new AssetLocation(bait));
            if (item == null) return TextCommandResult.Error($"smalltest fish: no item {bait}");
            bobber.BaitStack = new ItemStack(item);
        }
        bobber.Pos.SetPos(found.X + 0.5, found.Y + 0.8, found.Z + 0.5);
        sapi.World.SpawnEntity(bobber);
        testBobberId = bobber.EntityId;
        string line = $"smalltest fish: bobber {bobber.EntityId} on the water at {found.X} {found.Y} {found.Z}, bait {(string.IsNullOrEmpty(bait) ? "none" : bait)}";
        sapi.Logger.Notification(line);
        return TextCommandResult.Success(line);
    }

    /// <summary><c>smalltest fishcheck</c>: the test bobber's state and what it could catch, then reeled in: what came up.</summary>
    private TextCommandResult SmallFishCheck(IServerPlayer player)
    {
        if (player?.Entity == null) return TextCommandResult.Error("run it as a player");
        Entity[] fish = sapi.World.GetEntitiesAround(player.Entity.Pos.XYZ, 32, 48, e => e is EntityFish && e.Alive);
        string near = fish.Length == 0 ? "none" : $"{fish.Length}, nearest {fish.Min(f => f.Pos.DistanceTo(player.Entity.Pos)):0} blocks, {player.Entity.Pos.Y - fish.Average(f => f.Pos.Y):0} blocks down on average";
        if (sapi.World.GetEntityById(testBobberId) is not EntityBobber bobber || !bobber.Alive)
            return TextCommandResult.Success($"smalltest fishcheck: no live test bobber; fish within 32 blocks: {near}");
        object state = typeof(EntityBobber).GetField("bobberState", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(bobber);
        bool catchable = bobber.HasCatchable(bobber.BaitStack, out float abundance);
        var before = new Dictionary<string, int>();
        foreach (ItemSlot slot in Backrooms.Regions.L974.Carried(player))
            before[slot.Itemstack.Collectible.Code.ToString()] = before.GetValueOrDefault(slot.Itemstack.Collectible.Code.ToString()) + slot.StackSize;
        bobber.TryCatchFish(player.Entity);
        var after = new Dictionary<string, int>();
        foreach (ItemSlot slot in Backrooms.Regions.L974.Carried(player))
            after[slot.Itemstack.Collectible.Code.ToString()] = after.GetValueOrDefault(slot.Itemstack.Collectible.Code.ToString()) + slot.StackSize;
        string got = string.Join(", ", after.Where(kv => kv.Value > before.GetValueOrDefault(kv.Key)).Select(kv => $"{kv.Value - before.GetValueOrDefault(kv.Key)} {kv.Key}"));
        bobber.Die(EnumDespawnReason.Removed);
        testBobberId = 0;
        string line = $"smalltest fishcheck: state {state}, catchable {catchable}, abundance {abundance:0.##}, caught: {(got.Length == 0 ? "nothing" : got)}; fish within 32 blocks: {near}";
        sapi.Logger.Notification(line);
        return TextCommandResult.Success(line);
    }

    private const int GalleryPerRow = 3, GalleryStep = 9;
    private BlockPos galleryOrigin;

    /// <summary>
    /// <c>smalltest widegallery</c>: every wide prop's anchor (<see cref="Props.WideProps"/>) and every two-block bed's head,
    /// in their first look, set down through their own placing code as the caller would by hand (facing them), in rows
    /// of six running north of where they stand, each on a cleared granite pad. Says which were set down and which not.
    /// </summary>
    private TextCommandResult SmallWideGallery(IServerPlayer player)
    {
        if (player?.Entity == null) return TextCommandResult.Error("run it as a player");
        var picks = new List<Block>();
        var seen = new HashSet<string>();
        foreach (Block block in sapi.World.Blocks)
        {
            if (block?.Code == null || block.Code.Domain != "backrooms" || block.Variant == null) continue;
            if (block.Variant.TryGetValue("side", out string side) && side != "north") continue;
            bool wide = Props.WideProps.AnchorOf(sapi.World, block) != null;
            bool bed = block is Needs.Beds.BlockBackroomsBed { IsHead: true, IsTwoBlock: true } && block.Variant.ContainsKey("part");
            if (!wide && !bed) continue;
            if (seen.Add(Props.WideProps.BasePath(block))) picks.Add(block);
        }
        IBlockAccessor ba = sapi.World.BlockAccessor;
        int granite = sapi.World.GetBlock(new AssetLocation("game:rock-granite")).Id;
        BlockPos at = player.Entity.Pos.AsBlockPos;
        galleryOrigin = at.Copy();
        var report = new List<string>();
        // The whole gallery cleared to a granite floor (a field's crops hid the props)
        int rows = (picks.Count + GalleryPerRow - 1) / GalleryPerRow, half = GalleryStep * GalleryPerRow / 2 + 2;
        for (int x = at.X - half; x <= at.X + half; x++)
            for (int z = at.Z - 6 - GalleryStep * rows; z <= at.Z + 2; z++)
            {
                ba.SetBlock(granite, new BlockPos(x, at.Y - 1, z));
                for (int dy = 0; dy <= 5; dy++) ba.SetBlock(0, new BlockPos(x, at.Y + dy, z));
            }
        // (As a builder in creative mode would: wide props come whole only there)
        EnumGameMode mode = player.WorldData.CurrentGameMode;
        player.WorldData.CurrentGameMode = EnumGameMode.Creative;
        for (int i = 0; i < picks.Count; i++)
        {
            int col = i % GalleryPerRow, row = i / GalleryPerRow;
            var cell = new BlockPos(at.X - GalleryStep * (GalleryPerRow - 1) / 2 + GalleryStep * col, at.Y, at.Z - 6 - GalleryStep * row);
            for (int dx = -2; dx <= 2; dx++)
                for (int dz = -2; dz <= 2; dz++)
                {
                    ba.SetBlock(granite, cell.AddCopy(dx, -1, dz));
                    for (int dy = 0; dy <= 4; dy++) ba.SetBlock(0, cell.AddCopy(dx, dy, dz));
                }
            // As by hand from in front of it (to the south): the prop faces them
            player.Entity.Pos.SetPos(cell.X + 0.5, cell.Y, cell.Z + 4.5);
            player.Entity.Pos.Yaw = 0;
            var sel = new BlockSelection { Position = cell.Copy(), Face = BlockFacing.UP, HitPosition = new Vec3d(0.5, 0, 0.5) };
            string failure = "";
            bool placed = picks[i].TryPlaceBlock(sapi.World, player, new ItemStack(picks[i]), sel, ref failure);
            int blocks = 0;
            for (int dx = -2; dx <= 2; dx++) for (int dz = -2; dz <= 2; dz++) for (int dy = 0; dy <= 4; dy++) if (ba.GetBlock(cell.AddCopy(dx, dy, dz)).Id != 0) blocks++;
            report.Add($"{row}.{col} {Props.WideProps.BasePath(picks[i])}: {(placed ? $"{blocks} blocks" : "refused " + failure)}");
        }
        player.WorldData.CurrentGameMode = mode;
        player.Entity.TeleportToDouble(at.X + 0.5, at.Y, at.Z + 0.5);
        string line = $"smalltest widegallery: {picks.Count} props, {(picks.Count + GalleryPerRow - 1) / GalleryPerRow} rows; " + string.Join("; ", report);
        sapi.Logger.Notification(line);
        return TextCommandResult.Success(line);
    }

    /// <summary><c>smalltest widelook &lt;n&gt;</c>: stands the caller south of the gallery's nth prop, a little raised, looking north at it.</summary>
    private TextCommandResult SmallWideLook(IServerPlayer player, int n)
    {
        if (player?.Entity == null || galleryOrigin == null) return TextCommandResult.Error("smalltest widegallery first");
        n = Math.Max(0, n);
        int col = n % GalleryPerRow, row = n / GalleryPerRow;
        player.Entity.TeleportToDouble(galleryOrigin.X - GalleryStep * (GalleryPerRow - 1) / 2 + GalleryStep * col + 0.5, galleryOrigin.Y + 3, galleryOrigin.Z - 6 - GalleryStep * row + 5.5);
        return TextCommandResult.Success($"smalltest widelook: prop {n}");
    }

    private TextCommandResult SmallTurn()
    {
        int turning = 0, turnedForms = 0, sideOnly = 0, own = 0;
        var examples = new List<string>();
        var neither = new SortedDictionary<string, int>();
        foreach (Block block in sapi.World.Blocks)
        {
            if (block?.Code == null || block.Code.Domain != "backrooms" || block.Variant == null) continue;
            bool sided = block.Variant.ContainsKey("side") || block.Variant.ContainsKey("axis");
            if (!sided) continue;
            if (block.BlockBehaviors?.OfType<Props.BlockBehaviorTurnToPlacer>().Any() == true)
            {
                turning++;
                if (block.Variant.TryGetValue("side", out string side) ? side == "north" : block.Variant["axis"] == "we") turnedForms++;
                if (examples.Count < 4 && turning % 150 == 1) examples.Add(block.Code.Path);
            }
            else if (block.BlockBehaviors?.Any(b => b is BlockBehaviorHorizontalOrientable or Salvage.BlockBehaviorDismantle) == true) own++;
            else
            {
                sideOnly++;
                string why = block.GetType().Name + " " + string.Join("+", (block.BlockBehaviors ?? Array.Empty<BlockBehavior>()).Select(b => b.GetType().Name));
                neither[why] = neither.GetValueOrDefault(why) + 1;
            }
        }
        string line = $"smalltest turn: {turning} blocks ({turnedForms} of them north or we forms) turn to face whoever sets them down (e.g. {string.Join(", ", examples)}); {own} blocks turn by their own orientable or take-whole behaviour; {sideOnly} turned blocks do neither (their own block code places them, or their turned forms are not all there: {string.Join("; ", neither.Select(k => $"{k.Key} {k.Value}"))})";
        sapi.Logger.Notification("[backrooms] " + line);
        return TextCommandResult.Success(line);
    }

    /// <summary>What the creative inventory gained (<see cref="Props.CreativeFormsSystem"/>) and how many tall props set down whole; the full list goes to the log.</summary>
    private TextCommandResult SmallForms()
    {
        var added = Props.CreativeFormsSystem.Added;
        var byFamily = added.GroupBy(c => c.Split('-')[0]).OrderByDescending(g => g.Count()).Take(12).Select(g => $"{g.Key} {g.Count()}");
        sapi.Logger.Notification("[backrooms] smalltest forms list: " + string.Join(" ", added));
        sapi.Logger.Notification("[backrooms] smalltest forms skipped: " + string.Join(", ", Props.CreativeFormsSystem.Skipped));
        string line = $"smalltest forms: {added.Count} more forms in the creative inventory (by first code part: {string.Join(", ", byFamily)}); {Props.CreativeFormsSystem.Skipped.Count} families with too many looks left as they were; {Props.TurnToPlacerSystem.Stacking} lower blocks set a tall prop down whole (of {Props.TurnToPlacerSystem.Given} that turn or stack)";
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

    /// <summary>The water class a container stack holds (stack attribute, absent is 0 = clean).</summary>
    private static int WaterClassOf(ItemStack s) => s.Attributes.GetInt(VanillaDrinks.ClassKey, 0);

    private TextCommandResult SmallPour()
    {
        var bowl = sapi.World.GetBlock(new AssetLocation("game", "bowl-blue-fired")) as BlockLiquidContainerBase;
        var bucket = sapi.World.GetBlock(new AssetLocation("game", "woodbucket")) as BlockLiquidContainerBase;
        var jug = sapi.World.GetBlock(new AssetLocation("game", "jug-blue-fired")) as BlockLiquidContainerBase;
        Item water = sapi.World.GetItem(new AssetLocation("game", "waterportion"));
        Entity dummy = sapi.World.LoadedEntities.Values.FirstOrDefault(e => e is EntityAgent && e.Alive);
        if (bowl == null || bucket == null || jug == null || water == null || dummy == null) return TextCommandResult.Error("needs bowl-blue-fired, woodbucket, jug-blue-fired, waterportion and some living entity");
        if (!Backrooms.Needs.Needs.ThirstOn(sapi.World)) return TextCommandResult.Error("thirst is off in this world");
        var report = new System.Text.StringBuilder("smalltest pour:");
        int fails = 0;
        void Check(string name, int got, int want)
        {
            report.Append($" [{(got == want ? "ok" : "FAIL")} {name}: {got} want {want}]");
            if (got != want) fails++;
        }
        ItemStack Full(BlockLiquidContainerBase block, int cls)
        {
            var st = new ItemStack(block);
            block.TryPutLiquid(st, new ItemStack(water, 100000), block.CapacityLitres);
            if (cls != 0) st.Attributes.SetInt(VanillaDrinks.ClassKey, cls);
            return st;
        }
        // The game's pour: take from the source, put into the sink (also the other way round: put the content read from the source, then take)
        int Pour(BlockLiquidContainerBase from, ItemStack src, BlockLiquidContainerBase to, ItemStack dst, float litres)
        {
            ItemStack content = from.GetContent(src);
            int moved = to.TryPutLiquid(dst, content, litres);
            if (moved > 0) from.TryTakeContent(src, moved);
            return moved;
        }
        // 1. a foul bucket into an empty bowl, a jug and a bowl that held something else
        ItemStack b = Full(bucket, (int)WaterKind.Foul), bw = new ItemStack(bowl);
        Pour(bucket, b, bowl, bw, 1f);
        Check("foul bucket into empty bowl", WaterClassOf(bw), (int)WaterKind.Foul);
        Check("bucket keeps its class while it holds water", WaterClassOf(b), (int)WaterKind.Foul);
        // 2. mixing takes the worse
        ItemStack tainted = Full(bowl, (int)WaterKind.Tainted), salt = Full(jug, (int)WaterKind.Salt), clean = Full(bowl, 0);
        ItemStack jugDst = new ItemStack(jug);
        Pour(bowl, tainted, jug, jugDst, 1f);
        Check("tainted bowl into empty jug", WaterClassOf(jugDst), (int)WaterKind.Tainted);
        Pour(jug, salt, jug, jugDst, 1f);
        Check("salt into tainted jug (salt is worse)", WaterClassOf(jugDst), (int)WaterKind.Salt);
        Pour(bowl, clean, jug, jugDst, 1f);
        Check("clean into salt jug stays salt", WaterClassOf(jugDst), (int)WaterKind.Salt);
        var dirty = Full(bucket, (int)WaterKind.Tainted);
        var cleanBowl = Full(bowl, 0);
        bowl.TryTakeContent(cleanBowl, 1); // (some of it)
        Pour(bucket, dirty, bowl, cleanBowl, 1f);
        Check("tainted into a half-full clean bowl", WaterClassOf(cleanBowl), (int)WaterKind.Tainted);
        // 3. clean into an empty container leaves no class; an emptied container forgets its class
        ItemStack e = new ItemStack(bowl);
        Pour(bowl, Full(bowl, 0), bowl, e, 1f);
        Check("clean into empty bowl", WaterClassOf(e), 0);
        ItemStack f = Full(bowl, (int)WaterKind.Foul);
        bowl.TryTakeContent(f, bowl.GetContent(f).StackSize);
        Check("emptied bowl forgets its class", WaterClassOf(f), 0);
        // 4. a bowl filled from a stack of bowls (the game splits one off and fills that): it takes the water block's class
        FieldInfo fk = typeof(VanillaDrinks).GetField("fillKind", BindingFlags.Static | BindingFlags.NonPublic);
        fk.SetValue(null, (int)WaterKind.Tainted + 1);
        var stackOf3 = new DummySlot(new ItemStack(bowl, 3));
        ItemStack split = null;
        bowl.SplitStackAndPerformAction(dummy, stackOf3, st => { split = st; return bowl.TryPutLiquid(st, new ItemStack(water, 999999), bowl.CapacityLitres); });
        fk.SetValue(null, 0);
        Check("bowl split off a stack, filled from tainted water", split == null ? -1 : WaterClassOf(split), (int)WaterKind.Tainted);
        Check("the bowls left in the stack are untouched", WaterClassOf(stackOf3.Itemstack), 0);
        // 5. a split-off bowl poured from a foul bucket
        var stack2 = new DummySlot(new ItemStack(bowl, 2));
        ItemStack split2 = null;
        ItemStack fb = Full(bucket, (int)WaterKind.Foul);
        bowl.SplitStackAndPerformAction(dummy, stack2, st => { split2 = st; return Pour(bucket, fb, bowl, st, 1f); });
        Check("bowl split off a stack, poured from a foul bucket", split2 == null ? -1 : WaterClassOf(split2), (int)WaterKind.Foul);
        string result = report + (fails == 0 ? " ALL OK" : $" {fails} FAILED");
        sapi.Logger.Notification("[backrooms] " + result);
        return TextCommandResult.Success(result);
    }

    /// <summary>The water class of a container set down in the world, by what a bowl filled from it ends up holding (the game's own route:
    /// the content read from the block, put into the held container, taken from the block).</summary>
    private int PlacedBowlClass(BlockLiquidContainerBase placed, BlockPos pos, bool takeIt, out ItemStack bowlStack)
    {
        var bowl = sapi.World.GetBlock(new AssetLocation("game", "bowl-blue-fired")) as BlockLiquidContainerBase;
        bowlStack = new ItemStack(bowl);
        ItemStack content = placed.GetContent(pos);
        int moved = bowl.TryPutLiquid(bowlStack, content, 1f);
        if (moved > 0 && takeIt) placed.TryTakeContent(pos, moved);
        return WaterClassOf(bowlStack);
    }

    /// <summary>The first living entity: the straw dummy that searches in the tests.</summary>
    private Entity SearchActor() => sapi.World.LoadedEntities.Values.FirstOrDefault(e => e is EntityAgent && e.Alive);

    private TextCommandResult SmallSearch(string phase, int x, int z, string yText)
    {
        var search = sapi.ModLoader.GetModSystem<Backrooms.Salvage.SearchSystem>();
        if (search == null) return TextCommandResult.Error("no search system");
        var report = new System.Text.StringBuilder("smalltest search:");
        int fails = 0;
        void Check(string name, bool ok, string extra = "")
        {
            report.Append($" [{(ok ? "ok" : "FAIL")} {name}{extra}]");
            if (!ok) fails++;
        }
        IBlockAccessor ba = sapi.World.BlockAccessor;
        if (phase == "check")
        {
            if (!int.TryParse(yText, out int y)) return TextCommandResult.Error("check needs x z y");
            var pos = new BlockPos(x, y, z);
            if (ba.GetChunkAtBlockPos(pos) == null)
            {
                sapi.WorldManager.LoadChunkColumn(x >> 5, z >> 5, true);
                return TextCommandResult.Success("smalltest search: the chunk is loading; try again in a moment");
            }
            Block there = ba.GetBlock(pos);
            Check("the dresser is still there", there.Code?.Path.StartsWith("dresser") == true, " (" + there.Code + ")");
            Check("it is still searched after a restart", search.IsSearched(pos, there));
            report.Append(fails == 0 ? " ALL OK" : " FAILED");
            return TextCommandResult.Success(report.ToString());
        }
        Entity actor = SearchActor();
        if (actor == null) return TextCommandResult.Error("needs some living entity (place a dummy)");
        BlockPos at = actor.Pos.AsBlockPos.AddCopy(3, 0, 2);  // (clear of the row 'placed set' leaves full for the restart)
        Vec3d Centre(BlockPos p) => p.ToVec3d().Add(0.5, 0.5, 0.5);
        Block Get(string code) => sapi.World.GetBlock(new AssetLocation("backrooms", code));
        Block fridge = Get("fridge-north"), ajar = Get("fridgeajar-north"), dresser = Get("dresser-north");
        if (fridge == null || ajar == null || dresser == null) return TextCommandResult.Error("needs fridge-north, fridgeajar-north and dresser-north");
        string[] materialCodes = { "backrooms:metalbracket", "backrooms:scrapwire" };

        // 1. A fridge: searched, it gives food and becomes the fridge ajar; searched again, nothing left; broken, only its materials
        var given = new List<ItemStack>();
        Backrooms.Salvage.SearchSystem.Outcome first = Backrooms.Salvage.SearchSystem.Outcome.NotSearchable;
        for (int i = 0; i < 60 && first != Backrooms.Salvage.SearchSystem.Outcome.Found; i++)
        {
            given.Clear();
            ba.SetBlock(fridge.Id, at);
            first = search.Search(at, actor, null, st => { st.StackSize = 0; return true; }, given);
        }
        Check("a searched fridge gives food", first == Backrooms.Salvage.SearchSystem.Outcome.Found, " (" + string.Join(", ", given.Select(g => g.StackSize + " " + g.Collectible.Code.ToShortString())) + ")");
        Check("the fridge became the fridge ajar", ba.GetBlock(at).Id == ajar.Id, " (" + ba.GetBlock(at).Code + ")");
        Check("it gave none of its materials", given.All(g => !materialCodes.Contains(g.Collectible.Code.ToString())));
        Check("searched again: nothing left", search.Search(at, actor, null, _ => true) == Backrooms.Salvage.SearchSystem.Outcome.AlreadySearched);
        int stray = 0, rolls = 300;
        long materials = 0;
        for (int i = 0; i < rolls; i++)
            foreach (ItemStack st in ajar.GetDrops(sapi.World, at, null, 1f) ?? Array.Empty<ItemStack>())
            {
                if (materialCodes.Contains(st.Collectible.Code.ToString())) materials += st.StackSize; else stray++;
            }
        Check("broken after, it gives only materials", stray == 0 && materials > 0, $" ({materials} materials, {stray} other stacks in {rolls} breaks)");

        // 2. A dresser (0.707.7: it has an emptied block, the bare dresser): becomes it, remembered; it gives only materials broken
        Block dresserBare = Get("dresserbare-north");
        if (dresserBare == null) return TextCommandResult.Error("needs dresserbare-north");
        BlockPos dpos = at.AddCopy(1, 0, 0);
        int before = search.RememberedCount;
        var dgiven = new List<ItemStack>();
        ba.SetBlock(dresser.Id, dpos);
        var d1 = search.Search(dpos, actor, null, st => { st.StackSize = 0; return true; }, dgiven);
        Check("a dresser is searched", d1 is Backrooms.Salvage.SearchSystem.Outcome.Found or Backrooms.Salvage.SearchSystem.Outcome.FoundNothing, " (" + d1 + ")");
        Check("it becomes the bare dresser and its place is remembered", ba.GetBlock(dpos).Id == dresserBare.Id && search.RememberedCount == before + 1, " (" + ba.GetBlock(dpos).Code + ")");
        Check("searched again: nothing left", search.Search(dpos, actor, null, _ => true) == Backrooms.Salvage.SearchSystem.Outcome.AlreadySearched);
        int dstray = 0; long dmat = 0;
        for (int i = 0; i < rolls; i++)
            foreach (ItemStack st in dresserBare.GetDrops(sapi.World, dpos, null, 1f) ?? Array.Empty<ItemStack>())
                if (st.Collectible.Code.ToString() == "game:cloth-plain") dmat += st.StackSize; else dstray++;
        Check("a searched dresser breaks into its cloth only", dstray == 0 && dmat > 0, $" ({dmat} cloth, {dstray} other stacks in {rolls} breaks)");
        // (A fresh one, same block, further along: an unsearched dresser still gives its loot as before)
        BlockPos fresh = at.AddCopy(2, 0, 0);
        ba.SetBlock(dresser.Id, fresh);
        int loot = 0;
        for (int i = 0; i < rolls; i++)
            foreach (ItemStack st in dresser.GetDrops(sapi.World, fresh, null, 1f) ?? Array.Empty<ItemStack>())
                if (st.Collectible.Code.ToString() != "game:cloth-plain") loot++;
        Check("an unsearched dresser breaks into everything as before", loot > 0, $" ({loot} loot stacks in {rolls} breaks)");

        // 3. A full inventory: what does not fit falls at the searcher's feet
        BlockPos fpos = at.AddCopy(3, 0, 0);
        int seen = 0;
        var fgiven = new List<ItemStack>();
        for (int i = 0; i < 60 && seen == 0; i++)
        {
            fgiven.Clear();
            ba.SetBlock(fridge.Id, fpos);
            int items0 = sapi.World.GetEntitiesAround(actor.Pos.XYZ, 1.2f, 2, e => e is EntityItem).Length;
            search.Search(fpos, actor, null, _ => false, fgiven);
            int items1 = sapi.World.GetEntitiesAround(actor.Pos.XYZ, 1.2f, 2, e => e is EntityItem).Length;
            seen = fgiven.Count > 0 ? items1 - items0 : 0;
            if (fgiven.Count > 0 && seen <= 0) break;
        }
        Check("with no room, the loot drops at the searcher's feet", seen > 0 && fgiven.Count > 0, $" ({fgiven.Count} stacks found, {seen} item entities set down)");
        Check("the prop stays, emptied, all the same", ba.GetBlock(fpos).Id == ajar.Id);

        // 4. An unsearched fridge breaks as before: its food and its materials
        long food = 0, mats = 0;
        for (int i = 0; i < rolls; i++)
            foreach (ItemStack st in fridge.GetDrops(sapi.World, Centre(fpos).AsBlockPos, null, 1f) ?? Array.Empty<ItemStack>())
                if (materialCodes.Contains(st.Collectible.Code.ToString())) mats += st.StackSize; else food += st.StackSize;
        Check("an unsearched fridge breaks into food and materials", food > 0 && mats > 0, $" ({food} food, {mats} materials in {rolls} breaks)");

        // 5. A kitchen cabinet the world made stripped: its leftovers (what breaking it gives) can be searched once, then nothing; unsearched, breaking it gives them
        Block cabinet = Get("kitchencabinet-north"), bare = Get("kitchencabinetbare-north");
        if (cabinet == null || bare == null) return TextCommandResult.Error("needs kitchencabinet-north and kitchencabinetbare-north");
        BlockPos bpos = at.AddCopy(4, 0, 0);
        ba.SetBlock(bare.Id, bpos);
        long bareLoot = 0;
        for (int i = 0; i < rolls; i++)
            foreach (ItemStack st in bare.GetDrops(sapi.World, bpos, null, 1f) ?? Array.Empty<ItemStack>()) bareLoot += st.StackSize;
        Check("an unsearched stripped cabinet still breaks into its leftovers", bareLoot > 0, $" ({bareLoot} items in {rolls} breaks)");
        var bgiven = new List<ItemStack>();
        var bout = Backrooms.Salvage.SearchSystem.Outcome.NotSearchable;
        for (int i = 0; i < 80 && bout != Backrooms.Salvage.SearchSystem.Outcome.Found; i++)
        {
            // (a fresh spot each try: a search that rolled nothing is remembered where it was, and that spot is done)
            bgiven.Clear();
            bpos = at.AddCopy(4 + i % 8, 2 + i / 8, 3);
            ba.SetBlock(bare.Id, bpos);
            bout = search.Search(bpos, actor, null, st => { st.StackSize = 0; return true; }, bgiven);
        }
        Check("a stripped cabinet is searched once for its leftovers", bout == Backrooms.Salvage.SearchSystem.Outcome.Found && ba.GetBlock(bpos).Id == bare.Id, " (" + string.Join(", ", bgiven.Select(g => g.StackSize + " " + g.Collectible.Code.ToShortString())) + ")");
        Check("and then there is nothing left", search.Search(bpos, actor, null, _ => true) == Backrooms.Salvage.SearchSystem.Outcome.AlreadySearched);
        long bareAfter = 0;
        for (int i = 0; i < rolls; i++)
            foreach (ItemStack st in bare.GetDrops(sapi.World, bpos, null, 1f) ?? Array.Empty<ItemStack>()) bareAfter++;
        Check("a searched stripped cabinet breaks into nothing more", bareAfter == 0, $" ({bareAfter} stacks in {rolls} breaks)");
        // A full cabinet a player searches: its loot (knife, candle, seeds too) once, it becomes the bare cabinet, searched, and breaks into no more
        BlockPos cpos = at.AddCopy(4, 0, 1);
        var cgiven = new List<ItemStack>();
        var cout = Backrooms.Salvage.SearchSystem.Outcome.NotSearchable;
        for (int i = 0; i < 80 && cout != Backrooms.Salvage.SearchSystem.Outcome.Found; i++)
        {
            cgiven.Clear();
            ba.SetBlock(cabinet.Id, cpos);
            cout = search.Search(cpos, actor, null, st => { st.StackSize = 0; return true; }, cgiven);
        }
        Check("a full cabinet searched gives its loot", cout == Backrooms.Salvage.SearchSystem.Outcome.Found, " (" + string.Join(", ", cgiven.Select(g => g.StackSize + " " + g.Collectible.Code.ToShortString())) + ")");
        Check("it became the bare cabinet", ba.GetBlock(cpos).Id == bare.Id);
        Check("searched again: nothing left", search.Search(cpos, actor, null, _ => true) == Backrooms.Salvage.SearchSystem.Outcome.AlreadySearched);
        long cafter = 0;
        for (int i = 0; i < rolls; i++)
            foreach (ItemStack st in bare.GetDrops(sapi.World, cpos, null, 1f) ?? Array.Empty<ItemStack>()) cafter++;
        Check("broken after, the knife, candle and seeds do not come twice", cafter == 0, $" ({cafter} stacks in {rolls} breaks)");

        // 6. Level 188's wardrobe, searched by its lower half (the clothes are there): the upper half, with nothing of its own
        // to find, goes bare with it; the Basement's floor junk is not searched (breaking it picks it up)
        Block wLower = Get("l188-wardrobe-lower-north"), wUpper = Get("l188-wardrobe-upper-north");
        Block wLowerBare = Get("l188-wardrobebare-lower-north"), wUpperBare = Get("l188-wardrobebare-upper-north");
        if (wLower == null || wUpper == null || wLowerBare == null || wUpperBare == null) return TextCommandResult.Error("needs the l188 wardrobe and its bare parts");
        BlockPos wpos = at.AddCopy(6, 0, 0);
        var wout = Backrooms.Salvage.SearchSystem.Outcome.NotSearchable;
        for (int i = 0; i < 80 && wout != Backrooms.Salvage.SearchSystem.Outcome.Found; i++)
        {
            ba.SetBlock(wLower.Id, wpos);
            ba.SetBlock(wUpper.Id, wpos.UpCopy());
            wout = search.Search(wpos, actor, null, st => { st.StackSize = 0; return true; });
        }
        Check("a wardrobe searched by its lower half", wout == Backrooms.Salvage.SearchSystem.Outcome.Found, " (" + wout + ")");
        Check("its lower half is bare", ba.GetBlock(wpos).Id == wLowerBare.Id, " (" + ba.GetBlock(wpos).Code + ")");
        Check("and its upper half went with it", ba.GetBlock(wpos.UpCopy()).Id == wUpperBare.Id, " (" + ba.GetBlock(wpos.UpCopy()).Code + ")");
        ba.SetBlock(wUpper.Id, wpos.UpCopy());
        Check("the upper half alone is not searched", search.Search(wpos.UpCopy(), actor, null, _ => true) == Backrooms.Salvage.SearchSystem.Outcome.NotSearchable);
        ba.SetBlock(0, wpos.UpCopy());
        Block junk = Get("basement-junk-crowbar-north");
        Check("the Basement's floor junk is not searched", junk != null && !search.Knows(junk));

        // 7. The one that stays for a restart
        if (phase == "set")
        {
            BlockPos keep = at.AddCopy(5, 0, 0);
            ba.SetBlock(dresser.Id, keep);
            search.Search(keep, actor, null, st => { st.StackSize = 0; return true; });
            Check("a dresser is left searched", search.IsSearched(keep, ba.GetBlock(keep)));
            search.ReloadForTest();
            Check("and is read back from the save data", search.IsSearched(keep, ba.GetBlock(keep)));
            report.Append($" set at {keep.X} {keep.Z} {keep.Y};");
        }
        report.Append(fails == 0 ? " ALL OK" : " FAILED");
        return TextCommandResult.Success(report.ToString());
    }

    /// <summary>
    /// A survival player with <paramref name="held"/> in hand, as far as drops and the cache extras ask: the game's own class with
    /// nothing but a hotbar and a game mode, known to no server and saved nowhere. (Not a proxy: IPlayer has a member that
    /// no other assembly can implement.)
    /// </summary>
    private IServerPlayer StubPlayer(ItemSlot held)
    {
        const string uid = "smalltest";
        void Set(object on, string field, object value) =>
            on.GetType().GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(on, value);
        var player = (ServerPlayer)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ServerPlayer));
        var data = (ServerWorldPlayerData)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ServerWorldPlayerData));
        Set(data, "PlayerUID", uid);
        data.GameMode = EnumGameMode.Survival;
        Set(data, "connected", true);  // (else the game calls it a spectator)
        var hotbar = new DummyInventory(sapi, 12);
        hotbar[0].Itemstack = held.Itemstack;
        var inventories = new Vintagestory.API.Datastructures.OrderedDictionary<string, InventoryBase> { ["hotbar-" + uid] = hotbar };
        Set(player, "worlddata", data);
        Set(player, "inventoryMgr", new ServerPlayerInventoryManager(inventories, player, null));
        return player;
    }

    private TextCommandResult SmallFixes()
    {
        var search = sapi.ModLoader.GetModSystem<Backrooms.Salvage.SearchSystem>();
        var rewards = sapi.ModLoader.GetModSystem<Rewards>();
        if (search == null || rewards == null || layout == null) return TextCommandResult.Error("This is not a Backrooms world");
        Entity actor = SearchActor();
        if (actor == null) return TextCommandResult.Error("needs some living entity (place a dummy)");
        var report = new System.Text.StringBuilder("smalltest fixes:");
        int fails = 0;
        void Check(string name, bool ok, string extra = "")
        {
            report.Append($" [{(ok ? "ok" : "FAIL")} {name}{extra}]");
            if (!ok) fails++;
        }
        IBlockAccessor ba = sapi.World.BlockAccessor;
        Block Get(string code) => sapi.World.GetBlock(new AssetLocation("backrooms", code));
        Block cabinet = Get("kitchencabinet-north"), bare = Get("kitchencabinetbare-north"), gift = Get("fun-gift-blue-small");
        Item sawItem = sapi.World.GetItem(new AssetLocation("game", "saw-copper"));
        if (cabinet == null || bare == null || gift == null || sawItem == null) return TextCommandResult.Error("needs kitchencabinet-north, kitchencabinetbare-north, fun-gift-blue-small and saw-copper");
        var saw = new DummySlot(new ItemStack(sawItem));
        var empty = new DummySlot();
        IServerPlayer sawing = StubPlayer(saw), barehanded = StubPlayer(empty);
        BlockPos at = actor.Pos.AsBlockPos.AddCopy(3, 0, -4);
        bool Piece(ItemStack[] drops, Block piece) => drops != null && drops.Length == 1 && drops[0].StackSize == 1 && drops[0].Collectible.Code.Equals(piece.Code);

        // (A position in a level whose Class scales food: drops and cache extras are asked there without loading it)
        BlockPos deep = null;
        for (int i = 1; i <= 2000 && deep == null; i++)
        {
            int x = at.X + (i % 2 == 0 ? 1 : -1) * (i / 2) * 256, z = at.Z + (i % 7 - 3) * 512;
            if (Backrooms.Salvage.ScarcitySystem.ClassScale(sapi.World, x, z) < 1f) deep = new BlockPos(x, at.Y, z);
        }
        if (deep == null) return TextCommandResult.Error("found no level with a Class food scale");

        // 1. Sawn whole where drops are scaled: the piece and nothing else
        int rolls = 200, whole = 0, more = 0;
        for (int i = 0; i < rolls; i++)
        {
            if (Piece(cabinet.GetDrops(sapi.World, deep, sawing), cabinet)) whole++;
            more += (cabinet.GetDrops(sapi.World, deep, barehanded) ?? Array.Empty<ItemStack>()).Length;
        }
        Check("sawn in a scaled level, a full cabinet gives itself only", whole == rolls, $" ({whole} of {rolls})");
        Check("bare-handed it still gives its drops there", more > 0, $" ({more} stacks)");

        // 2. Cache extras: none for a piece sawn whole (also with a saw that broke on that use), some for one broken
        int sawn = 0, lastUse = 0, broken = 0;
        for (int i = 0; i < 400; i++)
        {
            rewards.Breaking(cabinet, saw, deep);
            rewards.PayBreak(sawing, cabinet.Id, deep, (_, _) => sawn++);
            rewards.Breaking(cabinet, saw, deep);
            rewards.PayBreak(barehanded, cabinet.Id, deep, (_, _) => lastUse++);
            rewards.Breaking(cabinet, empty, deep);
            rewards.PayBreak(barehanded, cabinet.Id, deep, (_, _) => broken++);
        }
        Check("no extras for a cache sawn whole", sawn == 0, $" ({sawn})");
        Check("nor when the saw broke doing it", lastUse == 0, $" ({lastUse})");
        Check("a cache broken by hand still pays extras", broken > 0, $" ({broken})");

        // 3. A stripped cabinet set down by a player counts as searched and saws whole; one the world set does not
        BlockPos mine = at.AddCopy(0, 0, -1), worlds = at.AddCopy(1, 0, -1);
        ba.SetBlock(bare.Id, mine);
        ba.SetBlock(bare.Id, worlds);
        search.OnPlacedBlock(sawing, 0, new BlockSelection { Position = mine }, new ItemStack(bare));
        Check("a stripped cabinet set down has nothing to find", search.NothingToFind(mine, bare));
        Check("and a search of it gives nothing", search.Search(mine, actor, null, _ => true) == Backrooms.Salvage.SearchSystem.Outcome.AlreadySearched);
        Check("and it still saws away whole", Piece(bare.GetDrops(sapi.World, mine, sawing), bare));
        Check("one the world set down can still be searched", !search.NothingToFind(worlds, bare));
        ba.SetBlock(0, mine);
        ba.SetBlock(0, worlds);

        // 4. A popper gift searched: one bang, nothing in it, and the opened box does not bang again
        BlockPos pop = null;
        for (int i = 0; i < 400 && pop == null; i++)
        {
            BlockPos p = at.AddCopy(i % 20, 3 + i / 20, -2);
            if (Regions.BlockFunGift.IsPopper(p)) pop = p;
        }
        if (pop == null) Check("a popper position was found", false);
        else
        {
            ba.SetBlock(gift.Id, pop);
            var given = new List<ItemStack>();
            int bangs = Regions.BlockFunGift.Bangs;
            var outcome = search.Search(pop, actor, null, _ => true, given);
            Check("a searched popper bangs and gives nothing", Regions.BlockFunGift.Bangs == bangs + 1 && given.Count == 0 && outcome == Backrooms.Salvage.SearchSystem.Outcome.FoundNothing, $" ({Regions.BlockFunGift.Bangs - bangs} bangs, {given.Count} stacks, {outcome})");
            Block open = ba.GetBlock(pop);
            Check("it stands opened", open.Code.Path.StartsWith("fun-giftopen"), " (" + open.Code + ")");
            open.OnBlockBroken(sapi.World, pop, null);
            Check("broken after, it does not bang again", Regions.BlockFunGift.Bangs == bangs + 1, $" ({Regions.BlockFunGift.Bangs - bangs} bangs)");
        }

        // 5. A drink from a stack of filled bowls, clean and foul: the water bar moves by a portion, the others stay full
        var bowl = sapi.World.GetBlock(new AssetLocation("game", "bowl-blue-fired")) as BlockLiquidContainerBase;
        Item water = sapi.World.GetItem(new AssetLocation("game", "waterportion"));
        if (bowl == null || water == null || actor is not EntityAgent agent || !Backrooms.Needs.Needs.ThirstOn(sapi.World))
            Check("thirst, a bowl and water are there to drink with", false);
        else
        {
            MethodInfo stop = typeof(BlockLiquidContainerBase).GetMethod("tryEatStop", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (var (kind, perLitre) in new[] { (WaterKind.Clean, WaterClass.CleanHydration), (WaterKind.Foul, WaterClass.FoulHydration) })
            {
                var one = new ItemStack(bowl);
                bowl.TryPutLiquid(one, new ItemStack(water, 100000), bowl.CapacityLitres);
                if (kind != WaterKind.Clean) one.Attributes.SetInt(VanillaDrinks.ClassKey, (int)kind);
                float full = bowl.GetCurrentLitres(one), expected = (float)(perLitre * Math.Min(full, bowl.DrinkPortionSize));
                one.StackSize = 4;
                var slot = new DummySlot(one);
                Backrooms.Needs.Needs.SetHydration(actor, 750);
                stop.Invoke(bowl, new object[] { 1f, slot, agent });
                float change = Backrooms.Needs.Needs.Hydration(actor) - 750;
                Check($"a {kind.ToString().ToLowerInvariant()} bowl from a stack of 4", Math.Abs(change - expected) < 0.5f && slot.Itemstack.StackSize == 3
                    && Math.Abs(bowl.GetCurrentLitres(slot.Itemstack) - full) < 0.001f && WaterClassOf(slot.Itemstack) == (kind == WaterKind.Clean ? 0 : (int)kind),
                    string.Create(CultureInfo.InvariantCulture, $" (water bar {change:0.#} want {expected:0.#}, {slot.Itemstack.StackSize} left)"));
            }
        }

        string result = report + (fails == 0 ? " ALL OK" : $" {fails} FAILED");
        sapi.Logger.Notification("[backrooms] " + result);
        return TextCommandResult.Success(result);
    }

    private TextCommandResult SmallPlaced(string phase, int x, int z, string yText)
    {
        var bowl = sapi.World.GetBlock(new AssetLocation("game", "bowl-blue-fired")) as BlockLiquidContainerBase;
        var bucket = sapi.World.GetBlock(new AssetLocation("game", "woodbucket")) as BlockLiquidContainerBase;
        var barrel = sapi.World.GetBlock(new AssetLocation("game", "barrel")) as BlockLiquidContainerBase;
        Item water = sapi.World.GetItem(new AssetLocation("game", "waterportion"));
        if (bowl == null || bucket == null || barrel == null || water == null) return TextCommandResult.Error("needs bowl-blue-fired, woodbucket, barrel and waterportion");
        if (!Backrooms.Needs.Needs.ThirstOn(sapi.World)) return TextCommandResult.Error("thirst is off in this world");
        var report = new System.Text.StringBuilder("smalltest placed:");
        int fails = 0;
        void Check(string name, int got, int want)
        {
            report.Append($" [{(got == want ? "ok" : "FAIL")} {name}: {got} want {want}]");
            if (got != want) fails++;
        }
        ItemStack Held(BlockLiquidContainerBase block, int cls)
        {
            var st = new ItemStack(block);
            block.TryPutLiquid(st, new ItemStack(water, 100000), block.CapacityLitres);
            if (cls != 0) st.Attributes.SetInt(VanillaDrinks.ClassKey, cls);
            return st;
        }
        // The game's pour of a held container into a set-down one, and back out (BlockLiquidContainerBase.OnHeldInteractStep)
        int PourIn(BlockLiquidContainerBase held, ItemStack stack, BlockLiquidContainerBase placed, BlockPos pos, float litres)
        {
            int moved = placed.TryPutLiquid(pos, held.GetContent(stack), litres);
            if (moved > 0) held.TryTakeContent(stack, moved);
            return moved;
        }
        int Tainted = (int)WaterKind.Tainted, Foul = (int)WaterKind.Foul;
        if (phase == "set")
        {
            Entity dummy = sapi.World.LoadedEntities.Values.FirstOrDefault(e => e is EntityAgent && e.Alive);
            if (dummy == null) return TextCommandResult.Error("needs some living entity (place a dummy)");
            BlockPos at = dummy.Pos.AsBlockPos.AddCopy(3, 0, 0);
            BlockPos[] spots = { at, at.AddCopy(1, 0, 0), at.AddCopy(2, 0, 0), at.AddCopy(3, 0, 0), at.AddCopy(4, 0, 0) };
            var blocks = new[] { barrel, barrel, bucket, barrel, barrel };
            for (int i = 0; i < spots.Length; i++)
            {
                sapi.World.BlockAccessor.SetBlock(blocks[i].Id, spots[i]);
                if (sapi.World.BlockAccessor.GetBlockEntity(spots[i]) == null) return TextCommandResult.Error("no block entity at " + spots[i]);
            }
            // 0: tainted into a barrel, out into a bowl; 1: clean in, clean out; 2: foul into a set-down bucket
            ItemStack tb = Held(bowl, Tainted);
            PourIn(bowl, tb, barrel, spots[0], 1f);
            Check("tainted barrel into a bowl", PlacedBowlClass(barrel, spots[0], false, out _), Tainted);
            PourIn(bowl, Held(bowl, 0), barrel, spots[1], 1f);
            Check("clean bowl into a barrel, out again", PlacedBowlClass(barrel, spots[1], false, out _), 0);
            PourIn(bucket, Held(bucket, Foul), bucket, spots[2], 5f);
            Check("foul bucket into a set-down bucket, out into a bowl", PlacedBowlClass(bucket, spots[2], false, out _), Foul);
            // 3: mixing takes the worse; then empty it, and clean water poured in afterwards is clean
            PourIn(bowl, Held(bowl, 0), barrel, spots[3], 1f);
            PourIn(bowl, Held(bowl, Tainted), barrel, spots[3], 1f);
            Check("tainted into a clean barrel", PlacedBowlClass(barrel, spots[3], false, out _), Tainted);
            PourIn(bowl, Held(bowl, Foul), barrel, spots[3], 1f);
            Check("foul into a tainted barrel", PlacedBowlClass(barrel, spots[3], false, out _), Foul);
            PourIn(bowl, Held(bowl, Tainted), barrel, spots[3], 1f);
            Check("tainted into a foul barrel stays foul", PlacedBowlClass(barrel, spots[3], false, out _), Foul);
            barrel.TryTakeContent(spots[3], barrel.GetContent(spots[3]).StackSize);
            Check("an emptied barrel forgets its class", VanillaDrinks.PlacedClassAt(spots[3]), 0);
            PourIn(bowl, Held(bowl, 0), barrel, spots[3], 1f);
            Check("clean water into the emptied barrel is clean", PlacedBowlClass(barrel, spots[3], false, out _), 0);
            // 4: tainted drained bowl by bowl: the class stays until the last is out, then goes; bowls filled from it are all tainted
            PourIn(bowl, Held(bowl, Tainted), barrel, spots[4], 1f);
            int litres = (int)barrel.GetCurrentLitres(spots[4]);
            Check("some water went in", litres > 0 ? 1 : 0, 1);
            Check("a bowl filled from it takes it out (tainted)", PlacedBowlClass(barrel, spots[4], true, out ItemStack taken) , Tainted);
            Check("the litre is out", (int)barrel.GetCurrentLitres(spots[4]), 0);
            Check("and the barrel forgets", VanillaDrinks.PlacedClassAt(spots[4]), 0);
            // Leave two full for the restart: spots[0] (tainted) and spots[2] (foul bucket), the clean one at spots[1]
            sapi.World.BlockAccessor.SetBlock(0, spots[4]);
            report.Append($" set at {spots[0].X} {spots[0].Z} {spots[0].Y}");
        }
        else if (phase == "check")
        {
            if (!int.TryParse(yText, out int y)) return TextCommandResult.Error("check needs x z y");
            var origin = new BlockPos(x, y, z);
            if (sapi.World.BlockAccessor.GetChunkAtBlockPos(origin) == null)
            {
                sapi.WorldManager.LoadChunkColumn(x / 32, z / 32, true);  // (kept: with no player about it would be let go again before the next try)
                return TextCommandResult.Error("loading the chunk, try again");
            }
            if (sapi.World.BlockAccessor.GetBlockEntity(origin) == null)
                return TextCommandResult.Success("smalltest placed: FAILED, no container at " + origin + " (" + sapi.World.BlockAccessor.GetBlock(origin).Code + ")");
            Check("tainted barrel is tainted after a restart", PlacedBowlClass(barrel, origin, false, out _), Tainted);
            Check("clean barrel is clean after a restart", PlacedBowlClass(barrel, origin.AddCopy(1, 0, 0), false, out _), 0);
            Check("foul bucket is foul after a restart", PlacedBowlClass(bucket, origin.AddCopy(2, 0, 0), false, out _), Foul);
            PourIn(bowl, Held(bowl, Foul), barrel, origin, 1f);
            Check("foul poured in after a restart makes it foul", PlacedBowlClass(barrel, origin, false, out _), Foul);
            // A new barrel where a foul one stood (its entry is stale: no one told us it went) takes the class of what is poured in, not the old one
            sapi.World.BlockAccessor.SetBlock(0, origin);
            sapi.World.BlockAccessor.SetBlock(barrel.Id, origin);
            PourIn(bowl, Held(bowl, 0), barrel, origin, 1f);
            Check("clean water in a new barrel where a foul one stood is clean", PlacedBowlClass(barrel, origin, false, out _), 0);
        }
        else return TextCommandResult.Error("placed set | placed check <x> <z> <y>");
        string result = report + (fails == 0 ? " ALL OK" : $" {fails} FAILED");
        sapi.Logger.Notification("[backrooms] " + result);
        return TextCommandResult.Success(result);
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
