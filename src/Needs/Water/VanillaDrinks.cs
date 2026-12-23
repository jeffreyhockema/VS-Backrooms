using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NeedsApi = Backrooms.Needs.Needs;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Backrooms.Worldgen;
using Vintagestory.GameContent;

namespace Backrooms.Needs.Water;

/// <summary>
/// A vanilla liquid drunk from a bowl, jug, bucket or cup fills the water bar (with thirst on): the game gives those drinks
/// satiety only, and plain water none at all (a container of water cannot be drunk). Two patches on
/// <c>BlockLiquidContainerBase</c>, which every vanilla liquid container is: water gets a nutrition entry of nothing (so
/// the held container can be drunk from, on both sides), and a drink the game finishes hydrates by the litres it took.
/// </summary>
public class VanillaDrinks : ModSystem
{
    private const string HarmonyId = "backroomsss.vanilladrinks";
    private static int users;
    private static readonly object gate = new();
    private static Harmony harmony;

    /// <summary>Hydration per litre by liquid, in the meter's own units (0..1500): as a litre drunk from clean water in the world
    /// (<c>WaterClass.CleanHydration</c>, 600, the same as a bottle of Almond Water): water and juice 600, milk 500, cider, wine and
    /// mead 300, spirits 50, vinegar -200 (brine's -300 is the world's own). Other liquids give none.</summary>
    public static float PerLitre(string path)
    {
        if (path == null) return 0;
        if (path.StartsWith("waterportion") || path.StartsWith("juiceportion")) return WaterClass.CleanHydration;
        if (path.StartsWith("milkportion")) return 500;
        if (path.StartsWith("ciderportion")) return 300;
        if (path.StartsWith("spiritportion")) return 50;
        if (path.StartsWith("vinegarportion")) return -200;
        return 0;
    }

    public override void Start(ICoreAPI api)
    {
        lock (gate)
        {
            if (users++ > 0) return;
            harmony = new Harmony(HarmonyId);
            harmony.UnpatchAll(HarmonyId);
            try
            {
                var perLitre = AccessTools.Method(typeof(BlockLiquidContainerBase), nameof(BlockLiquidContainerBase.GetNutritionPropertiesPerLitre));
                var eatStop = AccessTools.Method(typeof(BlockLiquidContainerBase), "tryEatStop");
                harmony.Patch(perLitre, postfix: new HarmonyMethod(typeof(VanillaDrinks), nameof(PerLitrePostfix)));
                var fill = AccessTools.Method(typeof(BlockLiquidContainerBase), nameof(BlockLiquidContainerBase.TryFillFromBlock),
                    new[] { typeof(ItemSlot), typeof(EntityAgent), typeof(BlockPos) });
                if (fill != null) harmony.Patch(fill, prefix: new HarmonyMethod(typeof(VanillaDrinks), nameof(FillPrefix)), finalizer: new HarmonyMethod(typeof(VanillaDrinks), nameof(FillFinalizer)));
                else api.Logger.Warning("[backrooms] vanilla drinks: the fill hook was not found; bowls and buckets of world water are all clean");
                var put = AccessTools.Method(typeof(BlockLiquidContainerBase), nameof(BlockLiquidContainerBase.TryPutLiquid), new[] { typeof(ItemStack), typeof(ItemStack), typeof(float) });
                var take = AccessTools.Method(typeof(BlockLiquidContainerBase), nameof(BlockLiquidContainerBase.TryTakeContent), new[] { typeof(ItemStack), typeof(int) });
                var get = AccessTools.Method(typeof(BlockLiquidContainerBase), nameof(BlockLiquidContainerBase.GetContent), new[] { typeof(ItemStack) });
                if (put != null && take != null && get != null)
                {
                    harmony.Patch(put, prefix: new HarmonyMethod(typeof(VanillaDrinks), nameof(PutPrefix)), postfix: new HarmonyMethod(typeof(VanillaDrinks), nameof(PutPostfix)));
                    harmony.Patch(take, prefix: new HarmonyMethod(typeof(VanillaDrinks), nameof(TakePrefix)), postfix: new HarmonyMethod(typeof(VanillaDrinks), nameof(TakePostfix)));
                    harmony.Patch(get, postfix: new HarmonyMethod(typeof(VanillaDrinks), nameof(GetContentPostfix)));
                }
                else api.Logger.Warning("[backrooms] vanilla drinks: the pour hooks were not found; poured water is clean");
                // The same for a container set down in the world (a barrel, a bucket, a bowl): the water is in its block entity
                var putAt = AccessTools.Method(typeof(BlockLiquidContainerBase), nameof(BlockLiquidContainerBase.TryPutLiquid), new[] { typeof(BlockPos), typeof(ItemStack), typeof(float) });
                var takeAt = AccessTools.Method(typeof(BlockLiquidContainerBase), nameof(BlockLiquidContainerBase.TryTakeContent), new[] { typeof(BlockPos), typeof(int) });
                var getAt = AccessTools.Method(typeof(BlockLiquidContainerBase), nameof(BlockLiquidContainerBase.GetContent), new[] { typeof(BlockPos) });
                if (putAt != null && takeAt != null && getAt != null)
                {
                    harmony.Patch(putAt, prefix: new HarmonyMethod(typeof(VanillaDrinks), nameof(PutAtPrefix)), postfix: new HarmonyMethod(typeof(VanillaDrinks), nameof(PutAtPostfix)));
                    harmony.Patch(takeAt, prefix: new HarmonyMethod(typeof(VanillaDrinks), nameof(TakeAtPrefix)), postfix: new HarmonyMethod(typeof(VanillaDrinks), nameof(TakeAtPostfix)));
                    harmony.Patch(getAt, postfix: new HarmonyMethod(typeof(VanillaDrinks), nameof(GetContentAtPostfix)));
                }
                else api.Logger.Warning("[backrooms] vanilla drinks: the placed-container hooks were not found; water poured into a barrel or a set-down bucket is clean");
                harmony.Patch(eatStop, prefix: new HarmonyMethod(typeof(VanillaDrinks), nameof(EatStopPrefix)),
                    postfix: new HarmonyMethod(typeof(VanillaDrinks), nameof(EatStopPostfix)));
            }
            catch (Exception e) { api.Logger.Warning("[backrooms] vanilla drinks: the hooks could not be applied ({0}); bowls and jugs give no hydration", e.Message); }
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

    /// <summary>Water, which the game says has no nutrition at all, is a drink when thirst is on: an entry of nothing.</summary>
    public static void PerLitrePostfix(BlockLiquidContainerBase __instance, IWorldAccessor world, ItemStack itemstack, ref FoodNutritionProperties __result)
    {
        if (__result != null || !NeedsApi.ThirstOn(world)) return;
        string path = __instance.GetContent(itemstack)?.Collectible?.Code?.Path;
        if (path != null && path.StartsWith("waterportion")) __result = new FoodNutritionProperties { Satiety = 0, FoodCategory = EnumFoodCategory.NoNutrition };
    }

    /// <summary>The stack attribute that says where the water in a vanilla container came from (a <see cref="WaterKind"/> as an int;
    /// absent means clean).</summary>
    public const string ClassKey = "backrooms:waterclass";

    private static int Rank(WaterKind k) => k switch { WaterKind.Tainted => 1, WaterKind.Salt => 2, WaterKind.Foul => 3, _ => 0 };

    /// <summary>The class (<see cref="WaterKind"/> as an int) plus one of the water a fill from a block is putting in, or 0 when no such fill is under way.</summary>
    [ThreadStatic] private static int fillKind;

    /// <summary>Content stacks that were read out of a container whose water had a class (so a pour into another container can carry it).</summary>
    private static readonly ConditionalWeakTable<ItemStack, object> sourceClass = new();

    private static readonly FieldInfo apiField = AccessTools.Field(typeof(CollectibleObject), "api");

    private static IWorldAccessor WorldOf(CollectibleObject c) => (apiField?.GetValue(c) as ICoreAPI)?.World;

    /// <summary>A fill from a block starts: the class of the water in that block (the container may be one of a stack, split off by the game
    /// only inside the call, so the class is applied where the water goes in, in <see cref="PutPostfix"/>).</summary>
    public static void FillPrefix(BlockLiquidContainerBase __instance, ItemSlot itemslot, EntityAgent byEntity, BlockPos pos)
    {
        fillKind = 0;
        try
        {
            IWorldAccessor world = byEntity?.World;
            if (world == null || world.Side != EnumAppSide.Server || pos == null || !NeedsApi.ThirstOn(world)) return;
            Block fluid = world.BlockAccessor.GetBlock(pos, BlockLayersAccess.Fluid);
            if (fluid == null || fluid.LiquidCode != "water" && fluid.LiquidCode != "saltwater") return;
            WorldLayout layout = null;
            try { layout = BackroomsWorld.IsBackroomsClimate(world.Config) ? BackroomsWorld.CreateLayout(world) : null; }
            catch (Exception) { /* plain water */ }
            fillKind = (int)WaterClass.Of(world, layout, fluid, pos) + 1;
        }
        catch (Exception e) { byEntity?.World?.Logger.Warning("[backrooms] vanilla drinks: could not read the water class ({0})", e.Message); }
    }

    public static void FillFinalizer() => fillKind = 0;

    /// <summary>What the content of a container is, remembered with its water's class when it has one.</summary>
    public static void GetContentPostfix(ItemStack containerStack, ItemStack __result)
    {
        try
        {
            if (__result == null || containerStack?.Attributes == null || !__result.Collectible.Code.Path.StartsWith("waterportion")) return;
            int cls = containerStack.Attributes.GetInt(ClassKey, 0);
            if (cls != 0) sourceClass.AddOrUpdate(__result, cls);
        }
        catch (Exception) { }
    }

    /// <summary>The class of the water a container gives up (it follows the stack that comes out); an emptied container forgets its class.</summary>
    public static void TakePrefix(ItemStack containerStack, out int __state) => __state = containerStack?.Attributes?.GetInt(ClassKey, 0) ?? 0;

    public static void TakePostfix(BlockLiquidContainerBase __instance, ItemStack containerStack, int __state, ItemStack __result)
    {
        try
        {
            if (__result != null && __state != 0 && __result.Collectible.Code.Path.StartsWith("waterportion")) sourceClass.AddOrUpdate(__result, __state);
            if (__state != 0 && __instance.GetContent(containerStack) == null) containerStack.Attributes.RemoveAttribute(ClassKey);
        }
        catch (Exception) { }
    }

    /// <summary>The litres a container held before water was put in.</summary>
    public static void PutPrefix(BlockLiquidContainerBase __instance, ItemStack containerStack, out float __state)
    {
        __state = -1;
        try { if (containerStack != null) __state = __instance.GetCurrentLitres(containerStack); } catch (Exception) { }
    }

    /// <summary>Water put into a container (filled from a block, poured from another container, one of a stack or alone) gives the container
    /// the water's class: the worse of it and what was already in there. Water of no known class (a pour from a clean container) changes nothing.</summary>
    public static void PutPostfix(BlockLiquidContainerBase __instance, ItemStack containerStack, ItemStack liquidStack, int __result, float __state)
    {
        try
        {
            if (__result <= 0 || containerStack == null) return;
            IWorldAccessor world = WorldOf(__instance);
            if (world == null || world.Side != EnumAppSide.Server || !NeedsApi.ThirstOn(world)) return;
            int src = fillKind - 1;
            if (src < 0)
            {
                if (liquidStack == null || !sourceClass.TryGetValue(liquidStack, out object boxed)) return;
                src = (int)boxed;
            }
            int was = __state > 0 ? containerStack.Attributes.GetInt(ClassKey, 0) : 0;
            int now = Rank((WaterKind)src) > Rank((WaterKind)was) ? src : was;
            if (now == 0 || now == (int)WaterKind.Clean) containerStack.Attributes.RemoveAttribute(ClassKey);
            else containerStack.Attributes.SetInt(ClassKey, now);
        }
        catch (Exception e) { WorldOf(__instance)?.Logger.Warning("[backrooms] vanilla drinks: could not record the water class ({0})", e.Message); }
    }

    // ---- Containers set down in the world: the class is kept per block position (the water is a stack in a block entity, and an attribute on
    // it would stop the next pour of plain water merging with it). Saved by PlacedWaterSystem under its own key; an entry means "the water
    // in the container at this position has this class", and it is dropped when the container empties, is broken or is built over, and
    // never trusted for a container that was empty before a pour. ----

    private static readonly Dictionary<string, int> placedClass = new();

    private static string PosKey(BlockPos p) => p.X + " " + p.Y + " " + p.Z;

    /// <summary>The class (<see cref="WaterKind"/> as an int) of the water in the container set down at a position; 0 when clean or unknown.</summary>
    public static int PlacedClassAt(BlockPos pos)
    {
        if (pos == null) return 0;
        lock (placedClass) return placedClass.TryGetValue(PosKey(pos), out int c) ? c : 0;
    }

    public static void SetPlacedClass(BlockPos pos, int cls)
    {
        if (pos == null) return;
        lock (placedClass)
        {
            if (cls == 0 || cls == (int)WaterKind.Clean) placedClass.Remove(PosKey(pos));
            else placedClass[PosKey(pos)] = cls;
        }
    }

    /// <summary>Every entry, for saving: "x y z class" lines.</summary>
    public static string PlacedToText()
    {
        var sb = new System.Text.StringBuilder();
        lock (placedClass) foreach (var kv in placedClass) sb.Append(kv.Key).Append(' ').Append(kv.Value).Append('\n');
        return sb.ToString();
    }

    public static void PlacedFromText(string text)
    {
        lock (placedClass)
        {
            placedClass.Clear();
            foreach (string line in (text ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] f = line.Trim().Split(' ');
                if (f.Length == 4 && int.TryParse(f[0], out int x) && int.TryParse(f[1], out int y) && int.TryParse(f[2], out int z) && int.TryParse(f[3], out int c) && c != 0)
                    placedClass[x + " " + y + " " + z] = c;
            }
        }
    }

    public static int PlacedCount() { lock (placedClass) return placedClass.Count; }

    /// <summary>What a set-down container's content is, remembered with its water's class.</summary>
    public static void GetContentAtPostfix(BlockPos pos, ItemStack __result)
    {
        try
        {
            if (__result == null || !__result.Collectible.Code.Path.StartsWith("waterportion")) return;
            int cls = PlacedClassAt(pos);
            if (cls != 0) sourceClass.AddOrUpdate(__result, cls);
            else sourceClass.Remove(__result); // (this is the container's own stack: it may carry an older tag)
        }
        catch (Exception) { }
    }

    public static void TakeAtPrefix(BlockPos pos, out int __state) => __state = PlacedClassAt(pos);

    public static void TakeAtPostfix(BlockLiquidContainerBase __instance, BlockPos pos, int __state, ItemStack __result)
    {
        try
        {
            if (__result != null && __state != 0 && __result.Collectible.Code.Path.StartsWith("waterportion")) sourceClass.AddOrUpdate(__result, __state);
            // (Only the server forgets: in single player the client shares this table and may run its own take first)
            if (__state != 0 && WorldOf(__instance)?.Side == EnumAppSide.Server && __instance.GetContent(pos) == null) SetPlacedClass(pos, 0);
        }
        catch (Exception) { }
    }

    public static void PutAtPrefix(BlockLiquidContainerBase __instance, BlockPos pos, out float __state)
    {
        __state = -1;
        try { if (pos != null) __state = __instance.GetCurrentLitres(pos); } catch (Exception) { }
    }

    /// <summary>Water put into a set-down container: the worse of what the water was and what was in there; a container that was empty starts again.</summary>
    public static void PutAtPostfix(BlockLiquidContainerBase __instance, BlockPos pos, ItemStack liquidStack, int __result, float __state)
    {
        try
        {
            if (__result <= 0 || pos == null) return;
            IWorldAccessor world = WorldOf(__instance);
            if (world == null || world.Side != EnumAppSide.Server || !NeedsApi.ThirstOn(world)) return;
            int src = 0;
            if (liquidStack != null && sourceClass.TryGetValue(liquidStack, out object boxed)) src = (int)boxed;
            int was = __state > 0 ? PlacedClassAt(pos) : 0;
            SetPlacedClass(pos, Rank((WaterKind)src) > Rank((WaterKind)was) ? src : was);
        }
        catch (Exception e) { WorldOf(__instance)?.Logger.Warning("[backrooms] vanilla drinks: could not record the water class of a set-down container ({0})", e.Message); }
    }

    /// <summary>What a container held before the sip: the liquid's code, the litres, the class its water was filled as, and how many containers were in the stack.</summary>
    public struct Before { public string Code; public float Litres; public WaterKind Kind; public int Count; }

    public static void EatStopPrefix(BlockLiquidContainerBase __instance, ItemSlot slot, EntityAgent byEntity, out Before __state)
    {
        __state = default;
        if (byEntity?.World?.Side != EnumAppSide.Server || slot?.Itemstack == null || !NeedsApi.ThirstOn(byEntity.World)) return;
        ItemStack content = __instance.GetContent(slot.Itemstack);
        if (content == null) return;
        WaterKind kind = content.Collectible.Code.Path.StartsWith("waterportion") ? (WaterKind)slot.Itemstack.Attributes.GetInt(ClassKey, 0) : WaterKind.Clean;
        __state = new Before { Code = content.Collectible.Code.Path, Litres = __instance.GetCurrentLitres(slot.Itemstack), Kind = kind, Count = slot.Itemstack.StackSize };
    }

    public static void EatStopPostfix(BlockLiquidContainerBase __instance, ItemSlot slot, EntityAgent byEntity, Before __state)
    {
        if (__state.Code == null || slot?.Itemstack == null) return;
        // From a stack of filled containers the game drinks out of a copy of one and takes one off the stack: what is left
        // in the slot is untouched, so the sip is measured by the portion
        bool fromStack = slot.Itemstack.StackSize < __state.Count;
        float taken = fromStack ? Math.Min(__state.Litres, __instance.DrinkPortionSize) : __state.Litres - __instance.GetCurrentLitres(slot.Itemstack);
        if (taken > 0) Sip(byEntity, __state.Code, taken, __state.Kind);
        // (Emptied: the next fill starts clean)
        if (!fromStack && __instance.GetCurrentLitres(slot.Itemstack) <= 0) slot.Itemstack.Attributes.RemoveAttribute(ClassKey);
    }

    /// <summary>Server: the drinker has taken <paramref name="litres"/> of a liquid (by its item code path). Water that was filled
    /// from a tainted, salt or foul source in the world has the effect that source has in <c>WaterSystem.Drink</c>, per litre.</summary>
    public static void Sip(Entity entity, string code, float litres, WaterKind kind = WaterKind.Clean)
    {
        if (litres <= 0) return;
        float perLitre = PerLitre(code);
        string message = null;
        if (code != null && code.StartsWith("waterportion"))
            switch (kind)
            {
                case WaterKind.Tainted:
                    perLitre = WaterClass.TaintedHydration;
                    Drinks.AddStability(entity, WaterClass.TaintedStability * litres);
                    if (entity.World.Rand.NextDouble() < WaterClass.SickChance * litres) NeedsApi.MakeSick(entity, WaterClass.SickHours);
                    message = "backrooms:drink-tainted";
                    break;
                case WaterKind.Salt:
                    perLitre = WaterClass.SaltHydration;
                    message = "backrooms:drink-salt";
                    break;
                case WaterKind.Foul:
                    perLitre = WaterClass.FoulHydration;
                    Drinks.AddStability(entity, WaterClass.TaintedStability * litres);
                    if (entity.World.Rand.NextDouble() < WaterClass.FoulSickChance * litres) NeedsApi.MakeSick(entity, WaterClass.SickHours);
                    message = "backrooms:drink-foul";
                    break;
            }
        if (perLitre != 0) NeedsApi.Hydrate(entity, perLitre * litres);
        if (message != null && (entity as EntityPlayer)?.Player is IServerPlayer sp)
            sp.SendMessage(GlobalConstants.GeneralChatGroup, Say.T(sp, message), EnumChatType.Notification);
    }
}

/// <summary>Saves and keeps tidy the water class of containers set down in the world (<see cref="VanillaDrinks.PlacedClassAt"/>): world save
/// data under <c>backrooms-placedwater</c> (lines of "x y z class"), an entry dropped when its block is broken or built over, and a held
/// container that carried a class when it was set down handing it to the block.</summary>
public class PlacedWaterSystem : ModSystem
{
    public const string SaveKey = "backrooms-placedwater";

    public override bool ShouldLoad(EnumAppSide forSide) => forSide == EnumAppSide.Server;

    public override void StartServerSide(ICoreServerAPI api)
    {
        VanillaDrinks.PlacedFromText(null);
        api.Event.SaveGameLoaded += () =>
        {
            try
            {
                byte[] data = api.WorldManager.SaveGame.GetData(SaveKey);
                VanillaDrinks.PlacedFromText(data == null ? null : System.Text.Encoding.UTF8.GetString(data));
            }
            catch (Exception e) { api.Logger.Warning("[backrooms] placed water class: could not read the saved data ({0})", e.Message); }
        };
        api.Event.GameWorldSave += () =>
        {
            if (VanillaDrinks.PlacedCount() > 0 || api.WorldManager.SaveGame.GetData(SaveKey) != null)
                api.WorldManager.SaveGame.StoreData(SaveKey, System.Text.Encoding.UTF8.GetBytes(VanillaDrinks.PlacedToText()));
        };
        api.Event.DidBreakBlock += (byPlayer, oldBlockId, blockSel) => { if (blockSel?.Position != null) VanillaDrinks.SetPlacedClass(blockSel.Position, 0); };
        api.Event.DidPlaceBlock += (byPlayer, oldBlockId, blockSel, withItem) =>
        {
            BlockPos pos = blockSel?.Position;
            if (pos == null) return;
            int cls = withItem?.Attributes?.GetInt(VanillaDrinks.ClassKey, 0) ?? 0;
            Block placed = api.World.BlockAccessor.GetBlock(pos);
            if (cls != 0 && placed is BlockLiquidContainerBase c && c.GetContent(pos) != null) VanillaDrinks.SetPlacedClass(pos, cls);
            else VanillaDrinks.SetPlacedClass(pos, 0);
        };
    }
}
