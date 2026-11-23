using System;
using System.Collections.Generic;

namespace Backrooms.Worldgen;

/// <summary>
/// What a wanderer's note can tell you: where the nearest gate out of a level is, the nearest other way out (an
/// elevator, a stairwell, a pit), the nearest place where something was left untouched, or the nearest refuge.
/// Each search goes outward cell by cell and stops at the first ring that finds something. Every search takes an
/// optional <c>skip</c>: places (block x, z) not to name, so a reader's second note can point at the next place rather
/// than the one their first note already marked.
/// </summary>
public sealed partial class WorldLayout
{
    /// <summary>The cells around one, nearest first: ring 0 is the cell itself, ring r the square r cells out.</summary>
    private static IEnumerable<(int Mx, int Mz, int Ring)> CellsOutward(int mx0, int mz0, int rings)
    {
        for (int r = 0; r <= rings; r++)
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                    if (Math.Max(Math.Abs(dx), Math.Abs(dz)) == r) yield return (mx0 + dx, mz0 + dz, r);
    }

    /// <summary>
    /// Searches outward for the nearest tile (in the same level) that matches, within <paramref name="radius"/> blocks.
    /// Once something is found, only one more ring is searched (a nearer match may lie in the next ring's corner).
    /// </summary>
    private (int X, int Z)? NearestTile(int gx, int gz, int level, int radius, Func<Tile, bool> match, int min = 0, Func<int, int, bool> skip = null)
    {
        (int X, int Z)? best = null;
        long bestD = long.MaxValue;
        int stopAfter = int.MaxValue;
        foreach ((int mx, int mz, int ring) in CellsOutward(MacroOf(gx), MacroOf(gz), radius / MacroSize + 1))
        {
            if (ring > stopAfter) break;
            if (LevelAt(mx, mz) != level) continue;
            // (Built afresh rather than through the small cell cache, which a wide search would only flush)
            Tile[] tiles = BuildMacro(mx, mz);
            for (int i = 0; i < tiles.Length; i++)
            {
                if (!match(tiles[i])) continue;
                int x = mx * MacroSize + i % MacroSize, z = mz * MacroSize + i / MacroSize;
                long d = (long)(x - gx) * (x - gx) + (long)(z - gz) * (z - gz);
                if (d > (long)radius * radius || d < (long)min * min || d >= bestD) continue;
                if (skip != null && skip(x, z)) continue;
                bestD = d;
                best = (x, z);
                stopAfter = Math.Min(stopAfter, ring + 1);
            }
        }
        return best;
    }

    /// <summary>The nearest way into another level that is not a gate: an elevator, a stairwell that goes somewhere, a pit, a noclip wall, stairs down.</summary>
    public (int X, int Z)? NearestThreshold(int gx, int gz, int level, int radius, Func<int, int, bool> skip = null) =>
        NearestTile(gx, gz, level, radius, t => t.Kind == TileKind.Pit || t.Under == Unders.Noclip || t.Under is >= Unders.Descent1 and <= Unders.Descent3
            || t.Kind == TileKind.Door && t.Pattern == WallPattern.Elevator || t.Stair > 0 && t.Under == 0 && t.Level is 1 or 4 or 5, skip: skip);

    /// <summary>
    /// The nearest supply box or crate that nobody has opened yet (not counting any right beside you). Never the two boxes
    /// by the spawn point: the layout cannot know a player opened them, and a note should not send them back to where they woke.
    /// </summary>
    public (int X, int Z)? NearestCache(int gx, int gz, int level, int radius, Func<int, int, bool> skip = null)
    {
        (int X, int Z)? spawn = level == 0 ? SpawnPoint() : null;
        Func<int, int, bool> skipped = spawn is not { } s ? skip : (x, z) => Math.Abs(x - s.X) <= SpawnBoxReach && Math.Abs(z - s.Z) <= SpawnBoxReach || skip != null && skip(x, z);
        return NearestTile(gx, gz, level, radius, t => !t.Looted && (t.SupplyBox || IsCrate(t, t.Level)), min: 12, skip: skipped);
    }

    /// <summary>How far from the spawn point its supply boxes lie (<c>PlaceSpawnBox</c>: two to three blocks), with some to spare.</summary>
    private const int SpawnBoxReach = 4;
    private (int X, int Z)? spawnPoint;
    private readonly object spawnPointLock = new();

    private (int X, int Z)? SpawnPoint()
    {
        lock (spawnPointLock) return spawnPoint ??= FindSpawn();
    }

    /// <summary>
    /// The nearest refuge: the Manila Room, a Sanctum, the Beverly Room, the Snackrooms, a wanderer who trades, the
    /// 9th Road. Decided cell by cell, so it is cheap to search far (Level 1, 4, 8 and 11 also ask <see cref="WandererSite"/>, which for Level 4 from layout version 5 builds the candidate cell's tiles).
    /// </summary>
    public (int X, int Z)? NearestRefuge(int gx, int gz, int level, int radius, Func<int, int, bool> skip = null)
    {
        foreach ((int mx, int mz, int ring) in CellsOutward(MacroOf(gx), MacroOf(gz), radius / MacroSize + 1))
        {
            if (LevelAt(mx, mz) != level) continue;
            int cx = mx * MacroSize + MacroSize / 2, cz = mz * MacroSize + MacroSize / 2;
            bool refuge = level switch
            {
                0 => IsManilaMacro(mx, mz),
                3 => IsSanctum(mx, mz),
                5 => HotelZoneAt(mx, mz) == HotelZone.Beverly,
                6 => IsSnackrooms(mx, mz),
                _ => false,
            };
            if (refuge && !(skip != null && skip(cx, cz))) return (cx, cz);
            if (level is 1 or 4 or 8 or 11 && WandererSite(mx, mz) is { } site && !(skip != null && skip(site.X, site.Z))) return site;
        }
        return null;
    }

    // ================= What the notes' own marks point at (src/Notes/MarkResolver.cs) =================

    /// <summary>The nearest manhole down into Level 3's flooded tunnels (where the clay is).</summary>
    public (int X, int Z)? NearestManhole(int gx, int gz, int radius, Func<int, int, bool> skip = null) =>
        NearestTile(gx, gz, 3, radius, t => t.Under == 2 && t.Kind != TileKind.Wall, skip: skip);

    /// <summary>The buoy over the nearest sunken room in Level 7 (layout version 9), where its line goes down.</summary>
    public (int X, int Z)? NearestSunkenRoom(int gx, int gz, int radius, Func<int, int, bool> skip = null) =>
        Version < 9 ? null : NearestTile(gx, gz, 7, radius, t => t.Zone == L7ZoneLine, skip: skip);

    /// <summary>
    /// The nearest stone circle (<see cref="L7Feature.Circle"/>) or cave mouth (<see cref="L7Feature.Cave"/>) in Level 7: the tile
    /// in its middle that takes a diver away. Decided cell by cell (<see cref="L7FeatureOf"/>), so cheap to search far; only a
    /// cell that holds one is built, to find a tile of it (a sea stack's ledge can take the very middle).
    /// </summary>
    public (int X, int Z)? NearestL7Feature(int gx, int gz, L7Feature kind, int radius, Func<int, int, bool> skip = null)
    {
        int under = kind == L7Feature.Circle ? Unders.Circle : kind == L7Feature.Cave ? Unders.Cave : -1;
        if (under < 0) return null;
        foreach ((int mx, int mz, int _) in CellsOutward(MacroOf(gx), MacroOf(gz), radius / MacroSize + 1))
        {
            if (LevelAt(mx, mz) != 7 || L7FeatureOf(mx, mz) != kind) continue;
            Tile[] tiles = BuildMacro(mx, mz);
            (int X, int Z)? best = null;
            int bestD = int.MaxValue;
            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i].Under != under) continue;
                int lx = i % MacroSize, lz = i / MacroSize;
                int d = (lx - L7FeatureMiddle) * (lx - L7FeatureMiddle) + (lz - L7FeatureMiddle) * (lz - L7FeatureMiddle);
                if (d < bestD) { bestD = d; best = (mx * MacroSize + lx, mz * MacroSize + lz); }
            }
            if (best is not { } p || skip != null && skip(p.X, p.Z)) continue;
            return p;
        }
        return null;
    }

    /// <summary>
    /// The nearest way out of Level 15 that is there (an ESCAPE panel that works, the orange pane, an office's first step
    /// down, a MEDICAL CENTER door), within <paramref name="radius"/> blocks, and the level it leads to (3, 11, 4, or
    /// <see cref="Level14"/>); only ESCAPE panels if <paramref name="escapeOnly"/>. Wing by wing outward, building only the
    /// wings whose hash draws them for one (<see cref="L15ExitDrawn"/>, <see cref="L14MedWingDrawn"/>): one in twenty-five
    /// or fewer, so it can look a long way. Layout only (worker-thread safe on a layout of its own). Reads each world's own rates.
    /// </summary>
    public (int X, int Z, int To)? NearestL15WayOut(int gx, int gz, int radius, bool escapeOnly, Func<int, int, bool> skip = null)
    {
        int hx0 = Hashing.FloorDiv(gx, L15Period), hz0 = Hashing.FloorDiv(gz, L15Period), rings = radius / L15Period + 1;
        (int X, int Z, int To)? best = null;
        long bestD = (long)radius * radius + 1;
        void Consider(int x, int z, int to)
        {
            long d = (long)(x - gx) * (x - gx) + (long)(z - gz) * (z - gz);
            if (d >= bestD || skip != null && skip(x, z)) return;
            bestD = d;
            best = (x, z, to);
        }
        for (int r = 0; r <= rings; r++)
        {
            // (A wing r rings out is at least r - 1 wings away)
            if (best != null && (long)(r - 1) * L15Period * (r - 1) * L15Period > bestD) break;
            for (int j = -r; j <= r; j++)
                for (int i = -r; i <= r; i++)
                {
                    if (Math.Max(Math.Abs(i), Math.Abs(j)) != r) continue;
                    int hx = hx0 + i, hz = hz0 + j;
                    byte kind = L15ExitDrawn(hx, hz);
                    if (kind != L15ExitNone && (!escapeOnly || kind == L15ExitEscape))
                    {
                        L15Plan plan = L15PlanOf(hx, hz);
                        if (plan.Exit == kind)
                        {
                            var (x, z) = plan.World(plan.ExitA, plan.ExitB);
                            Tile t = TileAt(x, z);
                            ushort under = kind switch { L15ExitEscape => Unders.L15Escape, L15ExitWindow => Unders.L15Window, _ => Unders.L15Stairs };
                            if (t.Level == Level15 && t.Under == under) Consider(x, z, kind switch { L15ExitEscape => 3, L15ExitWindow => 11, _ => 4 });
                        }
                    }
                    if (!escapeOnly && L14MedDoorIn(hx, hz) is { } d && IsL14MedDoor(TileAt(d.X, d.Z))) Consider(d.X, d.Z, Level14);
                }
        }
        return best;
    }

    /// <summary>The nearest stretch of barn wall in Level 10 that isn't quite there (the way into the city).</summary>
    public (int X, int Z)? NearestBarnWall(int gx, int gz, int radius, Func<int, int, bool> skip = null)
    {
        // (Field by field, not tile by tile: a barn's noclip stretch is always at the same place from its farmstead's site, so
        // the notes can look thousands of blocks out; WorldLayout.Level10.cs)
        foreach ((int x, int z) in BarnWallsNear(gx, gz, radius))
            if (skip == null || !skip(x, z)) return (x, z);
        return null;
    }

    /// <summary>The heart of the nearest den in the same level. Decided cell by cell, so cheap to search far.</summary>
    public (int X, int Z)? NearestDen(int gx, int gz, int level, int radius, Func<int, int, bool> skip = null)
    {
        foreach ((int mx, int mz, int ring) in CellsOutward(MacroOf(gx), MacroOf(gz), radius / MacroSize + 1))
        {
            if (LevelAt(mx, mz) != level || DenAt(mx, mz) == DenKind.None) continue;
            int cx = mx * MacroSize + MacroSize / 2, cz = mz * MacroSize + MacroSize / 2;
            if (skip != null && skip(cx, cz)) continue;
            return (cx, cz);
        }
        return null;
    }

    /// <summary>The middle of the nearest block of Red Rooms in Level 0. Decided cell by cell.</summary>
    public (int X, int Z)? NearestRedRoom(int gx, int gz, int radius, Func<int, int, bool> skip = null)
    {
        foreach ((int mx, int mz, int ring) in CellsOutward(MacroOf(gx), MacroOf(gz), radius / MacroSize + 1))
        {
            if (LevelAt(mx, mz) != 0 || !IsRedRoom(mx, mz)) continue;
            int cx = mx * MacroSize + MacroSize / 2, cz = mz * MacroSize + MacroSize / 2;
            if (skip != null && skip(cx, cz)) continue;
            return (cx, cz);
        }
        return null;
    }

    /// <summary>
    /// The nearest way into the Hub from Level 1 (the grey door at a maintenance hall's end: the corridor in front of it)
    /// or Level 2 (a steel door with a chalk circle). Level 1's are found by the same hash as
    /// <see cref="MarkHubDoorInLevel1"/>, hall block by hall block, without building any cell.
    /// </summary>
    public (int X, int Z)? NearestHubEntrance(int gx, int gz, int level, int radius, Func<int, int, bool> skip = null)
    {
        if (level == 2) return NearestTile(gx, gz, 2, radius, t => t.Kind == TileKind.Door && t.Under == Unders.HubEntrance, skip: skip);
        if (level != 1) return null;
        (int X, int Z)? best = null;
        long bestD = (long)radius * radius;
        int bx0 = Hashing.FloorDiv(gx - radius - HallOffset - 2, HallGrid), bx1 = Hashing.FloorDiv(gx + radius - HallOffset - 2, HallGrid);
        int bz0 = Hashing.FloorDiv(gz - radius - HallOffset - 2, HallGrid), bz1 = Hashing.FloorDiv(gz + radius - HallOffset - 2, HallGrid);
        for (int bz = bz0; bz <= bz1; bz++)
            for (int bx = bx0; bx <= bx1; bx++)
            {
                if (Hashing.Unit(Hashing.Hash(seed, bx, bz, SaltHubLevel1)) >= 1 / 250.0) continue;
                int dx = bx * HallGrid + HallOffset + 2 + 6, dz = bz * HallGrid + HallOffset + 2;
                int dmx = MacroOf(dx), dmz = MacroOf(dz);
                if (LevelAt(dmx, dmz) != 1 || !IsLevel1Corridors(dmx, dmz) || RingFraction(dx, dz, 1) < 0.5) continue;
                if (HallBlockPlan(bx, bz)[6].Kind != TileKind.Wall || LevelAt(MacroOf(dx), MacroOf(dz - 1)) != 1) continue;
                if (skip != null && skip(dx, dz - 1)) continue;
                long d = (long)(dx - gx) * (dx - gx) + (long)(dz - 1 - gz) * (dz - 1 - gz);
                if (d < bestD) { bestD = d; best = (dx, dz - 1); }
            }
        return best;
    }

    /// <summary>The middle of the nearest room in Level Fun where a party is going on (the altered note's "party").</summary>
    public (int X, int Z)? NearestParty(int gx, int gz, int radius, Func<int, int, bool> skip = null)
    {
        (int X, int Z)? best = null;
        long bestD = long.MaxValue;
        foreach (FunRoom room in FunRoomsNear(gx, gz, radius))
        {
            if (room.Guests <= 0) continue;
            int cx = (room.X0 + room.X1) / 2, cz = (room.Z0 + room.Z1) / 2;
            if (skip != null && skip(cx, cz)) continue;
            long d = (long)(cx - gx) * (cx - gx) + (long)(cz - gz) * (cz - gz);
            if (d < bestD) { bestD = d; best = (cx, cz); }
        }
        return best;
    }

    // ================= Notes left lying where a story puts one (src/Notes/NoteSystem.Spots.cs) =================

    private const ulong SaltNoteSpot = 0x707F;

    /// <summary>Whether a cell of Level 5 is the Beverly Room.</summary>
    public bool IsBeverlyMacro(int mx, int mz) => LevelAt(mx, mz) == 5 && HotelZoneAt(mx, mz) == HotelZone.Beverly;

    /// <summary>
    /// The notes lying loose in a cell (cell-local tile, and the paper: door, way, cache, refuge or folded): beside the cache
    /// of half the dens (folded), on the floor of the Manila Room and of a Red Room block (folded), at one chalk-crossed dead
    /// end in eight in Level 0, in a Sanctum, the Beverly Room and a food court, beside where a runner arrives in
    /// Level !, by Kitty's kitchen table, and at the Hub's outposts and Level 3999's camps. Their own salt, so nothing else
    /// in the layout moves.
    /// </summary>
    public List<(int Lx, int Lz, string Kind)> NoteSpots(int mx, int mz)
    {
        var spots = new List<(int, int, string)>();
        int level = LevelAt(mx, mz);
        Tile[] tiles = null;
        Tile[] Tiles() => tiles ??= BuildMacro(mx, mz);
        void Near(int cx, int cz, string kind, int reach = 10)
        {
            if (FreeNear(Tiles(), cx, cz, reach) is { } at) spots.Add((at.X, at.Z, kind));
        }

        const int c = MacroSize / 2;
        // (Half the dens: the rest still have their caches, and a folded note may be in a box)
        if (DenAt(mx, mz) != DenKind.None && (Version < 14 || DenAt(mx, mz) != DenKind.Nest) && Hashing.Unit(Hashing.Hash(seed, mx, mz, SaltNoteSpot + 1)) < 0.5) Near(c, c, "folded", 6);
        // The story note of the first gate into a higher survival class (layout version 12; the note's key is note-gate-class in
        // tools/gen_notes.py: it is the next folded note of the rare track, and a world without that story just gets a folded note)
        if (Version >= 12 && level is 1 or 2 && FirstClassGate() is { } classGate)
        {
            int ox = MacroOf(classGate.X), oz = MacroOf(classGate.Z);
            if ((mx, mz) == (ox, oz) && level == classGate.From || (mx, mz) == (ox - 1, oz) && LevelAt(mx, mz) == classGate.From && LevelAt(ox, oz) != classGate.From
                || (mx, mz) == (ox, oz - 1) && LevelAt(mx, mz) == classGate.From && LevelAt(ox, oz) != classGate.From)
                Near(classGate.X - mx * MacroSize, classGate.Z - mz * MacroSize, "folded", 8);
        }
        switch (level)
        {
            case 0:
                if (IsManilaMacro(mx, mz)) Near(c + 1, c + 1, "way", 4);
                if (IsRedRoom(mx, mz)) Near(c, c, "folded", 14);
                Tile[] t0 = Tiles();
                for (int i = 0; i < t0.Length; i++)
                {
                    if (t0[i].Chalk == 0 || ChalkBits.Symbol(t0[i].Chalk) != 2 || !FreeFloor(t0[i])) continue;
                    int lx = i % MacroSize, lz = i / MacroSize;
                    if (Hashing.Unit(Hashing.Hash(seed, mx * MacroSize + lx, mz * MacroSize + lz, SaltNoteSpot)) < 1 / 8.0) spots.Add((lx, lz, "door"));
                }
                break;
            case 3 when IsSanctum(mx, mz): Near(c, c, "way", 12); break;
            case 5 when IsBeverlyMacro(mx, mz): Near(c + 2, c, "door", 8); break;
            case 6 when IsSnackrooms(mx, mz): Near(c, c, "way", 12); break;
            // Level 974: on the floor by the kitchen table (the house's first visit)
            case Level974:
            {
                var (tx, tz) = L974At(mx, mz, 6, 13);
                Near(tx - mx * MacroSize, tz - mz * MacroSize, "refuge", 3);
                break;
            }
            // The Hub's outposts and Level 3999's camps (the Megacolony): beside the camp
            case Hub or Level3999 when WandererSite(mx, mz) is { } camp:
                Near(camp.X - mx * MacroSize, camp.Z - mz * MacroSize, "way", 4);
                break;
            // Level 15: by an abandoned camp
            case Level15:
                foreach (var (cx, cz) in L15PlanOf(Hashing.FloorDiv(mx * MacroSize, L15Period), Hashing.FloorDiv(mz * MacroSize, L15Period)).CampSpots)
                    if (MacroOf(cx) == mx && MacroOf(cz) == mz) Near(cx - mx * MacroSize, cz - mz * MacroSize, "cache", 3);
                break;
            // Level 14: a folded note in each of the T.14.R.G.'s rooms, by their broken containment chamber (L14Plan.NoteSpots)
            case Level14: for (int hz = Hashing.FloorDiv(mz * MacroSize, L14Period) - 1; hz <= Hashing.FloorDiv(mz * MacroSize + MacroSize - 1, L14Period); hz++) for (int hx = Hashing.FloorDiv(mx * MacroSize, L14Period) - 1; hx <= Hashing.FloorDiv(mx * MacroSize + MacroSize - 1, L14Period); hx++) foreach (var (nx, nz) in L14PlanOf(hx, hz).NoteSpots) if (MacroOf(nx) == mx && MacroOf(nz) == mz) Near(nx - mx * MacroSize, nz - mz * MacroSize, "folded", 3); break;
            // Level 52: now and then on a campus, about the middle of the cell (its own salt)
            case Level52 when L52CampusAt(mx * MacroSize + c, mz * MacroSize + c, out _) != null
                && Hashing.Unit(Hashing.Hash(seed, mx, mz, SaltL52Room + 9)) < 0.12:
                Near(c, c, "cache", 12);
                break;
            // Level 36: by the Travel Agency's booths and desks, in the Lost and Found offices, at Gate C32 (WorldLayout.Level36.cs)
            case Level36: L36NoteSpots(mx, mz, Near); break;
            // Level 47: at the foot of the Order's way-stones now and then, and on the manor's long table (WorldLayout.Level47.Glade.cs)
            case Level47: L47NoteSpots(mx, mz, Near); break;
            case RunLevel:
            {
                int lane = RunLaneAt(mx * MacroSize + c, mz * MacroSize + c);
                if (lane < 0) break;
                var (ax, az) = RunWorld(lane, RunPlan(lane).Arrival.X, RunPlan(lane).Arrival.Z);
                int alx = ax - mx * MacroSize, alz = az - mz * MacroSize;
                if (alx >= 0 && alz >= 0 && alx < MacroSize && alz < MacroSize) Near(alx, alz, "door", 3);
                break;
            }
        }
        return spots;
    }

    private (int X, int Z, int From)? firstClassGate;
    private bool firstClassGateKnown;

    /// <summary>
    /// The gate out of Level 1 or Level 2 into a level of a higher survival class (one that has a placard) nearest the spawn,
    /// as its doorway and the level it leads out of; null if there is none within reach. The same for everyone in a world.
    /// </summary>
    public (int X, int Z, int From)? FirstClassGate()
    {
        lock (firstClassGateLock)
        {
            if (!firstClassGateKnown) { firstClassGate = FindFirstClassGate(); firstClassGateKnown = true; }
            return firstClassGate;
        }
    }

    private readonly object firstClassGateLock = new();

    private (int X, int Z, int From)? FindFirstClassGate()
    {
        long best = long.MaxValue;
        int sx = spawnMacroX * MacroSize, sz = spawnMacroZ * MacroSize;
        (int, int, int)? found = null;
        // Growing radii: the nearest gate is usually close, and a wide scan builds thousands of gate blocks under the lock.
        // A gate found within a radius is the nearest overall only if it lies within that radius itself (the square holds corners beyond it)
        foreach (int radius in new[] { 1000, 2000, 4000, 6000 })
        {
            foreach (int from in new[] { 1, 2 })
                foreach (var (x, z, to) in GatesNear(sx, sz, from, radius))
                {
                    if (PlacardKind(from, to) == null) continue;
                    long d = (long)(x - sx) * (x - sx) + (long)(z - sz) * (z - sz);
                    if (d < best) { best = d; found = (x, z, from); }
                }
            if (found != null && best <= (long)radius * radius) break;
        }
        return found;
    }

    private static bool FreeFloor(in Tile t) =>
        t.Kind == TileKind.Floor && t.Variant == 0 && t.Stack == 0 && !t.SupplyBox && t.Stair == 0 && t.Under == 0;

    /// <summary>The free floor tile nearest a cell-local spot (not right in a doorway), within the reach, or null.</summary>
    private static (int X, int Z)? FreeNear(Tile[] tiles, int cx, int cz, int reach)
    {
        for (int r = 0; r <= reach; r++)
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != r) continue;
                    int x = cx + dx, z = cz + dz;
                    if (x < 1 || z < 1 || x >= MacroSize - 1 || z >= MacroSize - 1) continue;
                    if (!FreeFloor(tiles[TileIndex(x, z)])) continue;
                    bool doorway = false;
                    foreach ((int ox, int oz) in Steps)
                        if (tiles[TileIndex(x + ox, z + oz)].Kind is TileKind.Door or TileKind.Doorway or TileKind.ArchDoor) doorway = true;
                    if (!doorway) return (x, z);
                }
        return null;
    }
}
