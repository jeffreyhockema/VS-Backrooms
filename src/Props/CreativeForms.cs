using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;

namespace Backrooms.Props;

/// <summary>
/// The creative inventory lists one form of each of this mod's blocks (the north one, the lower one, the first colour),
/// so a builder could not have the other colours, papers, signs and designs that the levels are built with. Each block
/// listed there now brings the forms of it that look different with it: one entry per colour, palette, decor, sign,
/// design, kind and the like, in the same tabs and turned and stacked as the listed one is. Not listed, as in the game's
/// own blocks: the turned forms (a prop turns to face you, <see cref="TurnToPlacerSystem"/>), the parts of a prop more
/// than one block big (its lower block sets it down whole), and its states (on and off, open and shut, lit, worn by
/// use), which come of using it. A block none of whose forms is listed (a way out of a level, a builder's twin) stays
/// out. Only the creative tabs change: no block's code, drops or behaviour. After the assets load, on both sides.
/// </summary>
public class CreativeFormsSystem : ModSystem
{
    // Variant groups that turn, split or switch a block rather than give it another look
    private static readonly HashSet<string> NotLookGroups = new(StringComparer.Ordinal)
    {
        "side", "facing", "axis", "dir", "hinge", "pier", "rise", "turn", "way", "join", "joins", "belt", "lined", "conf", "shift",
        "north", "east", "south", "west",
        "part", "half", "row", "tier", "quad", "corner", "col", "lr", "hand", "end", "cell", "piece", "q", "a", "b", "c", "leaf",
        "pose", "phase", "height", "course", "fill", "form", "backing", "family",
        "state", "stage", "glass", "light",
    };

    // A family with more looks than this (a sign's every letter and number, say) lists none of them more: the menu
    // would be all one block
    private const int MaxPerFamily = 24;

    // Words in a value that turn, split or switch the block: a "kind" of redyellow-ns is a look (redyellow) and a way
    // (ns), so only the kinds that run ns as the listed one does come with it, and a kind of only such words (head,
    // foot) is no look at all
    private static readonly HashSet<string> NotLookWords = new(StringComparer.Ordinal)
    {
        "north", "east", "south", "west", "we", "ns", "ew", "sn",
        "head", "foot", "feet", "l", "r", "m", "left", "right", "lower", "upper", "middle", "mid", "top", "bottom", "base",
        "on", "off", "open", "closed", "shut", "lit", "dead", "ajar", "locked", "broken", "flicker",
    };

    // Families whose numbers count what is left (a cake's slices, a plate's cookies) rather than tell looks apart
    private static readonly HashSet<string> CountingFamilies = new(StringComparer.Ordinal) { "fun-cake", "fun-cookieplate" };

    /// <summary>The block codes the server's pass added to the creative inventory (for the dev listing).</summary>
    public static IReadOnlyList<string> Added { get; private set; } = Array.Empty<string>();

    /// <summary>The families with more looks than <see cref="MaxPerFamily"/>, left as they were (for the dev listing).</summary>
    public static IReadOnlyList<string> Skipped { get; private set; } = Array.Empty<string>();

    // After the blocks' own tabs are read (they come with the assets) and the placing behaviours (1.5)
    public override double ExecuteOrder() => 1.6;

    public override void AssetsFinalize(ICoreAPI api)
    {
        // (Lists of this pass's own: in single player the client's and the server's run side by side)
        var added = new List<string>();
        var skipped = new List<string>();
        var families = new Dictionary<string, List<Block>>(StringComparer.Ordinal);
        foreach (Block block in api.World.Blocks)
        {
            if (block?.Code == null || block.Code.Domain != "backrooms" || block.Variant == null || block.Variant.Count == 0) continue;
            string key = BasePath(block) + "|" + string.Join(",", block.Variant.Keys);
            if (!families.TryGetValue(key, out var list)) families[key] = list = new List<Block>();
            list.Add(block);
        }
        foreach (var family in families.Values)
        {
            List<Block> listed = family.Where(b => b.CreativeInventoryTabs?.Length > 0).ToList();
            if (listed.Count == 0 || listed.Count == family.Count || listed.Any(b => b.CreativeInventoryStacks != null)) continue;
            string[] groups = family[0].Variant.Keys.ToArray();
            bool counting = CountingFamilies.Contains(BasePath(family[0]));
            // (Compass words only where the family joins on more than one side: a cabinet's kind e is a look)
            var compass = groups.Where(g => family.Any(b => Words(b.Variant[g]).Any(w => w.Length > 1 && IsCompass(w)))).ToHashSet();
            string Look(Block b, string g) => string.Join("-", Words(b.Variant[g]).Where(w => !IsNotLookWord(w, counting, compass.Contains(g))));
            string NotLook(Block b, string g) => string.Join("-", Words(b.Variant[g]).Where(w => IsNotLookWord(w, counting, compass.Contains(g))));
            string[] looks = groups.Where(g => !NotLookGroups.Contains(g) && family.Select(b => Look(b, g)).Distinct().Count() > 1).ToArray();
            if (looks.Length == 0) continue;
            Block template = listed[0];
            string LookOf(Block b) => string.Join("|", looks.Select(g => b.Variant[g]));
            bool SameOtherwise(Block b) => groups.All(g => looks.Contains(g)
                ? NotLook(b, g) == NotLook(template, g)
                : b.Variant[g] == template.Variant[g]);
            var shown = new HashSet<string>(listed.Select(LookOf), StringComparer.Ordinal);
            var more = new List<Block>();
            foreach (Block b in family)
                if (!(b.CreativeInventoryTabs?.Length > 0) && SameOtherwise(b) && shown.Add(LookOf(b))) more.Add(b);
            if (more.Count > MaxPerFamily) { skipped.Add($"{BasePath(template)} ({more.Count})"); continue; }
            foreach (Block b in more)
            {
                b.CreativeInventoryTabs = (string[])template.CreativeInventoryTabs.Clone();
                added.Add(b.Code.Path);
            }
        }
        if (api.Side != EnumAppSide.Server) return;
        Added = added;
        Skipped = skipped;
        api.Logger.Notification("[backrooms] creative inventory: {0} more forms of listed blocks that look different (colours, designs, kinds); {1} families with too many left as they were", added.Count, skipped.Count);
    }

    /// <summary>The words of a value: each gives a look, or turns, splits or switches the block.</summary>
    private static IEnumerable<string> Words(string value) => value.Split('-', '_');
    private static bool IsNotLookWord(string word, bool counting, bool compass) =>
        NotLookWords.Contains(word) || counting && word.All(char.IsDigit) || compass && IsCompass(word);

    // n, ne, nes, nesw and the like: the sides a post or rail joins on
    private static bool IsCompass(string word) => word.Length is > 0 and <= 4 && word.All(c => c is 'n' or 'e' or 's' or 'w') && word.Distinct().Count() == word.Length;

    /// <summary>The block's code path without its variant values (they follow its base name in order).</summary>
    private static string BasePath(Block block)
    {
        string suffix = string.Concat(block.Variant.Values.Select(v => "-" + v));
        string path = block.Code.Path;
        return path.EndsWith(suffix, StringComparison.Ordinal) ? path[..^suffix.Length] : path;
    }
}
