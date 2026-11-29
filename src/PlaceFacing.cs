using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Backrooms;

/// <summary>
/// Which way a turned block of this mod faces when a player sets it down. The mod's models face the way their
/// <c>side</c> (or <c>facing</c>) says: a north desk, chair, vending machine or locker has its front to the north.
/// The game's <c>Block.SuggestedHVOrientation</c> gives the way the player looks, so a piece set down with it turned its
/// back on whoever placed it (the take-whole furniture since 0.701.3, the plushes): it is turned round here. Two kinds
/// keep the way the player looks, as before: beds (the head away from you, as the game's own beds lie) and the built
/// twins of the building recipes (walls, facades and roofs, whose placing builders already know).
/// </summary>
public static class PlaceFacing
{
    public static BlockFacing For(Block block, IPlayer byPlayer, BlockSelection blockSel)
    {
        BlockFacing look = Block.SuggestedHVOrientation(byPlayer, blockSel)[0];
        return KeepsLook(block) ? look : look.Opposite;
    }

    public static bool KeepsLook(Block block) => block is Needs.Beds.BlockBackroomsBed || block.Code?.Path.StartsWith("built-", System.StringComparison.Ordinal) == true;
}
