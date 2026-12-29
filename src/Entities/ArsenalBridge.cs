using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Backrooms.Notes;
using Backrooms.Worldgen;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace Backrooms.Entities;

/// <summary>
/// Modern Arsenal (modid <c>modernarsenal</c>, the same author's firearms mod), when it is installed and new enough to
/// answer the bridge (0.500.0-pre.3 on). Both mods talk over the game's event bus, so neither references the other:
/// <list type="bullet">
/// <item><c>modernarsenal:bridge</c>: Backrooms pushes an empty tree and Modern Arsenal fills it in (contract version,
/// its version, its rusted-loot settings, the guns its server owner disabled, the calibers of its corroded rounds). No
/// answer, no loot: an older Modern Arsenal never gets guns in caches that would fire without a sound.</item>
/// <item><c>modernarsenal:noise</c>: Modern Arsenal pushes one per shot (a burst counts as one every half second), per
/// launch and per blast, with its noise radius before its own enclosed-space boost. Here it goes on the noise bus as
/// loudness radius / 32 (a pistol as loud as forcing a door with a pry bar, a heavy rifle nearly three times that), and
/// raises the shooter's noise as anything loud does, so hunters come for it from afar.</item>
/// </list>
/// What the levels give (the user's decisions, docs/design/modernarsenal/plan.md): rusted guns, rusted parts, spent brass
/// and corroded rounds, only from Level 4 down (danger 0.4, as other mods' schematics), and never in Level 15, whose
/// M.E.G. notice says no firearm was ever recovered there. The iron guns, which found parts can restore, from Level 4;
/// steel civilian and police guns from danger 0.74 (Level 8); military rifles very rarely there; the heavy weapons and
/// old grenades only at danger 0.82 (Levels 9, 10, 11, 73, Fun, !). Guns are relics here, washed in from elsewhere:
/// Backrooms adds none of its own. The 9th Road and the city trade a little of it, never guns. One rare folded note,
/// in the deep caches, warns what a shot calls.
/// </summary>
public class ArsenalBridge : ModSystem
{
    public const string ModId = "modernarsenal";
    public const string BridgeEvent = "modernarsenal:bridge", NoiseEvent = "modernarsenal:noise";
    /// <summary>The bridge contract this side speaks.</summary>
    public const int Contract = 1;
    /// <summary>The stack attribute that makes a folded note read a special track (<see cref="NoteSystem.ReadHeld"/>).</summary>
    public const string NoteTrackKey = "backrooms:noteTrack";
    /// <summary>The note's track (tools/gen_notes.py) and its one entry.</summary>
    public const string NoteTrack = "arsenal-shot", NoteKey = "arsenal-1";

    /// <summary>What Modern Arsenal said over the bridge, or null if it did not answer (not installed, or too old).</summary>
    public sealed record Info(int Bridge, string Version, bool RustedLoot, double LootMult, HashSet<string> DisabledGuns, bool Corroded, string[] Calibers,
        bool SimpleAmmo = false, string[] AmmoKeys = null);

    /// <summary>The danger the arsenal loot starts at (Level 4), the steel guns (Level 8) and the heavies and grenades (Level 9 and the like).</summary>
    public const double LootDanger = 0.4, SteelDanger = 0.74, HeavyDanger = 0.82;

    /// <summary>Chances per cache broken (before Modern Arsenal's RustedGunLootMult): a gun (shallower, deeper), a heavy, rusted parts, brass, rounds, grenades, the note.</summary>
    public const double GunChance = 0.0125, DeepGunChance = 0.02, HeavyChance = 0.001, PartChance = 0.02, BrassChance = 0.025,
        RoundsChance = 0.02, GrenadeChance = 0.004, NoteChance = 0.01;

    /// <summary>How far a gun's noise radius goes for one unit of loudness (a Hound hears loudness 1 at 32 blocks).</summary>
    public const double BlocksPerLoudness = 32, MaxLoudness = 3;

    private enum Tier { Iron, Steel, Military }

    /// <summary>The guns a cache may hold, with Modern Arsenal's own rusted-gun weights.</summary>
    private static readonly (string Id, Tier Tier, double Weight)[] Guns =
    {
        ("m1911", Tier.Iron, 18), ("marlin39a", Tier.Iron, 12), ("r870", Tier.Iron, 11), ("win21", Tier.Iron, 6),
        ("m9", Tier.Steel, 18), ("deagle", Tier.Steel, 7), ("mp5", Tier.Steel, 7), ("ump45", Tier.Steel, 7), ("sw27", Tier.Steel, 5),
        ("marlin336", Tier.Steel, 5), ("spas12", Tier.Steel, 4), ("model70", Tier.Steel, 3),
        ("ak47", Tier.Military, 8), ("m4a1", Tier.Military, 4), ("scarh", Tier.Military, 2.5), ("garand", Tier.Military, 2.5), ("thompson", Tier.Military, 2.5),
    };
    /// <summary>The heavy weapons, only at <see cref="HeavyDanger"/>, by their rusted-gun weights.</summary>
    private static readonly (string Id, double Weight)[] Heavies =
    {
        ("m40a3", 2.5), ("m249", 0.8), ("bar", 0.8), ("m79", 0.6), ("barrett", 0.5), ("rpg7", 0.5),
    };
    /// <summary>Calibers by weight (Modern Arsenal's), the danger they start at, and how many corroded rounds a find holds.</summary>
    private static readonly (string Cal, double Weight, double Danger, int Min, int Max)[] Calibers =
    {
        ("9mm", 28, LootDanger, 3, 8), ("45acp", 20, LootDanger, 3, 7), ("12ga", 16, LootDanger, 2, 5), ("22lr", 14, LootDanger, 8, 20), ("357", 8, LootDanger, 3, 8),
        ("762x39", 12, SteelDanger, 3, 8), ("556", 10, SteelDanger, 3, 8), ("3030", 6, SteelDanger, 2, 5), ("3006", 6, SteelDanger, 2, 5), ("762x51", 6, SteelDanger, 2, 5),
        ("50ae", 4, SteelDanger, 2, 4), ("50bmg", 1, HeavyDanger, 1, 2),
    };

    /// <summary>The calibers that share "pistol" rounds in a Simple Ammo world; the .22, 12 gauge and .50 BMG keep their own, the rest are "rifle".</summary>
    private static readonly HashSet<string> PistolClass = new(StringComparer.Ordinal) { "9mm", "45acp", "357", "50ae", "762x25" };

    /// <summary>
    /// The key a caliber's rounds and casings have in this world, or null if it has none. In a Simple Ammo world (Modern Arsenal 0.600.0-pre.1
    /// on, the default of new worlds from 0.700.0-pre.1) the guns take class rounds only, so a 9 mm find is a pistol round.
    /// </summary>
    internal static string KeyOf(Info info, string cal)
    {
        if (!info.SimpleAmmo) return cal;
        string key = info.AmmoKeys.Contains(cal) ? cal : PistolClass.Contains(cal) ? "pistol" : "rifle";
        return info.AmmoKeys.Contains(key) ? key : null;
    }

    private static ArsenalBridge instance;
    private ICoreServerAPI sapi;
    private MenaceSystem director;
    private NoteSystem notes;
    private Info last;

    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Server;

    public override double ExecuteOrder() => 1.3;

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        instance = this;
        api.Event.ServerRunPhase(EnumServerRunPhase.RunGame, () =>
        {
            if (api.WorldManager.SaveGame.WorldType != BackroomsWorld.WorldTypeCode) return;
            director = api.ModLoader.GetModSystem<MenaceSystem>();
            notes = api.ModLoader.GetModSystem<NoteSystem>();
            last = Query();
            if (last != null) api.Event.RegisterEventBusListener(OnNoise, 0.5, NoiseEvent);
            api.Logger.Notification("[backrooms] {0}", last == null
                ? (api.ModLoader.IsModEnabled(ModId) ? "Modern Arsenal is installed but too old to answer the bridge (0.500.0-pre.3 or later): no arsenal loot, no gunshot noise" : "no Modern Arsenal")
                : $"Modern Arsenal {last.Version} (bridge {last.Bridge}): rusted guns, parts, brass and corroded rounds from Level 4 down; shots and blasts are heard");
        });
        api.ChatCommands.Get("backrooms")?
            .BeginSubCommand("arsenal")
                .WithDescription("Dev test: what Modern Arsenal said over the bridge; 'arsenal note' gives you the gunshot note; 'arsenal sim <level> <caches>' rolls that many caches of a level for the arsenal loot alone and counts what they give")
                .WithArgs(api.ChatCommands.Parsers.OptionalWord("what"), api.ChatCommands.Parsers.OptionalWord("level"), api.ChatCommands.Parsers.OptionalInt("caches", 1000))
                .HandleWith(OnCommand)
            .EndSubCommand();
    }

    public override void Dispose()
    {
        if (instance == this) instance = null;
        base.Dispose();
    }

    /// <summary>Asks Modern Arsenal over the event bus; null if nothing answered.</summary>
    public Info Query()
    {
        if (sapi == null) return null;
        var tree = new TreeAttribute();
        try { sapi.Event.PushEvent(BridgeEvent, tree); }
        catch (Exception e)
        {
            sapi.Logger.Warning("[backrooms] Modern Arsenal's bridge threw: {0}", e.Message);
            return null;
        }
        int bridge = tree.GetInt("bridge");
        if (bridge < 1) return null;
        string[] disabled = (tree["disabledGuns"] as StringArrayAttribute)?.value ?? Array.Empty<string>();
        string[] calibers = (tree["calibers"] as StringArrayAttribute)?.value ?? Array.Empty<string>();
        string[] keys = (tree["ammoCalibers"] as StringArrayAttribute)?.value ?? Array.Empty<string>();
        bool simple = tree.GetBool("simpleAmmo") && keys.Length > 0;
        // (Corroded rounds are a special load: where Modern Arsenal has those turned off, no gun takes them)
        bool corroded = (simple || tree.GetBool("corrodedAmmo", tree.GetBool("corroded"))) && tree.GetBool("ammoTypes", true);
        return new Info(bridge, tree.GetString("version", "?"), tree.GetBool("rustedLoot", true), tree.TryGetFloat("lootMult") ?? 1f,
            new HashSet<string>(disabled.Select(s => s?.Trim().ToLowerInvariant()), StringComparer.Ordinal), corroded, calibers, simple, keys);
    }

    // ================= Noise =================

    private void OnNoise(string eventName, ref EnumHandling handling, IAttribute data)
    {
        if (data is not ITreeAttribute tree || director?.Layout == null) return;
        double loudness = Loudness(tree.GetFloat("radius"));
        if (loudness <= 0) return;
        var at = new Vec3d(tree.GetDouble("x"), tree.GetDouble("y"), tree.GetDouble("z"));
        string source = tree.GetString("kind") is "explosion" or "flash" ? "blast" : "gunshot";
        Entity who = sapi.World.GetEntityById(tree.GetLong("entityId"));
        // A shooter's own noise rises as for any loud thing they do; a blast with no one behind it only carries
        if (who != null && who.Alive) director.MakeNoise(who, Math.Min(1, loudness), at, loudness, source);
        else director.RaiseNoise(at, loudness, source, null);
    }

    /// <summary>The loudness on the noise bus of a Modern Arsenal noise radius (blocks).</summary>
    public static double Loudness(double radius) => radius <= 0 ? 0 : Math.Min(MaxLoudness, radius / BlocksPerLoudness);

    // ================= Loot =================

    /// <summary>
    /// What a cache broken at danger <paramref name="d"/> in <paramref name="level"/> holds from Modern Arsenal, each
    /// handed to <paramref name="give"/>: at most one of each kind. <paramref name="byPlayer"/> (null in the rig) decides
    /// whether the note is still worth dropping.
    /// </summary>
    internal void RollCache(IServerPlayer byPlayer, int level, double d, Random rand, Action<ItemStack, bool> give)
    {
        if (d < LootDanger || level == WorldLayout.Level15) return;
        // (Asked again each time: a server owner may change Modern Arsenal's settings while the world runs)
        Info info = last == null ? null : Query() ?? last;
        if (info == null) return;
        if (info.RustedLoot)
        {
            double mult = Math.Clamp(info.LootMult, 0, 20);
            bool Roll(double chance) => rand.NextDouble() < Math.Min(1, chance * mult);

            if (Roll(d >= SteelDanger ? DeepGunChance : GunChance) && PickGun(info, d, rand) is { } gun && Make("rustedgun-" + gun, 1) is { } g) give(g, true);
            if (d >= HeavyDanger && Roll(HeavyChance) && PickHeavy(info, rand) is { } heavy && Make("rustedgun-" + heavy, 1) is { } h) give(h, true);
            if (Roll(PartChance) && Make(rand.Next(2) == 0 ? "rustedpart-mechanism" : "rustedpart-barrel", 1) is { } part) give(part, true);
            if (Roll(BrassChance) && PickCaliber(info, d, rand, brass: true) is { } bc && Make(bc.Cal == "12ga" ? "hull-12ga" : "casing-" + KeyOf(info, bc.Cal), 4 + rand.Next(9)) is { } casings) give(casings, true);
            if (info.Corroded && Roll(RoundsChance) && PickCaliber(info, d, rand, brass: false) is { } rc && Make("ammocorroded-" + KeyOf(info, rc.Cal), rc.Min + rand.Next(rc.Max - rc.Min + 1)) is { } rounds) give(rounds, true);
            if (d >= HeavyDanger && Roll(GrenadeChance) && Make(rand.Next(3) == 0 ? "grenade-flash" : "grenade-frag", 1) is { } grenade) give(grenade, true);
        }
        // The note is Backrooms' own: dropped until its finder has read it (the rig, with no player, counts it every time)
        if (rand.NextDouble() < NoteChance && (byPlayer == null || notes?.LogOf(byPlayer.PlayerUID).Has(NoteKey) != true) && NoteStack() is { } note) give(note, true);
    }

    private static string PickGun(Info info, double d, Random rand)
    {
        var pool = new List<(string, double)>();
        foreach (var (id, tier, weight) in Guns)
        {
            if (info.DisabledGuns.Contains(id)) continue;
            double w = tier switch
            {
                // (Deeper down, an iron gun is half as likely as it was: the steel ones take its place)
                Tier.Iron => d >= SteelDanger ? weight * 0.5 : weight,
                Tier.Steel => d >= SteelDanger ? weight : 0,
                _ => d >= SteelDanger ? weight * 0.25 : 0,
            };
            if (w > 0) pool.Add((id, w));
        }
        return Pick(pool, rand);
    }

    private static string PickHeavy(Info info, Random rand) => Pick(Heavies.Where(h => !info.DisabledGuns.Contains(h.Id)).Select(h => (h.Id, h.Weight)).ToList(), rand);

    private static (string Cal, int Min, int Max)? PickCaliber(Info info, double d, Random rand, bool brass)
    {
        var pool = new List<(string, double)>();
        foreach (var c in Calibers)
        {
            if (d < c.Danger) continue;
            // (.22 is rimfire: no casing to find. Corroded rounds only of the calibers Modern Arsenal says it has)
            if (brass ? c.Cal == "22lr" : info.Calibers.Length > 0 && !info.Calibers.Contains(c.Cal)) continue;
            if (KeyOf(info, c.Cal) == null) continue;
            pool.Add((c.Cal, c.Weight));
        }
        string cal = Pick(pool, rand);
        if (cal == null) return null;
        var e = Calibers.First(x => x.Cal == cal);
        return (e.Cal, e.Min, e.Max);
    }

    private static string Pick(List<(string Id, double Weight)> pool, Random rand)
    {
        double total = pool.Sum(p => p.Weight);
        if (total <= 0) return null;
        double r = rand.NextDouble() * total;
        foreach (var (id, w) in pool)
        {
            r -= w;
            if (r <= 0) return id;
        }
        return pool[^1].Id;
    }

    private ItemStack Make(string path, int size)
    {
        var loc = new AssetLocation(ModId, path);
        if (sapi.World.GetItem(loc) is { } item) return new ItemStack(item, size);
        if (sapi.World.GetBlock(loc) is { } block && block.Id != 0) return new ItemStack(block, size);
        return null;
    }

    /// <summary>The folded note that reads the gunshot note (<see cref="NoteTrack"/>) for whoever has not read it yet.</summary>
    private ItemStack NoteStack()
    {
        if (sapi.World.GetItem(new AssetLocation("backrooms", NoteSystem.NoteItemCode("folded"))) is not { } item) return null;
        var stack = new ItemStack(item);
        stack.Attributes.SetString(NoteTrackKey, NoteTrack);
        return stack;
    }

    // ================= Wanderers =================

    /// <summary>
    /// A wanderer's trade list with Modern Arsenal's wares added, when it answered the bridge: the 9th Road's camps now
    /// and then sell a Gun Repair Kit, a lens and small lots of corroded 9 mm, .22 and 12 gauge, dearly; the road and the
    /// city buy spent brass and corroded rounds. Never a gun, never live ammunition. Other sites, or no Modern Arsenal:
    /// the list as it was.
    /// </summary>
    public static TradeProperties WithWares(string site, TradeProperties props)
    {
        if (instance?.last is not { } info || props == null || site is not ("road" or "city")) return props;
        var selling = new List<TradeItem>();
        var buying = new List<TradeItem>();
        if (site == "road")
        {
            selling.Add(Ware("gunkit", 1, 0.5f, 7, 1.5f));
            selling.Add(Ware("gunpart-lens", 1, 0.5f, 4, 1));
            if (info.Corroded)
            {
                selling.Add(Ware("ammocorroded-" + KeyOf(info, "9mm"), 5, 1, 3, 0.75f));
                selling.Add(Ware("ammocorroded-22lr", 10, 1, 2, 0.5f));
                selling.Add(Ware("ammocorroded-12ga", 3, 1, 3, 0.75f));
            }
        }
        foreach (string cal in new[] { "9mm", "45acp", "357", "556", "762x51", "3006" }.Select(c => KeyOf(info, c)).Distinct()) buying.Add(Ware("casing-" + cal, 10, 2, 1, 0.25f));
        buying.Add(Ware("hull-12ga", 6, 2, 1, 0.25f));
        if (info.Corroded) foreach (string cal in new[] { "9mm", "45acp", "12ga" }.Select(c => KeyOf(info, c)).Distinct()) buying.Add(Ware("ammocorroded-" + cal, 6, 1, 1, 0.25f));
        props.Selling.List = Append(props.Selling.List, selling);
        props.Buying.List = Append(props.Buying.List, buying);
        return props;
    }

    private static TradeItem Ware(string path, int stacksize, float stock, float price, float priceVar) => new()
    {
        Type = EnumItemClass.Item,
        Code = new AssetLocation(ModId, path),
        StackSize = stacksize,
        Stock = NatFloat.createUniform(stock, stock * 0.5f),
        Price = NatFloat.createUniform(price, priceVar),
    };

    /// <summary>The list with the wares the game knows added (one it cannot resolve is left out, quietly).</summary>
    private static TradeItem[] Append(TradeItem[] list, List<TradeItem> wares)
    {
        var all = new List<TradeItem>(list ?? Array.Empty<TradeItem>());
        foreach (TradeItem ware in wares)
            if (instance.sapi.World.GetItem(ware.Code) != null && !all.Any(t => t.Code?.Equals(ware.Code) == true)) all.Add(ware);
        return all.ToArray();
    }

    // ================= The dev command =================

    private TextCommandResult OnCommand(TextCommandCallingArgs args)
    {
        string what = args[0] as string;
        if (what == "note")
        {
            if (args.Caller.Player is not IServerPlayer player) return TextCommandResult.Error("arsenal note: for a player");
            if (NoteStack() is not { } note) return TextCommandResult.Error("No folded note item.");
            player.InventoryManager.TryGiveItemstack(note, true);
            return TextCommandResult.Success("Gave the gunshot note (read once per player; after that it reads as any folded note).");
        }
        if (what != "sim")
        {
            Info info = Query();
            if (info == null) return TextCommandResult.Success(sapi.ModLoader.IsModEnabled(ModId) ? "Modern Arsenal is installed but did not answer the bridge (too old?)." : "Modern Arsenal is not installed.");
            return TextCommandResult.Success($"Modern Arsenal {info.Version}, bridge {info.Bridge} (this side speaks {Contract}); rusted loot {(info.RustedLoot ? "on" : "off")} x{info.LootMult.ToString("0.##", CultureInfo.InvariantCulture)}; "
                + $"disabled guns: {(info.DisabledGuns.Count == 0 ? "none" : string.Join(", ", info.DisabledGuns))}; corroded rounds: {(info.Corroded ? string.Join(", ", info.SimpleAmmo ? info.AmmoKeys : info.Calibers) : "no")}{(info.SimpleAmmo ? " (Simple Ammo)" : "")}");
        }
        if (last == null) return TextCommandResult.Error("Modern Arsenal did not answer the bridge: nothing to roll.");
        string levelArg = args[1] as string;
        int level = WorldLayout.FromDisplayName(levelArg);
        if (level < 0) return TextCommandResult.Error("arsenal sim <level> <caches>: unknown level " + levelArg);
        int caches = Math.Clamp((int)args[2], 1, 1000000);
        double d = Danger.OfLevel(level);
        if (level == WorldLayout.Level14) d = Math.Min(d, 0.5);
        var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var finds = new SortedDictionary<string, int>(StringComparer.Ordinal);
        Random rand = new Random(12345);
        int any = 0;
        for (int i = 0; i < caches; i++)
        {
            bool got = false;
            RollCache(null, level, d, rand, (stack, _) =>
            {
                string key = stack.Collectible.Code.Path;
                if (key.StartsWith("rustedgun-", StringComparison.Ordinal)) key = "gun " + key.Substring(10);
                counts[key] = counts.GetValueOrDefault(key) + stack.StackSize;
                finds[key] = finds.GetValueOrDefault(key) + 1;
                got = true;
            });
            if (got) any++;
        }
        var sb = new StringBuilder($"arsenal sim level {levelArg} (danger {d.ToString("0.00", CultureInfo.InvariantCulture)}), {caches} caches: {any} gave something ({100.0 * any / caches:0.0}%)");
        int guns = finds.Where(f => f.Key.StartsWith("gun ", StringComparison.Ordinal)).Sum(f => f.Value);
        sb.Append($"; guns {guns} (one per {(guns == 0 ? "-" : (caches / (double)guns).ToString("0", CultureInfo.InvariantCulture))} caches)");
        foreach (var kv in finds) sb.Append($"\n  {kv.Key}: {kv.Value} finds, {counts[kv.Key]} in all");
        return TextCommandResult.Success(sb.ToString());
    }
}
