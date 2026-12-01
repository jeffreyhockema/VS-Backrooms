using System;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace Backrooms.Props;

/// <summary>
/// Sets a block down turned to face whoever sets it down (<see cref="PlaceFacing"/>), as the take-whole furniture
/// (<see cref="Salvage.BlockBehaviorDismantle"/>) is: a block with a <c>side</c> variant (the four directions) or an
/// <c>axis</c> one (we or ns). A prop two or three blocks high (a <c>part</c>, <c>half</c>, <c>row</c> or <c>tier</c>
/// variant of <c>lower</c> and <c>upper</c>, and <c>middle</c> if it has one) is set down whole from its lower block:
/// the blocks over it go on top, turned the same way, and if there is no room for them nothing is set down. Placing
/// only: what it drops, what picking it gives and how a schematic turns it are the block's own, as before (breaking one
/// block of a tall prop leaves the others, as in the levels).
/// </summary>
public class BlockBehaviorTurnToPlacer : BlockBehavior
{
    private readonly string group, stackGroup;
    private readonly string[] tiers;

    public BlockBehaviorTurnToPlacer(Block block, string group, string stackGroup = null, string[] tiers = null) : base(block)
    {
        this.group = group;
        this.stackGroup = stackGroup;
        this.tiers = tiers;
    }

    public override bool TryPlaceBlock(IWorldAccessor world, IPlayer byPlayer, ItemStack itemstack, BlockSelection blockSel, ref EnumHandling handling, ref string failureCode)
    {
        if (byPlayer == null) return false;
        handling = EnumHandling.PreventDefault;
        Block turned = block;
        if (group != null)
        {
            BlockFacing facing = PlaceFacing.For(block, byPlayer, blockSel);
            turned = world.GetBlock(BlockCodes.WithVariant(block, group, Value(group, facing))) ?? block;
        }
        if (!turned.CanPlaceBlock(world, byPlayer, blockSel, ref failureCode)) return false;

        // The blocks over a tall prop's lower one: each must exist and have room, or nothing is set down
        Block[] above = Array.Empty<Block>();
        if (stackGroup != null && turned.Variant[stackGroup] == tiers[0])
        {
            above = tiers.Skip(1).Select(t => world.GetBlock(BlockCodes.WithVariant(turned, stackGroup, t))).ToArray();
            if (above.Any(b => b == null)) above = Array.Empty<Block>();
            for (int i = 0; i < above.Length; i++)
            {
                BlockPos pos = blockSel.Position.UpCopy(i + 1);
                if (pos.Y >= world.BlockAccessor.MapSizeY) { failureCode = "outsideworld"; return false; }
                if (!world.BlockAccessor.GetBlock(pos).IsReplacableBy(above[i])) { failureCode = "notreplaceable"; return false; }
                if (!above[i].CanPlaceBlock(world, byPlayer, Above(blockSel, i + 1), ref failureCode)) return false;
            }
        }

        turned.DoPlaceBlock(world, byPlayer, blockSel, itemstack);
        for (int i = 0; i < above.Length; i++) above[i].DoPlaceBlock(world, byPlayer, Above(blockSel, i + 1), itemstack);
        return true;
    }

    private static BlockSelection Above(BlockSelection blockSel, int up) =>
        new() { Position = blockSel.Position.UpCopy(up), Face = blockSel.Face, HitPosition = blockSel.HitPosition };

    public static string Value(string group, BlockFacing facing) => group == "side" ? facing.Code : facing.Axis == EnumAxis.Z ? "we" : "ns";
}

/// <summary>
/// The Backrooms' furniture and props come in four turned forms (the levels set each one facing where it should), but
/// only the north one is in the creative inventory, and it was set down facing north whichever way you stood: of some
/// 780 such block types only the handful with an orientable behaviour (and the take-whole furniture) turned. Every
/// one of this mod's blocks with a <c>side</c> or <c>axis</c> variant whose turned forms all exist, that has nothing of
/// its own for placing (an orientable or take-whole behaviour, a door's, a bed's own block code), now turns to face you.
/// A tall prop's lower block (lower and upper, see <see cref="BlockBehaviorTurnToPlacer"/>) sets the whole prop down,
/// turned or not. After the assets load, on both sides (the client places too, ahead of the server).
/// </summary>
public class TurnToPlacerSystem : ModSystem
{
    private static readonly string[] Sides = { "north", "east", "south", "west" };
    private static readonly string[] Axes = { "we", "ns" };
    // The variant groups that stack a prop's blocks one on another, bottom first (pitched roofs' and walls' lower and
    // upper forms, under other group names, are not stacked: they sit side by side or diagonally)
    private static readonly string[] StackGroups = { "part", "half", "row", "tier" };
    private static readonly string[] Tiers = { "lower", "middle", "upper" };

    /// <summary>How many blocks were given the behaviour, and how many of those set a tall prop down whole.</summary>
    public static int Given, Stacking;

    // After the systems that give blocks their placing behaviours (props, the Hub's and Level 3999's doors)
    public override double ExecuteOrder() => 1.5;

    public override void AssetsFinalize(ICoreAPI api)
    {
        int given = 0, stacking = 0;
        foreach (Block block in api.World.Blocks)
        {
            if (block?.Code == null || block.Code.Domain != "backrooms" || block.Variant == null || block.Variant.Count == 0) continue;
            string group = block.Variant.ContainsKey("side") ? "side" : block.Variant.ContainsKey("axis") ? "axis" : null;
            if (group != null)
            {
                string[] values = group == "side" ? Sides : Axes;
                if (!values.Contains(block.Variant[group]) || !values.All(v => api.World.GetBlock(BlockCodes.WithVariant(block, group, v)) != null)) group = null;
            }
            string stackGroup = null;
            string[] tiers = null;
            foreach (string g in StackGroups)
            {
                if (!block.Variant.TryGetValue(g, out string value) || value != "lower") continue;
                string[] have = Tiers.Where(t => api.World.GetBlock(BlockCodes.WithVariant(block, g, t)) != null).ToArray();
                if (have.Length < 2 || have[^1] != "upper") continue;
                stackGroup = g;
                tiers = have;
                break;
            }
            if (group == null && stackGroup == null) continue;
            if (PlacesItself(block)) continue;
            Regions.BehaviorInjection.Add(block, new BlockBehaviorTurnToPlacer(block, group, stackGroup, tiers));
            given++;
            if (stackGroup != null) stacking++;
        }
        Given = given;
        Stacking = stacking;
        if (api.Side == EnumAppSide.Server)
            api.Logger.Notification("[backrooms] turn to face you: {0} blocks are set down facing whoever places them or whole ({1} of them the lower block of a tall prop, set down with the blocks over it)", given, stacking);
    }

    /// <summary>Whether the block, or one of its behaviours, has a way of its own to be set down.</summary>
    private static bool PlacesItself(Block block)
    {
        var blockArgs = new[] { typeof(IWorldAccessor), typeof(IPlayer), typeof(ItemStack), typeof(BlockSelection), typeof(string).MakeByRefType() };
        if (block.GetType().GetMethod(nameof(Block.TryPlaceBlock), blockArgs)?.DeclaringType != typeof(Block)) return true;
        var behaviourArgs = new[] { typeof(IWorldAccessor), typeof(IPlayer), typeof(ItemStack), typeof(BlockSelection), typeof(EnumHandling).MakeByRefType(), typeof(string).MakeByRefType() };
        return block.BlockBehaviors?.Any(b => b is BlockBehaviorHorizontalOrientable or Salvage.BlockBehaviorDismantle
            || b.GetType().GetMethod(nameof(BlockBehavior.TryPlaceBlock), behaviourArgs)?.DeclaringType != typeof(BlockBehavior)) == true;
    }
}
