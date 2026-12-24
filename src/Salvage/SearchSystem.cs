using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Backrooms.Entities;
using ProtoBuf;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.API.Util;

namespace Backrooms.Salvage;

/// <summary>One prop of <c>config/searchables.json</c>: a block (wildcards ok), the block it turns into once searched (or null), the materials it is made of.</summary>
public class SearchEntry
{
    /// <summary>The full block's code path (a wildcard pattern, ours; "fridge-*").</summary>
    public string block;
    /// <summary>The emptied block's code path, with {variant} placeholders ("fridgeajar-{side}"), or null: the block stays and its position is remembered as searched.</summary>
    public string emptied;
    /// <summary>What this prop is made of (item codes, wildcards ok), in place of the table's default list: searching never gives it, and breaking a searched prop gives only it.</summary>
    public string[] materials;
    /// <summary>What this prop is made of besides the table's default list.</summary>
    public string[] extraMaterials;
}

/// <summary>The searchables table: which props can be searched, and what counts as the material they are made of.</summary>
public class SearchTable
{
    public string[] materials = Array.Empty<string>();
    public List<SearchEntry> props = new();
}

/// <summary>
/// Searching: right-click and hold on a prop that gives loot when broken (a fridge, a cupboard, a box, a dresser) for
/// <see cref="Seconds"/> and rummage through it: the loot it would give comes now, the prop stays, and it is searched
/// from then on. A searched prop breaks for its materials only (planks, brackets, wire, cloth), the loot is not
/// rolled twice. Which props, and what they turn into, is data: <c>config/searchables.json</c>. A prop with an emptied
/// block (the stripped fridge, the open drum) swaps to it; one without keeps its block and its position is kept in the
/// save data ("backrooms-searched"), and forgotten when the block is gone.
/// </summary>
public class SearchSystem : ModSystem
{
    /// <summary>Server to one player: there is nothing left in the prop at this position (they searched it, set it down, or just tried it).</summary>
    [ProtoContract]
    public class SearchedPacket
    {
        [ProtoMember(1)] public int X;
        [ProtoMember(2)] public int Y;
        [ProtoMember(3)] public int Z;
        [ProtoMember(4)] public int BlockId;
        /// <summary>Whether to say so (they tried it and it was empty already).</summary>
        [ProtoMember(5)] public bool Tell;
    }

    public const float Seconds = 1.5f;
    public const string SaveKey = "backrooms-searched";
    private const string Channel = "backrooms-search";
    public const string TablePath = "config/searchables.json";

    /// <summary>What a prop's search came to.</summary>
    public enum Outcome { NotSearchable, AlreadySearched, Found, FoundNothing }

    /// <summary>A prop from the table, resolved against the blocks that exist.</summary>
    internal sealed class Prop
    {
        public SearchEntry Entry;
        public Block Emptied;
        public (string Domain, string Path)[] Materials;
    }

    private ICoreAPI api;
    private ICoreServerAPI sapi;
    private SearchTable table = new();
    private (string Domain, string Path)[] defaultMaterials = Array.Empty<(string, string)>();
    /// <summary>Full blocks by id, and the blocks they turn into (with what they are made of) by id.</summary>
    private readonly Dictionary<int, Prop> full = new();
    private readonly Dictionary<int, Prop> emptiedBlocks = new();
    /// <summary>A part of a tall prop with nothing of its own to find (the wardrobe's upper half) by id, to the emptied block
    /// it becomes when the part under or over it is searched.</summary>
    private readonly Dictionary<int, Block> followers = new();
    /// <summary>Server: positions searched whose block stays as it was (position to the block's code when it was searched).</summary>
    private readonly Dictionary<(int, int, int), string> remembered = new();
    private bool dirty;

    public override double ExecuteOrder() => 1.35;

    public static SearchSystem Of(IWorldAccessor world) => world?.Api?.ModLoader?.GetModSystem<SearchSystem>();

    public override void Start(ICoreAPI api)
    {
        this.api = api;
        api.Network.RegisterChannel(Channel).RegisterMessageType<SearchedPacket>();
    }

    private static (string Domain, string Path) Split(string code, string domain = "backrooms")
    {
        var loc = AssetLocation.Create(code, domain);
        return (loc.Domain, loc.Path);
    }

    /// <summary>
    /// The block attribute the server marks a searchable prop with ("full") or its emptied block ("emptied" if the world's own
    /// stripped ones still hold scraps, "bare" if there is never anything in it), for the client: the loot that makes a prop searchable is added to its drops on the server only, so the client cannot work
    /// out the table itself (it found 96 of the server's 454 and so never began a search on a fridge).
    /// </summary>
    public const string SearchAttribute = "backroomsSearch";

    public override void AssetsFinalize(ICoreAPI api)
    {
        this.api = api;
        if (api.Side == EnumAppSide.Client)
        {
            int marked = 0;
            foreach (Block block in api.World.Blocks)
            {
                string mark = block?.Code == null || block.Id == 0 ? null : block.Attributes?[SearchAttribute].AsString(null);
                if (mark is not ("full" or "emptied" or "bare")) continue;
                block.BlockBehaviors = new BlockBehavior[] { new BlockBehaviorSearchable(block, mark != "bare") }.Concat(block.BlockBehaviors ?? Array.Empty<BlockBehavior>()).ToArray();
                marked++;
            }
            api.Logger.Notification("[backrooms] searching: {0} blocks can be searched or were searched (as the server marked them)", marked);
            return;
        }
        try
        {
            IAsset asset = api.Assets.TryGet(new AssetLocation("backrooms", TablePath));
            table = asset == null ? new SearchTable() : JsonUtil.FromString<SearchTable>(asset.ToText()) ?? new SearchTable();
        }
        catch (Exception ex)
        {
            api.Logger.Error("[backrooms] searching: could not read {0}; nothing can be searched: {1}", TablePath, ex);
            table = new SearchTable();
        }
        defaultMaterials = (table.materials ?? Array.Empty<string>()).Select(c => Split(c)).ToArray();
        full.Clear();
        emptiedBlocks.Clear();
        followers.Clear();
        int missing = 0;
        foreach (SearchEntry entry in table.props)
        {
            (string, string)[] mats = entry.materials != null ? entry.materials.Select(c => Split(c)).ToArray()
                : entry.extraMaterials == null ? defaultMaterials : defaultMaterials.Concat(entry.extraMaterials.Select(c => Split(c))).ToArray();
            foreach (Block block in api.World.Blocks)
            {
                if (block?.Code == null || block.Code.Domain != "backrooms" || block.IsMissing || block.Id == 0) continue;
                bool wild = entry.block.Contains('*');
                if (!(wild ? WildcardUtil.Match(entry.block, block.Code.Path) : block.Code.Path == entry.block || block.Code.Path.StartsWith(entry.block + "-", StringComparison.Ordinal))) continue;
                var prop = new Prop { Entry = entry, Materials = mats };
                // (A part of a prop that gives nothing, or only what it is made of, has nothing to find; a part of a tall
                // prop like that with an emptied block of its own follows the part that is searched)
                if (!HasLoot(prop, block))
                {
                    if (entry.emptied != null && block.Variant["part"] != null && EmptiedCode(entry, block) is Block follows) followers[block.Id] = follows;
                    continue;
                }
                if (entry.emptied != null)
                {
                    string code = entry.emptied;
                    foreach (var pair in block.Variant) code = code.Replace("{" + pair.Key + "}", pair.Value);
                    Block bare = api.World.GetBlock(new AssetLocation("backrooms", code));
                    if (bare == null || bare.Id == 0)
                    {
                        missing++;
                        api.Logger.Warning("[backrooms] searching: no block {0} for {1}: it is searched where it stands", code, block.Code.Path);
                    }
                    else
                    {
                        prop.Emptied = bare;
                        emptiedBlocks[bare.Id] = prop;
                    }
                }
                full[block.Id] = prop;
            }
        }
        // Ahead of the block's own behaviours: a searched prop gives only what it is made of, and a rummage is not a try of the door
        foreach (Block block in api.World.Blocks)
        {
            if (block?.Code == null || block.Id == 0) continue;
            bool isFull = full.TryGetValue(block.Id, out Prop prop);
            if (!isFull && !emptiedBlocks.TryGetValue(block.Id, out prop)) continue;
            bool hasLoot = isFull || HasLoot(prop, block);
            block.BlockBehaviors = new BlockBehavior[] { new BlockBehaviorSearchable(block, hasLoot) }.Concat(block.BlockBehaviors ?? Array.Empty<BlockBehavior>()).ToArray();
            // (for the client, which is sent the block types with their attributes after this)
            string json = block.Attributes?.ToString()?.Trim();
            string mark = "\"" + SearchAttribute + "\": \"" + (isFull ? "full" : hasLoot ? "emptied" : "bare") + "\"";
            if (string.IsNullOrEmpty(json) || json == "null") block.Attributes = JsonObject.FromJson("{" + mark + "}");
            else if (json.StartsWith("{")) block.Attributes = JsonObject.FromJson("{" + mark + (json.TrimStart('{').TrimStart().StartsWith("}") ? "" : ",") + json.Substring(1));
        }
        api.Logger.Notification("[backrooms] searching: {0} kinds of prop can be searched, {1} turn into an emptied block, {2} entries name a block that does not exist", full.Count, full.Values.Count(p => p.Emptied != null), missing);
    }

    // ----- What a block is -----

    /// <summary>Whether the prop at a position has been searched: it is an emptied block, or its position is remembered.</summary>
    public bool IsSearched(BlockPos pos, Block block)
    {
        if (block == null) return false;
        if (!full.ContainsKey(block.Id) && !emptiedBlocks.ContainsKey(block.Id)) return false;
        return remembered.TryGetValue((pos.X, pos.Y, pos.Z), out string code) && code == block.Code.ToString();
    }

    /// <summary>
    /// Whether there is nothing to find in the prop at a position: it has been searched (a player's search, which swaps a full prop
    /// to its emptied block and remembers it there, or a search of one the world made stripped), or it is an emptied block that
    /// gives nothing but its materials anyway.
    /// </summary>
    public bool NothingToFind(BlockPos pos, Block block)
    {
        if (IsSearched(pos, block)) return true;
        return emptiedBlocks.TryGetValue(block.Id, out Prop prop) && !HasLoot(prop, block);
    }

    private bool HasLoot(Prop prop, Block block) => block.Drops != null && block.Drops.Any(d => d?.Code != null && !IsMaterial(prop, d.Code));

    /// <summary>Whether a block is one of the searchable props (full or emptied).</summary>
    public bool Knows(Block block) => block != null && (full.ContainsKey(block.Id) || emptiedBlocks.ContainsKey(block.Id));

    /// <summary>Whether this block is the emptied form of a searchable prop.</summary>
    public bool IsEmptiedBlock(int blockId) => emptiedBlocks.ContainsKey(blockId);

    private bool IsMaterial(Prop prop, CollectibleObject thing)
    {
        AssetLocation code = thing?.Code;
        if (code == null) return false;
        foreach (var (domain, path) in prop.Materials)
            if (domain == code.Domain && WildcardUtil.Match(path, code.Path)) return true;
        return false;
    }

    private bool IsMaterial(Prop prop, AssetLocation code)
    {
        if (code == null) return false;
        foreach (var (domain, path) in prop.Materials)
            if (domain == code.Domain && WildcardUtil.Match(path, code.Path)) return true;
        return false;
    }

    /// <summary>What a searched prop gives when broken: only its materials (the entries of its drops that are materials, rolled as the game rolls them).</summary>
    internal ItemStack[] RollMaterials(IWorldAccessor world, Block block, IPlayer byPlayer, float quantity)
    {
        Prop prop = full.TryGetValue(block.Id, out Prop p) ? p : emptiedBlocks.GetValueOrDefault(block.Id);
        if (prop == null || block.Drops == null) return null;
        var rolled = new List<ItemStack>();
        foreach (BlockDropItemStack drop in block.Drops)
        {
            if (drop?.Code == null || !IsMaterial(prop, drop.Code)) continue;
            ItemStack stack = drop.ToRandomItemstackForPlayer(byPlayer, world, quantity);
            if (stack != null) rolled.Add(stack);
        }
        return rolled.ToArray();
    }

    // ----- The search itself (server) -----

    /// <summary>The emptied block the table names for this block (its variants filled in), or null.</summary>
    private Block EmptiedCode(SearchEntry entry, Block block)
    {
        string code = entry.emptied;
        foreach (var pair in block.Variant) code = code.Replace("{" + pair.Key + "}", pair.Value);
        Block bare = api.World.GetBlock(new AssetLocation("backrooms", code));
        return bare == null || bare.Id == 0 ? null : bare;
    }

    /// <summary>The block of the same tall prop <paramref name="block"/> would have as part <paramref name="part"/> (its own part swapped), or null.</summary>
    private Block OtherPart(Block block, string part)
    {
        string own = block.Variant["part"];
        if (own == null) return null;
        // (CodeWithVariant would drop the code's second part: l14-cabinet-lower-south is not "l14" plus its variants)
        Block b = api.World.GetBlock(new AssetLocation(block.Code.Domain, System.Text.RegularExpressions.Regex.Replace(block.Code.Path, "(?<=-)" + own + "(?=-|$)", part)));
        return b == null || b.Id == 0 ? null : b;
    }

    /// <summary>
    /// Searches the prop at <paramref name="pos"/> as <paramref name="actor"/> (a player's entity, or a straw dummy in the tests): rolls the
    /// loot it would give broken (the scarcity setting, the level's class and the party all apply, as the same drop code
    /// rolls it; <paramref name="player"/>'s level-depth extras too), without its materials, hands each stack to
    /// <paramref name="give"/> (which takes what it can off the stack) and drops what is left at the actor's feet. The prop is
    /// swapped for its emptied block or its position remembered before anything is given, so two searchers never both get it.
    /// </summary>
    public Outcome Search(BlockPos pos, Entity actor, IServerPlayer player, System.Func<ItemStack, bool> give, List<ItemStack> given = null, List<ItemStack> spilled = null)
    {
        IWorldAccessor world = sapi.World;
        IBlockAccessor ba = world.BlockAccessor;
        Block block = ba.GetBlock(pos);
        if (!full.TryGetValue(block.Id, out Prop prop) && !emptiedBlocks.TryGetValue(block.Id, out prop)) return Outcome.NotSearchable;
        if (NothingToFind(pos, block)) return Outcome.AlreadySearched;

        // A popper (one gift in five) is no safer for being rummaged in: it opens, bangs and holds nothing. Marked first,
        // so the opened box does not bang again when it is broken (BlockFunGift.OnBlockBroken)
        if (block is Regions.BlockFunGift && full.ContainsKey(block.Id) && Regions.BlockFunGift.IsPopper(pos) && player?.WorldData.CurrentGameMode != EnumGameMode.Creative)
        {
            MarkSearched(pos, block, prop);
            Regions.BlockFunGift.Bang(world, pos, actor);
            return Outcome.FoundNothing;
        }

        // Roll it all first, then mark: the roll reads the block as it stands
        var loot = new List<ItemStack>();
        Entity previous = ScarcitySystem.testBreaker;
        ScarcitySystem.testBreaker = actor;
        try
        {
            // (No player: a saw in hand would take the prop whole. The party counts the actor)
            ItemStack[] rolled = block.GetDrops(world, pos, null, 1f);
            if (rolled != null)
                foreach (ItemStack stack in rolled)
                    if (stack != null && stack.StackSize > 0 && !IsMaterial(prop, stack.Collectible)) loot.Add(stack);
            // The deeper levels' fuller caches (Rewards): its contents again and what else was in it, as when it is broken
            if (player != null && player.WorldData.CurrentGameMode == EnumGameMode.Survival)
                sapi.ModLoader.GetModSystem<Rewards>()?.SearchBonus(player, pos, block, (stack, _) =>
                {
                    if (stack == null || stack.StackSize <= 0 || IsMaterial(prop, stack.Collectible)) return;
                    // (A saw in hand makes "its contents again" the prop itself: not loot)
                    if (stack.Collectible is Block b && b.Code.Domain == "backrooms" && b.FirstCodePart() == block.FirstCodePart()) return;
                    loot.Add(stack);
                });
        }
        finally { ScarcitySystem.testBreaker = previous; }

        MarkSearched(pos, block, prop);
        var centre = pos.ToVec3d().Add(0.5, 0.5, 0.5);
        sapi.ModLoader.GetModSystem<MenaceSystem>()?.RaiseNoise(centre.AddCopy(0, 0.5, 0), actor != null && Senses.Sneaking(actor) ? MenaceSystem.QuietDoorLoudness : MenaceSystem.DoorLoudness, "search", actor);
        world.PlaySoundAt(new AssetLocation("game:sounds/block/basketopen"), centre.X, centre.Y, centre.Z, null, true, 12, 0.6f);

        foreach (ItemStack stack in loot)
        {
            given?.Add(stack.Clone());
            give(stack);
            // What does not fit falls at the searcher's feet (the prop is still standing: set down in it, the find would not be seen)
            if (stack.StackSize <= 0) continue;
            spilled?.Add(stack);
            world.SpawnItemEntity(stack, actor != null ? actor.Pos.XYZ.Add(0, 0.3, 0) : centre);
        }
        return loot.Count > 0 ? Outcome.Found : Outcome.FoundNothing;
    }

    private void MarkSearched(BlockPos pos, Block block, Prop prop)
    {
        IBlockAccessor ba = sapi.World.BlockAccessor;
        // (A full prop with an emptied block becomes it, and is remembered as searched in that form, so searching or breaking it gives no more of the loot; a stripped prop the world made is remembered as it is)
        Block now = block;
        if (prop.Emptied != null && block.Id != prop.Emptied.Id && full.ContainsKey(block.Id))
        {
            ba.ExchangeBlock(prop.Emptied.Id, pos);
            ba.MarkBlockDirty(pos);
            now = prop.Emptied;
            // The parts over and under it with nothing of their own to find go with it (the wardrobe's rail is bare too)
            string part = block.Variant["part"];
            string[] stack = part == null ? null : Stacks.FirstOrDefault(st => st.Contains(part));
            if (stack != null)
            {
                int at = Array.IndexOf(stack, part);
                for (int i = 0; i < stack.Length; i++)
                {
                    if (i == at) continue;
                    BlockPos other = pos.UpCopy(i - at);
                    Block there = ba.GetBlock(other);
                    if (there.Id == 0 || OtherPart(block, stack[i])?.Id != there.Id || !followers.TryGetValue(there.Id, out Block bare)) continue;
                    ba.ExchangeBlock(bare.Id, other);
                    ba.MarkBlockDirty(other);
                }
            }
        }
        remembered[(pos.X, pos.Y, pos.Z)] = now.Code.ToString();
        dirty = true;
    }

    /// <summary>Forgets a remembered position once the block there has been broken (a tick later: the break's other handlers still see it searched).</summary>
    private void OnBrokeBlock(IServerPlayer byPlayer, int oldBlockId, BlockSelection sel)
    {
        if (sel?.Position == null) return;
        var key = (sel.Position.X, sel.Position.Y, sel.Position.Z);
        if (!remembered.ContainsKey(key)) return;
        sapi.Event.EnqueueMainThreadTask(() =>
        {
            if (remembered.Remove(key)) dirty = true;
        }, "backrooms-searched-forget");
    }

    /// <summary>
    /// A stripped prop a player sets down counts as searched: what it still gives when broken is what was left in the ones
    /// the world made, and searching, sawing and setting down again would give it for ever. (The game reports the block
    /// clicked into only, so the parts a tall prop sets over it are marked from here.)
    /// </summary>
    internal void OnPlacedBlock(IServerPlayer byPlayer, int oldBlockId, BlockSelection sel, ItemStack withItem)
    {
        if (sel?.Position == null) return;
        IBlockAccessor ba = sapi.World.BlockAccessor;
        Block placed = ba.GetBlock(sel.Position);
        for (int up = 0; up < 4; up++)
        {
            BlockPos pos = sel.Position.UpCopy(up);
            Block there = up == 0 ? placed : ba.GetBlock(pos);
            // (Over the placed block, only the other parts of the same tall prop: never a prop the world left there)
            if (up > 0 && (placed.Variant["part"] == null || there.Variant?["part"] == null || OtherPart(placed, there.Variant["part"])?.Id != there.Id)) break;
            if (!emptiedBlocks.ContainsKey(there.Id)) continue;
            remembered[(pos.X, pos.Y, pos.Z)] = there.Code.ToString();
            dirty = true;
            SendSearched(byPlayer, pos, false);
        }
    }

    /// <summary>Whether the block just broken at a position (the id it had) was a searched prop; Rewards' extra rolls are not made for one.</summary>
    internal bool BrokeSearched(BlockPos pos, int oldBlockId)
    {
        return (full.ContainsKey(oldBlockId) || emptiedBlocks.ContainsKey(oldBlockId)) && remembered.ContainsKey((pos.X, pos.Y, pos.Z));
    }

    // ----- Held interactions (server: who began, and when) -----

    private const long LagSlackMs = 300;
    private readonly Dictionary<string, (BlockPos Pos, long StartMs, float Health)> rummaging = new();

    private static float HealthOf(Entity entity) => entity?.WatchedAttributes.GetTreeAttribute("health")?.GetFloat("currenthealth") ?? 0f;

    /// <summary>Server: the hold began. False if there is nothing left to find (the player is told, and their client remembers it).</summary>
    internal bool Began(IPlayer player, BlockPos pos)
    {
        if (sapi == null || player?.Entity == null) return false;
        Block block = sapi.World.BlockAccessor.GetBlock(pos);
        if (NothingToFind(pos, block))
        {
            rummaging.Remove(player.PlayerUID);
            SendSearched(player as IServerPlayer, pos, true);
            return false;
        }
        rummaging[player.PlayerUID] = (pos.Copy(), sapi.World.ElapsedMilliseconds, HealthOf(player.Entity));
        sapi.Logger.Debug("[backrooms] searching: {0} began on {1} at {2}", player.PlayerName, block.Code, pos);
        return true;
    }

    /// <summary>Server, each step of the hold: false once the player has been hurt (it ends).</summary>
    internal bool Holding(IPlayer player)
    {
        if (sapi == null || player?.Entity == null) return true;
        if (!rummaging.TryGetValue(player.PlayerUID, out var began)) return true;
        if (HealthOf(player.Entity) < began.Health - 0.01f)
        {
            rummaging.Remove(player.PlayerUID);
            return false;
        }
        return true;
    }

    internal void Cancelled(IPlayer player)
    {
        if (player != null && rummaging.Remove(player.PlayerUID)) sapi?.Logger.Debug("[backrooms] searching: {0} let go early", player.PlayerName);
    }

    /// <summary>Server, on the player letting go: if they held it the whole time and were not hurt, the rummage is done.</summary>
    internal void Finished(IServerPlayer player, BlockPos pos, float secondsUsed)
    {
        if (!rummaging.Remove(player.PlayerUID, out var began)) return;
        long heldMs = sapi.World.ElapsedMilliseconds - began.StartMs;
        string why = secondsUsed < Seconds - 0.1f || heldMs < (long)(Seconds * 1000) - LagSlackMs ? "let go too soon"
            : !began.Pos.Equals(pos) ? "moved to another block" : HealthOf(player.Entity) < began.Health - 0.01f ? "hurt"
            // (Searching a claimed prop is using it)
            : !sapi.World.Claims.TryAccess(player, pos, EnumBlockAccessFlags.Use) ? "claimed" : null;
        sapi.Logger.Debug("[backrooms] searching: {0} let go after {1:0.00} s ({2} ms on the server): {3}", player.PlayerName, secondsUsed, heldMs, why ?? "searched");
        if (why != null) return;
        var spilled = new List<ItemStack>();
        Outcome outcome = Search(pos, player.Entity, player, stack => player.InventoryManager.TryGiveItemstack(stack, slotNotifyEffect: true), null, spilled);
        SendSearched(player, pos, outcome == Outcome.AlreadySearched);
        if (spilled.Count > 0) player.SendMessage(GlobalConstants.GeneralChatGroup, Say.T(player, "backrooms:search-noroom"), EnumChatType.Notification);
        if (outcome == Outcome.FoundNothing) player.SendMessage(GlobalConstants.GeneralChatGroup, Say.T(player, "backrooms:search-nothing"), EnumChatType.Notification);
    }

    private void SendSearched(IServerPlayer player, BlockPos pos, bool tell)
    {
        if (player?.Entity == null) return;
        sapi.Network.GetChannel(Channel).SendPacket(new SearchedPacket { X = pos.X, Y = pos.Y, Z = pos.Z, BlockId = sapi.World.BlockAccessor.GetBlock(pos).Id, Tell = tell }, player);
    }

    // ----- The client's side of the hold -----

    private ICoreClientAPI capi;
    /// <summary>Client: props the server said have nothing left in them (position to the block id then), so right-click there is free for what is in hand.</summary>
    private readonly Dictionary<(int, int, int), int> knownEmpty = new();
    private long holdMs = long.MinValue / 2, doneMs = long.MinValue / 2;
    private (int, int, int) donePos;

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        api.Network.GetChannel(Channel).SetMessageHandler<SearchedPacket>(packet =>
        {
            knownEmpty[(packet.X, packet.Y, packet.Z)] = packet.BlockId;
            // (On a slow line a button still held tries the prop again before the search's own answer is here)
            if (packet.Tell && !(donePos == (packet.X, packet.Y, packet.Z) && capi.ElapsedMilliseconds - doneMs < 3000)) TellEmpty();
        });
    }

    internal bool KnownEmpty(BlockPos pos, Block block) => knownEmpty.TryGetValue((pos.X, pos.Y, pos.Z), out int id) && id == block.Id;

    internal void HoldGoesOn() => holdMs = capi?.ElapsedMilliseconds ?? 0;

    /// <summary>Client: whether the button has been down since a search (the game starts an interaction afresh a quarter of a second after one ends).</summary>
    internal bool StillHeld() => capi != null && capi.ElapsedMilliseconds - holdMs < 400;

    /// <summary>Client: the hold lasted its whole time.</summary>
    internal void Done(BlockPos pos)
    {
        donePos = (pos.X, pos.Y, pos.Z);
        doneMs = capi?.ElapsedMilliseconds ?? 0;
    }

    internal void TellEmpty() => capi?.TriggerIngameError(this, "search-empty", Lang.Get("backrooms:search-empty"));

    /// <summary>Client: the hold was cut short: the button was let go, or the view moved off the prop (then the button is still down). After a mere click on a prop with something to find, says to hold it.</summary>
    internal void LetGo(float secondsUsed, bool searching)
    {
        if (capi == null || capi.Input.InWorldMouseButton.Right) return;
        holdMs = long.MinValue / 2;
        if (searching && secondsUsed < 0.6f) capi.TriggerIngameError(this, "search-hold", Lang.Get("backrooms:search-hold"));
    }

    // ----- Saving -----

    public override void StartServerSide(ICoreServerAPI api)
    {
        sapi = api;
        api.Event.SaveGameLoaded += Load;
        api.Event.GameWorldSave += Save;
        api.Event.PlayerDisconnect += player => rummaging.Remove(player.PlayerUID);
        api.Event.ServerRunPhase(EnumServerRunPhase.RunGame, () =>
        {
            api.Event.DidBreakBlock += OnBrokeBlock;
            api.Event.DidPlaceBlock += OnPlacedBlock;
        });
        api.Event.ServerRunPhase(EnumServerRunPhase.GameReady, () => api.ChatCommands.Get("backrooms")?
            .BeginSubCommand("searchlist")
                .WithDescription("Dev test: lists every prop that can be searched (config/searchables.json), what it gives to a search and what it is made of, and its emptied block; the full list goes to a file in the temp folder")
                .RequiresPrivilege(Privilege.controlserver)
                .HandleWith(_ => ListSearchables())
            .EndSubCommand()
            .BeginSubCommand("searchgallery")
                .WithDescription("Dev test (screenshots): the table's prop number <index> (from 0) set down full and emptied side by side, 4 blocks ahead the way you face, turned toward you; the ground there cleared first")
                .RequiresPrivilege(Privilege.controlserver)
                .WithArgs(api.ChatCommands.Parsers.Int("index"))
                .HandleWith(args => Gallery(args.Caller.Player as IServerPlayer, (int)args[0]))
            .EndSubCommand());
    }

    private void Load()
    {
        remembered.Clear();
        try
        {
            byte[] data = sapi.WorldManager.SaveGame.GetData(SaveKey);
            if (data == null) return;
            foreach (string line in Encoding.UTF8.GetString(data).Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] part = line.Trim().Split(' ', 4);
                if (part.Length == 4 && int.TryParse(part[0], out int x) && int.TryParse(part[1], out int y) && int.TryParse(part[2], out int z))
                    remembered[(x, y, z)] = part[3];
            }
        }
        catch (Exception ex)
        {
            sapi.Logger.Error("[backrooms] searching: could not read the searched props; they count as unsearched: {0}", ex);
            try
            {
                byte[] raw = sapi.WorldManager.SaveGame.GetData(SaveKey);
                if (raw != null && sapi.WorldManager.SaveGame.GetData(SaveKey + "-unreadable") == null) sapi.WorldManager.SaveGame.StoreData(SaveKey + "-unreadable", raw);
            }
            catch (Exception) { }
            remembered.Clear();
        }
    }

    private void Save()
    {
        if (!dirty) return;
        dirty = false;
        var text = new StringBuilder();
        foreach (var ((x, y, z), code) in remembered) text.Append(x).Append(' ').Append(y).Append(' ').Append(z).Append(' ').Append(code).Append('\n');
        sapi.WorldManager.SaveGame.StoreData(SaveKey, Encoding.UTF8.GetBytes(text.ToString()));
    }

    /// <summary>How many positions are remembered as searched (tests).</summary>
    public int RememberedCount => remembered.Count;

    /// <summary>Saves the remembered positions now, and forgets them in memory so that the next read comes from the save data (tests of a restart).</summary>
    public void ReloadForTest()
    {
        dirty = true;
        Save();
        Load();
    }

    // ----- The gallery (dev, screenshots) -----

    /// <summary>The vertical part chains a tall prop is built of (its "part" variant, bottom first).</summary>
    private static readonly string[][] Stacks = { new[] { "lower", "upper" }, new[] { "base", "mid1", "mid2", "crown" } };

    private TextCommandResult Gallery(IServerPlayer player, int index)
    {
        if (player == null) return TextCommandResult.Error("gallery: a player only");
        if (index < 0 || index >= table.props.Count) return TextCommandResult.Error($"gallery: index 0 to {table.props.Count - 1}");
        SearchEntry entry = table.props[index];
        BlockFacing facing = BlockFacing.HorizontalFromYaw(player.Entity.Pos.Yaw), toward = facing.Opposite, right = facing.GetCW();
        var blocks = sapi.World.BlockAccessor;
        BlockPos at = player.Entity.Pos.AsBlockPos;
        BlockPos Off(int fwd, int side, int up) => at.AddCopy(facing.Normali.X * fwd + right.Normali.X * side, up, facing.Normali.Z * fwd + right.Normali.Z * side);
        for (int f = 1; f <= 6; f++)
            for (int s = -5; s <= 5; s++)
                for (int u = 0; u <= 5; u++) blocks.SetBlock(0, Off(f, s, u));
        // One full block of the entry that has an emptied block: turned toward the player if it turns, the bottom part of a tall prop
        var candidates = full.Where(kv => kv.Value.Entry == entry && kv.Value.Emptied != null).Select(kv => sapi.World.Blocks[kv.Key]).OrderBy(b => b.Id).ToList();
        if (candidates.Count == 0) return TextCommandResult.Success($"gallery {index}: {entry.block}: nothing to show");
        int Score(Block b)
        {
            int score = 0;
            foreach (var pair in b.Variant)
            {
                if (pair.Key is "side" or "facing" or "horizontalorientation") score += pair.Value == toward.Code ? 10 : -10;
                if (pair.Key == "part" && Stacks.Any(st => st.Skip(1).Contains(pair.Value))) score -= 5;
                if (pair.Key == "part" && Stacks.Any(st => st[0] == pair.Value)) score += 2;
            }
            return score;
        }
        Block chosen = candidates.OrderByDescending(Score).First();
        // The parts over it, for a tall prop
        var column = new List<Block> { chosen };
        string part = chosen.Variant["part"];
        string[] stack = part == null ? null : Stacks.FirstOrDefault(st => st[0] == part);
        if (stack != null)
            foreach (string over in stack.Skip(1))
            {
                Block b = OtherPart(chosen, over);
                if (b == null) break;
                column.Add(b);
            }
        Block EmptiedOf(Block b) => full.TryGetValue(b.Id, out Prop p) && p.Emptied != null ? p.Emptied : followers.TryGetValue(b.Id, out Block f) ? f : b;
        // A two-wide prop (the home bar: its "half" l and r) gets its other half beside it, on the left as seen from in front
        string half = chosen.Variant["half"];
        Block HalfOf(Block b) => half == null ? null : sapi.World.GetBlock(new AssetLocation(b.Code.Domain, System.Text.RegularExpressions.Regex.Replace(b.Code.Path, "(?<=-)" + half + "(?=-)", half == "l" ? "r" : "l")));
        for (int u = 0; u < column.Count; u++)
        {
            blocks.SetBlock(column[u].Id, Off(4, -2, u));
            blocks.SetBlock(EmptiedOf(column[u]).Id, Off(4, 2, u));
            if (HalfOf(column[u]) is Block other && other.Id != 0)
            {
                int side = half == "l" ? -1 : 1;
                blocks.SetBlock(other.Id, Off(4, -2 + side, u));
                blocks.SetBlock(EmptiedOf(other).Id, Off(4, 2 + side, u));
            }
        }
        return TextCommandResult.Success($"gallery {index}: {chosen.Code.Path} -> {EmptiedOf(chosen).Code.Path} ({column.Count} high{(half != null ? ", two wide" : "")})");
    }

    // ----- The list (dev) -----

    private TextCommandResult ListSearchables()
    {
        var all = new StringBuilder();
        var groups = new SortedDictionary<string, (string Emptied, SortedSet<string> Loot, SortedSet<string> Materials)>();
        foreach (Block block in api.World.Blocks)
        {
            if (block?.Code == null || !full.TryGetValue(block.Id, out Prop prop)) continue;
            string family = block.Code.Domain + ":" + prop.Entry.block;
            if (!groups.TryGetValue(family, out var g)) groups[family] = g = (prop.Entry.emptied ?? "(remembered)", new SortedSet<string>(), new SortedSet<string>());
            if (block.Drops != null)
                foreach (BlockDropItemStack drop in block.Drops)
                    if (drop?.Code != null) (IsMaterial(prop, drop.Code) ? g.Materials : g.Loot).Add(drop.Code.ToShortString());
        }
        foreach (var (family, g) in groups)
            all.Append(family).Append(" -> ").Append(g.Emptied).Append("\n  loot: ").Append(string.Join(", ", g.Loot)).Append("\n  materials: ").Append(string.Join(", ", g.Materials)).Append('\n');
        // And every block of ours that gives drops but is not in the table, for the table's author
        var rest = new SortedDictionary<string, SortedSet<string>>();
        foreach (Block block in api.World.Blocks)
        {
            if (block?.Code == null || block.Code.Domain != "backrooms" || block.Id == 0 || block.Drops == null || block.Drops.Length == 0) continue;
            if (full.ContainsKey(block.Id) || emptiedBlocks.ContainsKey(block.Id)) continue;
            string first = block.FirstCodePart();
            // (A level's own props share their first part: l14-cabinet, fun-shelf)
            if (System.Text.RegularExpressions.Regex.IsMatch(first, "^(l[0-9]+|fun|end|run|basement|hub)$") && block.Code.Path.Split('-').Length > 1) first += "-" + block.Code.Path.Split('-')[1];
            if (!rest.TryGetValue(first, out var set)) rest[first] = set = new SortedSet<string>();
            foreach (BlockDropItemStack drop in block.Drops)
                if (drop?.Code != null && drop.Code.Path is not ("rubble" or "carpetfibre" or "wallpaperstrip") && !IsMaterial(new Prop { Materials = defaultMaterials }, drop.Code)) set.Add(drop.Code.ToShortString());
        }
        all.Append("\nNOT IN THE TABLE (first code part: drops that are not default materials)\n");
        foreach (var (first, set) in rest.Where(r => r.Value.Count > 0)) all.Append(first).Append(": ").Append(string.Join(", ", set)).Append('\n');
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "night-r2search");
        System.IO.Directory.CreateDirectory(dir);
        string file = System.IO.Path.Combine(dir, "searchlist.txt");
        System.IO.File.WriteAllText(file, all.ToString());
        return TextCommandResult.Success($"{groups.Count} searchable families, {full.Count} blocks, {emptiedBlocks.Count} emptied blocks; full list in {file}");
    }
}

/// <summary>
/// Gives a searchable prop (and its emptied block) the search: hold right-click on it for <see cref="SearchSystem.Seconds"/>.
/// Letting go, looking away or being hurt before then ends it with nothing found; the loot comes in
/// <see cref="OnBlockInteractStop"/> on the server, on the server's own count of how long it was held. A prop with nothing
/// left in it leaves right-click to whatever is in hand (food, a bandage, a block to set down on it). It also makes a
/// searched prop break for its materials only.
/// </summary>
public class BlockBehaviorSearchable : BlockBehavior
{
    /// <summary>Whether a prop of this kind can still have something in it (false: an emptied block that gives its materials only).</summary>
    private readonly bool hasLoot;
    private WorldInteraction[] help;

    public BlockBehaviorSearchable(Block block, bool hasLoot) : base(block)
    {
        this.hasLoot = hasLoot;
    }

    // (Crouched with something in hand the game tries that first, setting it down or using it, and only then the block: a
    // quiet search with a weapon in hand works)
    public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel, ref EnumHandling handling)
    {
        if (blockSel?.Position == null || byPlayer?.Entity == null || SearchSystem.Of(world) is not { } search) return false;
        BlockPos pos = blockSel.Position;
        if (world.Side == EnumAppSide.Server)
        {
            handling = EnumHandling.PreventSubsequent;
            return search.Began(byPlayer, pos);
        }
        if (!hasLoot || search.KnownEmpty(pos, block))
        {
            // (Still the hold that searched it: it does nothing more until the button is let go, so what is in hand is not eaten or set down by it)
            if (search.StillHeld())
            {
                handling = EnumHandling.PreventSubsequent;
                return true;
            }
            if (byPlayer.InventoryManager?.ActiveHotbarSlot?.Empty != false) search.TellEmpty();
            return false;
        }
        handling = EnumHandling.PreventSubsequent;
        search.HoldGoesOn();
        world.PlaySoundAt(new AssetLocation("game:sounds/block/cloth"), pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5, byPlayer, true, 10, 0.5f);
        EntityPlayer entity = byPlayer.Entity;
        world.RegisterCallback(_ => Rustle(world, entity, byPlayer, pos, 5), 450);
        return true;
    }

    /// <summary>The sound of rummaging, every so often while the hold lasts.</summary>
    private void Rustle(IWorldAccessor world, EntityPlayer entity, IPlayer player, BlockPos pos, int repeats)
    {
        if (repeats <= 0 || entity.Controls.HandUse != EnumHandInteract.BlockInteract || world.BlockAccessor.GetBlock(pos).Id != block.Id) return;
        world.PlaySoundAt(new AssetLocation("game:sounds/block/cloth"), pos.X + 0.5, pos.Y + 0.5, pos.Z + 0.5, player, true, 10, 0.5f);
        world.RegisterCallback(_ => Rustle(world, entity, player, pos, repeats - 1), 450);
    }

    public override bool OnBlockInteractStep(float secondsUsed, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel, ref EnumHandling handling)
    {
        handling = EnumHandling.PreventSubsequent;
        SearchSystem search = SearchSystem.Of(world);
        // (The server keeps it open until the client's stop arrives, unless the player was hurt)
        if (world.Side == EnumAppSide.Server) return search?.Holding(byPlayer) ?? true;
        search?.HoldGoesOn();
        return secondsUsed < SearchSystem.Seconds || !hasLoot || blockSel?.Position == null || search?.KnownEmpty(blockSel.Position, block) == true;
    }

    public override void OnBlockInteractStop(float secondsUsed, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel, ref EnumHandling handling)
    {
        handling = EnumHandling.PreventSubsequent;
        if (blockSel?.Position == null) return;
        if (world.Side == EnumAppSide.Client && secondsUsed >= SearchSystem.Seconds) SearchSystem.Of(world)?.Done(blockSel.Position);
        if (world.Side != EnumAppSide.Server || byPlayer is not IServerPlayer player) return;
        SearchSystem.Of(world)?.Finished(player, blockSel.Position, secondsUsed);
    }

    public override bool OnBlockInteractCancel(float secondsUsed, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel, ref EnumHandling handling)
    {
        handling = EnumHandling.PreventSubsequent;
        SearchSystem search = SearchSystem.Of(world);
        if (world.Side == EnumAppSide.Server) search?.Cancelled(byPlayer);
        else search?.LetGo(secondsUsed, hasLoot && blockSel?.Position != null && !search.KnownEmpty(blockSel.Position, block));
        return true;
    }

    public override ItemStack[] GetDrops(IWorldAccessor world, BlockPos pos, IPlayer byPlayer, ref float dropQuantityMultiplier, ref EnumHandling handling)
    {
        if (world.Side != EnumAppSide.Server) return null;
        SearchSystem search = SearchSystem.Of(world);
        if (search == null || !search.IsSearched(pos, block)) return null;
        // (Taken apart whole with a saw or hammer: the other behaviour's drop)
        if (block.GetBehavior<BlockBehaviorDismantle>() is { } dismantle && dismantle.TakesWhole(byPlayer?.InventoryManager?.ActiveHotbarSlot)) return null;
        handling = EnumHandling.PreventSubsequent;
        return search.RollMaterials(world, block, byPlayer, dropQuantityMultiplier);
    }

    // (A prop known to have nothing left in it shows no "Search")
    public override int GetPlacedBlockInteractionHelpCount(IWorldAccessor world, BlockSelection selection, IPlayer forPlayer, ref EnumHandling handling) => Offers(world, selection) ? 1 : 0;

    public override WorldInteraction[] GetPlacedBlockInteractionHelp(IWorldAccessor world, BlockSelection selection, IPlayer forPlayer, ref EnumHandling handling)
    {
        if (!Offers(world, selection)) return Array.Empty<WorldInteraction>();
        help ??= new[] { new WorldInteraction { ActionLangCode = "backrooms:heldhelp-search", MouseButton = EnumMouseButton.Right } };
        return help;
    }

    private bool Offers(IWorldAccessor world, BlockSelection selection) =>
        hasLoot && (selection?.Position == null || SearchSystem.Of(world)?.KnownEmpty(selection.Position, block) != true);
}
