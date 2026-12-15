using System;
using HarmonyLib;
using Vintagestory.API.Common;

namespace Backrooms.Wear;

/// <summary>
/// Pleather armour was retired for carpet armour (feedback round 2026-11): the game's remapper (<c>config/remaps.json</c>) turns every
/// old piece into the same piece of carpet armour but only swaps the code, so a piece keeps its remaining uses (a full 175 of pleather's 175
/// reads 175/250). A converted piece wants its share instead (a full one 250/250). The remapper leaves no mark, so the first time the game
/// asks a carpet armour piece how much life it has, a piece with a stored durability of at most pleather's 175 is scaled once by 250/175
/// and stamped (<see cref="ScaledKey"/>); every piece the game meets is stamped, so none is scaled twice. (Cost: a carpet piece that was
/// made as carpet and worn down to 175 or less before this ran gets the same one-time scaling.)
/// </summary>
public class ConvertedPleather : ModSystem
{
    private const string HarmonyId = "backroomsss.convertedpleather";
    /// <summary>The stack attribute that says a carpet armour piece has been through the check.</summary>
    public const string ScaledKey = "backrooms:durscaled";
    public const int PleatherLife = 175, CarpetLife = 250;

    private static int users;
    private static readonly object gate = new();
    private static Harmony harmony;

    public override void Start(ICoreAPI api)
    {
        lock (gate)
        {
            if (users++ > 0) return;
            harmony = new Harmony(HarmonyId);
            harmony.UnpatchAll(HarmonyId);
            try
            {
                var m = AccessTools.Method(typeof(CollectibleObject), nameof(CollectibleObject.GetRemainingDurability), new[] { typeof(ItemStack) });
                harmony.Patch(m, prefix: new HarmonyMethod(typeof(ConvertedPleather), nameof(Prefix)));
            }
            catch (Exception e) { api.Logger.Warning("[backrooms] converted pleather: the hook could not be applied ({0}); converted armour keeps its absolute uses", e.Message); }
        }
    }

    public override void Dispose()
    {
        lock (gate)
        {
            if (--users > 0) return;
            harmony?.UnpatchAll(HarmonyId);
            harmony = null;
        }
    }

    public static void Prefix(ItemStack itemstack)
    {
        try
        {
            AssetLocation code = itemstack?.Collectible?.Code;
            if (code == null || code.Domain != "backrooms" || !code.Path.StartsWith("armor-carpet-")) return;
            Scale(itemstack);
        }
        catch (Exception) { /* a stack we cannot read is left as it is */ }
    }

    /// <summary>Scales a piece once; returns whether it changed the durability.</summary>
    public static bool Scale(ItemStack stack)
    {
        var attrs = stack.Attributes;
        if (attrs == null || attrs.HasAttribute(ScaledKey)) return false;
        attrs.SetInt(ScaledKey, 1);
        if (!attrs.HasAttribute("durability")) return false;
        int d = (int)attrs.GetDecimal("durability", CarpetLife);
        if (d > PleatherLife) return false;
        attrs.SetInt("durability", Math.Min(CarpetLife, (int)Math.Round(d * (double)CarpetLife / PleatherLife)));
        return true;
    }
}
