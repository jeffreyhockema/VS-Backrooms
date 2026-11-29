using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace Backrooms;

/// <summary>
/// No rain in the Backrooms, seen or unseen. The climate hooks set the rainfall to nothing everywhere, so the client never
/// draws rain; but the game's rain amount (<c>WeatherSystemBase.GetRainCloudness</c>, which <c>GetPrecipitation</c> is
/// worked out from) only leans on the rainfall, and where its weather noise runs high it still rains a little at rainfall 0.
/// Fires (a pit kiln, a campfire), barrels and other mods' machines ask that amount on the server, so under an open sky
/// (Level 10's fields, Level 94) a kiln went out and a barrel filled in rain nobody could see. In a Backrooms world the
/// amount is now always none. Set per side (in single player the client and the server share a process, and so the patch):
/// <see cref="ServerDry"/> once the server knows it is a Backrooms world, <see cref="ClientDry"/> once the client does.
/// (Not the game's own <c>/weather setprecip</c> override: that one is kept in the save.)
/// </summary>
public class NoRainSystem : ModSystem
{
    private const string HarmonyId = "backroomsss.norain";

    /// <summary>Whether this process's server, and its client, are in a Backrooms world.</summary>
    public static volatile bool ServerDry, ClientDry;

    private static readonly object patchLock = new();
    private static int patchUsers;
    private bool patched;

    public override void Start(ICoreAPI api)
    {
        lock (patchLock)
        {
            patched = true;
            if (patchUsers++ > 0) return;
            var harmony = new Harmony(HarmonyId);
            harmony.UnpatchAll(HarmonyId);
            harmony.Patch(AccessTools.Method(typeof(WeatherSystemBase), nameof(WeatherSystemBase.GetRainCloudness)),
                prefix: new HarmonyMethod(typeof(NoRainSystem), nameof(RainCloudnessPrefix)));
        }
    }

    /// <summary>A rain cloudness of 0 is no rain (the precipitation is the cloudness less a half, floored at 0) and no rain cloud.</summary>
    private static bool RainCloudnessPrefix(WeatherSystemBase __instance, ref float __result)
    {
        if (!(__instance is WeatherSystemServer ? ServerDry : ClientDry)) return true;
        __result = 0f;
        return false;
    }

    public override void Dispose()
    {
        lock (patchLock)
        {
            if (patched && --patchUsers == 0) new Harmony(HarmonyId).UnpatchAll(HarmonyId);
            patched = false;
        }
        base.Dispose();
    }
}
