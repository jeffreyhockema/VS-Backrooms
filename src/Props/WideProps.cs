using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Backrooms.Props;

/// <summary>
/// The props more than one block wide or deep (a long sofa's two halves, a bed's head and foot, a tent's four quarters,
/// a goal's three posts in two tiers): where each block of one sits from the one the creative inventory holds (the
/// anchor), as the levels set them down. With these, <see cref="BlockBehaviorTurnToPlacer"/> sets the whole prop down
/// from its anchor, turned to face whoever places it. Read off each family's own generator code
/// (src/Worldgen), so a placed prop is the same shape as a found one. Families not here are set down a block at a time,
/// as before.
/// </summary>
public static class WideProps
{
    /// <summary>One block of a prop: its parts' variant values, and where it sits from the anchor.</summary>
    /// <param name="Right">Blocks along the prop's own right hand (looking the way it faces); negative is its left, the viewer's right.</param>
    /// <param name="Forward">Blocks the way it faces; negative is behind it.</param>
    /// <param name="Up">Blocks up.</param>
    public sealed record Part(KeyValuePair<string, string>[] Values, int Right, int Forward, int Up);

    /// <summary>A family: its code without its variant values, whether it turns (a <c>side</c> variant) or lies by the compass, and its parts, anchor first.</summary>
    public sealed record Family(string Code, bool Compass, Part[] Parts);

    // Each: the family's code (without its variant values), then its blocks, the anchor (the one the creative inventory
    // holds) first: "group=value;group=value@right,forward,up". A leading ! is a family with no side, set by the compass
    // (right is east, forward is north).
    private static readonly string[] Specs =
    {
        // Sat on or stood behind: the next part to the prop's own right
        "longsofa part=l@0,0,0 part=r@1,0,0",
        "l73-settee part=l@0,0,0 part=r@1,0,0",
        "basement-sofa half=l@0,0,0 half=r@1,0,0",
        "basement-bench half=l@0,0,0 half=r@1,0,0",
        "basement-pooltable half=l@0,0,0 half=r@1,0,0",
        "basement-bar half=l;part=lower@0,0,0 half=r;part=lower@1,0,0 half=l;part=upper@0,0,1 half=r;part=upper@1,0,1",
        "l23-counter part=l@0,0,0 part=m@1,0,0 part=r@2,0,0",
        // Hung on a wall or built into one: the next part to the right as seen from in front
        "firedoor half=l@0,0,0 half=r@-1,0,0",
        "l73-sampler part=l@0,0,0 part=r@-1,0,0",
        "l188-headboard lr=l@0,0,0 lr=r@-1,0,0",
        "l52-post part=l;half=lower@0,0,0 part=r;half=lower@-1,0,0 part=l;half=upper@0,0,1 part=r;half=upper@-1,0,1",
        "l52-goal part=l;half=lower@0,0,0 part=m;half=lower@-1,0,0 part=r;half=lower@-2,0,0 part=l;half=upper@0,0,1 part=m;half=upper@-1,0,1 part=r;half=upper@-2,0,1",
        "l52-dugout part=l;half=lower@0,0,0 part=m;half=lower@-1,0,0 part=r;half=lower@-2,0,0 part=l;half=upper@0,0,1 part=m;half=upper@-1,0,1 part=r;half=upper@-2,0,1",
        "l52-score part=l;row=lo@0,0,0 part=m;row=lo@-1,0,0 part=r;row=lo@-2,0,0 part=l;row=hi@0,0,1 part=m;row=hi@-1,0,1 part=r;row=hi@-2,0,1",
        "l73-tapestry part=bl@0,0,0 part=br@-1,0,0 part=tl@0,0,1 part=tr@-1,0,1",
        "l974-window part=bl@0,0,0 part=br@-1,0,0 part=tl@0,0,1 part=tr@-1,0,1",
        "l188-window part=ll@0,0,0 part=lr@-1,0,0 part=ul@0,0,1 part=ur@-1,0,1",
        "l188-window-scene part=ll@0,0,0 part=lr@-1,0,0 part=ul@0,0,1 part=ur@-1,0,1",
        "l188-stairwindow part=ll@0,0,0 part=lr@-1,0,0 part=ul@0,0,1 part=ur@-1,0,1",
        "l188-outerwindow part=ll@0,0,0 part=lr@-1,0,0 part=ul@0,0,1 part=ur@-1,0,1",
        "l188-entrywindow part=ll@0,0,0 part=lr@-1,0,0 part=ul@0,0,1 part=ur@-1,0,1",
        "basement-lift half=l;part=lower@0,0,0 half=r;part=lower@-1,0,0 half=l;part=upper@0,0,1 half=r;part=upper@-1,0,1 half=l;part=dial@0,0,2 half=r;part=dial@-1,0,2",
        "cagelift half=l;part=lower@0,0,0 half=r;part=lower@-1,0,0 half=l;part=upper@0,0,1 half=r;part=upper@-1,0,1 half=l;part=dial@0,0,2 half=r;part=dial@-1,0,2",
        "liftdoor half=l;part=lower@0,0,0 half=r;part=lower@-1,0,0 half=l;part=upper@0,0,1 half=r;part=upper@-1,0,1 half=l;part=header@0,0,2 half=r;part=header@-1,0,2",
        // Lain on: the foot the way the prop faces (a stretcher, a table, a tub, the dead), or behind it (a bunk)
        "l14-gurney part=head@0,0,0 part=foot@0,1,0",
        "l14-optable part=head@0,0,0 part=foot@0,1,0",
        "l974-bathtub part=head@0,0,0 part=foot@0,1,0",
        "l15-corpse pose=head@0,0,0 pose=feet@0,1,0",
        "l15-bunk part=head@0,0,0 part=foot@0,-1,0",
        // Tents: the far quarters to the right, the back ones behind
        "camptent part=nw@0,0,0 part=ne@1,0,0 part=sw@0,-1,0 part=se@1,-1,0",
        "l23-tent part=nw@0,0,0 part=ne@1,0,0 part=sw@0,-1,0 part=se@1,-1,0",
        // By the compass
        "!l974-rug part=nw@0,0,0 part=ne@1,0,0 part=sw@0,-1,0 part=se@1,-1,0",
        "!l188-hatch part=nw@0,0,0 part=ne@1,0,0 part=sw@0,-1,0 part=se@1,-1,0",
    };

    private static readonly Dictionary<string, Family> ByCode = Specs.Select(Parse).ToDictionary(f => f.Code, StringComparer.Ordinal);

    private static Family Parse(string spec)
    {
        string[] words = spec.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        bool compass = words[0].StartsWith('!');
        var parts = words.Skip(1).Select(w =>
        {
            string[] at = w.Split('@');
            var values = at[0].Split(';').Select(v => v.Split('=')).Select(kv => new KeyValuePair<string, string>(kv[0], kv[1])).ToArray();
            int[] o = at[1].Split(',').Select(n => int.Parse(n, CultureInfo.InvariantCulture)).ToArray();
            return new Part(values, o[0], o[1], o[2]);
        }).ToArray();
        return new Family(words[0].TrimStart('!'), compass, parts);
    }

    /// <summary>Every family, for the dev listing.</summary>
    public static IEnumerable<Family> All => ByCode.Values;

    /// <summary>The family a block is the anchor of (every part group at the anchor's value, and every other part's block there), or null.</summary>
    public static Family AnchorOf(IWorldAccessor world, Block block)
    {
        if (block?.Code == null || block.Code.Domain != "backrooms" || block.Variant == null) return null;
        if (!ByCode.TryGetValue(BasePath(block), out Family family)) return null;
        Part anchor = family.Parts[0];
        if (!anchor.Values.All(kv => block.Variant.TryGetValue(kv.Key, out string v) && v == kv.Value)) return null;
        if (!family.Compass && !block.Variant.ContainsKey("side")) return null;
        // (At least one other block must be there: a family whose blocks are all missing is no prop)
        return family.Parts.Skip(1).Any(p => BlockOf(world, block, p) != null) ? family : null;
    }

    /// <summary>The block of a part, as the anchor is otherwise (its look, its side), or null if there is none.</summary>
    public static Block BlockOf(IWorldAccessor world, Block anchor, Part part)
    {
        Block at = anchor;
        foreach (var kv in part.Values)
        {
            if (!at.Variant.ContainsKey(kv.Key)) return null;
            at = world.GetBlock(BlockCodes.WithVariant(at, kv.Key, kv.Value));
            if (at == null) return null;
        }
        return at;
    }

    /// <summary>Where a part sits, from the anchor's position, for a prop facing <paramref name="facing"/> (null: by the compass).</summary>
    public static BlockPos Offset(BlockPos anchor, Part part, BlockFacing facing)
    {
        // Facing f (x, z), its right hand is (-z, x): north's right is east
        int fx = facing?.Normali.X ?? 0, fz = facing?.Normali.Z ?? -1;
        int rx = -fz, rz = fx;
        return anchor.AddCopy(part.Right * rx + part.Forward * fx, part.Up, part.Right * rz + part.Forward * fz);
    }

    /// <summary>The block's code path without its variant values (they follow its base name in order).</summary>
    public static string BasePath(Block block)
    {
        string suffix = string.Concat(block.Variant.Values.Select(v => "-" + v));
        string path = block.Code.Path;
        return path.EndsWith(suffix, StringComparison.Ordinal) ? path[..^suffix.Length] : path;
    }
}
