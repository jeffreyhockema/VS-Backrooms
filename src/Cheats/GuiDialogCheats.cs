using System;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Backrooms.Entities;
using Backrooms.Map;
using Backrooms.Salvage;
using Backrooms.Worldgen;

namespace Backrooms.Cheats;

/// <summary>
/// The cheat menu. Most buttons send <c>/backrooms</c> debug commands (and a few vanilla ones) as chat commands, so
/// the server decides whether the player may use them and the replies show in chat; the View tab's, and restarting
/// the tutorial, act on this client only. A status line on every tab says where you are and how the world is set.
/// </summary>
public class GuiDialogCheats : GuiDialog
{
    private const double Width = 600, ButtonHeight = 26, Gap = 6, RowGap = 10, LineHeight = 18;

    private static readonly string[] Tabs = { "Travel", "Player", "Creatures", "World", "View", "Dev" };
    private static readonly string[] LevelNumbers = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "37", "94", "!", "Fun", "End", "Hub", "974", "3999", "188", "73", "Basement", "52", "31", "120", "36", "15", "23", "14", "47" };

    /// <summary>A level's name on a button: "Level 37", "Level !", but "The End", "The Hub" and "The Basement".</summary>
    private static string LevelLabel(string number) => number is "End" or "Hub" or "Basement" ? "The " + number : "Level " + number;
    private static readonly string[] EncounterKinds = { "hunt", "stalk", "glimpse", "ambient" };
    private static readonly string[] Distances = { "auto", "4", "8", "14", "24", "40" };

    private static readonly string[] CreatureCodes = Roster.AllCodes.Append("backrooms:wanderer-male").ToArray();

    /// <summary>The <c>nearest</c> targets that are camera spots (for the screenshots), for the Dev tab.</summary>
    private static readonly (string Code, string Name, int Radius, int MaxRadius)[] PhotoSpots =
        CheatSystem.Targets.Where(t => !CheatSystem.GameplayTargets.Contains(t.Code) && t.Code != "manhole").ToArray();

    /// <summary>The kinds of note <c>/backrooms note read</c> takes; <c>give</c> takes all but the last.</summary>
    private static readonly string[] NoteKinds = { "door", "way", "cache", "refuge", "folded", "altered" };

    /// <summary>The world settings the World tab can change, with their options (as in worldconfig.json).</summary>
    private static readonly (string Code, string Label, string[] Values)[] Settings =
    {
        ("backroomsMenace", "Entities", new[] { "off", "verylow", "low", "normal", "high", "veryhigh" }),
        (ScarcitySystem.ConfigKey, "Scarcity", new[] { "plentiful", "normal", "sparse", "scarce" }),
        (MapSetting.Code, "Map", new[] { "seen", "nowaypoints", "none" }),
    };

    private readonly CheatSystem cheats;
    // (The dialog lives as long as the session, so the tab and choices are still there when it is opened again)
    private int tab;
    private string creature = CreatureCodes[0];
    private string encounter = EncounterKinds[0];
    private string distance = Distances[0];
    private string featureCode = "";
    /// <summary>The level the Travel tab's feature list was made for (it is made again when you go to another).</summary>
    private int composedLevel = -2;
    private string photoSpot = PhotoSpots[0].Code;
    private string noteKind = NoteKinds[0];
    private readonly string[] settingChoice = new string[Settings.Length];
    private long statusListener;

    public GuiDialogCheats(ICoreClientAPI capi, CheatSystem cheats) : base(capi)
    {
        this.cheats = cheats;
    }

    public override string ToggleKeyCombinationCode => CheatSystem.HotkeyCode;

    public override void OnGuiOpened()
    {
        Compose();
        base.OnGuiOpened();
        statusListener = capi.Event.RegisterGameTickListener(_ => OnStatusTick(), 500);
    }

    /// <summary>Keeps the status line current, and the Travel tab's feature list to the level you are in.</summary>
    private void OnStatusTick()
    {
        // The role can change while the menu is open
        if (!cheats.Privileged)
        {
            TryClose();
            return;
        }
        if (tab == 0 && cheats.CurrentLevel() != composedLevel)
        {
            Compose();
            return;
        }
        SingleComposer?.GetDynamicText("status")?.SetNewText(cheats.StatusLine());
    }

    public override void OnGuiClosed()
    {
        base.OnGuiClosed();
        capi.Event.UnregisterGameTickListener(statusListener);
    }

    private void Compose()
    {
        ElementBounds dialogBounds = ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.RightMiddle)
            .WithFixedAlignmentOffset(-GuiStyle.DialogToScreenPadding, 0);
        ElementBounds bgBounds = ElementBounds.Fill.WithFixedPadding(GuiStyle.ElementToDialogPadding);
        bgBounds.BothSizing = ElementSizing.FitToChildren;
        // (The tabs sit on top of the dialog, like the character dialog's)
        ElementBounds tabBounds = ElementBounds.Fixed(0, -24, Width, 24);
        GuiTab[] tabs = Tabs.Select((name, i) => new GuiTab { Name = name, DataInt = i, Active = i == tab }).ToArray();

        GuiComposer composer = capi.Gui.CreateCompo("backrooms-cheats", dialogBounds)
            .AddShadedDialogBG(bgBounds)
            .AddDialogTitleBar("Backrooms cheats", () => TryClose())
            .AddHorizontalTabs(tabs, tabBounds, OnTabClicked, CairoFont.WhiteSmallText(), CairoFont.WhiteSmallText().WithColor(GuiStyle.ActiveButtonTextColor), "tabs")
            .BeginChildElements(bgBounds);

        double y = GuiStyle.TitleBarHeight + 4;
        composer.AddDynamicText(cheats.StatusLine(), CairoFont.WhiteDetailText(), ElementBounds.Fixed(0, y, Width, LineHeight), "status");
        y += LineHeight + 2;
        if (!cheats.Privileged)
        {
            y = Note(composer, "No controlserver privilege: the server will refuse these.", y,
                CairoFont.WhiteDetailText().WithColor(GuiStyle.ErrorTextColor));
        }
        y += 4;
        switch (tab)
        {
            case 0: y = ComposeTravel(composer, y); break;
            case 1: y = ComposePlayer(composer, y); break;
            case 2: y = ComposeCreatures(composer, y); break;
            case 3: y = ComposeWorld(composer, y); break;
            case 4: y = ComposeView(composer, y); break;
            default: y = ComposeDev(composer, y); break;
        }
        Note(composer, "Replies show in chat. F7 or .cheats toggles this menu.", y + 4);

        composer.EndChildElements();
        composer.GetHorizontalTabs("tabs").activeElement = tab;
        SingleComposer = composer.Compose();
    }

    // ================= Tabs =================

    private double ComposeTravel(GuiComposer c, double y)
    {
        y = Heading(c, "Go to a level", y);
        y = ButtonGrid(c, y, LevelNumbers.Select(n => n == "36"
            ? B("Level 36 (exp.)", $"/backrooms goto {n}", "Experimental: not reachable in play (its airplane-sign doors in Levels 9 and 11 stay locked); only the cheats go there")
            : B(LevelLabel(n), $"/backrooms goto {n}")).ToArray(), 7);

        // The special places of the level you are in (made again when you go to another level)
        composedLevel = cheats.CurrentLevel();
        y = Heading(c, "Go to feature (in this level)", y + RowGap);
        FeatureCatalog.Entry[] features = composedLevel < 0 ? Array.Empty<FeatureCatalog.Entry>() : FeatureCatalog.ForLevel(composedLevel);
        if (features.Length == 0)
        {
            y = Note(c, composedLevel < 0 ? "Not a Backrooms world." : $"{LevelLabel(WorldLayout.DisplayNumber(composedLevel))} has no special places listed.", y);
        }
        else
        {
            if (!features.Any(f => f.Code == featureCode)) featureCode = features[0].Code;
            c.AddDropDown(features.Select(f => f.Code).ToArray(), features.Select(f => f.Name).ToArray(), Array.FindIndex(features, f => f.Code == featureCode),
                (code, _) => featureCode = code, ElementBounds.Fixed(0, y, 400, ButtonHeight), "feature");
            c.AddSmallButton("Go", () => Send($"/backrooms feature {featureCode}"), ElementBounds.Fixed(410, y, Width - 410, ButtonHeight));
            c.AddAutoSizeHoverText("To the nearest one in this level, beside or in it (/backrooms back undoes it)",
                CairoFont.WhiteDetailText(), 360, ElementBounds.Fixed(410, y, Width - 410, ButtonHeight));
            y += ButtonHeight + Gap;
        }

        y = Heading(c, "Go to nearest (in this level)", y + RowGap);
        return ButtonGrid(c, y, new[]
        {
            B("Gate", "/backrooms nearest gate", "The nearest door, stair or elevator that leads to another level"),
            B("Way out", "/backrooms nearest threshold", "The nearest of any way out of this level"),
            B("Unopened cache", "/backrooms nearest cache", "The nearest sealed box or crate not yet opened"),
            B("Refuge", "/backrooms nearest refuge", "The nearest safe place or trader"),
            B("Den", "/backrooms nearest den", "The nearest creatures' den"),
        }, 3);
    }

    private double ComposePlayer(GuiComposer c, double y)
    {
        y = Heading(c, "Game mode", y);
        y = ButtonGrid(c, y, new[]
        {
            B("Survival", "/gm survival"),
            B("Creative", "/gm creative"),
            B("Spectator", "/gm spectator"),
        }, 3);

        y = Heading(c, "Survival", y + RowGap);
        y = ButtonGrid(c, y, new[]
        {
            B("Heal and rest", "/backrooms heal", "Health, food, water, body temperature and stability back to full, rested, and your time awake reset"),
            B("Die (test waking)", "/backrooms die"),
            B("Where am I?", "/backrooms where"),
        }, 3);

        y = Heading(c, "Set state", y + RowGap);
        y = ButtonGrid(c, y, new[]
        {
            B("Health 10%", "/backrooms stat health 0.1"),
            B("Food 5%", "/backrooms stat food 0.05"),
            B("Stability 0", "/backrooms stat stability 0"),
            B("Stability 0.4", "/backrooms stat stability 0.4"),
            B("Thirst 10%", "/backrooms stat thirst 0.1", "Hydration to 10%: parched, the bar flashes"),
            B("Rest 10%", "/backrooms stat rest 0.1", "Rest to 10% (about 54 awake hours): exhausted"),
            B("Drowsy", "/backrooms stat rest 0.58", "Rest to 58% (25 awake hours): drowsy, you can sleep now"),
            B("Dead tired", "/backrooms stat rest 0", "Rest to 0 (60 awake hours): dead on your feet, the screen dims and blinks"),
            B("Needs", "/backrooms needs", "Says your hydration, awake hours and band, caffeine, sickness, bed and the director's multiplier"),
        }, 4);

        y = Heading(c, "Time awake", y + RowGap);
        y = ButtonGrid(c, y, new[]
        {
            B("Rested", "/backrooms exposure 0"),
            B("Awake 6 h", "/backrooms exposure 6"),
            B("Awake 24 h", "/backrooms exposure 24"),
            B("Awake 72 h", "/backrooms exposure 72"),
        }, 4);

        y = Heading(c, "Kits", y + RowGap);
        return ButtonGrid(c, y, CheatSystem.Kits.Where(k => k.Code is "testing" or "explorer")
            .Select(k => B(k.Name, $"/backrooms kit {k.Code}", KitContents(k.Things))).ToArray(), 4);
    }

    private double ComposeCreatures(GuiComposer c, double y)
    {
        y = Heading(c, "Spawn a creature", y);
        string[] names = CreatureCodes.Select(code => Lang.Get("backrooms:item-creature-" + code.Split(':')[1])).ToArray();
        c.AddStaticText("Creature", CairoFont.WhiteSmallText(), ElementBounds.Fixed(0, y + 4, 90, ButtonHeight))
            .AddDropDown(CreatureCodes, names, Math.Max(0, Array.IndexOf(CreatureCodes, creature)), (code, _) => creature = code,
                ElementBounds.Fixed(90, y, 220, ButtonHeight), "creature");
        y += ButtonHeight + Gap;
        c.AddStaticText("Encounter", CairoFont.WhiteSmallText(), ElementBounds.Fixed(0, y + 4, 90, ButtonHeight))
            .AddDropDown(EncounterKinds, EncounterKinds, Math.Max(0, Array.IndexOf(EncounterKinds, encounter)), (code, _) => encounter = code,
                ElementBounds.Fixed(90, y, 220, ButtonHeight), "encounter");
        y += ButtonHeight + Gap;
        c.AddStaticText("Distance", CairoFont.WhiteSmallText(), ElementBounds.Fixed(0, y + 4, 90, ButtonHeight))
            .AddDropDown(Distances, Distances.Select(d => d == "auto" ? "auto (as the director would)" : d + " blocks").ToArray(),
                Math.Max(0, Array.IndexOf(Distances, distance)), (code, _) => distance = code, ElementBounds.Fixed(90, y, 220, ButtonHeight), "distance");
        c.AddSmallButton("Spawn", () => Send(SpawnCommand()), ElementBounds.Fixed(330, y, 120, ButtonHeight));
        c.AddSmallButton("Perceive", () => Send(PerceiveCommand()), ElementBounds.Fixed(460, y, 120, ButtonHeight));
        y += ButtonHeight + Gap;
        y = Note(c, "Smilers need the dark, the Thing deep water; auto picks a fitting spot or fails.", y);
        y = Note(c, "Perceive: held still that far off (20 on auto), it reports what it senses of you.", y);

        y = Heading(c, "Director", y + RowGap);
        y = ButtonGrid(c, y, new[]
        {
            B("Pause director", "/backrooms director off", "Nothing new is put down near anyone and no distant sounds play; what is out stays"),
            B("Resume director", "/backrooms director on"),
            B("Make noise", "/backrooms noise", "As loud as you can be: what hunts by sound comes to see"),
            B("Stop probes", "/backrooms perceive stop", "Ends every perception probe (Perceive), and its reports"),
            B("Felt rate here", "/backrooms feltrate here", "Tries the director's placement 60 times each for a glimpse, a stalker and a hunter where you stand, and says how many it could put down, why not, and the bodies an hour you would really meet"),
            B("Creative hunted", "/backrooms creativehunts", "Toggles whether a creative-mode player is hunted like anyone else (off by default); the reply says which"),
            B("Rate check here", "/backrooms ratecheck here", "Simulates 50 hours of the director's rolls for your level and band, and says how many bodies and sounds an hour that comes to"),
        }, 4);

        y = Heading(c, "Hives and Clumps", y + RowGap);
        y = ButtonGrid(c, y, new[]
        {
            B("Hive hearts here", "/backrooms hiveheart", "Puts down hive hearts at the nearest Deathmoth hive den (you must be within 40 blocks of it); breaking one raises the alarm and sends waves of females"),
            B("Break nearest heart", "/backrooms hiveheart break", "Breaks the nearest hive heart within 24 blocks as you would: every female within 16 blocks answers, and waves of 3 to 5 come for a minute"),
            B("Place remnant", "/backrooms remnant place", "A Clump remnant on the floor before you: burn it with a torch or firestarter, or it grows a Clump"),
            B("Burn remnants", "/backrooms remnant burn", "Burns every loaded Clump remnant away, as a lit torch or firestarter would (a puff of smoke)"),
            B("Grow remnants", "/backrooms remnant grow", "Makes every loaded Clump remnant ripe: each grows its Clump at its next check if you are within 48 blocks"),
        }, 3);

        y = Heading(c, "Skin-Stealers, Dullers, rats", y + RowGap);
        y = ButtonGrid(c, y, new[]
        {
            B("Feed stealer", "/backrooms feed fed", "The nearest Skin-Stealer within 64 blocks is fed: docile, standing about in its disguise, talking now and then"),
            B("Starve stealer", "/backrooms feed hungry", "The nearest Skin-Stealer within 64 blocks is hungry: in its waxy skin, it stalks"),
            B("Stealer status", "/backrooms feed status", "Says whether the nearest Skin-Stealer is fed (and for how long) or hungry"),
            B("Strike (6)", "/backrooms strike 6", "Hurts the nearest Backrooms creature within 16 blocks as you would, for 6: a Skin-Stealer stuns at 5 or more, a Duller outside its grab takes nothing"),
            B("Strike (2)", "/backrooms strike 2", "As Strike, for 2: below a Skin-Stealer's stun, but it still bleeds clear"),
            B("Armour: Hound L3", "/backrooms armourtest hound 3", "What one Hound blow does in Level 3 to a player (15 health) in each vanilla armour set, and how many blows it takes (the game's own armour rules, computed)"),
            B("Armour: Hound L8", "/backrooms armourtest hound 8", "As above for Level 8: unarmoured, leather, copper, bronze and iron sets"),
            B("Armour: Smiler L9", "/backrooms armourtest smiler 9", "As above for a Smiler in Level 9"),
        }, 3);

        y = Heading(c, "Manage", y + RowGap);
        return ButtonGrid(c, y, new[]
        {
            B("Clear nearby (64)", "/backrooms clear 64"),
            B("Clear all (512)", "/backrooms clear 512"),
        }, 3);
    }

    private double ComposeWorld(GuiComposer c, double y)
    {
        y = Heading(c, "Reality Shift", y);
        y = ButtonGrid(c, y, new[]
        {
            B("Start (2 h)", "/backrooms shift 2"),
            B("Start (8 h)", "/backrooms shift 8"),
            B("End", "/backrooms shift 0"),
        }, 4);

        y = Heading(c, "Events", y + RowGap);
        y = ButtonGrid(c, y, new[]
        {
            B("L1 Flickering", "/backrooms flicker", "The lights round you go out and Hounds hunt until they come back"),
            B("Rats' Screaming", "/backrooms scream", "The lights fail (the Screaming comes by itself only in Level 2) and a pack of Death Rats runs past"),
            B("Mangled's weather", "/backrooms mangled", "Its cold weather comes down on you; in the Suburbs, it then comes"),
            B("L10 fog spell", "/backrooms fogspell", "Moves the calendar on to the thick of the next spell of fog over Level 10's fields"),
            B("Stability blackout", "/backrooms blackout", "The blackout of a minute at zero stability, now: the lights go, then you wake a level back"),
            B("L Fun Party Fever", "/backrooms fever 0.5", "Gives you half a bar of Party Fever (stability capped, hunger up); /backrooms fever 0 clears it, 1 makes you join the party"),
            B("End distortion", "/backrooms distort", "One of The End's distortions: the floor shakes and for twelve seconds you are shown somewhere else; walk into a wall to go through (in The End only)"),
            B("L5 Beast", "/backrooms beast", "The Beast of Level 5 chooses you: the music stops, a drum, then he comes with his offer (anywhere)"),
        }, 4);

        y = Heading(c, "Time", y + RowGap);
        y = ButtonGrid(c, y, new[]
        {
            B("Morning", "/time set morning"),
            B("Day", "/time set day"),
            B("Night", "/time set night"),
            B("Midnight", "/time set midnight"),
            B("+1 hour", "/time add 1 hour"),
            B("+1 day", "/time add 1 day"),
            B("Stop time", "/time stop"),
            B("Resume time", "/time resume"),
        }, 4);

        y = Heading(c, "World settings", y + RowGap);
        ITreeAttribute config = capi.World.Config;
        for (int i = 0; i < Settings.Length; i++)
        {
            var (code, label, values) = Settings[i];
            string current = config?.GetString(code, "") is { Length: > 0 } set ? set : values[code == MapSetting.Code ? 0 : Array.IndexOf(values, "normal")];
            settingChoice[i] ??= current;
            int index = i;
            c.AddStaticText(label, CairoFont.WhiteSmallText(), ElementBounds.Fixed(0, y + 4, 90, ButtonHeight))
                .AddDropDown(values, values, Math.Max(0, Array.IndexOf(values, settingChoice[i])), (value, _) => settingChoice[index] = value,
                    ElementBounds.Fixed(90, y, 160, ButtonHeight), "setting-" + code)
                .AddSmallButton("Set", () => Send($"/worldconfig {code} {settingChoice[index]}"), ElementBounds.Fixed(260, y, 70, ButtonHeight))
                .AddStaticText("world: " + current, CairoFont.WhiteDetailText(), ElementBounds.Fixed(345, y + 5, Width - 345, ButtonHeight));
            y += ButtonHeight + Gap;
        }
        int version = config?.GetAsInt(BackroomsWorld.LayoutVersionKey, 1) ?? 1;
        string food = config?.HasAttribute(BackroomsWorld.WorldgenFoodKey) == true ? $"{config.GetFloat(BackroomsWorld.WorldgenFoodKey):0.##}"
            : version < 7 ? "1 (before v7)" : "not recorded";
        int levelSize = config?.GetInt(BackroomsWorld.LayoutLevelSizeKey, 100) ?? 100;
        y = Note(c, $"Fixed at creation: layout v{version}, worldgen food {food}, level size {levelSize}%.", y + 2);
        return Note(c, "Set takes effect after a server restart; rejoin to see it here.", y);
    }

    private double ComposeView(GuiComposer c, double y)
    {
        y = Heading(c, "This client only", y);
        bool hasMap = MapSetting.HasMap(capi.World.Config);
        y = ButtonGrid(c, y, new[]
        {
            new Button("Debug HUD on/off", cheats.ToggleHud, "Level, depth through it, cell and tile under your feet, Level 0's zone, dens, sanctuaries, stability, temperature"),
            new Button("Fog off/on", cheats.ToggleClearAir, "No fog, and the scene at full brightness"),
            hasMap ? new Button("Reveal map (loaded)", () => cheats.RevealMap(256), "Maps every loaded column within 256 blocks") : default,
        }, 3);
        if (!hasMap) c.AddStaticText("Reveal map: no map in this world", CairoFont.WhiteDetailText().WithColor(GuiStyle.DialogDefaultTextColor),
            ElementBounds.Fixed(2 * ((Width - 2 * Gap) / 3 + Gap), y - ButtonHeight - Gap + 5, (Width - 2 * Gap) / 3, ButtonHeight));
        return Note(c, "The HUD reads the layout under your feet from the seed, on this client.", y);
    }

    private double ComposeDev(GuiComposer c, double y)
    {
        y = Heading(c, "Photo spots (nearest in this level)", y);
        c.AddDropDown(PhotoSpots.Select(t => t.Code).ToArray(), PhotoSpots.Select(t => t.Name).ToArray(),
            Math.Max(0, Array.FindIndex(PhotoSpots, t => t.Code == photoSpot)), (code, _) => photoSpot = code, ElementBounds.Fixed(0, y, 400, ButtonHeight), "photospot");
        c.AddSmallButton("Go", () => Send($"/backrooms nearest {photoSpot}"), ElementBounds.Fixed(410, y, 90, ButtonHeight));
        y += ButtonHeight + Gap;

        y = Heading(c, "Inspect here", y + RowGap);
        y = ButtonGrid(c, y, new[]
        {
            B("Column", "/backrooms column", "The block stack, block entities and light of the column you stand in"),
            new Button("Can break", () => SendHere("/backrooms canbreak {0} {1}"), "The tool tier each block of this column needs, and what it breaks down to"),
            new Button("Ground", () => SendHere("/backrooms ground {0} {1}"), "Rock, ore and caves under the foundations of this chunk, by depth"),
            new Button("Dump (32)", () => SendHere("/backrooms dump {0} {1} 32"), "Writes the blocks and light within 32 blocks to ModData/backrooms (run twice: the first loads the chunks)"),
            B("Where", "/backrooms where"),
        }, 5);

        y = Heading(c, "Systems", y + RowGap);
        y = ButtonGrid(c, y, new[]
        {
            B("Entity log on/off", "/backrooms entitylog", "What the director and the entities decide, to the server log"),
            B("Menace readout", "/backrooms menace"),
            B("End loop on", "/endloop on", "The End's looping long aisles and the Turnaround"),
            B("End loop off", "/endloop off"),
        }, 4);
        c.AddStaticText("Note", CairoFont.WhiteSmallText(), ElementBounds.Fixed(0, y + 4, 50, ButtonHeight))
            .AddDropDown(NoteKinds, NoteKinds, Math.Max(0, Array.IndexOf(NoteKinds, noteKind)), (kind, _) => noteKind = kind,
                ElementBounds.Fixed(50, y, 120, ButtonHeight), "notekind");
        double half = (Width - 180 - Gap) / 2;
        c.AddSmallButton("Read one here", () => Send($"/backrooms note read {noteKind}"), ElementBounds.Fixed(180, y, half, ButtonHeight))
            .AddSmallButton("Give 4", () => noteKind == "altered" ? Say("Level Fun's altered notes can be read here, not given") : Send($"/backrooms note give {noteKind} 4"),
                ElementBounds.Fixed(180 + half + Gap, y, half, ButtonHeight));
        y += ButtonHeight + Gap;
        y = ButtonGrid(c, y, new[]
        {
            B("Note status", "/backrooms note status", "Where you are in each sequence of notes (J opens the journal)"),
            new Button("Note log", () => Send($"/backrooms note log {capi.World.Player.PlayerName}"), "Every note you have read, in order"),
            B("Forget all notes", "/backrooms note reset", "Empties your journal, so the sequence starts again"),
        }, 3);

        y = Heading(c, "Perception tests", y + RowGap);
        y = ButtonGrid(c, y, new[]
        {
            B("Dummy here", "/backrooms dummy place here", "Puts a straw dummy down in front of you, to stand in for a player (the first try may only load the chunks: try again)"),
            B("Dummy at a nest", "/backrooms dummy place nest", "Puts a straw dummy down 8 blocks from the heart of a Level 8 spider nest, to test what a noise there does (the first try may only load the chunks: try again)"),
            B("Dummy: torch", "/backrooms dummy light 14", "The nearest straw dummy carries a torch"),
            B("Dummy: no light", "/backrooms dummy light 0", "The nearest straw dummy carries no light"),
            B("Dummy: sneak", "/backrooms dummy sneak", "Toggles whether the nearest straw dummy sneaks"),
            B("Dummy: run", "/backrooms dummy run", "Toggles whether the nearest straw dummy counts as running"),
            B("Dummy: stare", "/backrooms dummy face toward", "The nearest straw dummy looks at the nearest creature (a stare, for the Hound's nerve)"),
            B("Dummy: back turned", "/backrooms dummy face away", "The nearest straw dummy turns its back on the nearest creature (what sets a Hound off)"),
            B("Dummy: unsteady", "/backrooms dummy stability 0.3", "Sets the nearest straw dummy's Reality Stability to 0.3"),
            B("Dummy: noise", "/backrooms dummy noise 0.5", "The nearest straw dummy makes a noise, at loudness 0.5, which the creatures can hear"),
            B("Remove dummies", "/backrooms dummy remove", "Removes every straw dummy put down for tests"),
            B("Walker: Level 1, 10 min", "/backrooms walker start 1 leather 7 10", "A simulated player: a straw dummy walking from an arrival to the nearest gate and through it, again and again, for 10 minutes (health 15, hunger, leather armour); the director treats it as a player"),
            B("Walker: status", "/backrooms walker status", "Where the walker is, its health and hunger, and the encounters it has seen, fled and died of"),
            B("Walker: stop", "/backrooms walker stop", "Stops the walker and removes its dummy"),
        }, 4);

        y = Heading(c, "Feature tests", y + RowGap);
        var crucible = CheatSystem.Kits.First(k => k.Code == "crucible");
        var pottery = CheatSystem.Kits.First(k => k.Code == "pottery");
        return ButtonGrid(c, y, new[]
        {
            B("Crucible kit", "/backrooms kit crucible", KitContents(crucible.Things)),
            B("Pottery kit", "/backrooms kit pottery", KitContents(pottery.Things)),
            B("Every item (chests)", "/backrooms allitems", "One of every Backrooms item in chests round you, to set down and look at on the ground"),
            B("Manhole ladder", "/backrooms nearest manhole", "In Level 3: down the nearest manhole, at the foot of its rungs"),
            new Button("Restart First Steps", cheats.RestartTutorial, "Starts the Backrooms: First Steps tutorial again from its first step, on this client"),
        }, 3);
    }

    // ================= Helpers =================

    /// <summary>A button: its label, what it does, and the text shown while the mouse is over it (none if null).</summary>
    private readonly record struct Button(string Label, Action OnClick, string Hover = null);

    private Button B(string label, string command, string hover = null) => new(label, () => Send(command), hover);

    /// <summary>What a kit holds, by the names the game gives the things, for its button's hover text.</summary>
    private string KitContents((string Code, int Quantity)[] things) => string.Join(", ", things.Select(t =>
    {
        var location = new AssetLocation(t.Code);
        CollectibleObject thing = (CollectibleObject)capi.World.GetItem(location) ?? capi.World.GetBlock(location);
        return $"{t.Quantity} {(thing != null ? new ItemStack(thing).GetName() : location.Path)}";
    }));

    private static double Heading(GuiComposer c, string text, double y)
    {
        c.AddStaticText(text, CairoFont.WhiteSmallishText(), ElementBounds.Fixed(0, y, Width, 24));
        return y + 26;
    }

    /// <summary>A line of small text (more if it wraps: its height is the lines it really takes, so nothing below overlaps it).</summary>
    private double Note(GuiComposer c, string text, double y, CairoFont font = null)
    {
        font ??= CairoFont.WhiteDetailText();
        int lines = Math.Max(1, capi.Gui.Text.GetQuantityTextLines(font, text, GuiElement.scaled(Width)));
        double lineHeight = Math.Max(LineHeight, capi.Gui.Text.GetLineHeight(font) / GuiElement.scaled(1));
        c.AddStaticText(text, font, ElementBounds.Fixed(0, y, Width, lineHeight * lines + 2));
        return y + lineHeight * lines + Gap;
    }

    /// <summary>Lays out buttons, <paramref name="columns"/> to a row (a default one leaves its place empty); returns the y below them.</summary>
    private static double ButtonGrid(GuiComposer c, double y, Button[] buttons, int columns)
    {
        double width = (Width - Gap * (columns - 1)) / columns;
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i].OnClick is not { } onClick) continue;
            double x = i % columns * (width + Gap), top = y + i / columns * (ButtonHeight + Gap);
            c.AddSmallButton(buttons[i].Label, () =>
            {
                onClick();
                return true;
            }, ElementBounds.Fixed(x, top, width, ButtonHeight));
            if (buttons[i].Hover != null) c.AddAutoSizeHoverText(buttons[i].Hover, CairoFont.WhiteDetailText(), 360, ElementBounds.Fixed(x, top, width, ButtonHeight));
        }
        int rows = (buttons.Length + columns - 1) / columns;
        return y + rows * (ButtonHeight + Gap);
    }

    private string SpawnCommand()
    {
        string code = creature.Split(':')[1];
        // (The encounter command takes x and z before the distance; a player's own position is used whatever they are)
        return distance == "auto" ? $"/backrooms encounter {code} {encounter}" : $"/backrooms encounter {code} {encounter} 0 0 {distance}";
    }

    /// <summary>A perception probe of the chosen creature, at the chosen distance (20 on auto).</summary>
    private string PerceiveCommand()
    {
        string code = creature.Split(':')[1];
        string blocks = distance == "auto" ? "20" : distance;
        return $"/backrooms perceive {code} {blocks}";
    }

    /// <summary>A command about the column you stand in, which takes its x and z (world coordinates, not the HUD's).</summary>
    private bool SendHere(string format)
    {
        var pos = capi.World.Player.Entity.Pos;
        return Send(string.Format(format, (int)Math.Floor(pos.X), (int)Math.Floor(pos.Z)));
    }

    private bool Send(string command)
    {
        capi.SendChatMessage(command);
        return true;
    }

    private bool Say(string text)
    {
        capi.ShowChatMessage(text);
        return true;
    }

    private void OnTabClicked(int index)
    {
        tab = index;
        Compose();
    }
}
