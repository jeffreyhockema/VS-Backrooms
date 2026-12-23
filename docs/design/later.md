# Ideas parked for later

Player suggestions and design questions that fit the mod but were not taken up yet, with why and what was weighed. Each
can be picked up as its own piece of work.

## Getting back to places you know (fast travel, home recall)

Raised by MeGustaSkibidi (ModDB, 2026-12): once a base is set up, most travel is walking the same known routes back to a
level for one resource, which becomes a chore. The point is accepted; how to answer it is not decided.

- The design so far: there is no fast travel. Thresholds are fixed links, every way back is a real route, and the
  waypoints the map keeps are the help given. A temporal gear moves where you wake, not where you are.
- Options weighed (2026-12-12): a home-recall item (a consumable that takes you to your bed, with a cost, a warm-up or a
  danger, so it is not free), shortcuts that open once a route has been walked often, or nothing beyond better
  waypoints. A recall item is about one to two days of work and touches progression (the depth gate, the scarcity of
  what deep levels give, the 0.800 escape arc's attention clock), so it wants a decision first.

## Level 5's rooms

Raised by MeGustaSkibidi: Level 5 is the dullest level once its rigid grid is learned (a tile grid, the same rooms).
Hotel pools, banquet halls or more in its lobbies and dining rooms were suggested. Changing its generator needs a new
layout version (new chunks only), so it is medium to large work; not now (the user, 2026-12-12).

## Sprinklers watering crops

Raised by MeGustaSkibidi: a pulled fire alarm's sprinklers wet the area for 25 seconds and put out fires, but do not
water farmland. About 20 lines (moisten farmland within the spray's radius); a niche gain, left for later.

## Suburbs porch houses without laundry or medicine cabinet

From layout version 14, a single-storey porch house in the Suburbs has no washer and no medicine cabinet. In
`PlanHouse` (`src/Worldgen/WorldLayout.Level9.cs`) a porch house has `v0 = 8` and `v1 = 17`, so `mid + 4` (`mid = v0 + 5`)
is the outside back wall, and `Put` does nothing on a tile that is not floor. About 15 % of the Porch-plan town houses are
affected. Fix, behind the next layout version (21): place both on a floor row the short plan has (for example
`Math.Min(mid + 4, v1 - 1)` for the cabinet, and for the laundry a free tile that is neither the bath nor a doorway).
Released layouts (up to 20) stay as they are.
