using System;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace Backrooms.Entities;

/// <summary>
/// Where stalkers and hunters come from (0.701.3, after a player's report on the mod page: "when I run or make noise the
/// monsters simply appear from thin air behind me instead of following the sound I've made; it would be cool to be able
/// to run in a place you know to be cleared, at least for some time").
///
/// Before, a stalker or hunter was put down 14 to 24 (or 18 to 30) blocks off, anywhere no one could see it: in a maze
/// that is mostly behind the player, round the corner they had just come past. Two rules now shape the place:
/// <list type="bullet">
/// <item><b>Cleared ground.</b> Every player's footsteps are kept for <see cref="ClearedMs"/> (three minutes): nothing that
/// stalks or hunts is put down within <see cref="ClearedRadius"/> blocks of them, nor where they looked in the last few
/// seconds (<see cref="InRecentView"/>). Only when every look fails that way is the rule eased, and even then never onto
/// the last <see cref="FreshMs"/> of the trail, so the ground just walked is always clear. A party's trails all count.
/// The rates are untouched (the same rolls); what comes, comes from where no one has been.</item>
/// <item><b>Heard from afar.</b> Someone who has been loud lately (running, breaking things, a fire, a door: their noise at
/// least <see cref="HeardNoise"/>) draws what comes from further off, <see cref="HeardMinDistance"/> to
/// <see cref="HeardMaxDistance"/> blocks rather than 14 to 24, and it does not simply know where they are: it goes to where
/// it heard them and follows their noise for its first <see cref="HeardFollowSeconds"/> seconds (it cries out as it
/// comes, loud enough to carry). Go quiet and slip away, and it reaches an empty place and has to search
/// (<c>AiTaskMenace.HeardStart</c>). Keep running and it follows the sound to you.</item>
/// </list>
/// Glimpses (meant to be seen), what lies in wait ahead (ambushes), what moves in the deep, ambient wanderers and the
/// set pieces' own bands are left as they were, except that the cleared-ground rule holds for the set pieces too.
/// </summary>
public partial class MenaceSystem
{
    /// <summary>How long (ms) a player's footsteps count as cleared ground, and how often one is noted.</summary>
    public const long ClearedMs = 180_000, TrailSampleMs = 2000;

    /// <summary>The part of the trail (ms) that is never given up, even when no other spot can be found.</summary>
    public const long FreshMs = 60_000;

    /// <summary>How near (blocks, across) a footstep a spot counts as on cleared ground, and how far up or down (another storey is not).</summary>
    public const double ClearedRadius = 8, ClearedHeight = 4;

    /// <summary>The noise (the player's 0-1 tally, as the menace reads it) from which what comes has heard them.</summary>
    public const double HeardNoise = 0.25;

    /// <summary>How loud (on the noise bus) a sound of theirs must be to mark where they were heard last.</summary>
    public const double HeardLoudness = 0.25;

    /// <summary>How old (ms) the last loud sound may be for what comes to go to it.</summary>
    public const long HeardRecentMs = 20_000;

    /// <summary>How far off (blocks) what has heard someone is put down.</summary>
    public const double HeardMinDistance = 28, HeardMaxDistance = 40;

    /// <summary>How long (seconds) what came for a noise follows the noise rather than its own senses.</summary>
    public const double HeardFollowSeconds = 24;

    /// <summary>Entity attributes: where it heard its target (x, y, z), and when (world ms).</summary>
    public const string HeardXKey = "backrooms:heardX", HeardYKey = "backrooms:heardY", HeardZKey = "backrooms:heardZ";

    /// <summary>Whether the two rules hold (<c>/backrooms cleared on|off</c>, for A/B tests with the walker). On by default.</summary>
    public static bool ClearedRules = true;

    /// <summary>
    /// For the telemetry: how long ago (s) the target last walked within <see cref="ClearedRadius"/> of a spot (-1: not in
    /// the last <see cref="ClearedMs"/>), and the angle (degrees) between their way of going over the last 10 s and the
    /// spot (180: right behind them; -1: they stood still).
    /// </summary>
    private (double TrailAge, double FromHeading) PlacementStats(Entity target, Vec3d spot)
    {
        if (target == null || !watches.TryGetValue(target.EntityId, out Watch watch)) return (-1, -1);
        long now = sapi.World.ElapsedMilliseconds;
        double age = -1;
        (long Ms, double X, double Y, double Z)? back = null;
        for (int i = watch.Trail.Count - 1; i >= 0; i--)
        {
            var s = watch.Trail[i];
            double dx = spot.X - s.X, dz = spot.Z - s.Z;
            if (age < 0 && Math.Abs(spot.Y - s.Y) <= ClearedHeight && dx * dx + dz * dz < ClearedRadius * ClearedRadius) age = (now - s.Ms) / 1000.0;
            if (back == null && now - s.Ms >= 10_000) back = s;
        }
        double heading = -1;
        if (back is { } b)
        {
            double mx = target.Pos.X - b.X, mz = target.Pos.Z - b.Z, sx = spot.X - target.Pos.X, sz = spot.Z - target.Pos.Z;
            double ml = Math.Sqrt(mx * mx + mz * mz), sl = Math.Sqrt(sx * sx + sz * sz);
            if (ml > 3 && sl > 0.5) heading = Math.Acos(Math.Clamp((mx * sx + mz * sz) / (ml * sl), -1, 1)) * 180 / Math.PI;
        }
        return (age, heading);
    }

    /// <summary>Notes a player's (or dummy's) footstep now and then; called with the view samples.</summary>
    private void NoteStep(Entity who, Watch watch, long now)
    {
        if (now < watch.NextStepMs) return;
        watch.NextStepMs = now + TrailSampleMs;
        watch.Trail.Add((now, who.Pos.X, who.Pos.Y, who.Pos.Z));
        watch.Trail.RemoveAll(s => now - s.Ms > ClearedMs);
    }

    /// <summary>Marks where someone was last heard: a sound of theirs loud enough (<see cref="HeardLoudness"/>).</summary>
    private void NoteHeard(Vec3d at, double loudness, Entity who)
    {
        if (who == null || loudness < HeardLoudness || !watches.TryGetValue(who.EntityId, out Watch watch)) return;
        watch.HeardAt = at.Clone();
        watch.HeardAtMs = sapi.World.ElapsedMilliseconds;
    }

    /// <summary>
    /// Where someone was last heard (a loud sound of theirs) and when (world ms), if within the last
    /// <see cref="HeardRecentMs"/>; null otherwise. What came for their noise follows this (AiTaskMenace).
    /// </summary>
    public (Vec3d At, long Ms)? LastHeard(Entity who)
    {
        if (who == null || !watches.TryGetValue(who.EntityId, out Watch watch) || watch.HeardAt == null) return null;
        long now = sapi.World.ElapsedMilliseconds;
        return now - watch.HeardAtMs <= HeardRecentMs ? (watch.HeardAt, watch.HeardAtMs) : null;
    }

    /// <summary>Whether what is coming for this one now comes for their noise: they have been loud, and lately.</summary>
    private bool ComesHeard(Entity target, Assessment a) =>
        a.Noise >= HeardNoise && LastHeard(target) != null;

    /// <summary>
    /// Whether a spot lies on ground someone near has just walked: within <see cref="ClearedRadius"/> blocks across and
    /// <see cref="ClearedHeight"/> up or down of a footstep younger than <paramref name="withinMs"/>. The target's own
    /// trail and those of the other players about (a party clears ground together).
    /// </summary>
    private bool OnClearedGround(Entity target, Vec3d spot, long withinMs)
    {
        long now = sapi.World.ElapsedMilliseconds;
        bool Walked(Entity who)
        {
            if (!watches.TryGetValue(who.EntityId, out Watch watch)) return false;
            foreach ((long ms, double x, double y, double z) in watch.Trail)
            {
                if (now - ms > withinMs || Math.Abs(spot.Y - y) > ClearedHeight) continue;
                double dx = spot.X - x, dz = spot.Z - z;
                if (dx * dx + dz * dz < ClearedRadius * ClearedRadius) return true;
            }
            return false;
        }
        if (Walked(target)) return true;
        foreach (IPlayer online in sapi.World.AllOnlinePlayers)
        {
            EntityPlayer other = online.Entity;
            if (other == null || other == target || !other.Alive || other.Pos.Dimension != target.Pos.Dimension) continue;
            if (other.Pos.DistanceTo(spot) > SightRange) continue;
            if (Walked(other)) return true;
        }
        return false;
    }
}
