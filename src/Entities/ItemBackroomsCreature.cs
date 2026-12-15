using Vintagestory.API.Common;
using Vintagestory.API.Server;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace Backrooms.Entities;

/// <summary>
/// The creative-inventory spawn item of one of our creatures (itemtypes/creature/creature.json). The game's ItemCreature
/// puts the entity down as it is, but our creatures leave at once (EntityBehaviorMenace.OnGameTick: "loaded back from a
/// save: not ours to keep") unless the director prepared them. So this prepares the one it places as the director would an
/// Ambient encounter for the player placing it, or a Hunt while sneaking. It changes nothing about the creature itself.
/// A creature of the water (the Thing) goes only into water: the item picks out water as well as blocks, and a click on
/// the surface puts it down a couple of blocks under it.
/// </summary>
public class ItemBackroomsCreature : ItemCreature
{
    /// <summary>The creatures of the water, whose items pick out water (their entities' habitat is Underwater).</summary>
    private static readonly string[] Aquatic = { "thething" };

    public override void OnLoaded(ICoreAPI api)
    {
        base.OnLoaded(api);
        if (System.Array.IndexOf(Aquatic, CodeEndWithoutParts(1)) >= 0) LiquidSelectable = true;
    }

    public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent, ref EnumHandHandling handHandling)
    {
        if (blockSel == null || byEntity is not EntityPlayer player) return;
        if (api.Side != EnumAppSide.Server)
        {
            handHandling = EnumHandHandling.PreventDefault;
            return;
        }
        IPlayer who = byEntity.World.PlayerByUid(player.PlayerUID);
        if (!byEntity.World.Claims.TryAccess(who, blockSel.Position, EnumBlockAccessFlags.BuildOrBreak)) return;

        EntityProperties type = byEntity.World.GetEntityType(new AssetLocation(Code.Domain, CodeEndWithoutParts(1)));
        if (type == null)
        {
            byEntity.World.Logger.Error("ItemBackroomsCreature: no such entity - {0}", Code);
            return;
        }

        BlockPos at;
        IBlockAccessor blocks = byEntity.World.BlockAccessor;
        if (blocks.GetBlock(blockSel.Position, BlockLayersAccess.Fluid).IsLiquid())
        {
            // The water itself was picked (only an aquatic creature's item picks it): a couple of blocks under where it was
            // clicked, as deep as the water goes
            at = blockSel.Position.Copy();
            for (int down = 0; down < 2 && blocks.GetBlock(at.DownCopy(), BlockLayersAccess.Fluid).IsLiquid(); down++) at.Down();
        }
        else
        {
            int dx = blockSel.DidOffset ? 0 : blockSel.Face.Normali.X, dy = blockSel.DidOffset ? 0 : blockSel.Face.Normali.Y, dz = blockSel.DidOffset ? 0 : blockSel.Face.Normali.Z;
            at = blockSel.Position.AddCopy(dx, dy, dz);
        }
        if (type.Habitat == EnumHabitat.Underwater && !blocks.GetBlock(at, BlockLayersAccess.Fluid).IsLiquid())
        {
            (who as IServerPlayer)?.SendIngameError("backrooms-needwater", Say.T(who as IServerPlayer, "backrooms:creature-needwater"));
            handHandling = EnumHandHandling.PreventDefault;
            return;
        }

        Entity entity = byEntity.World.ClassRegistry.CreateEntity(type);
        if (entity == null) return;
        if (who.WorldData.CurrentGameMode != EnumGameMode.Creative) slot.TakeOut(1);
        slot.MarkDirty();

        entity.Pos.X = at.X + 0.5;
        entity.Pos.Y = at.Y;
        entity.Pos.Z = at.Z + 0.5;
        entity.Pos.Yaw = byEntity.Pos.Yaw + System.MathF.PI;
        entity.Pos.Dimension = at.dimension;
        entity.PositionBeforeFalling.Set(entity.Pos.X, entity.Pos.Y, entity.Pos.Z);
        entity.Attributes.SetString("origin", "playerplaced");
        entity.WatchedAttributes.SetBool("noSpawnAnim", true);
        EntityBehaviorMenace.Prepare(entity, player, byEntity.Controls.Sneak ? Encounter.Hunt : Encounter.Ambient, passive: false, byEntity.World.ElapsedMilliseconds);
        byEntity.World.SpawnEntity(entity);
        handHandling = EnumHandHandling.PreventDefault;
    }
}
