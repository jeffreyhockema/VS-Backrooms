using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace Backrooms.Props;

/// <summary>
/// Sets a block down turned to face whoever sets it down (<see cref="PlaceFacing"/>), as the take-whole furniture
/// (<see cref="Salvage.BlockBehaviorDismantle"/>) is: a block with a <c>side</c> variant (the four directions) or an
/// <c>axis</c> one (we or ns). Placing only: what it drops, what picking it gives and how a schematic turns it are
/// the block's own, as before.
/// </summary>
public class BlockBehaviorTurnToPlacer : BlockBehavior
{
    private readonly string group;

    public BlockBehaviorTurnToPlacer(Block block, string group) : base(block)
    {
        this.group = group;
    }

    public override bool TryPlaceBlock(IWorldAccessor world, IPlayer byPlayer, ItemStack itemstack, BlockSelection blockSel, ref EnumHandling handling, ref string failureCode)
    {
        if (byPlayer == null) return false;
        handling = EnumHandling.PreventDefault;
        BlockFacing facing = PlaceFacing.For(block, byPlayer, blockSel);
        Block turned = world.GetBlock(BlockCodes.WithVariant(block, group, Value(group, facing))) ?? block;
        if (!turned.CanPlaceBlock(world, byPlayer, blockSel, ref failureCode)) return false;
        turned.DoPlaceBlock(world, byPlayer, blockSel, itemstack);
        return true;
    }

    public static string Value(string group, BlockFacing facing) => group == "side" ? facing.Code : facing.Axis == EnumAxis.Z ? "we" : "ns";
}

/// <summary>
/// The Backrooms' furniture and props come in four turned forms (the levels set each one facing where it should), but
/// only the north one is in the creative inventory, and it was set down facing north whichever way you stood: of some
/// 780 such block types only the handful with an orientable behaviour (and the take-whole furniture) turned. Every
/// one of this mod's blocks with a <c>side</c> or <c>axis</c> variant whose turned forms all exist, that has nothing of
/// its own for placing (an orientable or take-whole behaviour, a door's, a bed's own block code), now turns to face you.
/// After the assets load, on both sides (the client places too, ahead of the server).
/// </summary>
public class TurnToPlacerSystem : ModSystem
{
    private static readonly string[] Sides = { "north", "east", "south", "west" };
    private static readonly string[] Axes = { "we", "ns" };

    // After the systems that give blocks their placing behaviours (props, the Hub's and Level 3999's doors)
    public override double ExecuteOrder() => 1.5;

    public override void AssetsFinalize(ICoreAPI api)
    {
        int given = 0;
        foreach (Block block in api.World.Blocks)
        {
            if (block?.Code == null || block.Code.Domain != "backrooms" || block.Variant == null) continue;
            string group = block.Variant.ContainsKey("side") ? "side" : block.Variant.ContainsKey("axis") ? "axis" : null;
            if (group == null) continue;
            string[] values = group == "side" ? Sides : Axes;
            if (!values.Contains(block.Variant[group])) continue;
            if (!values.All(v => api.World.GetBlock(BlockCodes.WithVariant(block, group, v)) != null)) continue;
            if (PlacesItself(block)) continue;
            Regions.BehaviorInjection.Add(block, new BlockBehaviorTurnToPlacer(block, group));
            given++;
        }
        if (api.Side == EnumAppSide.Server)
            api.Logger.Notification("[backrooms] turn to face you: {0} blocks (every turned form) are set down facing whoever places them", given);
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
