using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace Backrooms.Entities;

/// <summary>
/// The creative-inventory spawn item of one of our creatures (itemtypes/creature/creature.json). The game's ItemCreature
/// puts the entity down as it is, but our creatures leave at once (EntityBehaviorMenace.OnGameTick: "loaded back from a
/// save: not ours to keep") unless the director prepared them. So this prepares the one it places as the director would an
/// Ambient encounter for the player placing it, or a Hunt while sneaking. It changes nothing about the creature itself.
/// </summary>
public class ItemBackroomsCreature : ItemCreature
{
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
        Entity entity = byEntity.World.ClassRegistry.CreateEntity(type);
        if (entity == null) return;
        if (who.WorldData.CurrentGameMode != EnumGameMode.Creative) slot.TakeOut(1);
        slot.MarkDirty();

        int dx = blockSel.DidOffset ? 0 : blockSel.Face.Normali.X, dy = blockSel.DidOffset ? 0 : blockSel.Face.Normali.Y, dz = blockSel.DidOffset ? 0 : blockSel.Face.Normali.Z;
        entity.Pos.X = blockSel.Position.X + dx + 0.5;
        entity.Pos.Y = blockSel.Position.Y + dy;
        entity.Pos.Z = blockSel.Position.Z + dz + 0.5;
        entity.Pos.Yaw = byEntity.Pos.Yaw + System.MathF.PI;
        entity.Pos.Dimension = blockSel.Position.dimension;
        entity.PositionBeforeFalling.Set(entity.Pos.X, entity.Pos.Y, entity.Pos.Z);
        entity.Attributes.SetString("origin", "playerplaced");
        entity.WatchedAttributes.SetBool("noSpawnAnim", true);
        EntityBehaviorMenace.Prepare(entity, player, byEntity.Controls.Sneak ? Encounter.Hunt : Encounter.Ambient, passive: false, byEntity.World.ElapsedMilliseconds);
        byEntity.World.SpawnEntity(entity);
        handHandling = EnumHandHandling.PreventDefault;
    }
}
