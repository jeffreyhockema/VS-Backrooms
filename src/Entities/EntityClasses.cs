using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace Backrooms.Entities;

/// <summary>A Deathmoth flies like a butterfly, but unlike one it can be struck.</summary>
public class EntityDeathmoth : EntityButterfly
{
    public override bool IsInteractable => true;

    /// <summary>EntityAgent's own tick, called past EntityButterfly's override (a non-virtual call through its function pointer).</summary>
    private static readonly System.IntPtr AgentTick = typeof(EntityAgent).GetMethod(nameof(EntityAgent.OnGameTick)).MethodHandle.GetFunctionPointer();
    private System.Action<float> agentTick;

    /// <summary>
    /// Dead, on the client, it skips the butterfly's tick: that clears the running animations and starts "fly" again
    /// whenever it is not feeding or resting, which would wipe the die animation and set a dead moth flapping.
    /// </summary>
    public override void OnGameTick(float dt)
    {
        if (!Alive)
        {
            Fall(dt);
        }
        if (!Alive && Api?.Side == EnumAppSide.Client)
        {
            agentTick ??= (System.Action<float>)System.Activator.CreateInstance(typeof(System.Action<float>), this, AgentTick);
            agentTick(dt);
            return;
        }
        base.OnGameTick(dt);
    }

    /// <summary>
    /// Its habitat is Air, and vanilla's gravity module (PModuleGravity) never applies to an Air entity, so a dead moth
    /// kept whatever motion it died with and hung or drifted up. Dead, it is pulled down by hand until it rests.
    /// </summary>
    private void Fall(float dt)
    {
        var pos = Pos;
        if (OnGround)
        {
            pos.Motion.Y = System.Math.Min(pos.Motion.Y, 0);
            return;
        }
        pos.Motion.Y = System.Math.Min(pos.Motion.Y, 0) - Vintagestory.API.Config.GlobalConstants.GravityPerSecond * dt;
    }
}

/// <summary>
/// A Death Rat: its horn tips glow, faintly, red; enough to give it away under a shelf in the dark, not enough to see
/// by. (A dropped torch lights the world the same way.)
/// </summary>
public class EntityDeathRat : EntityAgent
{
    private static readonly byte[] Horns = { 0, 7, 3 };

    public override byte[] LightHsv
    {
        get => Alive ? Horns : null;
        set { }
    }
}

/// <summary>Registers the entities' behaviour, AI tasks and Firesalt with the game, on both sides.</summary>
public class EntityClasses : ModSystem
{
    public override double ExecuteOrder() => 0.05;

    public override void Start(ICoreAPI api)
    {
        api.RegisterEntityBehaviorClass("backrooms-menace", typeof(EntityBehaviorMenace));
        api.RegisterEntity("EntityDeathmoth", typeof(EntityDeathmoth));
        api.RegisterEntity("EntityDeathRat", typeof(EntityDeathRat));
        api.RegisterEntity("EntityGiantSpider", typeof(EntityGiantSpider));
        api.RegisterEntityBehaviorClass("backrooms-faceling", typeof(EntityBehaviorFaceling));
        AiTaskRegistry.Register<AiTaskCurious>("backrooms-curious");
        AiTaskRegistry.Register<AiTaskGreet>("backrooms-greet");
        AiTaskRegistry.Register<AiTaskOutburst>("backrooms-outburst");
        AiTaskRegistry.Register<AiTaskCompanion>("backrooms-companion");
        AiTaskRegistry.Register<AiTaskAmble>("backrooms-amble");
        AiTaskRegistry.Register<AiTaskMenace>("backrooms-menace");
        AiTaskRegistry.Register<AiTaskScavenge>("backrooms-scavenge");
        AiTaskRegistry.Register<AiTaskMoth>("backrooms-moth");
        AiTaskRegistry.Register<AiTaskClump>("backrooms-clump");
        AiTaskRegistry.Register<AiTaskTheThing>("backrooms-thething");
        AiTaskRegistry.Register<AiTaskSpider>("backrooms-spider");
        AiTaskRegistry.Register<AiTaskBait>("backrooms-bait");
        api.RegisterItemClass("BackroomsMothJelly", typeof(ItemMothJelly));
        api.RegisterItemClass("BackroomsCreature", typeof(ItemBackroomsCreature));
        api.RegisterBlockClass("BackroomsFiresalt", typeof(BlockFiresalt));
        api.RegisterBlockEntityClass("BackroomsFiresalt", typeof(BlockEntityFiresalt));
        api.RegisterBlockClass("BackroomsMothHiveHeart", typeof(BlockMothHiveHeart));
        api.RegisterBlockClass("BackroomsClumpRemnant", typeof(BlockClumpRemnant));
        api.RegisterBlockEntityClass("BackroomsClumpRemnant", typeof(BlockEntityClumpRemnant));
    }
}
