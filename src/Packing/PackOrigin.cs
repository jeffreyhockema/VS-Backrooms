using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Vintagestory.API.Common;
using Vintagestory.Common;

namespace Backrooms.Packing;

/// <summary>
/// The mod's assets read from <c>assets.pack</c> (a zip of <c>&lt;domain&gt;/&lt;category&gt;/...</c>), as the
/// game's own folder origin reads them from a mod's <c>assets</c> folder: the same locations (lower case), the same
/// files left out, and the bytes read only when the game asks for them. Reads may come from any thread.
/// </summary>
public sealed class PackOrigin : IAssetOrigin, IDisposable
{
    private readonly string path;
    private readonly object gate = new();
    private readonly Dictionary<AssetLocation, string> entries = new();
    private readonly Dictionary<string, List<AssetLocation>> byCategory = new();
    private ZipArchive archive;

    public PackOrigin(string path)
    {
        this.path = path;
        archive = ZipFile.OpenRead(path);
        foreach (ZipArchiveEntry entry in archive.Entries)
        {
            string name = entry.FullName.Replace('\\', '/');
            if (name.EndsWith('/')) continue;
            string file = name[(name.LastIndexOf('/') + 1)..];
            if (file.Length == 0 || file[0] == '.' || file.Equals("thumbs.db", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".psd", StringComparison.OrdinalIgnoreCase)) continue;
            int slash = name.IndexOf('/');
            if (slash <= 0) continue;
            string domain = name[..slash].ToLowerInvariant();
            string assetPath = name[(slash + 1)..].ToLowerInvariant();
            int cut = assetPath.IndexOf('/');
            if (cut <= 0) continue;
            var location = new AssetLocation(domain, assetPath);
            if (entries.ContainsKey(location)) continue;
            entries[location] = name;
            string category = assetPath[..cut];
            if (!byCategory.TryGetValue(category, out List<AssetLocation> list)) byCategory[category] = list = new List<AssetLocation>();
            list.Add(location);
        }
    }

    public int Count => entries.Count;

    public string OriginPath => path;

    public bool IsAllowedToAffectGameplay() => true;

    public List<IAsset> GetAssets(AssetCategory category, bool shouldLoad = true)
    {
        var list = new List<IAsset>();
        if (!byCategory.TryGetValue(category.Code, out List<AssetLocation> locations)) return list;
        foreach (AssetLocation location in locations) list.Add(Make(location, shouldLoad));
        return list;
    }

    public List<IAsset> GetAssets(AssetLocation baseLocation, bool shouldLoad = true)
    {
        var list = new List<IAsset>();
        string domain = baseLocation.Domain.ToLowerInvariant(), start = baseLocation.Path.ToLowerInvariant();
        foreach (AssetLocation location in entries.Keys)
            if (location.Domain == domain && location.Path.StartsWith(start, StringComparison.Ordinal)) list.Add(Make(location, shouldLoad));
        return list;
    }

    public void LoadAsset(IAsset asset)
    {
        if (!TryLoadAsset(asset)) throw new Exception("Requested asset [" + asset + "] could not be found in " + path);
    }

    public bool TryLoadAsset(IAsset asset)
    {
        byte[] data = Read(asset.Location);
        if (data == null) return false;
        asset.Data = data;
        return true;
    }

    // (The game's own asset class: the game casts to it in places, e.g. AssetManager.GetMany<T>)
    private Asset Make(AssetLocation location, bool load) => new(load ? Read(location) : null, location, this) { FilePath = entries[location] };

    private byte[] Read(AssetLocation location)
    {
        if (!entries.TryGetValue(location, out string name)) return null;
        lock (gate)
        {
            // (Opened again if the game reads after the mod system let it go)
            archive ??= ZipFile.OpenRead(path);
            ZipArchiveEntry entry = archive.GetEntry(name);
            if (entry == null) return null;
            using Stream stream = entry.Open();
            var data = new byte[entry.Length];
            stream.ReadExactly(data);
            return data;
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            archive?.Dispose();
            archive = null;
        }
    }

    public override string ToString() => path;
}
