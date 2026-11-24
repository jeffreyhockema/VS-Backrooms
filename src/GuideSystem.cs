using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace Backrooms;

/// <summary>
/// The handbook and the tutorial in a Backrooms world. Other worlds keep the vanilla handbook and tutorial untouched.
///
/// Guides tab: the Starter Guide, the Progression Guide and the Temporal Stability page are rewritten for the
/// Backrooms (keeping their page codes, so every link to them still works); the Backrooms' own pages are added after
/// the Progression Guide; and every other vanilla guide gets a short "In the Backrooms" preface that says what is
/// different here (the vanilla text below it stays, because the crafting it describes is unchanged).
///
/// Tutorials tab: the game's First Steps tutorial is replaced by Backrooms: First Steps (BackroomsTutorial), which
/// also starts by itself the first time a client visits a Backrooms world.
///
/// The text is written in tools/gen_guide.py and lives in the lang file as guide-*-title, guide-*-text,
/// guide-bridge-* and tutorial-backrooms-*.
/// </summary>
public class GuideSystem : ModSystem
{
    /// <summary>Vanilla pages rewritten for the Backrooms: page code to our guide.</summary>
    private static readonly Dictionary<string, string> Rewritten = new()
    {
        ["craftinginfo-starterguide"] = "starter",
        ["craftinginfo-progressionguide"] = "progression",
        ["gamemechanicinfo-temporalstability"] = "stability",
    };

    /// <summary>
    /// Pages of our own, in the order they follow the Progression Guide. The Levels, Ways Between Levels and What Lives
    /// Here learn as the player does, and bring the level and creature pages with them (<see cref="DiscoveryPages"/>).
    /// </summary>
    private static readonly string[] Added =
    {
        "home", "finding", "salvage", "food", "rest", "levels", "thresholds", "entities",
    };

    /// <summary>Vanilla pages kept, with a Backrooms preface: page code to the preface's lang key suffix.</summary>
    private static readonly Dictionary<string, string> Bridged = new()
    {
        ["craftinginfo-knapping"] = "knapping",
        ["craftinginfo-clayforming"] = "clayforming",
        ["craftinginfo-mealcooking"] = "mealcooking",
        ["craftinginfo-charcoalburning"] = "charcoalburning",
        ["gamemechanicinfo-farming"] = "farming",
        ["gamemechanicinfo-foodpreservation"] = "foodpreservation",
        ["gamemechanicinfo-animalhusbandry"] = "animalhusbandry",
        ["gamemechanicinfo-panning"] = "panning",
        ["craftinginfo-smelting"] = "smelting",
        ["craftinginfo-smithing"] = "smithing",
        ["gamemechanicinfo-prospecting"] = "prospecting",
        ["craftinginfo-armor"] = "armor",
        ["gamemechanicinfo-mechanicalpower"] = "mechanicalpower",
        ["gamemechanicinfo-steelmaking"] = "steelmaking",
        ["craftinginfo-cokeoven"] = "cokeoven",
        ["gamemechanicinfo-weather"] = "weather",
        ["gamemechanicinfo-stonelayers"] = "stonelayers",
        ["craftinginfo-cheese"] = "cheese",
        ["craftinginfo-quenching"] = "quenching",
        ["gamemechanicinfo-fruittrees"] = "fruittrees",
        ["craftinginfo-alcohol"] = "alcohol",
        ["craftinginfo-dyemaking"] = "dyemaking",
        ["gamemechanicinfo-groundstorage"] = "groundstorage",
        ["craftinginfo-leathermaking"] = "leathermaking",
        ["gamemechanicinfo-greenhouse"] = "greenhouse",
        ["gamemechanicinfo-beehivekiln"] = "beehivekiln",
        ["gamemechanicinfo-shipbuilding"] = "shipbuilding",
        ["gamemechanicinfo-mountableanimals"] = "mountableanimals",
        ["gamemechanicinfo-fishing"] = "fishing",
    };

    private const string TutorialFlagFile = "backrooms-tutorial.json";

    private ICoreClientAPI capi;
    private ModSystemTutorial tutorials;
    private ITutorial vanillaFirstSteps;
    private BackroomsTutorial ours;
    private DiscoveryPages discovery;

    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Client;

    /// <summary>After ModSystemTutorial (default order), so its handbook and level-finalize handlers run before ours.</summary>
    public override double ExecuteOrder() => 1.0;

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        tutorials = api.ModLoader.GetModSystem<ModSystemTutorial>();
        tutorials.Tutorials.TryGetValue("firststeps", out vanillaFirstSteps);
        ours = new BackroomsTutorial(api);

        // Called each time the handbook builds its pages (on joining a world, and again when hotkeys change)
        api.ModLoader.GetModSystem<ModSystemSurvivalHandbook>().OnInitCustomPages += OnInitPages;
        api.Event.LevelFinalize += OnLevelFinalize;
    }

    private bool InBackrooms => capi.World?.Config != null && BackroomsWorld.IsBackroomsClimate(capi.World.Config);

    private void OnInitPages(List<GuiHandbookPage> pages)
    {
        bool backrooms = InBackrooms;
        SelectTutorial(backrooms);
        // The tutorial system has already added a page per registered tutorial; drop the one that does not belong here
        string hidden = "tutorial-" + (backrooms ? "firststeps" : BackroomsTutorial.Code);
        pages.RemoveAll(p => p is GuiHandbookTutorialPage && p.PageCode == hidden);
        if (!backrooms) return;

        int after = -1;
        discovery ??= new DiscoveryPages(capi);
        for (int i = 0; i < pages.Count; i++)
        {
            if (pages[i] is not GuiHandbookTextPage vanilla) continue;
            if (!Rewritten.ContainsKey(vanilla.pageCode) && !Bridged.ContainsKey(vanilla.pageCode)) continue;
            // Replaced by a page that draws its text in tiles, so a long page does not exceed a GL driver's texture limit (see
            // TiledRichtext), and shows the far levels and creatures it names only once they are found (DiscoveryPages.Resolve)
            var page = DiscoveryPage.From(vanilla);
            page.Filter = discovery.Resolve;
            vanilla.Dispose();
            pages[i] = page;
            if (Rewritten.TryGetValue(page.pageCode, out string guide))
            {
                page.Title = Title(guide);
                page.Text = Text(guide);
                page.Init(capi);
                if (guide == "progression") after = i;
            }
            else if (Bridged.TryGetValue(page.pageCode, out string bridge))
            {
                string preface = Lang.Get($"backrooms:guide-bridge-{bridge}");
                string text = Lang.Get(page.Text);
                if (!text.StartsWith(preface, StringComparison.Ordinal)) page.Text = preface + "<br><br>" + text;
                page.Init(capi);
            }
        }

        if (after < 0) after = pages.Count - 1;
        foreach (string guide in Added)
        {
            IEnumerable<GuiHandbookTextPage> added = guide switch
            {
                "levels" => discovery.LevelPages(),
                "thresholds" => new[] { discovery.Thresholds() },
                "entities" => discovery.EntityPages(),
                _ => new[] { Plain(guide) },
            };
            foreach (GuiHandbookTextPage page in added) pages.Insert(++after, page);
        }
    }

    /// <summary>Registers the tutorial that belongs to this world and unregisters the other.</summary>
    private void SelectTutorial(bool backrooms)
    {
        tutorials.Tutorials.Remove("firststeps");
        tutorials.Tutorials.Remove(BackroomsTutorial.Code);
        if (backrooms) tutorials.Tutorials[BackroomsTutorial.Code] = ours;
        else if (vanillaFirstSteps != null) tutorials.Tutorials["firststeps"] = vanillaFirstSteps;
    }

    private void OnLevelFinalize()
    {
        if (!InBackrooms) return;
        SelectTutorial(true);
        if (capi.LoadModConfig<TutorialFlag>(TutorialFlagFile)?.Started == true)
        {
            // Started on this client before: not started again, but a player who has not finished it is told where it is
            capi.Event.RegisterCallback(_ =>
            {
                if (capi.World?.Player == null || tutorials.CurrentTutorial != null) return;
                if (capi.World.Player.WorldData.CurrentGameMode == EnumGameMode.Creative) return;
                // The tutorial's steps exist only once something has asked for them (TutorialBase.Complete indexes the
                // last step, and throws on an empty list): make them, then load the saved progress into them. Progress
                // is 0 on an empty list, where Complete is not safe
                ours.GetTutorialSteps(false);
                if (tutorials.GetTutorialProgress(BackroomsTutorial.Code) < 1f) capi.ShowChatMessage(Lang.Get("backrooms:tutorial-backrooms-resume"));
            }, 2500);
            return;
        }
        // Once per client: the vanilla tutorial is opt-in, but a Backrooms newcomer has no cattails to look for
        capi.Event.RegisterCallback(_ =>
        {
            if (capi.World?.Player == null) return;
            // (The once-only flag is spent only when the tutorial really starts: not in creative, not over another tutorial)
            if (tutorials.CurrentTutorial != null) return;
            if (capi.World.Player.WorldData.CurrentGameMode == EnumGameMode.Creative) return;
            capi.StoreModConfig(new TutorialFlag { Started = true }, TutorialFlagFile);
            tutorials.StartTutorial(BackroomsTutorial.Code);
            capi.ShowChatMessage(Lang.Get("backrooms:tutorial-backrooms-started"));
        }, 2500);
    }

    private GuiHandbookTextPage Plain(string guide)
    {
        var page = new DiscoveryPage { pageCode = "backrooms-" + guide, Title = Title(guide), Text = Text(guide), Filter = discovery.Resolve };
        // With Modern Arsenal (new enough to have its corroded rounds, which is when the server's caches hold its loot), the
        // Salvage page says so in one more paragraph
        if (guide == "salvage" && capi.ModLoader.IsModEnabled(Entities.ArsenalBridge.ModId) && capi.World.GetItem(new AssetLocation(Entities.ArsenalBridge.ModId, "ammocorroded-9mm")) != null)
            page.Text = Lang.Get(Text(guide)) + "<br><br>" + Lang.Get("backrooms:guide-salvage-arsenal");
        page.Init(capi);
        return page;
    }

    private static string Title(string guide) => $"backrooms:guide-{guide}-title";

    private static string Text(string guide) => $"backrooms:guide-{guide}-text";

    public class TutorialFlag
    {
        public bool Started;
    }
}
