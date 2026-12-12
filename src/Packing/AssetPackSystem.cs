using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using Vintagestory.API.Common;

namespace Backrooms.Packing;

/// <summary>
/// The release zip carries the mod's assets as one file, <c>assets.pack</c>, beside the dll, rather than as some
/// 12,000 loose files. The game unpacks every code mod's zip into <c>VintagestoryData/Cache/unpack/</c> on its
/// main thread, file by file, and never checks that it finished: with 12,000 files the window stopped answering
/// long enough for Windows (or the player) to close it, and every later start used the half-filled folder, so half
/// the textures were missing for good (2026-12). One large file unpacks in a moment.
///
/// Here, before the game looks for mod assets, the pack is checked against the copy in the mod's own zip (and
/// copied out again if it is missing, cut short or damaged), then handed to the game as an asset origin of its
/// own (<see cref="PackOrigin"/>). If it cannot be mended, loading stops with a message that says how to fix it,
/// rather than starting a world with the mod's blocks missing.
///
/// A folder install (a development build, or a player who unzipped the mod) has no pack and loose assets, which the
/// game reads as it always has: this system then does nothing.
/// </summary>
public class AssetPackSystem : ModSystem
{
    public const string PackName = "assets.pack";

    private PackOrigin origin;
    private List<IAssetOrigin> registeredIn;

    // Before any other system (the asset search runs after every system's StartPre)
    public override double ExecuteOrder() => 0;

    public override void StartPre(ICoreAPI api)
    {
        string folder = ModFolder();
        if (folder == null) return;
        string pack = Path.Combine(folder, PackName);
        string zip = Mod.SourceType == EnumModSourceType.ZIP ? Mod.SourcePath : null;
        long expected = ExpectedLength(zip);
        // A folder install with loose assets, or an old build: nothing packed
        if (expected < 0 && !File.Exists(pack)) return;

        try
        {
            string problem = Check(pack, expected);
            if (problem != null)
            {
                api.Logger.Warning("[backrooms] {0} in {1} {2}: the game was probably closed while it unpacked the mod. Copying it out of {3} again.",
                    PackName, folder, problem, zip ?? "(no zip)");
                Repair(pack, zip);
                string still = Check(pack, expected);
                if (still != null) throw new IOException(PackName + " " + still + " after copying it out again");
                api.Logger.Notification("[backrooms] {0} repaired", PackName);
            }
            // (Tests of the message below: "fail" on both sides, "fail-client" or "fail-server" on one)
            string test = Environment.GetEnvironmentVariable("BACKROOMS_PACK_TEST");
            if (test == "fail" || test == "fail-" + api.Side.ToString().ToLowerInvariant())
                throw new IOException("test failure (BACKROOMS_PACK_TEST=" + test + ")");
            origin = new PackOrigin(pack);
        }
        catch (Exception e)
        {
            api.Logger.Error("[backrooms] the mod's files could not be read: {0}", e);
            // (The game logs and goes on past any other exception from a mod's StartPre, and would start the world
            // with the mod's blocks missing; a FormatException is the one it lets through, and loading stops on it)
            throw new FormatException(BrokenMessage(folder, e.Message), e);
        }

        Register(api);
        api.Logger.Notification("[backrooms] assets: {0} files from {1}", origin.Count, PackName);
    }

    public override void Dispose()
    {
        registeredIn?.Remove(origin);
        registeredIn = null;
        origin?.Dispose();
        origin = null;
    }

    /// <summary>The folder the game unpacked the mod into (or the mod's folder, for a folder install).</summary>
    private string ModFolder()
    {
        // (ModContainer.FolderPath is not in the API: read it by name, and fall back on where the dll is)
        if (Mod.GetType().GetProperty("FolderPath", BindingFlags.Public | BindingFlags.Instance)?.GetValue(Mod) is string path && Directory.Exists(path))
            return path;
        string dll = typeof(AssetPackSystem).Assembly.Location;
        return string.IsNullOrEmpty(dll) ? null : Path.GetDirectoryName(dll);
    }

    /// <summary>The size of the pack in the mod's zip, or -1 if there is no zip or no pack in it.</summary>
    private static long ExpectedLength(string zip)
    {
        if (zip == null || !File.Exists(zip)) return -1;
        try
        {
            using ZipArchive archive = ZipFile.OpenRead(zip);
            return archive.GetEntry(PackName)?.Length ?? -1;
        }
        catch (Exception)
        {
            return -1;
        }
    }

    /// <summary>What is wrong with the unpacked pack, or null if it is whole.</summary>
    private static string Check(string pack, long expected)
    {
        if (!File.Exists(pack)) return "is missing";
        long length = new FileInfo(pack).Length;
        if (expected >= 0 && length != expected) return $"is {length} bytes, not {expected}";
        try
        {
            // (Its table of contents is at the end: a file cut short does not open)
            using ZipArchive archive = ZipFile.OpenRead(pack);
            if (archive.Entries.Count == 0) return "is empty";
        }
        catch (Exception e)
        {
            return "is damaged (" + e.Message + ")";
        }
        return null;
    }

    private static void Repair(string pack, string zip)
    {
        if (zip == null || !File.Exists(zip)) throw new FileNotFoundException("the mod's zip is not where the game found it", zip);
        using ZipArchive archive = ZipFile.OpenRead(zip);
        ZipArchiveEntry entry = archive.GetEntry(PackName) ?? throw new FileNotFoundException(PackName + " is not in " + zip);
        string temp = pack + ".part";
        entry.ExtractToFile(temp, overwrite: true);
        File.Move(temp, pack, overwrite: true);
    }

    private void Register(ICoreAPI api)
    {
        // The game searches the origins in this list together with the mods' own folders, before the mods' folders
        // (so a resource pack or another mod can still replace one of these assets, as before). It is a public
        // field of the game's asset manager but not in the API, so it is looked up by name.
        if (api.Assets.GetType().GetField("CustomModOrigins", BindingFlags.Public | BindingFlags.Instance)?.GetValue(api.Assets) is List<IAssetOrigin> list)
        {
            list.RemoveAll(o => o is PackOrigin);
            list.Add(origin);
            registeredIn = list;
            return;
        }
        // (Should the game ever rename it: add each asset by hand, which the API allows)
        api.Logger.Warning("[backrooms] the game's asset manager has changed; adding the mod's assets one by one");
        foreach (AssetCategory category in AssetCategory.categories.Values)
        {
            if ((category.SideType & api.Side) == 0) continue;
            foreach (IAsset asset in origin.GetAssets(category, false)) api.Assets.Add(asset.Location, asset);
        }
    }

    /// <summary>
    /// What the player reads in the game's crash window when the pack cannot be mended. In English only: it is shown
    /// before the mod's language files are loaded. It says whose limitation this is (the game's unpacking, not the mod
    /// or the save) and how to reach the folder, which Windows hides.
    /// </summary>
    private static string BrokenMessage(string folder, string detail)
    {
        string trimmed = folder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string parent = Path.GetDirectoryName(trimmed) ?? trimmed, name = Path.GetFileName(trimmed);
        return "Backrooms: Survival Story could not read its own files (" + detail + ").\n\n" +
            "This is a limitation of how Vintage Story unpacks mods: if the unpacking is interrupted (the game was closed, " +
            "crashed or lost power part way), the game keeps using the incomplete copy on every later start instead of " +
            "unpacking the mod again. The mod tried to repair it and could not. Nothing is wrong with your world or your save.\n\n" +
            "To fix it:\n" +
            "1. Close Vintage Story.\n" +
            "2. Delete the folder named " + name + " inside this one:\n" +
            "   " + parent + "\n" +
            "   (Windows hides it: copy that path, paste it into File Explorer's address bar and press Enter.)\n" +
            "3. Start the game again, and give the first load a minute even if Windows says it is not responding.\n\n" +
            "If that does not help, download the mod again.";
    }
}
