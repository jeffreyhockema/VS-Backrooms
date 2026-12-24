# Backrooms: Survival Story — Player Guide

This guide holds everything, spoilers included: every level and every creature. The in-game handbook (H) shows a level's page only once you have been there, and a creature's once you have met it; if you would rather find things out for yourself, it and the notes you find will tell you enough to survive.

## Playing

Create a new world and pick the **Backrooms: Survival Story** playstyle. It only affects worlds created with that playstyle. Normal worlds are untouched. A world keeps the layout it was made with; this guide describes the newest.

Leave the World width and length at the default (1,024,000): it is what the mod is made for. From 102,400 by 102,400 blocks up every level has room. In a smaller world the far levels lie past the edge of the map and cannot be reached, and the game says so to whoever runs the world when they join.

- **Map (M / F6):** the map only shows what you have actually seen. It reveals the area around you along your line of sight, so walls block it. Explored areas are remembered between sessions, so you can find your way back.
- **Handbook (H):** in a Backrooms world the Guides tab is rewritten for the Backrooms, in the voice of the vanilla guides. The Starter Guide, the Progression Guide and Reality Stability replace their vanilla pages; eight pages are added after the Progression Guide (Home and Expeditions; Finding the Way; Salvage; Food and Water; Rest and Sleep; The Levels; Ways Between Levels; What Lives Here); and every other vanilla guide (knapping, farming, smelting, steelmaking…) keeps its text but opens with an "In the Backrooms" preface saying what is different here. The Levels, Ways Between Levels and What Lives Here learn as you do: The Levels always lists Levels 0 to 11 by name, and any other level once you have been there, and each level has its own page once you have visited it; Ways Between Levels gives the ways out of the levels you have been to; What Lives Here lists the creatures of the levels you have been to, each with its own page once you have met it (seen it close for a second, or traded blows). Other worlds keep the vanilla handbook.
- **Tutorial:** the Tutorials tab holds *Backrooms: First Steps*, a 15-step quick start on the game's own tutorial system (read the pocket note, open the boxes, glass, cutting, shiv, bags, scraper, tinder, torch, map, handbook) that replaces the vanilla First Steps in Backrooms worlds and starts by itself the first time you join one (`.tutorial hud` hides it; your progress is kept on your own computer).
- **Starting waypoint:** "Where I woke up" marks your starting point.
- **Your own waypoints:** right-click the map to add one.
- **Waypoints made for you:** every gate you walk through, and every elevator, stairwell, door or pit you take (with the way back, where there is one), is marked on your map the first time, in the colour of the level it leads to (every way to Level 2 is the same colour; a gate is the colour of the level on its far side); a way to another part of the same level is a grey ladder. Waypoints made before 0.610.3 keep their old pale violet. Reading a wanderer's note marks the place it tells of.
- **Less map, or none:** the *Backrooms map* world setting can take the waypoints made for you away, or the whole map (see the world settings below).
- **Notes and the journal (J):** wanderers' notes say what earlier wanderers learned, in order, and every note read is kept in your journal (see *Notes and the journal* below).
- **Marking a moment (F8):** the mod keeps a private log of your play (nothing is sent anywhere; switch it off with `/backrooms telemetry off`). In singleplayer it is on your own computer; on a multiplayer server the host keeps the log of everyone, each player is told once per session in chat, and only an operator can turn it off. F8, or `.mark some words` (on a server only an operator can), drops a marker in it with where you are and what was happening, for when something felt wrong or unfair; the developer's report script turns the log into numbers.
- **Dark areas** are easier to explore with a candle.
- **Arriving in a level** shows its name, with a word of advice for the dangerous ones.
- **Surveyor's chalk** (sometimes found in crumbled ceiling tiles, or crafted from a vanilla chalk stone) marks walls with an arrow, a cross or a circle. Choose the mark with the tool mode key (F), and click a mark again to change it. Chalk marks show bright white on the map. White chalk is joined by red, blue, yellow and green sticks (found in Level 4's filing cabinets, Level 5's suitcases and Level 52's chalkboards), and each colour's marks are its own: use one for the way home and another for a danger.
- **Captions:** with the Closed Captions mod installed, every one of the mod's sounds has a caption that says what you hear and never names what made it (English and Spanish).
- **In creative:** every creature has a spawn item in the Creatures tab (right-click to put it down going about its business, sneak and right-click to have it hunt you; the Thing goes only into water). Tall and wide props are set down whole and turned to face you.

## Surviving

### Home and expeditions

The Backrooms are survived from a home, in expeditions.

- **You wake where you last slept.** Die anywhere and you wake in the last bed you slept in, or in the Lobby if you have never slept in one. What you carried waits in your body where you fell, for as long as it takes (the map marks it, and it never despawns). A temporal gear moves where you wake, from any level, and is used up as it takes hold. Everything a home needs (a door, a chest, fire, seeds, soil) has to be brought back from deeper levels.
- **The walls between levels are solid, but for gates.** A gate (a doorway through) comes every few hundred blocks along a boundary. Chalk arrows on the walls nearby point the way to one, and wanderers' notes tell of them. Walking the wall looking for one is walking the most dangerous ground of a level.
- **Food is scarce.** Most supply boxes and crates were gone through long ago: a torn box or an emptied crate can be told from across the room and holds no real food, only now and then a few food scraps (one break in four on Normal, a quarter of a cracker packet). In worlds made since 0.700 the food props of Levels 1 to 4 are picked over too: about four in five of Level 1's metal shelves, drums and cardboard boxes, and three in five of those and of the fridges in Levels 2 to 5, are found stripped (emptied shelving, open drums, flattened cardboard, a fridge door ajar) and give no food. The Basement's pantry shelves (three in four) and Level 52's campus food props (three in five) are found stripped in every world. Level 0's boxes were left in twos and threes in the corners of rooms, about one cell in six (one in three or four in the blackouts), plus the caches at the hearts of dens; a sealed box holds some five minutes of walking's food. The deeper the level, the less is picked over; rooms behind locked doors and the hearts of dens were never touched. Hunger runs at 125%.
- **Playing together.** Food and drink go further in company: a box, crate, shelf, fridge or other store broken open with other players within 48 blocks in the same level gives 1.5 times its food and drink for two, twice for three, half as much again for each more (not dispensers or trade).
- **Heat and cold.** From 30 °C up you go thirsty faster (or hungry, with Thirst turned off), up to half again as fast (Levels 2 and 3, Level 5's boiler halls). Levels 6 and 8 are cold enough to want clothes. Level 0's blackout zones are cold and damp, so food keeps there.
- **Farming at home.** Crops grow in Level 0 under the ceiling lights (light 15 under a working troffer gives about 60% of daylight growth) on soil from potted plants, watered from a flooded room or a bucket. They need warmth as well as light: the Hub is too cold for them (2 to 14 °C) and its lamps are no grow lights, so farm in the Lobby or on Level 10. Seed packets come from Level 9's sheds and kitchens and, rarely, supply boxes.

| New | What it is | Where |
|---|---|---|
| Wanderer's note | Right-click to read: the next note due in your own sequence, kept in your journal; it marks the nearest gate, way out, sealed cache or refuge on your map, by its paper, that none of your earlier notes marked (the next one out each time; the nearest again only when nothing else is in range). Kept when read, and remembers who read it, so it can be passed on (one read per player); notes of one kind stack to 16 and are named by their kind, "(read)" once you have | Supply boxes, torn boxes, desks, filing cabinets, writing desks, tents, bedrolls, lost backpacks; lying loose at dens, the Manila Room, Red Rooms, chalk-crossed dead ends, Sanctums, the Beverly Room, food courts, Level !'s start rooms; one in every new player's pocket |
| Folded note | The rare paper: more exact information (routes, odds, rules), marked from twice as far | Deep caches, den hearts, Red Rooms, rooms behind locked doors, lost backpacks, bedrolls, tents, runners' remains, the far edge of a ring |
| Pry bar (24 uses) | Hold right-click on a locked door for 4 s: it gives for good if there is a room behind it, and everything near hears; a door set in solid wall comes away too and shows the wall | 2 metal brackets + iron nails and strips; tool shelves, toolboxes, workbenches |
| Seed packet | 4 vanilla seeds, opened in the crafting grid | Tool shelves, kitchen cupboards, now and then a supply box |
| Torn supply box, emptied crate | Picked over: scraps and boards, no real food (now and then food scraps) | Over half the boxes and crates in Level 0 (about a third in its blackouts), four in five in Level 1, fewer deeper |

### Notes and the journal

- **A note is blank until it is read.** What it says is the next entry due in that player's own sequence: the first note anyone reads is always the same, and **the series comes in order**. After the first three, notes alternate between *The Wanderer's Way* (25 entries carrying a player from waking to the far levels, some waiting until you have been somewhere) and the track of the level the note is read in (one per level, 3 to 9 entries, Levels 0 to 188).
- **A cast of writers** carries them: Dez the scavenger, A. Lindqvist the surveyor, M.E.G. Field Team 9 (their count falls from six to one), Tom writing to his wife Ruth, Nell the grower, and many one-off hands.
- **Folded notes** (a rarer paper) give the next entry of the level's rare track, then of a general one: exact routes, odds and rules. **Scraps** of flavour come when the tracks run dry; after everything, a note is just its map mark.
- **Map marks:** every note marks by its paper (door, way, cache, refuge); some entries also mark a place of their own (the Manila Room, a den, a manhole, the barn wall, an EXIT door that opens, a Hub entrance, a Red Room).
- **A note is kept when read** and remembers its readers (an attribute on the item). To whoever has read it, it is named "(read)" and reading it again only says it is in their journal; anyone else reading it gets the next entry in their own sequence, and marks of their own. One paper, one read per player, so notes can be shared on a server (a directions note that found nothing forgets its reader, to be read elsewhere). Fresh notes stack as before; read ones stack with notes read by the same players.
- **The journal** (J, or `.journal`) keeps every note read (of Directions, the last 40), per player on the server (it survives death and relog): The Wanderer's Way, the levels in order, Folded notes, Scraps, Directions; each with where and when it was read, and *Show on map* / *Mark again*.

### You are a scavenger

What you take is mostly salvage. The building itself can be broken (to shape a home, or to cut a way through), but it breaks *down*, never into blocks you can set up again (what you craft yourself is different, below); and where it holds the levels apart it does not break at all.

- **Search instead of smashing.** Hold right-click for a second and a half on a prop that gives loot when broken (cupboards, fridges, shelves, drums, boxes, crates, supply boxes, desks, dressers, bins, vending machines and the like): what it holds comes to you and the prop stays, drawn emptied where it has such a look. With no room in your bags the finds drop at your feet. Being hurt or letting go ends the search. It makes about as much noise as opening a door, far less while sneaking. A prop you have not searched still breaks for everything; a searched one breaks for its materials only. Searched props are remembered across restarts. (Crouched with something in your hand, right-click sets it down instead.)
- **The building breaks with the tool its material calls for, into scraps:**
  - Drywall, plaster and wallpaper (Levels 0, 4, 5, the houses): any tool, an axe best; bare hands at a seventh of the pace. Mostly dust; now and then a stick or a wallpaper strip.
  - Boards, panelling, floorboards and roofs: the same. Sticks, a little firewood, rarely a plank.
  - Concrete, brick, tile, marble and every floor slab: a copper pickaxe, like rock. **Rubble**; carpeted floors a few carpet fibres. Four rubble make a block of **rubble masonry** to build with.
  - Pipes, railings, poles and machinery: a copper pickaxe. Metal brackets, a little scrap wire from anything wired, now and then a copper or lead bit from pipes.
  - **Cloth** from the seats of Level 1's wrecked cars, Level 4's office chairs and Level 5's chairs and sofas, one or two a piece (the pleather they once gave is gone; any left in a world turns into carpet squares, and pleather armour into the same piece of carpet armour).
  - Glass: anything. Glass shards.
  - Vanilla rock and ore (Level 8, the cliffs) and soil break as in any world.
- **You can build with it again, from scratch.** The building never comes back as blocks, but a base can be made of the Backrooms' own look: bare drywall, yellow, dotted, manila and cream wallpaper (with baseboards), Level 0, office and hotel carpet (the lobby's too), ceiling tiles, the hotel's panelling and floors, concrete (with its floor, ceiling, wall and pavement forms), Level 3's brick, tile and cinder block walls, house floorboards, bathroom tiles, house siding and roofs, barn boards and the porch's deck, pool and subway tile and the Endless City's plain walls are grid recipes from plaster, mortar, rubble, wallpaper strips, carpet fibres, planks, bricks and clay tiles (57 recipes, plus asphalt in the barrel: 1 litre of tar and 4 rubble make 4 blocks; a block costs real salvage). What you craft comes back whole: break a block you made and you get that block (an axe or bare hands for drywall, wallpaper, carpet and tiles, a pickaxe for concrete and masonry); only the Backrooms' own walls break down. Desks, tables, chairs, sofas, wardrobes, bookshelves, dressers and partitions broken with a **saw** in hand come away whole and can be set down again facing the player, and so do the benches, desks, tables, chairs, stools and cabinets of the newer levels (the hospital, the mall, the food courts, the school, the party, the camp and the kitchens and sheds of the houses), and the metal pieces (filing cabinets, cafeteria, folding and stacked chairs, folding tables, luggage carts, service trolleys, and the newer levels' metal benches, stools, lab benches, wheelchairs and shelving) under a **hammer**; any other tool gives the lumber, cloth and brackets as before, even on a piece you set down yourself. Lights, machines, pipes, doors and anything that holds a level together are never craftable.
- Furniture and clutter are not the building: a minibar, a cake tin or a bin breaks like any block and gives what is in it, and what you made or won (rubble masonry, a plush or neon lamp from a prize counter) comes back whole.
- The walls between levels break like any other wall of their material: the gates are the easy way through, not the only one.
- **Never broken** (the block info says so):
  - Each level's roof: from its ordinary ceiling height up to the mantle cap, the blocks with nothing open above them. Level 0's ceiling tiles and crawlspace can come down; the slab over the crawlspace cannot. On a level with one plain ceiling, that ceiling is the roof. None under the open sky. In Level 8, ore and the minerals that come as ore blocks can be mined even from that rock.
  - The wall between two levels from the lower of their roof heights up (below that it breaks like any wall of its kind, so it can be broken through or tunnelled under).
  - Doors, elevators, vents, thin spots, vending machines, fountains and other dispensers, and landmarks.
  - Two buildings whole: Kitty's House in Level 974 (only its furniture breaks), and the hotel of Level 188, its walls, floors, windows, doors, stairs, deck and courtyard (only what is in its rooms breaks).
- Lights, lit or dead, break for glass shards, a bracket and some wire. Wrecked cars break with a copper pickaxe, the whole car at once, for brackets, wire, glass and a little copper.
- **The ground is vanilla's:** under every floor are 8 blocks of concrete, then the ground Vintage Story lays down in any world, from its own generators: the shape of the land (with its sea level put at the floor), rock strata and caves, and ore, coal, minerals and gems in Level 8's rock. The ore deposits are not laid under the other levels' floors. Where the land lay lower than the foundations it is filled up with its own rock; where it rose higher the levels replace it. Nothing of the surface is borrowed (no soil, plants, trees, ruins or story structures), nor the soil deposits (clay, peat, gravel), which would break out in the open levels' lawns and fields.

- **Loose objects break as normal:** supply boxes, crates, furniture, ceiling tiles and dead light fixtures.
  - Dead fixtures give glass shards, and sometimes a bracket or wire.
  - Ceiling tiles mostly give nothing, but the void above sometimes hides scrap wire, a metal bracket or rotten wood.
- **Walls and carpet can be cut:** right-click papered walls or carpet with a blade to cut away wallpaper strips or carpet fibres. The wall or floor stays, visibly bare. Crouched, the same cut on fresh carpet (Level 0's normal and stained, The End's) lifts one whole **carpet square** instead, quietly, and leaves the bare concrete under it for good; threadbare carpet gives none.
  - A glass shard works as a blade, but may snap each time.
  - The glass shiv and the improvised scraper are made for it: they peel the paper and lift the pile cleanly, two strips or fibres a cut, as does any vanilla knife of copper or better (a blade that holds an edge); a flint or bone knife gives one. Keep a shiv or scraper until you have copper.
  - Where a real tool would do better, it does a little: a bronze pickaxe gets a quarter more out of pipes, cable and machinery than a copper one, and an iron pickaxe half more; and a dead light fixture worked loose with a knife, scraper or chisel gives half as many glass shards again as one that is smashed. Nothing needs a better tool.

| Make | From |
|---|---|
| Glass shiv (a knife; cuts two a block) | glass shard + wallpaper strip + carpet fibres |
| Improvised scraper (a tougher knife; cuts two a block) | metal bracket + wallpaper strip + 2 carpet fibres |
| Twine | 18 carpet fibres |
| Carpet bag (4 slots) | 4 carpet squares + 2 carpet fibres |
| Carpet cap / jerkin / leggings (armour like a leather jerkin: 0.4 relative, 0.25 flat, tier 1, durability 250; silent) | 4 / 6 / 6 carpet squares + 1 / 2 / 1 twine + 2 / 4 / 2 carpet fibres, in a 3 by 2 / 3 by 3 / 3 by 3 grid; mend with a square |
| Dry grass (tinder) | 2 wallpaper strips |
| 2 sticks | rotten wood |
| Firewood | 2 rotten wood |
| Firewood | 3 planks + an axe |
| 2 sticks | a plank + a knife |
| Nails and strips | 2 metal brackets |
| Ceramic grit | 2 pottery shards + any stone (kept) |
| Blue clay | 2 ceramic grit + 1 soil |

With tinder, sticks and firewood, the vanilla fire starter, firepit and torches work as usual.

- **Clothes.** Everyday clothes turn up in every world: t-shirts, jeans, a hoodie, a work jacket, sneakers, work boots and a baseball cap, each a little warmth and no armour. A **lab coat** comes from the lockers of Levels 14 and 15 and the shelves of Level 120. A rare **hazmat suit and hood** (the same lockers and shelves) takes three quarters off Level 14's contamination, poison and stability drain, and the hood slows the smell of the Basement's dead to a quarter; both are hot and a little slow, give no armour and wear out.
- **Borax** is the steel flux and the hide-soak of the vanilla guides. A washer in the Suburbs' laundries holds a pinch, and in worlds from layout version 16 Level 8's claystone, sandstone, shale, limestone and chalk carry a little too.
- **Saltpeter** is for blasting powder (and is a fertiliser). The wanderers of the 9th Road's camps sell it four at a time, and the city's vendors too, a little dearer. It also grows as a pale crust on the rock of some of Level 8's dry caves, off the road, in its soft strata (limestone, sandstone, chalk, claystone and halite) and never where the bracket fungi grow or down by the flooded pockets: break it off, about a handful for every two blocks.
- **Bauxite, ilmenite and chromite** are the steel chain's minerals: every refractory brick takes crushed bauxite, a tier 3 brick crushed ilmenite as well, and chromium-tanned leather crushed chromite. Vanilla's own deposits of them lie far under Level 8, eighty blocks and more below its floor. In Level 8's caves, a layer of bauxite runs through the rock in about half of the level, among the other strata; ilmenite and chromite are in its granite, andesite, basalt and peridotite (and ilmenite in its slate), rarer than copper or tin, so a few hours in the caves turn up a little. Crush them in a pulverizer. The 9th Road's camps sell crushed bauxite sixteen at a time, and the city's vendors crushed ilmenite and chromite.
- **Guns (with Modern Arsenal).** The Backrooms add no guns of their own, but with the same author's Modern Arsenal installed (0.500.0-pre.3 or later) its guns turn up as relics, rarely, in caches broken open from Level 4 down (never in Level 15): a rusted gun, a rusted part, spent brass or a few corroded rounds, which misfire about one time in six. The iron guns that found parts can restore (M1911, Remington 870, Marlin 39A, Winchester 21) come from Level 4; steel pistols, shotguns, hunting rifles and submachine guns from Level 8; military rifles very rarely there; the heaviest weapons and old grenades only in the deepest levels (Levels 9, 10, 11, 73, Fun and !). A shot is a noise as loud as the gun, and hunters come for it from far off. The 9th Road's camps sometimes sell a Gun Repair Kit, a lens or a few corroded 9 mm, .22 or 12 gauge rounds; the road and the city buy spent brass and corroded rounds; no one sells a gun. Modern Arsenal's own rusted-loot settings and disabled guns are followed.

### A Vintage Story player wakes in the Backrooms

Breaking things down feeds Vintage Story's own progression, so the usual path from knapped flint to bronze still works. What changes is where each material comes from.

The levels are classed from 1 to 5, and the way down is a climb through the classes (see [Classes and placards](#classes-and-placards)):

- **Class 1:** Levels 0, 1, 4, 6 and 10 (and Levels 15 and 52). Level 1's cable spools and wrecked cars give copper, and Level 4 is the calm place to rest, with fountains of Almond Water.
- **Class 2:** Levels 5 and 11 (and the Basement and Level 120). Level 5's coal and beds, and the stores of the city.
- **Class 3:** Levels 2, 94 and 188 (and Level 47). Level 2 has the first copper: machine cabinets, and the mains of the pipe tunnels. Level 94's fire clay is the iron road's. Food and Almond Water thin out from here down.
- **Class 4:** Levels 3, 7 and 8 (and Levels 14 and 23). Clay and coal are in Level 3, a raid for anyone in sewn leather at least. Level 8's ore and tin are a dash off the 9th Road, whose lamps keep your stability up.
- **Class 5:** Levels 9 and Fun (and Level 73). Houses to strip, but a Hound kills in one blow there.
- Level 31, the Poolrooms and The End are Class 0.

- Level 0 (the Lobby): wanderers' supply boxes hold sticks and dry grass, but flint only about one time in twenty: the Lobby's blades are the glass shiv and the scraper, and fire starts with tinder cut from the wallpaper. Make a fire starter, torches and a firepit. Furniture breaks into planks, sticks and nails, so a chest or a barrel is possible before you own a saw.
- Level 1: where flint is found: the crumbling concrete leaves loose stones and flint about, and crates and shelves hold sticks, tinder, flint, charcoal and brackets. Knap a flint knife and axe. Toolboxes (here, in Level 2's tunnels and Level 9's garages) sometimes hold a copper hammer, chisel, saw or knife.
- Levels 2 and 3: cable drums, pipe stacks, fans and machine cabinets give copper and lead bits. Scrap wire smelts to copper. The flooded tunnel under Level 3 is floored with clay for pottery, moulds and a crucible. The generator rooms have coal heaped beside them, enough to smelt with.
- Level 4: office furniture gives lumber and paper. Fridges hold fruit and cheese. Storerooms sometimes hide a supply box. The dead potted plants give soil and pottery shards: pounded to grit with a stone and worked into soil, about four plants make one blue clay, a slow way to clay for whoever is not ready for Level 3's tunnel. The soil also builds a pit kiln, which needs no hole dug in the floor: set it in a corner (the walls are two of its sides) and close it in with two blocks of soil; it needs solid blocks that do not burn under it and on all four sides, and air above.
- The Level 10 crops grow in old, exhausted farmland, so seeds planted back in it will not grow. Hoe fresh soil instead.
- Resin, for axles, gears, windmills, the churn, the fruit press and lamellar armour: Level 10's pines bleed it (right-click a resin-streaked log; it comes back in about a week; a pine grown from a seed has none), and the wanderers of the Level 1 camp and the 9th Road sell it.
- Temporal gears are rare: early caches in Levels 1 to 5 give one in about 2 to 4 breaks in a hundred, deep caches under 1; wanderers at five of their sites sell one for 6 rusty gears.

### Water

Water is a bar of its own, above the food bar. It runs down about as hunger does: a full one lasts about 25 minutes of walking, or about 100 minutes standing still, and sprinting empties it faster. Above 30 °C it runs faster, up to half again as fast; heat makes you thirsty, not hungry.

- **Drinks.** Almond Water, Cashew Water and a plain water bottle fill two-fifths of the bar and give no food. Almond Water restores 15% stability and leaves an empty bottle. Almond Milk fills about a third and feeds you; soda about a fifth; juice boxes and strawberry milk about a quarter; Red Water about an eighth; Memory Juice less than a tenth. Chips, crackers and the other food are as before.
- **Coolers, fountains, pumps, taps and seeps** pour rather than hand out bottles: hold right-click with empty hands to drink straight from one, or right-click with an empty bottle to fill it. Each costs one of its few portions. Vending machines and fridges hand out sealed bottles.
- **Water in the world.** Crouch, and with empty hands hold right-click on water for a second to drink a litre. The clean pools of Level 8's caves, Level 10's ponds, the pools of Level 37, the basin of Level 94's town fountain and Level 974 fill the bar as well as Almond Water does. The sumps and puddles of Levels 1 to 5, the flooded tunnels, house pools, city water and fountains, the natatorium of Level 3999 and the water of Level 188 are tainted: half as much, a little stability lost, and one drink in four gives gut rot (thirst and hunger run faster for about 20 minutes). Level 7's sea and Level Fun's sea are salt: drinking makes you thirstier. The boiling pools of Level 5's sumps scald.
- **Bottles.** Empty bottles stack 16. Fill one from any water, clean, murky or salt by where it came from. A murky bottle boils clean in a lit firepit, and murky water boils clean by the batch in a clay cooking pot on one (up to six litres; pour it in and out with a bucket or bowl); salt water never does, and that is how water gets from the wet levels into the dry ones. Water keeps what it is when you pour it from one container to another, or into or out of one standing on the ground: tainted stays tainted, salt stays salt, and mixing clean water with bad gives the bad.
- **Running low.** Below two-fifths of the bar you slow, a quarter slower at empty; below a fifth it flashes. At empty you lose a little health every few seconds (0.2 every six seconds), Reality Stability drains (a -0.2 offset), and the Wretches come for the parched as they do for the starving.
- **Settings.** *Thirst* (under Survival challenges) turns all of this off. With it off, drinks are food as before, nothing runs dry, no bottles are left, world water cannot be drunk, and heat drains hunger.

### Rest

The Rest bar sits above your health. It starts full at 48 minutes of play awake (a game hour is two real minutes here, and a day is 48), and it empties as you stay awake. Sprinting tires you four times as fast as walking.

- **Rested** (0 to 48 minutes awake). Nothing. A bed will not take you yet: "not tired enough".
- **Drowsy** (48 to 90 minutes). You can sleep, and you are told once: "You could sleep now". From about an hour awake Reality Stability starts to drain, a little.
- **Exhausted** (90 to 120 minutes). You walk a tenth slower, Reality Stability drains faster the longer you go, and the things that live here come more often (up to two and a half times as often, as the Hunt grows).
- **Dead on your feet** (from two hours). You walk a fifth slower, your Reality Stability drains hard (a -0.5 offset), the bar flashes, the screen dims and blinks, and the things that live here come up to three and a half times as often. The Wretches come for you as they do for the starving. Nothing kills you outright; the Backrooms do.

**Sleeping.** Right-click a bed once you are drowsy. While you sleep the Rest bar fills, and the clock runs fast as in any Vintage Story world: a night's sleep in a good bed takes you from dead on your feet to rested. On a server the clock hurries only when everyone is asleep.

**Beds.** Each bed has a quality that sets how fast it refills you. Hotel beds (Level 5's rooms, the houses of Levels 9, 11 and 94, Kitty's bedroom and Level 188's rooms) are the best, at full quality. Hospital beds are 0.9. Cots (the Safe Zone, the Hub) and sleeping bags are 0.75. Makeshift beds and bedrolls of the camps are 0.6, and so is the carpet bedroll, which you can make: a 2 by 3 grid of **6 carpet squares + 2 flax twine + 4 wallpaper strips** (a stack of 3 squares in each top slot, a twine in each middle slot, 2 strips in each bottom slot). It goes down anywhere, and breaks back into itself.

**What wakes you.** You wake rested, or sooner if you take damage ("Pain wakes you"), a creature that hunts or stalks you comes within six blocks ("Something is in the room"), or your water or food falls below a tenth ("Thirst wakes you" or "Hunger wakes you"; you cannot sleep again until you have eaten or drunk). Crouching gets you up.

**Night visits.** Sleeping in an ordinary level can draw a visit: a hunting creature placed out of sight 12 to 18 blocks away, coming for the sleeper. Per slept game hour the odds are 6% times the level's danger: about one night in sixteen in Level 1, one in four or five in Level 5, more than one in three in the deepest levels. Level 0, the safe places and anywhere beside a wanderer never get a visit. A closed door within four blocks of the bed halves the odds.

**Blue and Green Almond Water.** Blue hydrates and makes you drowsy at once, and steadies you (+0.25). Green hydrates, holds the tiredness off for about twenty minutes, and then the sleep it held back lands at once (eight hours of wakefulness, sixteen real minutes; drink two and it lands twice).

Sitting by a fire or beside a wanderer keeps the things back (see [Home and expeditions](#home-and-expeditions)), but only sleep refills the Rest bar.

### Reality Stability

The gear on the HUD shows how firmly this place has hold of you. It is Vintage Story's temporal stability, with the Backrooms' own geography.

- **Each area has its own stability.** Where it is low the gear turns backwards and your stability drains. When yours is low the world distorts, and at zero you take damage. Below about a third the air of whatever level you are in thickens, goes a dull brown-grey and dims, more the lower you fall, and clears as you recover.
  - Kind places: the Manila Room, the Level 1 car park, all of Level 4, the Beverly Room, Level !'s Safe Zone, The End's central hall, the Hub, Kitty's House for its first 18 hours, Level 3999 wherever its neon is lit (the lobbies most), and Level 188's guest rooms.
  - Bad places: Level 0's blackout zones and above all its Red Rooms, Level 2, Level 3 (worst in its flooded tunnels), the hotel corridors and above all the boiler halls, Level ! outside the Safe Zone, all of Level Fun (and its Party Fever lowers your cap), The End away from its middle and after two hours there, Kitty's House after 18 hours, Level 3999's failing neon and its Neon Blackout (3999.1), Level 188's corridors, courtyard and roof (most of all near a beckoning window).
- **Almond Water** restores some stability when you drink it (Blue and Green too; see Water above).
- **Going without** sleep or water drains it too: see Water and Rest above. Exhaustion and an empty water bar drain you wherever you stand.
- **Reality Shifts:** about once every 30 in-game hours the lights fail for a few hours. Everything beyond a few steps is lost in black, except where the light is the sky's (Levels 10, 94, 52, 73 and 47, and Level 11's streets, not its subway); stability drains everywhere. A minute at zero in one is a blackout (see Classes and placards).

### Classes and placards

Each level has a class, from 1 to 5, that says how hard it is. The M.E.G. put a placard on the near-side wall of every gate into a higher class, beside the opening: the level it leads to, its class, and a warning line. Class 3 reads THINGS HERE OUTRUN YOU, Class 4 ARMOUR OR DON'T, and Class 5 NO UNARMOURED TRAVEL. The first time you cross into a higher class, the game tells you so in chat.

- **The classes.** Class 0: Level 31, the Poolrooms and The End. Class 1: Levels 0, 1, 4, 6, 10, 15 and 52, and Levels !, 974, 3999 and the Hub. Class 2: Levels 5, 11 and 120, and the Basement. Class 3: Levels 2, 47, 94 and 188. Class 4: Levels 3, 7, 8, 14 and 23. Class 5: Levels 9, Fun and 73.
- **What the classes ask.** From Level 3 on, what lives there outruns a sprint and kills an unarmoured person in two blows (one or two by Level 8; a Hound in one at Level 9). Sewn leather halves a Level 3 blow. Copper or bronze lamellar stands three blows at Level 8, and iron plate many at Level 9. The Lobby's carpet armour (a leather jerkin's worth, silent) wears out fast at depth. Metal armour makes you louder. See [What Lives Here](#things-that-live-here).
- **Food and water.** From Class 3 down, caches, crates, supply boxes and the dispensers hold less food and Almond Water: seven tenths of their usual share in Class 3, half in Class 4 and about a third (0.35) in Class 5, on top of the world setting. The Basement's share is a quarter, whatever its class. Level 94, the Snackrooms, the Hub and Kitty's House keep theirs.
- **Shortcuts.** Ways down to a higher level are about a quarter as common in new worlds, from stairwells, elevators, steel doors and the like. Ways back up are unchanged.
- **The blackout.** At zero stability you black out after about a minute, from any cause: a dark pocket, a Reality Shift, or hunger and thirst. You wake a level back, with what you carried, and your stability at half.

### Things that live here

The Backrooms are not empty, but what lives in them is there to be heard and glimpsed far more than fought. The handbook page *What Lives Here* covers them too.

- **Danger rises towards the edge of each level.** In the heart of a level you hear things down the hall and see things far off that leave when you come near. Further out, things follow at a distance. Near the edge into the next level, and near its elevators, stairs, pits and noclip walls, they hunt.
- **They come bolder** when you stand in the dark, when your Reality Stability is low, when you run, and during a Reality Shift. After a close call you are left alone for a while: a minute and a half in Level 0, less the deeper you go.
- **Exposure:** the longer you are out without resting, the bolder they come (up to +0.3 menace after ten in-game hours). Resting is a minute by a lit firepit or burning Firesalt, beside a wanderer, in a safe place, asleep in a bed, or at home (within 48 blocks of where you wake).
- **Noise:** breaking something open, forcing a door and running all carry. Noise adds to the menace and dies away within twenty seconds. What comes for a noise starts further off (28 to 40 blocks rather than 14 to 24), cries out as it comes, and goes to where it heard you, following you while you stay loud: go quiet and slip away, and it reaches an empty place and searches.
- **Cleared ground:** nothing that follows or hunts is put down within 8 blocks of where you have walked in the last three minutes, or where you have just looked; only when there is nowhere else does it come onto ground older than a minute. In a party, everyone's ground counts.
- **Armour.** Unarmoured, a catch takes you in two or three hits at Level 3, and in one or two by Level 8. Leather (Hound and Skin-Stealer hides) halves the Level 3 blow; copper or bronze lamellar lets you stand three blows at Level 8, and iron plate many from Level 9 on. Carpet armour (squares cut from Level 0's floor) stops as much as a leather jerkin and makes no sound; gambeson (sewn linen) comes after it, and the wanderers do not sell it. Armour is a trade-off: chain, lamellar, brigandine and scale make you louder as you move (heard from 40 per cent farther; plate from twice as far; sneaking halves the clank), cloth, carpet and leather do not. Most hunters outrun a sprint from Level 3 on, so from there armour and fire are the answer. Wretches, Clumps and Dullers are the exceptions: they ambush or reach for you rather than chase.
- **Dens:** about one cell in 25 in the heart of Levels 1–3, 5, 8 and 9, and one in 12 further out (one in four of Level 0's blackout cells), is a den: a Hound pack over a pile of bones, a Deathmoth hive, a rat warren, a Skin-Stealer's lair, or a Smiler's dark; in Level 8, a cell the dens leave empty may instead be a Giant Spider's nest (one in 14 in the heart, one in 7 further out, deep in the caves at least 22 blocks from the road), strung with cobwebs instead of chalked, with no cache. Within 18 blocks of its heart a den is as dangerous as a level's edge, and what lives there is what comes. Chalk crosses on the walls round it warn you off; two or three sealed boxes sit at its heart. In Level 2's tunnels, where a whole stretch may be dead, a warren has candle stubs burning under its crosses and by its cache; a Smiler's dark stays dark.
- **At the edge**, hunters are put down between you and the gate you are heading for, and anything stalking you gives chase once you run.
- **Level 0**'s heart stays empty but in a Reality Shift, when Smilers watch it from the dark. Further out, things watch and follow (the Bacteria, Smilers in the dark, Hounds at the edge), but nothing hunts there except in the Red Rooms.
- **Safe places:** the Manila Room, Level 3's Sanctums, the Beverly Room, the Snackrooms, the 9th Road and its camps, Level 37 (but for the dark of its Reservoir), Level 94 by day or indoors (outside its castle), the Hub, Kitty's House, The End (but for Smiler glimpses in its collapses), Level 3999 outside its Blackout, a Level 188 guest room with its door shut (unless its window is one of the Windows that day). Level 4's heart and Level 10's fields are calm. In Level 11's streets nothing attacks unless provoked; the subway below is not so kind.
- **Every entity has a counter you earn as you go:**

| Entity | Where | What it does | What keeps it back |
| --- | --- | --- | --- |
| Smiler | Dark places: Level 0's Red Rooms and Reality Shifts only, Levels 1–3, 6 (seen, never close), 8, 9, 94 by night, Level 37's Reservoir, The End's collapses, 188, 3999.1 | Eyes and a grin in the dark; cannot be killed | Light of 8 or more (a torch, not a candle); holding its gaze without running |
| Hound | Level 1's dark sections, Levels 2 and 8 (edges), 3, 4 (rare), 5, 9, 94 by night, 3999.1; passive in the city | Packs of 2–3, heard before seen; some starved, a rare old one tougher. In Levels 8 and 9 one pack at a time: none is sent while a pack is after you (bar a rare second one in Level 8's far dark and Level 9's edge and dens), and a quiet of three to five minutes follows a pack that has gone or been killed (shorter on the busier settings and for a party) | Fire (lit firepits, Firesalt); a steady stare holds one back for a few seconds before it breaks and comes on; weapons and armour |
| Faceling | Levels 1, 3 (the hostile Evolved), 4, 5, 9, 11, the Snackrooms; children in 5, 9, 11 and the Snackrooms | Seldom met. Wanders, sits, its blank face turning to follow you; right-click one and it waves, then turns and points toward the nearest way out it knows of, and you are told which way; one that knows none shrugs | Harmless unless hurt, and then every Faceling near turns on you. Hurrying away means Hounds are near |
| Deathmoth | Females in Levels 1, 2, 5, 9 (edges, hives); males in 5 and 94 | Circles open flame; settles on floors and tables; males drink at puddles and bodies; females bite near the edge | Candle draws few, a closed lantern none; smoke scatters them. Don't go at a settled female: she rears, and calls every female near |
| Skin-Stealer | Levels 1, 3, 5, 9, 94 by night, 188; lairs | Slow and strong; coughs and calls out from out of sight. The one thing that opens doors: hunting someone shut in, out towards the edge of a level, it knocks on their door, waits, and opens it. Fed (it has killed) it ambles and mutters, but turns on anyone within five blocks | Distance, fire, a door barred from the inside |
| Duller | Levels 1, 3, 4, 8, the subway | Scrapes inside the walls; reaches through them at people passing close by, sometimes taking something from your hotbar (it is dropped wherever the Duller goes) | Almond Water (5 minutes after a drink, or standing near a fountain or seep), facing it, keeping off the walls |
| Death Rat | Levels 1, 2, 5, 8, 9, the city's alleys (harmless by day in Level 94) | Packs that nip at your legs; horn tips glow faintly red in the dark; hairless in Level 2. Rarely, the Screaming: the lights fail and a pack goes past at a run | A carried torch, fire. Edible |
| Clump | Levels 1, 2, 3 | Buried with one arm out of the floor; wakes when you come close, or crawls after noise; grabs, feeds, buries itself again | Watching the floor; walking round; staying quiet |
| The Thing | Level 7, below the twilight zone | Circles divers far out; strikes once at one who stays deep too long with low stability, or anyone in the abyss | Surfacing, or the air under a sunken room's roof; a lit lantern or oil lamp held under water within 12 blocks of its rush breaks it off for 20 seconds (a torch goes out) |
| The Mangled | Level 9, rarely (far likelier in a Reality Shift) | An event: the air goes cold and a grey fog rolls in, voices call out of it, then a pillar of faces three times your height walks the streets; its tendrils lift you into the dark and drop you. Cannot be killed; striking it makes it stay longer | Indoors (it is too big for doors), waiting the three minutes out |
| The Beast of Level 5 | Level 5, rarely, above all in the boiler halls; anywhere for whoever owes him | An event: the hotel's music stops, a far-off drum, whispers, scraping closer through the pipes, a gentleman glimpsed at the edge of your sight; then an octopus-headed gentleman in a black fur suit steps out of a column of flame and offers a deal. Shake his hand (right-click) and you are healed, fed and steady, and he comes to collect in three days, wherever you are. Refused (struck, walked away from, or the offer let lapse), he unveils: moth wings, blades for claws, a little short of a sprint, blows that nearly kill in two. Brought down, he leaves Level 5's Level Key | Leaving the hotel or reaching the Beverly Room while the music is out; holding his gaze for five seconds without running (he is startled and gone, and a debt is forgiven); in a hunt, twenty seconds without being hit, or a safe place |
| Strider of the Neighborhood Watch | Level 9's streets and yards, out from the middle of the level (never within 200 blocks of the wall into Level 10) | A bloodshot eyeball on six legs three blocks tall, finding people by sight alone: a dozen blocks in the dark, forty for anyone carrying a light or standing in one. Its faintly glowing eye turns toward whoever it is making out; once sure it stares and runs them down, faster than a sprint, and hits hard. Too tall for doors: it watches through the windows, tapping, which wears on your stability | Darkness (put the light away), crouching, breaking its line of sight (it searches where it last saw you, and may wait nearby), not meeting its eye, indoors away from the windows. Hounds, Smilers, Skin-Stealers and Deathmoths within 24 blocks of one flee. It can be killed (30 health, more by Level 9's danger; arrows and thrown spears do twice the damage), for a good bounty |
| The Watcher | Level 9, above the streets and houses, rarely | The Strider's floating form: a silent eye that levitates a few blocks up. Seen in the open within twelve blocks you get two seconds' warning, then the beam turns you to dust. Nothing hurts or moves it | Break its line of sight in those two seconds, or be indoors (the beam needs open air; it only looks in at windows) |
| Bacteria | Level 0's outer reaches | A tall figure of black wires risen out of black mould, seen far off down a hallway and sometimes following. Run within about twenty blocks of one near the way out and it howls and gives chase, a little short of a sprint; it strikes once, or gives up when you walk, turn back towards the heart, or after 25 seconds, and sinks back into the mould. Corner it, or keep chasing it, and it turns on you | Walking, not running. It can be killed (20 health), for a good bounty |
| Wretch | The outer parts of Levels 1, 2, 3, 5 and 9; packs of up to three in Level 8's dark; the city's subway | Wanderers worn down to nothing; gurgle as they follow, snarl before they charge; quick bite, frail | Keeping fed (they come three times as readily at the last quarter of your hunger bar); one at a time; the 9th Road's lamps |
| Giant Spider | Level 8's dark off the 9th Road, and its spider nests | As long as you are, low in the dark, eyes shining, clicking now and then. Waits where it is; wakes when you come within about 5 blocks (3 creeping), run or make noise within 20, or hit it; rears and hisses, then chases faster than a sprint; venomous bite that burns for a few seconds after. A noise of 0.5 or more (a bang, a block broken, a fight, a forced door) within 24 blocks of a nest's heart wakes the whole nest, and the dark puts down one or two more if fewer than three are about. Elsewhere off the road, the same noise wakes any spider within 40 blocks and, now and then (at most once in four minutes), calls one out of the dark to hunt whoever made it, light or no light. Climbs walls; not slowed by cobwebs. Mends while it waits; flees badly hurt; bounty and a little raw meat | Going round its dark, creeping; the rear is your head start: run at once, away from its ground (about 24 blocks) and out of cobwebs; water (it can't swim); fire; the road |
| Animations | Level 94, by night | Clay, wooden and paper figures moving a frame at a time, hunting anything that does not look animated | Indoors (not a porch); standing still for a few seconds; a shard of the King's crown; fire for the wooden and paper ones |
| Robo-Men | The castle in Level 94 | Tin wind-up toys; touch, use or break anything in the castle and they come for a minute and a half, slow but hard-hitting | Leaving the castle's things alone |
| The horde | Level ! | Hounds, Skin-Stealers, Smilers, rats and moths running at nearly your sprint: a front that falls back while you sprint and catches whoever stops; caught is death. Puppets of the chase, worth nothing killed | Not stopping; the Safe Zone |
| Partygoer | Level Fun | Slow, nearsighted packs at the parties; a latch that turns to Party Fever unless treated within 30 s (three bites' worth and you join the party, guarded by a new one with a red balloon); claws once its chest opens below half health | Running, doors, fire; a poultice or bandage after a latch; a party hat and a red balloon as a disguise beyond 3 blocks |
| Carnivorous Balloon | Level Fun's dark corridors | A balloon tied to nothing: stings and holds you on touch; gasses when popped | Not touching it; poking it from out of reach |
| Kitty | Level 974 | Three metres tall and faceless; appears where you are not looking, watches, never harms. Takes the cute thing you brought and sends you to sleep | Good manners: breaking its things or striking it puts the lights out for a day |
| The Keymaster | The Hub's Tower | Invulnerable; gives one Level Key of a level you have been to and escorts you to its door; throws out anyone who breaks something of the Tower's (what you put down yourself, a torch to see by, is yours) | Nothing needed |
| Arcade Attendant | Level 3999's prize counters, food stalls and lobby desks | Faceless and polite, put down while anyone is near and never saved; invulnerable; right-click and it points the way to a lobby (from a lobby's reception desk, to the nearest food court) and marks it | Nothing needed |
| Smilers, Hounds, Partygoers | Level 3999.1, the Neon Blackout | The only danger in Level 3999: its dark fringe has the Threshold band | Light, fire; staying in the lit mall |
| The Windows | Level 188, about one room in sixteen, moving each in-game day | A figure beckons in a lit window; whispers within 6 blocks; within 2 for a second an arm comes out of the glass, holds, hurts and drags; six seconds at the glass is death | Two blows on the arm, or 3.5 blocks away; reading the windows and staying out of those rooms |
| Peripherals | Level 188's corridors and courtyard | A shape at the edge of the screen, gone when you turn to it; −0.02 stability each | Nothing; they only unsettle |
| Skin-Stealer, Smiler | Level 188 (upper corridors; the dark) | Light encounters, now and then | As elsewhere; a shut guest-room door |

- **Flickerings:** out towards the edge of Level 1 the lights of a section sometimes fail for a minute or two, and a pack of Hounds hunts you until they return (kill them all and the lights come back at once).
- **A full place sends nothing more.** Each band allows only so many menacing things about you at once (one in the heart of a level, two further out, three at the edge, more deeper down and on the high settings); while that many are about, nothing new is sent. (Before 0.700 one more always came, a whole pack clipped to one.)
- **Wanderers** who trade keep to camps in Level 1, outposts in Level 4, the 9th Road, the city, The End's Home rooms, the Hub's outposts and Level 3999's lobbies, about one every kilometre or two of travel: the vanilla trader (right-click to talk, then ask to trade), who never fights back. Each keeps to a site and deals in what it has and lacks, for rusty gears: Level 1's crate-pickers buy salvage and hides and sell Almond Water, Firesalt, candles, bandages and seeds; the M.E.G.'s outposts in Level 4 sell water, bottles, medicine, Firesalt and seeds and buy specimens and salvage; the 9th Road's camps sell food, rope, light, bronze, saltpeter and crushed bauxite; the B.N.T.G.'s city vendors sell candy, the coloured Almond Waters, Firesalt, bronze, saltpeter and crushed ilmenite and chromite and buy rare things; the Hub's camps sell field supplies (the M.E.G.'s also Level Keys); Level 3999's campers sell the mall's food and buy tickets; The End's Junkies trade only with someone carrying Memory Juice. Almond Water is a few bottles a week at most. They talk, too, in their own voices: what lives there and how to deal with it, water, safe sleep, the ways out, what is said of the next level, and whether there is a way home. Nothing hostile closes in on someone beside one.
- **Firesalt** is found in the coal heaped by Level 3's generators and Level 5's boilers, and from Level 8 can be made (salt + powdered sulfur = 2). Set down, it burns for half a day and nothing hostile comes within about 8 blocks; burnt out, it leaves a pinch of Fire Salt Ash, which works as flux at the anvil, like powdered borax.
- **Apart from the wanderers who trade, entities are never kept with the world.** They are put down out of sight for one player and despawn once they leave.
- **World settings** under Survival challenges when creating a world: *Backrooms entities* (Off: sounds only, Very low, Low, Normal, High, Very high), *Backrooms scarcity* (Plentiful: twice the food, Normal, Sparse: 0.6 times the food, Scarce: about a third). It scales everything you can eat or drink in every box, crate, cupboard and fridge, how much vending machines, water coolers, fountains and Kitty's fridge hold and how soon they refill, and Level 10's livestock. In new worlds on Sparse or Scarce, Level 9's gardens and Level 10's crops and berry bushes are thinner too (set by the scarcity the world was created with; changing it later doesn't change them). Seeds, notes and tools are not affected. And *Backrooms map*:
  - **Seen areas** (the default): the map as described above.
  - **Seen areas, no waypoints:** the map still fills in as you explore, but nothing is marked for you, not even where you woke up or where you died (vanilla's death waypoint is off too, and so is the mark of your body; you are told which way it lies when you wake). Add your own waypoints. Notes still give a direction and a number of paces, and your journal keeps them; registers, directories and the like tell you the direction and paces in chat instead of marking the map.
  - **None:** no world map and no minimap; the map keys do nothing and waypoints can't be made. Notes, registers and directories tell you the way as above. Chalk is how you find your way back, and crumbled ceiling tiles and lost backpacks give half as much again of it. A player granted vanilla's map privilege still sees the map, but the Backrooms treat the world as mapless for them too: nothing is marked, and the tutorial is the no-map one.
  - In both, the First Steps tutorial's note and map steps are worded for the setting, and The End's computers tell you the way out instead of marking it.
- **Thirst and Fatigue**, under Survival challenges (the water bar and the Rest bar; a night's sleep outside a safe place can draw a creature to your bed, halved by a shut door nearby): both on by default, in new worlds and in worlds made before this update (those get both on, with a one-time chat note). Turn one off when you make a world, or later with `/worldconfig backroomsThirst false` or `/worldconfig backroomsFatigue false` (they take effect at once).
- **Level size**, under World generation when creating a world: *Backrooms level size* (50%, 75%, 100%, the default, 150% or 200%) sets how wide the rings of levels are, so how far you go through each level before the next begins. Only the distance changes: the rooms, halls and buildings of every level are as big as ever, Level 10 still goes on forever, and the city and the other far places lie where they always do. At 50% and 75% no level is ever thinner anywhere than the thinnest stretch of a 100% world; at 150% and 200% in a map smaller than the default million blocks across, the rings are held back a kilometre and a half from the city where they would otherwise run into it, so in those directions they are not as much wider (but never narrower than at 100%). It is fixed when the world is created: changing it later changes nothing, and existing worlds stay at 100%.

### Props that still work

Some of what the building left on its walls still works, and everything that works makes a noise. What hunts by ear goes to see anything loud, and what hunts you takes the noise for you: a lure.

- **Fire alarms** (the red pull stations of Levels 1 and 4, Level 3's alarm bells, the hotel's fire-hose cabinets): right-click to pull. The bell rings for 25 seconds, loud enough to carry 40 blocks to a Hound, and the sprinkler heads within 12 blocks (Level 1's red sprinkler pipes, Level 4's ceiling heads) spray for as long: fires, firepits, torches (a lit one in your hand too) and candles under them go out, female Deathmoths scatter from the water and the males come down to drink it. A station is reset ten minutes after it is pulled; one with no heads near still rings.
- **Steam valves** (Level 2's valve wheels and gate valves, the valve manifolds and valved tanks of Levels 2, 3 and 5, Level 5's boiler-hall valves): right-click to turn. After a second's warning hiss the nearest steam pipe within 6 blocks (a leak first) blasts scalding steam for 5 seconds: down to the floor and a block either side from a pipe overhead, or straight across the passage from a wall pipe. Anything in it, you too, takes 1 heat damage every half second (10 over the whole blast), and creatures plan their way round it. The valve needs a minute to build its pressure again.
- **Breakers** (Level 1's breaker panels and power boxes, Level 3's knife switches and electrical panels): right-click to throw the main switch. The fuse blows with a bang, and every working light within 14 blocks (2 below, 6 above) goes dark, for real: Smilers come into the dark, a player standing in it draws more attention but is seen from much less far (a Hound sees 40 blocks in the light, 8 in the dark). The EXIT signs keep their own power. A **fuse** (now and then in toolboxes 12%, tool shelves 10%, machine cabinets 8%, workbenches and maintenance shelving 5%, cable spools 4%) fitted to the same box (right-click with it in hand) brings the lights back; left alone, the power comes back by itself after an in-game day. Tripped breakers are kept with the world.
- **Car alarms** (Level 1's wrecks and the city's parked cars): right-click a car and its alarm blares for 30 seconds; it will not go again for three minutes. A burnt-out wreck has nothing left, and one wreck in three has a flat battery.
- **Wind-up alarm clocks** (now and then in nightstands 12%, dressers 10%, writing desks 6% and office desks 3%): set one down and right-click to wind it; it rings for 15 seconds, 20 seconds later (right-click again while it ticks to add 20, up to two minutes; right-click while it rings to stop it). The spring holds six windings. Break it to pick it up: it keeps what it has left.
- **Radios** (Level 94's radio cabinets, Level 14's T.14.R.G. field desk radio) play static and a far-off tune for 40 seconds, and Level 5's **turntables** play their record through twice (33 seconds); right-click again to switch off.

### The topology lies

The rings are only how the world is built; the network of ways between the levels is the real map. It follows two rules, so you can learn it, mark it on your map and build routes out of what you have found.

**Every threshold always leads to the same place.** Where it leads is fixed the first time anyone goes through it, and saved with the world. A threshold is one thing however big it is: both halves of a gate, every step of a stairwell and every part of a lake's bottom lead to the same spot.

**If you walked through it, you can walk back. If you fell, dived or were taken, you cannot.**

- **Two-way thresholds with a partner:** an elevator arrives beside another elevator, a stairwell on another stairwell, a door beside a locked door. That partner becomes the way back, whatever it would have led to otherwise. Go through it and you come out where you left. (The stairwells of Levels 1 and 4 pair like the floors of a real building: go up a flight and you come out on the landing at the top of another stairwell's flight down, as if you had just come up it; go down and you come out at the foot of another stairwell's flight up, as if you had just come down it; either way you face away from the stairs, and turning round takes you back. Level 1's stairwells are each on a floor, painted on the landing's wall, from P5 at the top down to P1 and on to B1, B2 and B3: up comes out a floor higher, down a floor lower. Climb Level 1's stairs to nowhere and you come out on the landing at the top of a stairwell's flight down, or now and then standing near the top of a Level 4 stairwell's flight, facing down it; that one takes you nowhere until you have stepped off it, so walk down and come back up to go back.)
- **Doors and elevators without a partner** leave one of their kind instead (the first time anyone goes through): you step out of a door or an elevator in a wall nearby, in the level's own style (a wooden door or a lift in Level 0, a steel door or a freight lift in Levels 1 and 3, a steel door in Level 2, an office door or a lift in Level 4, a guest-room door or a lift in Level 5, a POOL door in Level 37), and using it takes you back. On Level 4's open floors, where no wall is near, a short stretch of wall of its own stands there with the door or lift in it. Elsewhere, where there is no plain stretch of wall near enough, or the level has no doors of its own, it leaves a thin spot, as below.
- **Other two-way thresholds without a partner** leave a **thin spot** where they put you down: a pale, wavering seam in the air that hums like a translocator. Right-click it to step back through. It stays there for good.
- **One-way thresholds** drop you somewhere fixed, with no way back from there.
- **The screen goes dark** the moment you go through any threshold and clears when you are put down. Where you are going may have to be made first, which can take a few seconds, so the dark is the Backrooms working, not the game hanging.

This is how Vintage Story's own translocators behave: a repaired one picks its exit once, a partner appears at the far end, and the pair is fixed from then on.

| From | Threshold | To | Way back |
|---|---|---|---|
| Levels 3, 4, 5 | An elevator (everyone standing in the car rides along) | Another elevator in Level 3, 4 or 5; from the hotel, now and then Level 1 | The elevator you arrive beside (in Level 1, a freight elevator in the wall) |
| Level 1 | Climbing a stairwell's flight up (a stair core's or a maintenance hall's) through the ceiling, two steps on into the dark of its shaft | A stairwell of the next floor up (from P5, another P5): on the landing at the top of its flight down, facing away from it. From P4 and P5, one flight in seven comes out instead on the landing at the top of a flight down in Level 4 | That flight down, back to the foot of the first |
| Level 1 | Going down a stairwell's flight down through the floor, to its last step, four blocks down in the dark under the wall | A stairwell of the next floor down: at the foot of its flight up, facing away from it | That flight up, back to the top of the first |
| Level 1 | Going down a flight down on the bottom floor, B3 | One flight in four (always the same ones) leads into a pipe tunnel of Level 2, standing on its floor, where the stairs give out; the rest lead to another B3 stairwell, at the foot of its flight up (the stairs keep going down) | Level 2: a thin spot. Another B3: its flight up |
| Level 1 | Climbing the stairs to nowhere into the wall (in new worlds, nearly always a dark doorway in the wall at the top of the third step: climb on through it, up two more steps in the dark, to a dead-end landing, and that is where you are taken) | Another stairwell in Level 1 (on any floor, on the landing at the top of its flight down), or now and then in Level 4: near the top of its flight, facing down it, as if you had come up it and over | The stairwell you arrive at (back near the top of the first) |
| Level 4 | Climbing a stairwell's flight up through the ceiling into the dark | Another stairwell of the office, on the landing at the top of its flight down: the stairs only ever come back to the same floor | That flight down |
| Level 4 | Going down a stairwell's flight down through the floor, to its last step under the wall | Another stairwell of the office, at the foot of its flight up; one flight in five (always the same ones) comes out in Level 0 instead | That flight up (in Level 0, a thin spot) |
| Level 5 | A hotel door: most are locked for good, a few open | Another part of the hotel, Level 3 or Level 0 | The hotel door you arrive beside, which now opens (elsewhere, a door in the wall) |
| Level 5 | Climbing the staff stairs behind an open door under a STAFF sign | Level 6 | Thin spot |
| Level 6 | Walking down a stairwell toward the sound of waves and on across its landing | Level 7, at the foot of the stairs into an entry room, facing into the room | Those stairs, back to the landing (if they already lead to another stairwell, a thin spot) |
| Level 7 | Climbing an entry room's stairs into the dark of the shaft over it | Level 6, on the landing of a stairwell down, facing up it | That stairwell (or a thin spot) |
| Level 5 | Climbing a front hall's grand staircase up through the ceiling, onto its third step | Level 4, on the landing at the top of a stairwell's flight down, facing away from it | That flight down, back near the top of the grand staircase |
| Level 2 | A steel door in a tunnel wall: most are locked, some open | Level 3, Level 4 or Level 1 | A door in the wall (or a thin spot) |
| Level 8 | A vent beside the 9th Road | Level 2 | Thin spot |
| Level 9 | The gate at the end of a field behind the houses | Level 10 | Thin spot |
| Level 10 | Walking into a stretch of barn wall that isn't quite there (in some barns, on the east wall between the stalls: by night a faint orange light between its boards, and the city's traffic heard through it) | Level 11, the Endless City | Thin spot |
| Level 11 | An office tower's elevators / a hotel's elevators | Level 4 / Level 5 | The elevator you arrive beside |
| Level 11 | A rowhouse's front door that is a Suburbs house's red door with a lamp lit behind its glass (in worlds made from 0.700, one rowhouse in four; the others' green doors are locked) | Level 9 | The locked front door you arrive beside, which now opens (and which no pry bar breaks) |
| Level 11 | A diner's kitchen door | Level 6.1 | The kitchen door you arrive beside in the food court |
| Level 11 | An apartment block's basement door / a substation's steel door / a subway maintenance door | Level 0 / Level 3 / Level 2 | A door in the wall (or a thin spot) |
| Level 11 | A parking garage's ramp down / a dark doorway off an alley / standing in a patch of wheat in a park | Level 1 / Level 6 / Level 10 | Thin spot |
| Level 5, Level 11 | A cyan door marked POOL (now and then one of the hotel's locked doors; the city's public baths) | Level 37, out of one of its own POOL doors | The POOL door you arrive beside |
| Level 37 | A POOL door | A corridor of Level 5, beside a locked guest door | That hotel door, which now opens |
| Level 37 | Walking on along a dry corridor whose tile gives way to office carpet | Level 4 | Thin spot |
| Level 37 | Walking into the black round mouth at the end of a tunnel of tiled arches | Level 7, on a ledge over the sea | Thin spot |
| Level 11 | Walking into the screen of a cinema (midtown) | Level 94: you fall out of the sky over the hills and land softly | Thin spot |
| Level 9 | The front door of a doll's house (one in a hundred and fifty, too cream and too clean) | A house's front door on the hills of Level 94 | That door |
| Level 94 | The front door of one house in forty | Level 9, out of a locked front door | That door, which now opens |
| Level 94 | A rusted gate with no sign on a hilltop, at twilight (dusk and dawn) only | Level 10 | Thin spot |
| Level 0 | Falling into a pit | Level 2 | None |
| Level 4 | Pressing the buttons of one of the few hungry vending machines (it takes you every time) | Level 6.1, the Snackrooms | None |
| Level 6 | A wire strung low across a corridor | Level 6.1 | None |
| Level 6.1 | Rusty doors / glass doors / kitchen doors / vents (they shut behind you) | Level 6 / Level 4 or 5 / another food court / Level 3 | None |
| Level 7 | Diving into the circle of standing stones (their tops glow faintly) / swimming into a cave mouth in the deep (ringed with faintly glowing rock) | Level 9 / the 9th Road in Level 8 | None |
| Level 10 | Diving to the bottom of a lake | Level 7 | None |
| Level 11 | Falling into an open manhole / a street that has caved in | Level 2 / Level 8 | None |
| Level 11 | Diving into the deep middle of a park fountain | Level 7 | None |
| Level 7 | Diving to a patch of white tile on the seabed in the twilight zone, faintly lit | Level 37 | None |
| Level 9 | Diving to the bottom of the one backyard pool in about seventeen that is still full, lit teal | Level 37 | None |
| Level 37 | Sinking to the bottom of a pit nobody has found the bottom of | A backyard pool in Level 9 | None |
| Level 94 | Opening the door of a house full of water | Level 7 | None |
| Level 94 | Winning the King's trial | Level 1, Level 4, or back to a town in Level 94 (fixed by the King's table) | None |
| Level 1 | A stair core's flight up with confetti trickled down to its foot, a balloon tied beside it (one stair core in twenty) | Level Fun's service stairs | Those stairs (which come out on the landing at the top of a Level 1 stairwell's flight down, on any floor) |
| Level 5 | Wooden double doors with big letters F-U-N (one locked room in 150) | Level Fun's FUN doors | Those doors |
| Level 11 | Gym doors painted with a tiger, a parrot and a giraffe, at the back of a parking garage | A Level Fun waiting room | Its exit door |
| Level 1 | A locked hall door under a glowing EXIT sign (one in 25) | The End, beside an EXIT door | That EXIT door |
| Level 11 | A closed-down bookstore's door | The End, beside an EXIT door | That EXIT door |
| The End | An EXIT door: two in three never open | Level 1 (40%), the Hub (25%, beside a service door), Level 11 (15%), Level 4 (10%), Level 5 (10%) | That door's partner, or a thin spot |
| The End | The real door in a fake reality | Level 0, 4, 5 or 9, by the place imitated | The locked door you arrive beside (5, 9), or a thin spot |
| The End | A vent up a ladder in a stockroom | Level 94, out of the sky | Thin spot |
| The End | Walking into a wall during a distortion | The scene it showed: Level 0, 4, 9, 37 or 94 (the snowfield leads nowhere) | Thin spot |
| Level 1, Level 2 | A grey door with the Hub's crop circle over it, partway along a maintenance hall (chalk arrows on the wall point to it) / one steel tunnel door in 40 (of those that would stay locked) | The Hub, beside a grey service door | That service door |
| Level 37 | Walking on along a dry corridor whose tile turns to concrete and asphalt (one corridor in five) | The Hub, at a tunnel end tiled white | That tiled end |
| The Hub | Walking into a stretch of wall whose seams don't meet (Far Tunnels) / on where the concrete turns to white tile | Level 4 / Level 37, at an asphalt corridor end | Thin spot / that corridor end |
| Level 1 | A red EXIT door where no door should be, in a solid car-park wall | Level !, a start room (it slams) | None |
| Level 2 | A smooth new wall closing a blind tunnel, red light at its foot: walk into it | Level ! | None |
| Level 37 | A dry corridor lit red, ending in a red EXIT door (one corridor in seven) | Level ! | None |
| Level ! | The real exit, at a dead end with no turn either side | Level 1, Level 4 or The End, fixed per hall (a locked red fire door marked NO RE-ENTRY is left there) | None |
| Level ! | Falling into a hole in the dark last stretch | Level 8 | None |
| Level 0 | Touching a TIME 4 FUN =) poster in a rare party-dressed room (a lit torch burns it for good) | Level Fun, an elevator lobby | None |
| Level Fun | Touching a reversed, blurred poster / going overboard from an open deck / diving to the bottom of a deep ball pit | Level 4 / Level 7's sea / the castle's ball pit in Level 94 | None |
| Level 4 | Walking through a lone wooden doorframe | The End | None (it is gone) |
| The End | Turning on a computer that says =) (one in four) | Level Fun | None |
| The Hub | The open carved doors in Tunnels 7, 10 and 5 ("178") | Level 1 / Level 11 / Level 6.1 | None |
| The Hub | Any other carved door, using its Level Key (used up) / the pink ribbon door, carrying something cute | That level / your house in Level 974 | None |
| The Hub | Falling into a rectangular hole in the road (Far Tunnels) | Level 94, out of the sky | None |
| Any level | A grey door that wasn't there (about once in ten in-game days, far from home; gone after five minutes) | The Hub | None |
| Any threshold | Crossing it carrying something cute: 1 in 20, 1 in 6 if held, at most once in two in-game days | Your own house in Level 974 (Kitty's detour) | None |
| Level 974 | Giving Kitty the cute thing you brought | Level 4's heart, Level 37 or Level 6.1, fixed per house | None |
| Level 10 | A lone arcade's revolving door, at the end of a line of five red-lit windmills (one arcade at most per 2048-block square of fields) | A lobby of Level 3999 | That lobby's revolving door |
| Level 11 | Walking into a stretch of alley wall flickering purple (one city block in 300) | Level 3999 | Thin spot |
| Level 3999 | A STAFF ONLY door: one in six opens, the rest are locked | The Hub, beside a grey service door | That service door |
| Level 3999 | The elevator at the back of a mini arcade | Level 0 | Thin spot |
| The Hub | The carved door with the 3999 sigil, using its Level Key (used up) | Level 3999, beside a STAFF ONLY door | None |
| Level 37 | Diving to glowing magenta tiles at the bottom of the deepest water (one plan block in 30, past 40% of the radius) | Level 3999, afloat in a natatorium's violet pool | None |
| The End | A computer that runs TRUEEND.EXE (6% of those that don't say "=)") | Level 3999, a lobby | None |
| Level 3999 | A themed cabinet played to the end (20 s) / walking into a rusted cabinet / a natatorium's drain | The level on its marquee (4, 5, 6, 7, 9, 10, 11, 37, 94, !, Fun, your house in 974) / the nearest block of Level 3999.1 / Level 37 | None |
| Level 0, Level 1 | Climbing in at a window where no window should be (one Level 0 cell in 300, outer three fifths; one Level 1 car-park cell in 250) | Level 188's courtyard, beside the window that shows that level | That window |
| The Hub, Level Fun | The Hub's lit tunnel window / Level Fun's one confetti window | Level 188, beside the matching courtyard window | That window |
| Level 188 | Climbing in at one of the twelve ground-storey windows that show other places | Level 0 (three), 1 (two), 2, 4, 5, 6, 9, the Hub, Level Fun | That level's window into 188, a door, or a thin spot |
| Level 188 | The fire door on each upper storey | Level 1 (2nd), Level 5 (3rd), Level 4 (4th), Level 2 (5th) | A thin spot (Levels 1, 4), or the locked door you arrive beside, which now opens (Levels 5, 2) |
| Level 188 | Opening a closed window's blind from inside its room (the window then shows where, and the room seals for three in-game days) | A place fixed per window (Level 0 16%, 1, 4, 5 10% each … The End, Level Fun, Motion 2% each) | None |
| Level 188 | Dropping through the hatch in the deck | Level 37 | None |
| Levels 0, 1, 2, 4, 5 | A patch of cracked floor, a few paces across, that gives way under you (rare) | The Basement: a long fall that hurts and does not kill | None |
| The Basement | Climbing to the top of a crack's shaft, about sixteen blocks up (a ladder, or blocks to stand on) | Level 0 | None |
| Levels 2, 3, 6 | A wooden door where no door should be, with faint pop music behind it (rarer in Level 6) | Level 31, a rink's lobby, beside a wooden door | That door |
| Level 31 | A revolving door in the front of a lobby (about one lobby in fifty) | Level 9, 10 or 11, always the same one for that door | None |
| Level 31 | Walking out of Skate Rental with skates the Coach did not give you, or leaving the level in his | Level 0, without the skates | None |
| Level 4 | A grey steel door marked SERVER ROOM, a cold green light under it and a placard beside it (a handful in the whole level) | Level 120, beside a steel door | That door |
| Level 120 | A steel door in a server room's wall, or in a Pitch-Black Hallway (look low for the warm light) | Level 4, an office door that is locked | None |
| Level 4 | A grey steel door under a green EMERGENCY EXIT sign, in an office wall with nothing behind it (rare) | Level 52, the end of a teaching block | That door |
| Level 11 | A brick high school with HIGH SCHOOL over a pair of steel doors (rare) | Level 52, the front doors of a campus quad | Those doors |
| Level 10 | A white wall at a field's edge, with one small reinforced door (rare) | Level 15, a main hall beside a reinforced door that does not open | None |
| Level 3 | A door that opens on Level 15 (rare) | Level 15, a main hall | None |
| Level 15 | The ESCAPE panel in a control room, and the gateway it opens / a glowing orange pane, broken / an out-of-place office's stairs down / a MEDICAL CENTER door in a medical bay | Level 3 / Level 11 / Level 4 / Level 14 | None |
| Level 37 | A huge hollow tree with green bark, growing up through the tiles (climb in) | Level 23, out of a hollow trunk | None |
| Level 23 | The hollow tree at Base Seedling / swimming down the well in the Heart of Water's pool | Level 37's green tree nearest the middle / Level 7's open sea | That tree / None |
| Levels 6, 9 | Lingering in Level 6's very deepest dark with no light / standing in the Gloom, a pool of black murk, a minute or two | Level 73, in sight of the Silver Castle | None |
| Level 73 | Asking Coran to lead you out, after a night under his roof | Level 9, out of a chained door in the north wall | None |
| Level 0 | A grey EMERGENCY EXIT door in a wall, a green running man over it (very rare) | Level 14, a reception room | None |
| Level 14 | A futuristic door / a red exit door / a patch of floor that gives way | Level 15 / Level ! / Level 73 | None |
| Level 10 | An ancient, hollow, mossy dead tree at a field's edge (very rare) | Level 47, out of a dead tree's hollow | None |
| Level 47 | Some of the dead trees' hollows / a green giant | Level 10, beside its dead tree / Level 23 | None |

Things to know:

- Some doors are one-way though walked through, as canon has them: Level !'s doors slam and lock, the Hub's carved doors and The End's lone doorframe vanish behind you, and the Snackrooms' doors and vents shut behind you.
- A threshold that has become someone's way back no longer leads where it would have. An unused elevator in Level 4 that a city elevator arrived beside now goes to the city.
- You wake in the last bed you slept in, wherever it is, or at your Level 0 home if you have slept in none; a temporal gear sets where you wake, from any level. A two-way way that comes out in Level 0 (a Level 4 stairwell, a hotel door, a city basement) is a good place for a home.

## How the levels fit together

![Map of the rings around where you wake](levels-overview.png)

*The rings of one world (seed 12345), about 23 km across, one pixel per 32 blocks. The far places lie further out still and are not shown.*

The levels nest like blobs within blobs around the spawn point. Level 0 runs somewhere between about 450 and 3,000 blocks from spawn to its edge, depending on the direction you walk. Each later ring is roughly 450 to 800 blocks across on average, so Level 10 lies something like 4 to 9 km out, and then goes on forever. (Those are the distances at the usual *Backrooms level size*; at 50% or 200% they are about half or twice as far.)

Where two levels meet the wall is solid but for **gates**: within each 320-block square of the world, each stretch of boundary between the same two levels has exactly one, so an island of one level inside another always has a way in. If a gate's doorway would open onto the back wall of a room or a locked room, a short way is broken through to open floor. Level 8 still opens only where the 9th Road runs through, the open-sky levels have no wall between them, and the places you can only noclip into (the city, Level 37, Level 94) have no way through their rims at all.

No ring is a circle. Each one is stretched and lopsided in its own way: a level may end after a few hundred blocks in one direction and go on for several times that in another, and the short way through one level need not line up with the short way through the next. Finding the way on is a matter of mapping, supplies, and luck.

Level 6.1 is not a ring: it is rare sealed cells scattered through Level 6. Where two levels meet there is a full-height wall; its gates are lined up with the corridors on either side where there are any.

The nine newest regions (the Basement and Levels 73, 52, 31, 120, 15, 23, 14 and 47) lie out past the rings like the far places, reached only by thresholds; see [Nine more places](#nine-more-places).

Each level looks like itself right up to the wall it shares with the next: the wall is two thick, each side with its own face, and the way through a gate is a short passage with the next level's doorway at its far end. Only that passage carries a touch of the next level: Level 0's carpet is worn to the concrete in the doorway to Level 1, and Level 4's carpet is the hotel's red in the doorway to Level 5.

## Level 0: the Lobby

The rules come from the original 2002 photos behind the 2019 creepypasta, the Backrooms Fandom and Wikidot wikis, and Kane Pixels' depiction.

- **Walls and floor:**
  - one wallpaper everywhere, as in Kane Parsons' footage and the film: dingy pale yellow with the photo's beaded-line and chevron stripes, over a thin dark baseboard;
  - brownish-beige Berber carpet with water stains, and a fissured drop ceiling 3 blocks up.
- **Lights:** recessed fluorescent troffers in a regular grid. Their spacing and orientation change between areas.
  - Most rooms are bright and even.
  - Some are dim, some have failing lights that stutter, buzz or die and flash back on (with a crackle), and a few have gone dark.
  - The hum fades where the lights are dead.
- **Layout:** a labyrinth of rooms and hallways, after Kane Pixels' footage and the 2026 film ("one long corridor that turns into a never-ending labyrinth").
  - The level is laid out in districts of about 44 blocks, staggered like brickwork so no wall lines up with the next. Walls between districts are gapped every dozen blocks or so.
  - In each district, rooms are split off by straight walls (some stop short or have a wide break, so rooms run into each other round corners). Then two- or three-wide hallways wind in from the gaps: they run 6–16 blocks (now and then up to ~26), turn hard, zigzag on, and open into a big room, join another hallway or end blind (some with a chalked cross).
  - Every room and hallway is joined to the rest by doorless openings, many more than needed, so rooms open into rooms. No straight hallway runs much past 25 blocks; only pillar halls give long views.
  - Set pieces among the rooms: a big empty room with free-standing partitions like the photo, rows of identical small rooms off a corridor, a room of pits. Whole districts can be pillar halls (whose pillars run on into the next pillar hall), arched rooms, open offices of big rooms, or blackout.
  - A two-wide hallway runs along the inside of the wall where the level ends (and round the Red Rooms), so nothing the wall cuts through is left cut off.
- **Zones:**
  - Lobby;
  - open office, like the famous photo;
  - pillar halls;
  - arches (the Wikidot wiki's "pale walls with archway holes"): plain cream stucco with a plinth for a baseboard. An area has the Lobby's own rooms, halls and ordinary doorways, and some of its walls (about one a room, more in the rooms where you come in and in dead ends, never all of them) are walls of archways: a row of round arches over half-height walls, a pier between every pair, seen through into the room or hall behind and not walked through, with now and then one full-height arch to walk under. You go through the plain doorways, so it is as easy to get about as the Lobby, with no more supplies to find and the same lighting. An arch stands over every opening into the area; a wall between a pale area and a papered one is pale on one side and yellow on the other;
  - blackout areas: dark, silent, soaked carpet, flooded rooms and the odd sputtering light.
- **Rare rooms:**
  - pit rooms, a grid of 2×2 shafts 30 blocks deep (falling in lands you in Level 2);
  - the Manila Room: 8×8, wooden floor, a doorway on each side, and a table under a chandelier;
  - the Red Rooms: a block of rooms papered in red and lit by a few dim red lamps, walled off but for one narrow gap in each side. Stability drains there faster than almost anywhere, and the supply boxes inside are untouched.
- **Supplies:** two sealed supply boxes beside where you wake; elsewhere stashes of two or three boxes in the corners of rooms, about one cell in six (one in three or four in the blackout zones), and the caches at the hearts of dens. Over half are torn open already. Flint is rare in them (about one box in twenty): the Lobby's blades are glass and bracket, and flint waits in Level 1. Blackout zones are cold (10 °C).

## Level 1: the Habitable Zone

An endless cross between an underground car park and an abandoned warehouse.

- **Halls:** grey concrete laid out like a real multi-storey car park.
  - Columns every 9 blocks, with yellow-and-black striped feet, painted bay letters A–F and concrete beams under the slab. Some sectors have massive 2×2 columns.
  - Rows of 3-wide stalls with painted dividers, wheel stops and oil stains, back to back along the column lines.
  - 6-wide two-way aisles with dashed yellow centre lines, lane arrows and floor drains. Cross aisles every five bays pass under striped clearance bars.
  - A few abandoned cars (red, blue or white, sat down on flat tyres, the side glass gone and the windscreen crazed, rusting through; the black ones burnt out), crates and pallets left in stalls, shear walls carrying fire hose cabinets and power boxes, puddles with wet-floor signs and cones. Now and then a whole bay of three stalls has been used as a store: crates stacked in front of each wheel stop, a pallet, boxes or a supply box nearer the aisle.
  - Stairs to nowhere: now and then a short, two-wide concrete flight at the back of a stall climbs straight into the fire wall or shear wall behind it (in new worlds nearly all of them go on in the dark: a doorway is cut in the wall at the top of the third step and the stairs climb two more steps, over the ceiling of the next stall or along inside the wall itself, to a dead-end landing; you are taken elsewhere only there).
  - Traffic signs (ONE WAY, no entry, EXIT) stand about, pointing at walls and dead ends, and dead security cameras look down from the walls.
  - Concrete fire walls, scarred here and there to the rebar, divide the car park into districts 3 cells (96 blocks) square. They are open where every other driving aisle and every cross aisle runs through. The maintenance halls fill whole districts. Each district has its grid of bays to itself: its first row of stalls backs onto its north fire wall, a driving aisle runs along its south one, and cross aisles run along its west and east ones and down its middle, so a fire wall never cuts through a row of stalls or along an aisle.
  - **Stair cores** stand in the four corners of every district, by the fire walls: white-painted boxes with black fire doors propped open under a lit EXIT sign (one sign centred over the pair of doors). A pedestrian crossing is painted across the aisle from the doors of those backing onto a fire wall. Inside the doors is a landing under a bare bulb, with a fire standpipe and the floor painted on the wall in a disc (P5 to P1 in yellow, B1 to B3 in orange), and from it two flights run side by side between white walls, one up and one down, as from the landing of a real stair core: the flight up climbs through an opening in the slab and on up a shaft into the dark, the flight down descends through an opening in the floor and on under the wall into the dark.
  - **Landmarks:** wanderer groups tie coloured cloths with their emblem round columns and leave supplies at the foot.
- **Overhead:** twin-tube fluorescents on chains (whole sections dead or failing together), tube lights on columns, white conduit and red sprinkler mains under the slab.
- **Maintenance halls** fill whole sectors. They are entered through pairs of black fire doors, each pair under one lit EXIT sign centred over it.
  - Walls are white-painted block with a grey dado and a yellow stripe, much brighter than the car park.
  - Tight 2-wide corridors run in a grid, with pipes along one side (some joints drip), power boxes, breaker panels, outlets, fire alarms and extinguishers. There are crude drawings and old portraits on string and nails, loose wiring, hanging EXIT signs at crossings, and plywood and toolboxes against the walls. Their lights are on their own circuits, so whole stretches never go dead, though a Flickering still puts them out.
  - Between the corridors are small side rooms behind open doorways or locked steel doors. Most are empty and dark. Others are storerooms (shelving along the back and side walls, crates stacked in the corners, a rack down the middle of a big one, and the floor inside the door left clear), electrical rooms, workshops (workbench, pegboard, plywood), pump rooms with leaking pipes, first-aid rooms with hospital beds, little offices and break rooms, wanderers' camps, and stairwells (laid out like the stair cores, with a flight up, a flight down and a painted floor, in a room long enough for them). No corner of a room is fenced off by its furniture.
  - Some blocks are big, littered maintenance halls, stockrooms (rows of two-high racks with aisles between them, crates, a pallet and supply boxes at the aisles' blind ends), encampments of tents and bedrolls round a burning barrel (as big as the real things: two-person ridge tents two blocks by two, their backs to the wall, and sleeping bags two blocks long; where one has no room it is left out), or corridors cutting straight through between rows of rooms.
- **Supplies:** wooden crates, alone or stacked, are the best source of food and Almond Water.
- **Atmosphere:** grey fog, with a low ground fog hanging over the concrete. Humid, 28 °C.

## Level 2: Pipe Dreams

The first copper is here.

Dark concrete utility tunnels on a lattice. Three-wide main tunnels every 64 blocks run on for miles (now and then a length of main between two crossings is stepped 4–8 blocks aside, so it jogs at each end); between them, 1–2-wide service tunnels every 16 blocks form a maze grown in from the mains, with only a few ways in and many dead ends. Some crossings of two mains widen into a pump gallery. Each stretch of tunnel is one lighting circuit: all lit, all dead or all failing.

- **3D pipework:**
  - Bundles of cream lagged, rusty and red fire-line pipes run along the top of every tunnel and meet at junction boxes where tunnels turn or branch; where a run stops with open tunnel beyond it, its pipes end in blind flanges and caps. They sit above head height, so they never block the way.
  - Whole stretches of wall carry two continuous round pipes, rust-red steel over canvas-lagged, standing off the wall, with a flanged joint every four blocks and a strut and clamps between, and risers and red valve wheels along them. They follow the walls round corners (mitred round an outer corner, meeting the next wall's pipes in an inner one) and end in a blind flange where the stretch ends; other stretches are control cabinets with dial gauges, brick or hazard signs.
  - Here and there a cracked joint hisses and puffs steam.
- **Lights:** sparse buzzing fluorescent fixtures in white or orange, wired in series, so long sections are completely dark.
- **Tramway:** down some mains run the rusting rails of the B.N.T.G.'s narrow-gauge tramway, and now and then its little electric locomotive and a loaded goods wagon stand dead on them where the power left them, in the middle lane.
- **Doors:** now and then a steel door is set in a tunnel wall, painted white, grey, cream or grey-green. Most are locked. Some stand open on a small storeroom of shelving, boxes and a dead computer. A few, which look no different, open onto Level 3, Level 4 or Level 1.
- **Props:** machine cabinets line the pump galleries. Where tunnels widen there are oil drums (some still hold Almond Water), flatbed trolleys, toolboxes, wooden crates and cardboard boxes, and the pieces of dismantled machines lie against the walls. There is the rare forgotten supply box. Food is scarce.
- **Atmosphere:** a dark, murky haze. Hot, 38 °C.

## Level 3: the Electrical Station

A hot (35 °C), cramped maze of derelict brick and two-tone glazed-tile maintenance halls fitted with electrical machinery.

- **Layout:** corridors on a lattice, joined into one connected maze, deliberately inconsistent in size.
  - Tight districts have 2-wide lanes every 8 blocks; wide districts have galleries 4 wide and 4 high every 16.
  - Some links are 1-wide squeezes, half of them only two blocks high. Some stretches are floored with steel grating.
  - In each region of 5×5 cells, a 2×2-cell hall four blocks high may stand: a transformer hall or an assembly line. There is at most one Sanctum in each 8×8 region.
  - Many side routes are blocked by indestructible bars of cold blue-grey steel, so the way on is visible but out of reach. Some have a plaque beside them: OUT OF BOUNDS, DO NOT ENTER.
- **Machinery:** transformers, conductor coils, switchgear cabinets, industrial fans, generators and cable spools stand in niches lining the corridors, on hazard-striped floors.
  - The walls carry round pipe runs, cable bundles, pressure gauges, knife switches, junction boxes, DANGER HIGH VOLTAGE signs, alarm bells, caged bulkhead lamps and the odd sparking outlet.
  - Cable bundles in trays overhead droop in loops and loose ends. More cables trail across the floor.
  - The pipes overhead are black with the sludge they carry.
- **Lights:** sparse amber fixtures; whole stretches are dark.
- **Electrical rooms:** the solid blocks hold rooms of cinder block, each with a small sign beside its door bearing a number and a line of jumbled text.
  - Room types: machine rooms of switchgear and transformers, generator rooms, boiler rooms (with a pool of the scalding black sludge they make), control rooms (an operator's desk facing the meters), assembly lines whose conveyors still carry parcels, transformers caged behind bars, supply caches (this is a loot-rich level), freight elevators, and barred window rooms glowing with impossible daylight.
- **Rare:** a **Sanctum**: a hushed hall of pale masonry under a ribbed stone vault, with a red carpet between columns and candelabra, leading to a winged statue nearly three blocks tall on a dark pedestal, its halo glowing faintly.
- **Rarer:** something dead, half noclipped into a wall at the floor, it and the wall round it gone purple and glowing faintly: purpified.
- **Manholes:** these drop into flooded utility tunnels beneath the corridors, where the water is freezing (−4 °C). Ladder rungs lead back up.

## Level 4: the Abandoned Office

One endless, quiet, cool (15 °C) office floor, almost completely devoid of furniture.

- **Feel:** grey carpet with darker marks where desks once stood, scattered papers and coffee stains, drywall with a dark skirting.
  - The drop ceiling has fluorescent troffers (about half dead), air diffusers, sprinkler heads and water-stained tiles, and the odd tile is missing; now and then a cable hangs down out of the gap from a tray in the dark above.
- **Windows:** only in the wall where the office floor ends (the edge of the level), in panes two blocks wide from a waist-high sill to the ceiling. Most are blacked out or shut behind blinds. The few left clear show only dark, cold glass, and you are better off not looking out of them for long.
- **Walls:** evacuation maps, fire alarms with strobes, extinguisher cabinets, stopped clocks, light switches by the doors, wall phones, framed motivational posters, and the pale marks of pictures long taken down.
- **Open-plan floors:** columns on an 8-block grid with dead plants beside them (broken, a potted plant gives sticks, soil and now and then pottery shards, the makings of a slow clay), chairs and boxes left behind, pale rows where desks stood, and cubicle farms that run on from cell to cell, nearly all cleared out to bare partitions (a few patches untouched). Now and then a deserted reception.
- **Office blocks:** a corridor grid of small rooms, crossed every 48 blocks by a broad, bright concourse. Most offices are emptied out and some are locked. There are also glass conference rooms, break rooms (counter, sink, microwave, fridge), copy rooms, humming server rooms, storerooms, a manager's office and restrooms.
- **Building cores:** stairwells under EXIT signs (a stairwell takes in the corridor beside it, and has a flight up through the ceiling and a flight down through the floor, side by side from a landing inside its door, like Level 1's) and elevator lobbies with two-wide lift doors stand together with a restroom round one crossing, about one core per 2×2 cells of offices.
- **Refuges:** the outposts of those who rest here, each round a trading wanderer: bedrolls on the carpet, a lantern, a folding table and chair, boxes of what they have gathered, a crate of supplies, now and then a tent, out on the open floor where there is room. The bedrolls are sleeping bags two blocks long, heads to either side of the lantern, and the tent a ridge tent two blocks by two in the corner behind them.
- **Almond Water:** drinking fountains, water coolers and vending machines still give it. Use them to take a bottle; each has a few left.
  - A few vending machines give nothing. They take whoever presses their buttons to the Snackrooms, every time, and always to the same food court.

## Level 5: the Terror Hotel

A 1930s grand hotel that never ends (20 °C), oddly clean and well kept.

- **Corridors:** long, 3-wide, double-loaded corridors (rooms on both sides), every 16 blocks. Now and then one does not carry on across a cross corridor but ends in a tall mirror.
  - Red-and-gold damask carpet, or walnut boards under a runner.
  - Mahogany wainscot under red panels in gilt frames, candle sconces and dome lights.
  - On the walls: portraits, gilt mirrors, landscapes, house phones, fire hose cabinets, clocks, and brass speakers playing jazz from nowhere.
  - Along the walls: console tables with lamps and dried flowers, bookshelves, curio cabinets, sofas and armchairs, radiators, luggage carts, room-service trolleys, laundry carts and ice machines.
  - Room-service trays left on the carpet outside doors, the plates still covered.
- **Elevators** are rare. Each is two blocks wide in a cross-corridor wall, with a call plate beside it. Most are antique copper cages under a floor dial; a few are modern lifts.
- **Guest rooms:** five blocks square, most with a toilet in an alcove by the door. Numbered doors with gold plaques, odd on one side of the corridor and even on the other, counting up 201, 203, 205, 207 and then, a few doors on, starting again; more than half locked. One locked door in three hundred reads 666. A ceiling fan turns over each furnished room. Open rooms are often fully furnished: the bed's head against the back wall, nightstands with lamps, a wardrobe, a writing desk with a green banker's lamp, an armchair or floor lamp, a suitcase, and a rug on bare boards. Now and then a turntable plays jazz.
- **Grand lobbies:** a taller coffered ceiling on mahogany beams, red faux-marble columns over white marble, and chandeliers.
  - Seating groups round coffee tables, a front desk with a guest book and bell, a grandfather clock, palms, luggage carts and bookshelves.
  - **Front halls** (one in about every four by four cells of lobby): the end of the hall closed by a panelled wall between its columns, the front desk on the hall's axis with a key rack (brass hooks and room keys) on the wall behind it, a lamp at either end and the clock; a red runner up the axis to the desk under the chandeliers; and either side of the desk a grand staircase, white marble with a runner and brass stair rods, climbing between marble walls up through the ceiling into the dark. Climb one and you come out in the Abandoned Office, at the top of a stairwell's flight down; that flight leads back down to it.
- **Dining halls:** round tables laid with china and candles for a dinner nobody comes to, chairs drawn up, chandeliers, a grand piano.
- **The Beverly Room:** a ballroom lined with doors on every side, most locked, a few opening onto somewhere else. On the small table under its great chandelier are a half-finished game of Mahjong and drinks nobody has touched. Placards stand beside its four real doors; the plates on its other doors are blank (they are no guest rooms' doors).
- **Boiler halls:** STAFF ONLY doors (a black and brass plate over the doorway, centred over it however wide it is) lead into hot (42 °C) halls of stained plaster crowded with pipes, valves and gauges. Barred machinery bays hold boilers, glowing furnaces and coal, under pipes and steam leaks.
  - The furnaces burn and smoke, the boilers steam and give off heat, and pressure tanks, gauge boards and damper levers fill the bays. Sumps of scalding water lie against some back walls.
- **Candles really burn:** in the sconces, on the dining tables and in the chandeliers.

## Level 6: Lights Out

Long grey concrete corridors (8 °C) in darkness that light barely reaches: a candle shows the floor at your feet, a torch a few steps, a lantern a stretch of corridor. Now and then the dark lifts for a heartbeat. Things scuttle, breathe and whisper out of sight. Stability is low and drifts.

- **Layout:** trunk corridors on a 64-block lattice, two wide; every fourth is a main trunk, three wide and never broken. Between the mains the minor trunks are a maze with one way in, so most wrong turns end blind a hundred blocks on. Narrow side passages, wet underfoot, wind a little way into the rock off every trunk and stop. Some crossings open into a chamber, deeper in often with stairs down.
- **Finding the stairs:** the faint sound of waves comes from the way the nearest stairs lie (within 160 blocks), louder as you close in, and chalk arrows on the trunk walls point toward them (from up to 400 blocks off).
- **Navigation fails:** the map only records what is within arm's reach. Chalk marks are the one thing that stays where you left it.
- **M.E.G. markings:** earlier explorers left arrows to the exits, crosses at dead ends, handprints and scratches on the walls.
- **A light switch** turns up on a wall now and then. It does nothing.
- **Chambers** open off the corridors. Deep in the level, a few hold stairs down toward the sound of waves: about one chamber in a hundred near Level 5, one in sixteen halfway through the level and one in five at its far edge. The stairs are a stairwell two blocks wide, eight steps down through the rock with headroom all the way to a landing eight blocks below the floor. Walk on across the landing and you come out at the foot of the stairs into one of Level 7's entry rooms; climb those stairs and you are back on the landing.
- **Tripwires** strung low across narrow, straight side passages drop you into the Snackrooms.
- **What others left:** at some dead ends lie a dead flashlight, a backpack or a bedroll (a sleeping bag two blocks long, laid out along the passage). Water stands on the floor in places.

## Level 6.1: the Snackrooms

A rare, sealed food court inside Level 6 (21 °C), bright and safe, with almost the highest stability anywhere (only the Manila Room's is higher).

- Restaurants with counters, registers, stoves and fryers; convenience stores with shelves and glass-fronted drinks fridges; seating areas with café tables, ficus trees and vending machines; a mall map.
- In about one food court in two, a shop "unenterable due to the sheer amount of vending machines piled on top of each other": dead machines standing, toppled and lying across each other's tops, wall to wall behind its windows. Only the one in the doorway still works; the rest salvage for brackets, glass, wire and the odd snack.
- Vending machines and drink fridges give chips, candy bars, crackers, soda, bottled water, Almond Water and cashew water, and restock once a week. Shelves, stoves and fryers can be salvaged.
- Getting in is unreliable, and so is getting out: every exit leads somewhere different, and only the kitchen door you came in by from a city diner leads reliably back.

## Level 7: Thalassophobia

An endless sea under a concrete ceiling (12 °C, 6 °C below the surface). It gets deeper and darker the further out you go: shallows near the walls, then the twilight zone, the midnight zone and the abyss, with trenches and the odd rocky island.

- **The ceiling and the light:** the lore's "high concrete ceiling suspended above the water", thirty-six blocks up, as high as the world allows, with its faint glowing patches far overhead. The level has no lamps but a "dim natural light" from nowhere, the same at every hour (no day and night), that fades as you dive until the midnight zone is dark. A thin grey sea haze hides the far distance.
- **Entry rooms** hang from the ceiling in piers of concrete, five blocks above the water: a forgotten study with a bookcase, a coffee table, a chair and a fluorescent lamp, its carpet soaked. The stairs from Level 6 come down into it, and you arrive at their foot; climb them back up and you are on the landing of the stairwell you came down. Across the room from the stairs a doorway opens onto the sea, and a rope ladder hangs from it down into the water: the way back up from the sea.
- **Air under the sea:** out over the twilight and midnight zones, about one stretch of sea in ten has a buoy with a rope ladder hanging from it all the way to the bottom. Under it lies a room on the seabed with air still trapped under its roof, its fluorescent light still on and showing through a window in each side. Climb down the line, swim in through the low tunnel in its foot beside the line, and come up through the hatch in its floor: there is air to breathe there before you climb back up. Each has a chest whose loot is better the deeper it lies: a **sea chest** in the twilight zone (rope, bandages, candles, chalk, flint, copper bits and scrap wire, food and Almond Water, now and then a copper knife or pickaxe, a rusty or a temporal gear, a note) and a supply box; a **sunken strongbox** in the midnight zone (copper and tin bronze ingots, silver and gold bits, a bronze pickaxe or knife or a copper prospecting pick now and then, rusty gears and, one in seven, a temporal gear) and a lost backpack. Wreck crates, scrap, bones and packs lie round them on the seabed. The deep ones are where the Thing circles, and the light inside a midnight room is too deep to light it: bring your own. While you breathe in one, the Thing waits outside. A wanderer's note in Level 7 may mark the nearest one. In any world, every cache on Level 7's seabed (wreck crates, packs, boxes, the chests) pays more the deeper it lies, the bottom of the midnight zone as much as the city.
- **Ways out of the sea:** Rare, and one way only: a ring of standing stones on the seabed of the twilight zone, their tops glowing faintly (dive into the middle of the ring), and small cave mouths in the dark of the midnight zone, ringed with faintly glowing rock (swim down into one). Both lie shallower than the tar of the abyss. A wanderer's note about either marks the nearest.
- **The seabed** holds bones, scrap metal, skeletons, lost backpacks and wreck crates to salvage, and pools of scalding tar (right-click one with an empty bucket to take tar, which a barrel with rubble turns into asphalt). **Sand:** the floor of the open sea, shallows and depths alike, is sand (limestone, sandstone, chalk and granite sand, a kind to a patch) with outcrops of the islands' dark rock and a fringe of gravel round them; the soaked carpet is gone from the bottom. It is the Backrooms' main source of sand, which mortar for fire bricks needs (slaked lime and a block of sand, from the barrel), so reaching it takes a dive. The islands themselves have none.
- **Stability** falls the deeper you dive.
- **Islands** rise in steps from the water's edge, and pillars of their dark rock stand up into the ceiling, from the larger islands and as sea stacks out of the shallows and the twilight zone: the landmarks you steer by. The ceiling's faint glow lies in irregular patches.
- **Camps** stand on some of the islands, after the manner of Fort Surrender: tents, bedrolls, a lantern (vanilla's own, so you can take it), a supply box. One camp in two has a shelter like the fort's own, "composed of broken furniture held together by tar": a ring of cabinets, bookcases and chairs, some stuck down on lumps of tar, round a bedroll. The tents are two-person ridge tents two blocks by two and the bedrolls sleeping bags two blocks long, on one step of the island, wherever they fit.
- **Old jetties** run out from the ledges over the water and simply stop. Driftwood and buoys float in the shallows; kelp rises from the twilight zone.
- **Things grow** where the water is shallow: seagrass, seaweed and wrack sway round the islands and ledges. Between the kelp of the twilight zone stands a dead reef, bleached coral and nothing else; the midnight zone and the abyss are bare. Shells and boulders lie on the island rims.
- Saltwater and reef fish swim here, near the surface. Boats work as in vanilla, and so does fishing, except that a line in this sea gets a bite every ten seconds or so from the sea's own fish (on a bare hook the young fish, perch and reef fish; with worms or meat the big ones too), and a spot is fished out and recovers.
- **A raft needs an oar.** The raft a waterlogged crate sometimes gives does not move without one. Now and then a crate holds an oar too; a crude oar is 2 logs and 2 rope, and the posts under the sea's jetties are oak logs (chop one with an axe).

## Level 8: Cave Systems

The 9th Road is the way in, and its lamps keep your stability up.

Real Vintage Story geology (9 °C): strata of real rock with ores, flooded pockets, stalactites, tar pools (a bucket takes tar from them; they scald anyone standing in them), and strata that are wrong, such as office carpet layers and vertical coal seams. Wretches roam the dark, and Giant Spiders lie in wait in it.

- **Almond Water** seeps out of the rock beside the road in places, trickling down a wet stain into a pool on the floor. Use a seep to fill a bottle; it comes back.
- **The 9th Road:** a gravel road through the caves, lit by lamps and marked by M.E.G. waypoints, with a few camps along it. The road is rare and the caves go on for ever: two long roads, a few hundred blocks apart, wander the length of the level, bending round rich mineral deposits (solid rock thick with one ore) and now and then splitting round one and meeting again. Every so often a way runs off a road through the level's wall into Level 7 or Level 9, or across to the other road; camps stand where such a way meets a road, at bends, beside the deposits and at the end of short spurs, and they are few and far between (you may walk a long way of road without passing one). The road does not always run on: now and then it ends in a wall of rubble, a rockfall with the lamps stopped short and a hundred or more blocks of solid rock beyond it, and picks up again on the far side. The way on lies down through the caves, away from the light: a cave mouth opens in the road's wall just before the rubble, and a rough, unlit passage leads off from the road, twenty to thirty-five blocks down and fifty or more blocks out, winding through chambers and past side passages that lead nowhere (and, now and then, close to a spider's nest), until it comes up on the far side. Digging straight through the rock is the other way. Stability is high on the road and lower off it. Where it reaches another level, it runs on through the wall. It is a rough arch (three blocks high at the sides, four to six in the middle, wherever a cave does not open over it), its lamps hang out over the road, and its camps are domed chambers, nine blocks high in the middle. The camps' tents are two-person ridge tents two blocks by two and their bedrolls sleeping bags two blocks long.
- **Ore** lies in veins and pockets, in few, rich blocks.
- **Spider nests:** here and there, well away from the road, the caves are strung thick with cobwebs for 18 blocks round a heart, with dry carcasses lying among them. Giant Spiders are what comes there. Cobwebs slow you to a quarter of your pace and burn.
- **In the caves:** cobwebs under the ceilings, quartz and amethyst growing from the rock, mushrooms and loose stones, and now and then the remains of somebody who went off the road.
  - Tapered stalactites and stalagmites in the rock they grow from, in groves, always leaving room to walk round.
  - Hanging lichen, bracket fungi on the walls, cave-ins of boulders, and big crystal clusters deep down.
  - In a few tall chambers, a colony of glowworms: the only light the caves make themselves; also glowing mushrooms in some stretches of cave and along the foot of the road's walls, mostly blood-red, now and then of many colours.

## Level 9: the Suburbs

An endless neighbourhood at midnight (14 °C) under an open sky that never gets light, a thin black cloud drifting over the stars.

- **The streets:** two-lane roads with a dashed centre line, zebra crossings and stop signs at the junctions, manhole covers, puddles and drifts of dead leaves, fire hydrants, street lamps (mostly dead), wheelie bins at the kerb and cars parked along it. A green street-name sign on a corner of every junction (the same sixteen names over and over), and at one junction in six a DOWNTOWN sign with an arrow toward the city.
- **The houses** differ: siding in white, blue, yellow or green, or brick, with a chimney; a porch with chairs or a garage with a drive and a basketball hoop; flower beds and shrubs out front, sometimes a white picket fence. The windows are framed and glazed, with a sill. About a third have two storeys (a hall with the stairs up it, three bedrooms and a bathroom upstairs), nearly half have a porch on posts with a deck and steps, the windows come in pairs, every other block or every third, and a coach lamp hangs by every front door, lit in the houses that still have power.
- **The houses** look like real ones: tall sash windows (shuttered on the front of a two-storey house and some others), a picture window in the living room, a two-storey house's roof over both its storeys, some gables facing the street, some garages under a lower roof of their own with the door cased in trim, brick chimneys capped with a flue pot (up a gable end or through the ridge). Front and back doors are real doors: right-click to open or shut them (some are found open). A locked house's front door stays shut until you force it with a pry bar. The stairs are open overhead all the way up, with a balustrade on the open side.
- **Houses are dungeons:** living rooms with a sofa and a TV that doesn't work, dining tables, kitchens with cupboards and pantries to search, bathrooms, a main bedroom and sometimes a child's room with a toy box, a laundry, garages with tools and sometimes a car. Family photos, paintings, clocks and mirrors hang on the walls; the ceiling lights are dead. Some houses are locked.
- **Backyards** are fenced (neighbours share one fence): a patio with a grill, and a swing set, a vegetable patch, a garden shed, a dog house or a drained pool.
- **Nobody mows:** real grass sways in the night wind, short on the front lawns, long and weedy in the backyards and empty lots, tallest against the fences. Ferns and fallen sticks lie under the trees: oak, birch and maple with round crowns.
- Raccoons, foxes and hares roam at night.
- Behind some houses, a path through a field leads to a gate.
- **Hounds come one pack at a time** here and in Level 8 (see *What lives here*), and the Suburbs are busy for everything else.
- **From the city:** a rowhouse's red front door puts you on the step of a house whose front door is locked. That door opens for you, and takes you back to the rowhouse; a pry bar will not break it.

## Level 10: Bumper Crop

Endless farmland under a leaden overcast that hides the sun (18 °C), and one of the safest places in the Backrooms. Now and then, for a few minutes, a spell of thick fog comes over the fields and lifts again (the lore's light rain is left out: Vintage Story's rain falls by region, not by level, and wets whatever is under it).

- **The fields are vast**, some two hundred blocks across and irregular: spelt, rye and flax with furrows and tractor tramlines running to the horizon, a scarecrow keeping watch and, further out, a lone grey tool shed, a galvanised water trough with a hand pump, or a field gate fallen flat in a trampled patch; stubble fields with hay bales left in rows; meadows of long grass and wildflowers. Hedgerows with the odd oak, or strips of rough grass, divide one field from the next.
- **Farm roads** wander for kilometres, two bare tire tracks with a strip of short grass between, lined with telegraph poles that carry no wires.
- **Farmsteads** stand alone: a farmhouse, a red barn with hay and stalls, a grain silo, a tool shed, an old tractor and plough in the yard. Fenced paddocks hold livestock; ponds lie in hollows ringed with reeds, sedge and water lilies. The beds are mud, with clay banks in places, and in a few ponds a patch of sand, a few blocks at most: enough to start on mortar, but the plentiful sand is on the floor of Level 7's sea.
- **The grass moves:** meadows of long grass in the wind, a wet, deep green rather than the yellow-green of the Suburbs' lawns, poppies, cornflowers and lupins along the field margins, cropped grass in the paddocks.
- **Pines** stand here and there among the oaks, tall and narrow, and one or two logs low on each trunk are streaked with resin: right-click one for resin, and it oozes again in about a week. Fell a pine and its resin is gone; one grown from a seed has none.
- **The soil is thin:** a metre down is a mass of worms. Dig into it and they erupt, biting and killing the crops around.
- **Some barns are thin too:** in some (about one farmstead in five in worlds made from 0.700; one in nine from 0.610, nearly half in the first worlds), a stretch of the east wall between the stalls isn't quite there. Its boards look slightly out of true, dust hangs in front of it, by night a faint orange light (the city's sodium lamps) shows between the boards, and the city's traffic can be heard through it from thirty blocks or so. Walk into it and you noclip into Level 11. The notes that mark the nearest one look up to two kilometres out (four for a fair copy).

## Level 11: the Endless City

A Western metropolis that goes on forever (17 °C), with its own day and night under a thin haze, and the safest, best-connected place in the Backrooms. It is not a ring: it lies some fifty kilometres out past the fields, behind a wall of black glass that no one has been beyond, and from the rings the only way in is to noclip (the Hub and Level Fun have doors of their own into it). Its streets lie 48 blocks below the other levels' floor, so its towers can rise almost to the top of the world.

- **The grid:** an avenue every hundred blocks and a street every seventy-six, so every block is the same size, cut in two by an alley. Many blocks look alike, and some are identical at a glance.
- **Districts:** downtown, always near the middle and elsewhere in patches, is all towers, up to 80 blocks high, of curtain glass, limestone or concrete, stepping back as they rise; some stand alone on granite plazas. Midtown is apartment blocks over stores, offices and hotels. Further out the buildings are mostly brick, three or four storeys at most: rowhouses behind railed yards, corner stores, churches, garages and substations. A rowhouse whose front door is a Suburbs house's red door, a lamp lit behind its glass, opens into Level 9; in worlds made from 0.700 that is about one rowhouse in four, and the rest keep the city's green door, locked (before, every rowhouse door led there).
- **Over a quarter of the buildings downtown, and fewer further out, can never be entered.** Their windows are dull black mirrors and they have no doors.
- **The rest have their lights on and their shelves stocked:**
  - office lobbies (reception desk, benches, ficus, stairs that climb into the ceiling and stop);
  - hotel lobbies under a chandelier;
  - apartment halls with mailboxes, a directory and a missing-person poster;
  - diners, grocery stores and bodegas, pharmacies (and farmacias), hardware stores, clothing stores and laundromats (a store with a pair of doors has a sign twice as wide centred over them);
  - churches with pews and candles, a museum whose galleries hang paintings of the other levels, parking garages with cars on every deck.

  The floors above the ground floor are dark behind their windows, and nobody has been up to them.
- **The streets are empty:**
  - cars are parked along every curb;
  - the traffic lights are dead, stuck on red or blinking amber, and most street lamps are out;
  - there are bus shelters, newspaper boxes, parking meters, phone booths, hydrants and mailboxes;
  - round advertising pillars pasted with posters stand on some corners, and billboards on legs stand on some of the low brick roofs, their posters to the street (Almond Water, the diner, "the city that never sleeps", one stripped to shreds);
  - street signs are in English and Spanish;
  - the only sound is a hum like distant traffic that isn't there.
- **Anomalies:** now and then a stretch of sidewalk has come loose and runs on up into the sky.
- **Almond Water is everywhere:** in vending machines, on street vendors' carts (nobody is minding them), in the fridges of every grocery.
- **The subway** runs under every avenue, two tracks in a tiled tunnel, with a station at every third street: platforms, benches, maps, an Almond Water machine, and stairs up to both sidewalks at both ends.
- **Parks:**
  - lawns behind iron railings, gravel paths, trees, benches and lamps;
  - a statue among flowers and a playground;
  - a fountain where the paths meet;
  - in some, a corner of wheat that nobody planted.
- **Scavenging:**
  - Grocery and pharmacy shelves hold canned food, flour and salt, and bandages.
  - Hardware stores hold copper tools, nails, rope and wire. Clothing racks and wardrobes hold clothes.
  - Dumpsters and bags of rubbish in the alleys give paper, rotten wood, glass and bones.
  - Parking meters give copper and silver bits.
- **The ways out are as many as they are hard to notice:** see the table above.

## Level 37: Sublimity, the Poolrooms

An expansive complex of rooms and corridors of white ceramic tile, flooded with lukewarm water (29 °C). It is not a ring: it lies far out to the west, and from the rings you get there through water or a door marked POOL (the Hub's tiled tunnel ends lead there too). It follows the lore of the Wikidot page by egglord, with Fandom and Miraheze as second opinions.

- **The tile** is a mosaic of small white squares (about 12 cm) in thin pale grout, glazed, on every surface; the edge of a deck where it drops into deep water is laid with coping. Rooms are rounded at their corners, as in the renders that defined the place.
- **Strict in design, senseless in purpose:** wandering flooded galleries every 96 blocks, with far too many pillars down their middles and a handrail along one wall; between them, a grid of rooms, all different, joined by halls on a lattice and by openings that make no sense:
  - domed rotundas round a circular pool, ringed by arched openings glowing white, with pool ladders;
  - natatoriums far too big to be pools: a shallow end, steps, and a deep end with no ledge to climb out onto;
  - wading halls in a forest of pillars; pools with a deck round them; basins stepping down to a deep middle; halls of water too deep to wade;
  - tunnels of tiled arch rings over shallow water, a step running along one side, ending in a black round mouth or in deep water going nowhere;
  - stair pits: broad steps going straight down into water too deep and dark to see the bottom of;
  - serpentine halls, a channel of water winding through in long curves, slits down the outside of each bend;
  - halls with a whole wall of slits; now and then a long dry corridor whose tile gives way, at its far end, to office carpet;
  - here and there a swim through a hole under a wall, surfacing through a sump in a gallery's floor.
- **Light:** no lamps. Tall slits set back into the walls glow with glare from somewhere you can never see, laying warm stripes across the tile; about a third of the floor is out of their reach, in the dark.
- **The water heals:** standing in it in the light mends 0.5 HP every 4 seconds, steadies you and counts as rest. Nothing hostile ever comes (a sanctuary everywhere but the Reservoir). There is no food at all.
- **Stability:** 1.35 in the light, 0.6 in the dark corners, 0.15 in the Reservoir.
- **What there is:** crusts of Epsom salt on the rims in the dark (2 Epsom salt above 1 linen = 3 of the best poultice); lost towels, flip-flops and pool noodles; at the bottom of the stair pits, what the drowned left.
- **Sound:** the soft wash of water, a drip or a lap now and then, and in the dark corners the water swelling until it drowns everything out.

### Level 37.1: the Sanguine Reservoir

One block in twenty, far out in the Poolrooms: the slits stop, the water stands deeper and red and holds on to whoever wades in it (half pace), and bright red sprouts on the pool floors are all the light there is. A chanting is heard from the way the nearest Reservoir lies, up to 160 blocks off. Smilers are the only thing ever seen there. On the bottom lie the people who stayed, and their gear, untouched. A sprout's red water heals every wound, and lowers for good how steady you can ever be (5% each drink, never below half).

## Level 94: Motion

The fire clay is here.

A stop-motion picture of the 1930s to 50s that never stops being made: round green hills mown in stripes, each with one cream house on top; winding roads in the valleys with a STOP sign at the junctions and a NO OUTLET sign at roads that go on forever; white picket fences, white water towers full of Almond Water, old cars parked in the middle of nowhere. It lies far out to the north, and everyone who comes falls into it out of the sky and lands softly. Its edge is the painted backdrop of the set.

- **The hills** are domes on a jittered lattice 56 blocks apart, mown in stripes, never steeper than one block up for every block across. Each house stands level on its hilltop, its yard falling away to the hill, a path (in steps) down to the nearest road. The houses are two storeys of cream-yellow clapboard under red or brown shingles, with flower beds and white picket fences; inside they are furnished in the 1950s: iceboxes, radio cabinets, telephones on little tables.
- **The grass is real:** short grass, as green as the turf, grows on the hills in the mown stripes, thicker on the dark ones, and it sways a little, slowly. Long grass and bright flowers grow along the fences and verges and round the water towers' legs.
- **The ground is clay:** the turf can be dug (poor soil), and the red modelling clay under it (clay for the potter); roads, paths and anything built only break down to rubble, with a pickaxe. The edge of the set is sealed underground.
- **Towns** in some valleys: eight houses round a paved plaza with a fountain of Almond Water, siren poles at its corners, milk vans full of Almond Milk at the kerb.
- **The gradient:** the nearer the middle, the more the houses come apart: a kitchen alone on a hill, then a bedroom that is one wall and a floor, then a living room with no room, then heaps of furniture, a car tipped on its side, a staircase climbing to nothing. Follow it to the glass mountain.
- **Day and night:** by day the siren poles play the same happy tune and nothing hunts. In the last hours of the afternoon the tune slows and goes flat; at dusk it stops, laughter comes from over the hills, and the Animations come out. Indoors (under a roof) is safe; out of doors, whoever stands quite still for four seconds is taken for a doll.
- **Plenty to eat:** iceboxes in every house, Almond Milk in the milk vans (restocked weekly), Almond Water from the fountains and the towers, real clay a block under the turf.
- **The glass mountain and the castle:** a cone of glass 40 blocks high in the middle, a white castle with red-roofed towers on its flat top. Its walls and roofs glow a little, so it still stands out at dusk, and it is on the horizon from anywhere in the hills: past the view distance a picture of it is drawn where it would be. Inside nothing is animated: a funhouse of checkerboard floors and striped walls with porthole rings, a ball pit sunk into the floor (you wade through it), two blinding halls all in white, the animation studio (the model of the town on its table), an arcade, slides. Robo-Men stand guard: touch, use or break anything in the castle and they come for a minute and a half.
- **The King:** the throne room, a dim old dining hall of dark panelling and deep red carpet under two chandeliers, has a door on each side; only one opens, a different one each day. Sit in the second chair at his table and he raises your nightmare (the kind of thing that has killed you most often) to fight you, at one and a half times its health; its blows are a quarter as strong when your stability is full and twice as strong when it is gone. Win, and he bursts into light: the first time you get a shard of his crown (while you carry it the Animations take you for one of their own), and you are carried to Level 1, Level 4 or back to a town.

## The seven far places

Seven more regions lie beyond every ring, like the city, the Poolrooms and Motion, reached only by thresholds (see the table above): Level ! to the south, Level Fun to the north-east, The End to the north-west, the Hub to the south-east, Level 974 to the south-west, Level 3999 far to the south-east beyond the Hub, and Level 188 north-north-east, between Motion and Level Fun.

### Level !: Run For Your Life!

One long hospital hallway, lit only by red EXIT signs, with an alarm blaring.

- **A lane for each runner:** 17 copies of the hall side by side, each about 480 blocks of running (about 70 seconds at the game's sprint of 6.8 blocks a second), with doglegs, two false exits (a door with a turn beside it, under a darker EXIT sign whose X has burnt out, dark underneath, opening on a closet), in one lane in five the Safe Zone, and in one in three a hole into Level 8. The true exit is at a dead end with no turn either side, under a bright sign, with a faint light coming from under it (a false exit has the same gap, dark); each lane's leads to Level 1 (9 lanes), Level 4 (5) or The End (3).
- **The chase:** a start room in red light (a hospital room's walls: crash rail, visiting hours, a hand-washing notice and a sanitiser dispenser), a chained door that bursts, the hall door that sticks (the way out, under the room's lit EXIT sign; it opens on the third pull, and every other door there says which one to take); the alarm muffled in the walls from the moment you arrive, deafening once the door bursts; then the horde's front runs at four fifths of the runner's own sprint (a little slower for its first 20 seconds), falling back out of sight while they sprint, and catching (killing) whoever comes within a block and a half. What is seen of it are the Backrooms' own entities puppeted along behind the front.
- **Hazards, all announced:** side doors flying open, shelving toppling, dented doors bursting, a vent dropping a Hound, an EXIT sign bursting into a wall of fire, heaps of junk on the floor (toys, boxes, tangled cords, fallen ceiling) that trip a sprinter who runs over them instead of jumping.
- **What is in the way** (packed: a set piece every few blocks): barricades of beds and chairs, tall supply cabinets with a door hanging open, and collapsed ceiling (a slab hanging from the hole onto rubble, live wires over it) to go round; gurneys (along, across or tipped on their sides), wheelchairs, IV stands, chairs, crash carts, fallen shelving and heaps of rubble to jump (a sprint-jump clears a block); lines of them across the hall with one gap, needles a block wide, and feints that open along a wall and end. Every straight is kept passable at a sprint (a block wide, two high, a column across per block forward, jumping a block).
- **The Safe Zone:** a blue stretch of hall and its side rooms; nothing comes in for three in-game hours (the walls shudder at two), not the horde nor what burst out of a door behind you. **Energy Bars** (bedside table, trays, Safe Zone shelves): food, and a second wind of +12% speed for 30 seconds.
- Escape once and every way in takes you elsewhere in your own level instead. A locked red fire door marked NO RE-ENTRY is left where you came out, and a present waits by it, once: break it open for 25 rusty gears and 2 temporal gears.

### Level Fun =)

Endless party rooms on a ship that cannot be this big (22 °C).

- **Layout:** 96-block plans of promenades and halls, elevator lobbies where they cross (people arrive only there; dressed for the party too: balloons, streamers, string lights over the doors, confetti, a TIME 4 FUN =) poster, the ship's directory and a potted palm, one pair of doors OUT OF ORDER =)), and in between party suites, themed rooms (movie night, Halloween, tea party), ball pits, bounce halls, arcades, kitchens, gift rooms, crew corridors, open decks over a black sea, waiting rooms. One block in eight has a cloned hallway. Everything is furnished in 3D: tables, cakes, plates, gifts, balloons, streamers, HAPPY BIRTHDAY bunting.
- **Partygoers:** guests round the head table of rooms with a balloon arch and music, nearsighted and slow, joining in by sight. Their latch is Party Fever unless treated in 30 s; full fever kills you and a new Partygoer guards your things. A party hat and a red balloon disguise you beyond 3 blocks. Carnivorous Balloons wait in the dark.
- **Food:** birthday cake by the slice, cookies, pumpkins, gifts (one in five a popper); Red Velvet cake feeds you and gives you fever. Wanderers' notes here are altered: "=)" means a lie.

### The End

A library that goes on forever under THE END IS NEAR, the cruellest trap: it looks like the way out (19 °C).

- **Layout:** 64-block departments on a wandering runway round a central hall: stacks, open floor, service desks, reading rooms, two-storey atriums, stockrooms with EXIT doors, collapses, long aisles, and six fake realities (the Lobby, an office, a hotel corridor, a house, a snowfield, Home) that the shelving blends into. Along about one department border in three, a stacks or open-floor department has the store's painted wall (yellow band, ghost marks, posters), broken by openings every 8 to 12 blocks; the central hall's EXIT doors stand at the back of little vestibules.
- **Mechanics:** stability 1.2 in the central hall, falling outward; after two in-game hours an isolation drain; lights out round you now and then; distortions (12 s of another place's fog and sound; walk into a wall during one and you go there); one-use computers that mark the nearest open exits (one in four says "=)" and takes you to Level Fun); fragile shelves.
- **Finds:** vanilla chairs, tables, ladders and shelves, paper, books (some written in), catalogue cards that mark the way out. The Junkies, wanderers in the Home fake realities, trade only with someone carrying Memory Juice.

### The Hub

A hidden crossroads of road tunnels under amber lamps, silent, cold (6 °C) and safe.

- **Layout:** ten numbered spokes from a roundabout round the Tower, five ring roads, and a lattice of side tunnels, all lined with carved concrete doors under crop-circle sigils (fixed per level in every world). In new worlds it is laid out as a road tunnel network: a round roundabout, long straights joined by round bends of even width, clean junctions with the sidewalk's kerb turning their corners; the big tunnels are two-lane roads with a yellow line down the middle, the narrow ones single-lane with a white give-way line where they come out into another tunnel. About 15,500 are dead; 20 lead somewhere (and one window climbs into Level 188): Levels 1, 11 and the Snackrooms ("178") open for anyone, Level 974's pink ribbon door for someone carrying something cute, the rest only to their **Level Key**, which is used up. Every carved door is one-way. Grey service doors are the ways back.
- **Level Keys:** found only in their own level (dens 4%, forced rooms 1.5%, worst places 8%, otherwise 0.2% of caches broken; Level !'s runners' remains, The End's desks and catalogues, Level Fun's gifts 4%), sold by the M.E.G. outpost's wanderer (two at a time, 30–45 rusty gears), or given by the Keymaster. A held key chimes from its door's direction, and you are told when you come near its door. A key is spent on its door the first time; after that the door knows you and opens without one.
- **The Tower:** a rotunda with a headless statue, a spiral stair past four galleries of forbidden doors to a meeting hall and a balcony over a black void. You are let in once, and again only after it has forgotten you, an in-game month after you left. The Keymaster gives one key of a level you have been to each visit, then escorts you to its door. Break anything of the Tower's own and he throws you out with nothing; a torch you set down to see by is yours to take up again. (An admin, or you in singleplayer, can grant another visit with `/backrooms hub reset [player]`.)
- **The Far Tunnels:** past the third ring road the lamps die out; a false wall to Level 4, holes to Level 94, tiled ends to Level 37.
- Now and then, far from home, a door into the Hub stands in a wall for five minutes (the manifest door).

### Level 974: Kitty's House

A small pink house with no outside, one for each player, where Kitty takes whoever carries something cute.

- **Getting in:** Kitty's detour on any threshold crossing (1 in 20 with something cute on you, 1 in 6 if held; 48 in-game hours apart), or the Hub's pink door. Cute: plush toys (Level 9's toy boxes, now and then suitcases and lost backpacks), vanilla flowers and seashells, Kitty's dresser clothes.
- **The house:** seven rooms, painted windows, a real bed (which, unlike every other, does not move where you wake: die in the house and you wake in your last bed elsewhere, or the Lobby), taps that fill buckets, a fridge and pantry that refill (turning to sweets after 24 and 48 hours), remembered meals, an old computer (e-mail, a map mark of where you will wake, DreamSleep). A sanctuary, stability 1.3, with an overstay drain from 18 hours.
- **Kitty:** appears where you are not looking, glides out of your way, watches you sleep, never harms. Breaking its things or striking it puts the lights out and empties the kitchen for a day. Give it the cute thing you brought and you wake in a safe place fixed per house (Level 4's heart, Level 37 or Level 6.1), watched over for three minutes.

### Level 3999: The Neon Paradise

An endless arcade-mall under neon, safe at its heart and dark at its fringe: an ordinary level with resources of its own (24 °C).

- **Layout:** 128-block plan blocks; concourses 12 wide and 18 high with galleries, balustrades, two opposite moving walkways (2.5 blocks a second), neon arches and bridges; junctions under a giant "3999" sign, with directories and escalators; service corridors; units of game areas (rows of one kind of machine, a prize counter, now and then a mini arcade with its elevator), game halls and food courts (gallery rings, five to seven stalls), lobbies (reception opposite a revolving door, a storey line of black marble, a row of machines on the back wall), bowling lanes, shuttered stores, and past 30% of the radius the violet-pooled Neon Natatorium (34 °C; its water heals half a point every four seconds). The rim looks onto a lit car park through painted windows. Arrivals are on lobby floors.
- **Tickets and prizes:** hold right-click to play a machine; each pays a player once per in-game day (cabinets 0–3, pinball 0–4, racers, dance and skee-ball 1–5, a 3% jackpot of 12; the claw a plush one go in four), at most 40 tickets a day. Prize counters give one prize of the dearest tier the held tickets afford (5, 15, 40, 200: candy and plushes, seeds and neon lamps, a lantern or pry bar, a temporal gear); food stalls a tray meal for 6; vending machines a snack or soda for one Almond Water, never empty. Machines, counters, doors and windows are indestructible.
- **Resources:** popcorn, cotton candy, Paradise Pop, tray meals; salvage from dead cabinets, air hockey, bins, fallen ceiling and dead neon: neon tubing, circuit boards (melt to copper, 10 an ingot), coin mechanisms (brass, 5 an ingot), plastic scrap (fuel); neon lamps (light 9) and glow bracelets, as prizes and by recipe. Plushes are cute (Level 974).
- **Safety:** stability 1.3 (lobbies 1.4, the Natatorium 1.35), a sanctuary, wanderers' camps in one lobby in four (the Megacolony). **Level 3999.1, the Neon Blackout:** one plan block in 14 past 65% of the radius, inside 48 blocks of failing neon: 14 °C, stability 0.15, the Threshold band with Smilers, Hounds and Partygoers; free prize cases and ticket piles.
- **Arcade Attendants** (plum or navy): behind the counters, stalls and desks while anyone is near; invulnerable; right-click for the way to a lobby (at a lobby's reception desk, the way to the nearest food court). Mall directories mark the nearest food court and lobby.
- **Light:** neon tubes (light 16 under the ceiling and galleries, and every six blocks across the lobbies' and food courts' ceilings), pillars (15, every ten blocks in lobbies and among the food courts' tables), wall tubes (13), base strips (12), signs (11–14): floors average about 10 in lobbies and food courts.

### Level 188: The Courtyard of Windows

One shared building: a dark courtyard of mossy lawns and a round wooden deck, walled in by a five-storey hotel with 160 courtyard windows, under a black sky.

- **The building** (88 × 58 blocks): five storeys of four blocks, a scissor stair to the roof (north-west corner), 32 courtyard windows a storey, inner and outer rooms furnished from one plan, corner suites, the lobby (locked front door, breakfast dispensers), dead lifts, housekeeping and the linen store, the roof with parapets and AC units; the courtyard's lawns, deck, hatch, benches, bollards and drain, and its one door (to the stair) under a green EXIT sign.
- **Windows:** each window's state is a function of the world and the hour (blinds down, glowing, up on a dark or lit room); twelve ground-storey windows show and lead to other places (two-way). Opening a blind from inside a room is being taken (one-way, fixed per window), after which the window shows where and the room seals for three in-game days (saved).
- **The Windows (Entity 2):** about one room in sixteen, moving each in-game day, never into an occupied room: a figure beckons within 6 blocks; within 2 for a second the arm grabs, holds, hurts and drags; two blows or 3.5 blocks frees you; six seconds at the glass is death. A stability drain near one.
- **Peripherals:** a shape at the screen's edge, gone when you turn toward it; −0.02 stability each.
- **Air:** courtyard 8 °C, rooms 21 °C, stair 15 °C, roof 6 °C; stability 1.05 in rooms, 0.95 in corridors, 0.85 in the courtyard, 0.8 on the roof; danger 0.45 (Skin-Stealers, Smilers in the dark); safe in a guest room with its door shut.
- **The guest book:** open on the lobby's reception desk; right-click the desk to read it.
- **Items:** the housekeeping keycard (opens rooms that are only locked, never sealed ones), cereal, juice boxes; wardrobes, minibars, carts, linen shelves and beds salvage to cloth, clothes, Almond Water, juice and crackers. The building itself (walls, floors, windows, doors, stairs, the deck and the courtyard) never breaks (as the lore has it, forcing its doors has always failed).

## Nine more places

Nine more regions lie beyond the rings, each reached only by thresholds (see the table above), and each with a handbook page that opens once you have been there. Level 73 lies to the north-north-west, the Basement to the south-south-west, Level 52 to the south-south-east and Level 31 to the west-north-west, close in; Level 120 far to the north-east, Level 15 far to the north-west, Level 23 far to the south-west, Level 14 far to the north-north-west and Level 47 far to the south-south-east, further still. Their ways in are rare, a quarter as common as the lore's own where they lead to a deeper level, and a walked way into a higher class has its M.E.G. placard. Old worlds get all nine and their ways in the parts nobody has reached yet. A tenth, Level 36 (the Airport), is built but experimental and not reachable in play yet; it is described below for completeness.

### Level 73: the Redlands

Class 5. One island of dark red ground in a black sea, under a full moon that never moves and now and then goes behind a cloud; cold (4 °C), and it drains you a little.

- **Getting in:** one way, from the Gloom in Level 9 (a rare patch of black murk that light does not reach: stay in it a minute or two, and you are warned), from the very deepest dark of Level 6 (rarer still), or from a patch of Level 14's floor that gives way. You arrive on the island with the Silver Castle in sight.
- **Getting out:** Coran, the castle's keeper, leads you out once you have slept a night under his roof and asked him (sneak and right-click him): he walks you round to a chained door in the north wall, and you come out in the Suburbs. One way. The castle's table feeds each wanderer once in twelve hours, and Coran leaves no carcass of what he kills.
- **The danger:** the whole island is hostile (Hounds in packs, Smilers, Death Rats, Skin-Stealers and more, all hunting until they die). Run for the castle and carry no light outside its walls.

### The Basement

Class 2. A basement far larger than any house: rooms of cinder block and pine panelling, furnace rooms, rec rooms, and then flooded passages (cold, 8 °C).

- **Getting in:** a rare patch of cracked floor in Levels 0, 1, 2, 4 or 5 gives way under you. The long fall hurts and does not kill, and it is one way.
- **Getting out:** climbing back up the crack, which takes a ladder or blocks to stand on and about sixteen blocks; you are hauled out into Level 0, and the crack is not behind you.
- **The danger:** the dead lie heaped in a few rooms and the smell builds until it chokes you (a hazmat hood slows it to a quarter); the flood's water makes you sick and is not safe to drink; and there is almost nothing to eat. Food is a quarter of a normal level's.

### Level 52: the Greenfield Campus

Class 1. School campuses standing apart on green hills under a blue sky that is the same at every hour; nothing lives here but the odd Faceling dressed as a teacher, which means no harm.

- **Getting in:** by a rare brick high school in the Endless City (go in by its steel doors), or by an EMERGENCY EXIT door in an office wall in Level 4. Two-way: walk out through the doors you came in by.
- **Getting out:** the same two doors. Other doors on the campuses only open onto rooms.
- **The danger:** none that moves. The level is a place to rest and to map, and to learn a long way from anything that hunts how little there is to eat: the snack machines never restock and few trees grow. Chalkboards give coloured chalk.

### Level 31: the Roller Rink

Class 0. A 1990s rink that goes on for ever, neon halls on dark carpet, muffled pop overhead, skates and laughter from above where nothing is (cool, 12 °C). Nothing hunts here.

- **Getting in:** a wooden door where no door should be in Level 2, 3 or 6 (rarer in 6), with faint pop music behind it. It opens in a rink's lobby, beside a wooden door that takes you back.
- **Getting out:** a revolving door in the front of a few lobbies, always to the same place: Level 9, 10 or 11, one way (the Coach marks the nearest on your map). Walk out of Skate Rental with a pair the Coach did not give you, or leave wearing his, and you noclip into Level 0 without them.
- **The danger:** staying. It is safe and warm, and the food court serves you free once every twelve hours, so nobody wants to leave.

### Level 36: the Airport (experimental)

*Not reachable in play in this version: its doors under an airplane sign in Levels 9 and 11 stay locked. What follows is how it plays once it opens.*

Class 1 on the lore's scale, but entered only from deep levels, so its food is thin (x0.35). An endless terminal, empty and spotless, where nobody sleeps and your Rest stays where it was.

- **Getting in:** most come in like luggage, on the baggage carousel in the claim hall; or by a door under an airplane sign in the wall of a street in the Suburbs or the Endless City, which opens in the same hall and shuts behind you into a door back.
- **Getting out:** a flight. A gate's screen names its level (the city, the Suburbs, the Poolrooms, Level 3999, Level 188 or Level 10's fields), and boarding opens about a hundred seconds before it goes; the flight takes 70, one way, to the same place every time. Or turn on a restroom sink, put your head under, and come up in the Poolrooms.
- **The danger:** the dark. Deeper in, whole wings and the back of house are blacked out, and only there, and rarely, something waits. Be in the cabin before the doors close.

### Level 120: Broken Servos

Class 2. Server rooms in clusters, racks ripped apart, wallpaper and rotting boards, every light smashed. Pitch dark.

- **Getting in:** in Level 4, a very rare grey steel door marked SERVER ROOM with a cold green light under it and a placard beside it. It opens on a server room here and takes you back.
- **Getting out:** a steel door in the wall of a server room (look low for the warm light under it), or in a Pitch-Black Hallway, opens on Level 4, one way.
- **The danger:** the dark and dying. Anyone who dies here gets up again as a Misglitch where they fell, guarding what they dropped, and its static is your only warning; and a runner trips on the cables in the Pitch-Black Hallways.

### Level 15: the Futuristic Halls

Class 1. Clean white halls and a hum that never stops, labs and dormitories and dead machines; no one is alive and nothing is out to get you, but every way out is one way and none is marked.

- **Getting in:** a rare white wall of the level's own panels at the edge of a Level 10 field, with one small reinforced door; or a door in Level 3 that opens on it. One way: you arrive in a main hall beside a reinforced door that does not open.
- **Getting out:** very few ways, about one block of halls in twenty-five, so the nearest is usually a few hundred blocks off and inside a room: most often the ESCAPE panel in a control room (it opens a security gateway to Level 3); more rarely a pane of orange glass in a machine room (a fall to a street of Level 11) or an office out of place with a stair down (Level 4); and, very rarely, a door in a medical bay marked MEDICAL CENTER (Level 14). A wanderer's note read here can mark the nearest way out on your map, and the M.E.G. notice about the ESCAPE panels the nearest one that works. The star door in the far machine room does not open.
- **The danger:** the dark squares. About one square in six the power is out; the machines stop, the air goes stale, and it wears on your stability. Stay in the light and never rest there.

### Level 23: the Petrified Garden

Class 4. A forest of stone trees under a lid of leaves, with a few holes through which a star that never moves shines (mild, 17 °C); it drains you slowly.

- **Getting in:** a huge hollow green-barked tree growing up through the Poolrooms' tiles (climb in), or a green giant of the Adderwood. You climb out of a hollow trunk and no tree behind you goes back.
- **Getting out:** the hollow tree at Base Seedling, the wanderers' camp, which comes out in the Poolrooms and brings you back; or the well in the bed of the Heart of Water's pool, which comes out in Level 7's open sea, one way. The Garden's clean water is the pool and Base Seedling's spring.
- **The danger:** keep quiet. The buried sentries (faces in the bark at head height) scream like chainsaws if you say "it's only a matter of time" near one, loud enough to hurt anyone close, and what hunts the ruins is worse.

### Level 14: the Hospital

Class 4. A hospital that never ends: dark halls, wards and surgical suites, a heavy smell of antiseptic, footsteps and whispering with nobody there.

- **Getting in:** a very rare grey EMERGENCY EXIT door (a green running man over it, a smell of antiseptic) in a Level 0 wall, or a door in a Level 15 medical bay marked MEDICAL CENTER. You arrive in a reception room whose door never lets you back in, so strip its desk first.
- **Getting out:** all one way, and rare: a futuristic door to Level 15, a red exit door to Level !, and a floor that gives way over the Redlands. Surgery doors can be pried open.
- **The danger:** the Hunter, who was once a patient, and what the air does in a contaminated room (a hazmat suit takes three quarters off it). Never meet its eyes; when the air turns cold and smoky, go.

### Level 47: the Adderwood

Class 3. An old-growth forest under a fog that lifts each night for a full moon much nearer than ours (cool, 11 °C), where what you are not looking at may not be where you left it. A bare trail winds through it, past stone posts with a snake cut into them. The snakes are sacred.

- **Getting in:** very rarely, an ancient dead tree, hollow and mossy, at the edge of a Level 10 field. Step into its hollow. One way.
- **Getting out:** some of the Adderwood's own dead hollows put you out in Level 10, beside its dead tree; a green giant, a huge hollow tree of green bark, puts you out in the Petrified Garden. One way each.
- **The danger:** harm no snake, or the Great Old Adder comes for you. At night packs of Black Shucks come out: climb the tallest tree you can and wait for the dawn. The bulls and the cows with calves among the elk charge.
