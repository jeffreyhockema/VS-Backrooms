using Backrooms.Worldgen;
/// doorblock: around the first arrival of each level (0-20), counts doorway/door tiles with a blocked neighbour tile (a prop that stops a walker, a crate)
/// on a side that is not wall. Usage: mapgen <seed> <cells> doorblock [verbose]
static class DoorBlock {
  static WorldLayout layout; static Dictionary<(int,int), Tile[]> cache = new();
  static Tile At(int x, int z) { int mx = WorldLayout.MacroOf(x), mz = WorldLayout.MacroOf(z); if (!cache.TryGetValue((mx,mz), out var t)) cache[(mx,mz)] = t = layout.BuildMacro(mx,mz); return t[WorldLayout.TileIndex(x-mx*32, z-mz*32)]; }
  static bool Blocked(Tile t) {
    if (t.Kind != TileKind.Floor) return false;
    if (t.Stack > 0 && t.Variant == 0 || t.SupplyBox) return true;
    return !(t.Variant == 0 || WorldLayout.IsWalkThroughProp(t.Variant));
  }
  public static void Run(WorldLayout l, int n, bool verbose) {
    layout = l; int total = 0; var perVar = new Dictionary<string,int>();
    var done = new HashSet<(int,int)>();
    var only = Environment.GetEnvironmentVariable("DB_LEVELS")?.Split(',').Select(int.Parse).ToHashSet();
    for (int lv = 0; lv <= 20; lv++) {
      if (only != null && !only.Contains(lv)) continue;
      var a = lv == 10 ? layout.FindArrival(10, 99991UL) : layout.FindArrival(lv, 99991UL);
      if (a is null) continue;
      int cmx = WorldLayout.MacroOf(a.Value.X), cmz = WorldLayout.MacroOf(a.Value.Z);
      int doors = 0, bad = 0; var local = new Dictionary<string,int>(); var ex = new List<string>();
      cache.Clear();
      for (int z = (cmz-n/2)*32+2; z < (cmz+n/2)*32-2; z++) for (int x = (cmx-n/2)*32+2; x < (cmx+n/2)*32-2; x++) {
        var t = At(x,z); if (t.Kind is not (TileKind.Doorway or TileKind.Door)) continue; doors++;
        bool any = false;
        foreach (var (dx,dz) in new[]{(1,0),(-1,0),(0,1),(0,-1)}) { var nb = At(x+dx,z+dz); if (!Blocked(nb)) continue; any = true;
          string k = $"L{nb.Level} {t.Kind} beside variant {nb.Variant}" + (nb.Variant==0?" (crate)":""); local[k] = local.GetValueOrDefault(k)+1;
          if (ex.Count < 6 || t.Kind == TileKind.Doorway && nb.Variant is 5 or 6 or 221) ex.Add($"{x},{z} door={t.Kind} cell-xz={Hashing.Mod(x,32)},{Hashing.Mod(z,32)} nb={nb.Kind} variant {nb.Variant} at {x+dx},{z+dz}"); }
        if (any) bad++;
      }
      total += bad;
      Console.WriteLine($"level {lv}: doorways {doors}, with a blocked side {bad}");
      foreach (var kv in local.OrderBy(k=>k.Key)) { Console.WriteLine($"    {kv.Key}: {kv.Value}"); perVar[kv.Key] = perVar.GetValueOrDefault(kv.Key)+kv.Value; }
      if (verbose) foreach (var e in ex) Console.WriteLine("      e.g. " + e);
    }
    Console.WriteLine($"TOTAL doorways with a blocked side: {total}");
  }
  /// pitborder: Level 0 shaft tiles on a cell's border row or column (the ones whose far wall lies in the next chunk). Usage: mapgen <seed> <cells> pitborder
  public static void PitBorder(WorldLayout l, int n) {
    layout = l; var a = layout.FindArrival(0, 99991UL); if (a is null) return;
    int cmx = WorldLayout.MacroOf(a.Value.X), cmz = WorldLayout.MacroOf(a.Value.Z); int shown = 0;
    for (int z = (cmz-n/2)*32; z < (cmz+n/2)*32; z++) for (int x = (cmx-n/2)*32; x < (cmx+n/2)*32; x++) {
      var t = At(x,z); if (t.Kind != TileKind.Pit || t.Level != 0) continue;
      int lx = Hashing.Mod(x,32), lz = Hashing.Mod(z,32);
      if (lx != 0 && lz != 0 && lx != 31 && lz != 31) continue;
      Console.WriteLine($"pit at {x},{z} (cell {lx},{lz}); neighbours W {At(x-1,z).Kind} E {At(x+1,z).Kind} N {At(x,z-1).Kind} S {At(x,z+1).Kind}");
      if (++shown >= 12) return;
    }
  }
}
