# [CP] Bulk Processing - in-game test list

Also published as a tickable page: https://claude.ai/artifact/ApQ57hU5s11vbtThcsFm6i - same 90 items, with pass/fail and notes that save as you go.

Nothing in this pack has been run in a real game yet. Everything below has been verified
against the game's own `Data/Machines`, `Data/Objects`, `Data/CraftingRecipes` and
`Data/Shops` by script, so the numbers are transcribed rather than remembered - but a
static audit cannot tell you what the game actually does with them.

Tick as you go. If a number is wrong, the number here is what the pack intends, so a
mismatch is a bug in the pack, not in the list.

**All expected values assume the Copper tier and every option at its default**:
capacity 10, `IngredientScale` 1, `PriceScale` 1, `RequireBars` true,
`PreserveQuality` true, all four speeds 1, all `Age*` true except `AgeAgedRoe`.

Capacity ladder, for scaling any of this to another tier:

| machine | Copper | Iron | Gold | Iridium | with `RespectStackLimit` off |
|---|---|---|---|---|---|
| nine of the fourteen | 10 | 25 | 50 | 100 | unchanged |
| Mayonnaise Machine | 10 | 25 | 50 | **99** | 100 |
| Bait Maker | 10 | 25 | 50 | **99** | 100 |
| Charcoal Kiln | 10 | 25 | 50 | **99** | 100 |
| Wood Chipper | **5** | **15** | **30** | **49** | 10 / 25 / 50 / 100 |
| Heavy Furnace | 2 | 5 | 10 | 20 | 10 / 25 / 50 / 100 |

`RespectStackLimit` defaults to ON, and the four trimmed machines are the ones where a
full load or its output would otherwise pass the 999 an inventory slot holds - the game
clamps the slot and loses the surplus. Each number is the largest capacity that keeps both
sides inside a stack. The Wood Chipper is 49 because its rare branch returns up to 20 wood
per load; the other three move 10 items per load, so 99.

The Heavy Furnace's clamped ladder is tighter than the stack limit alone needs: it puts
the machine's output on the same scale as every other machine's tier, so an iridium one
turns 500 ore into 100 bars like everything else. With the limit off it runs the standard
ladder and becomes super-bulk smelting - 2,500 ore in, 500 to 600 bars out - which needs a
stack limit of 2,500 rather than merely 1,000 to be usable.

**If you only have time for ten:** 20, 24, 27, 31, 36, 44, 46, 56, 64, 68.

---

## A. Does it load at all

- [ ] **1.** SMAPI log has no errors or warnings from `Epsilon.BulkProcessing`.
- [ ] **2.** `patch summary` in the SMAPI console lists every patch as applied, with no
      "errors" section. Expect 56 machines, 56 big craftables, 52 recipes, 108 shop
      entries, 56 sprite loads and 20 second-frame edits.
- [ ] **3.** GMCM shows the mod with all 40 options, four sections (Machines, Appearance,
      Difficulty, Behavior) plus the cask's 15 `Age*` toggles, and every label and
      description reads properly rather than showing a raw i18n key.
- [ ] **4.** Nothing about vanilla machines has changed: an ordinary Furnace still takes
      5 copper ore and 1 coal for 1 bar in 30 minutes.

## B. Buying and crafting

Copper tier, defaults. Prices are the machine itself; the recipe scroll is 1/50th of it.

| machine | vendor | price | recipe |
|---|---|---|---|
| Cask | Robin | 8,500 | Wood x200, Hardwood x10, Copper Bar x5 |
| Keg | Gus | 42,000 | Wood x300, Oak Resin x10, Copper Bar x15, Iron Bar x10 |
| Preserves Jar | Gus | 33,000 | Wood x500, Stone x400, Coal x80, Copper Bar x5 |
| Furnace | Clint | 18,000 | Copper Ore x200, Stone x250, Copper Bar x5 |
| Heavy Furnace | Clint | 16,400 | Copper Ore x80, Stone x200, Copper Bar x2, Iron Bar x6 |
| Wood Chipper | Robin | 10,000 | (purchase only) |
| Charcoal Kiln | Clint | 19,000 | Wood x200, Copper Bar x25 |
| Bait Maker | Willy | 79,000 | Coral x30, Sea Urchin x10, Copper Bar x5, Iron Bar x30 |
| Cheese Press | Pierre | 42,000 | Wood x450, Stone x450, Hardwood x100, Copper Bar x15 |
| Mayonnaise Machine | Pierre | 20,000 | Wood x150, Stone x150, Earth Crystal x10, Copper Bar x15 |
| Oil Maker | Gus | 83,000 | Slime x500, Hardwood x200, Copper Bar x5, Gold Bar x10 |
| Dehydrator | Pierre | 23,000 | Wood x300, Clay x20, Fire Quartz x10, Copper Bar x5 |
| Fish Smoker | Willy | 68,500 | Hardwood x100, Sea Jelly x10, River Jelly x10, Cave Jelly x10, Copper Bar x5 |
| Loom | Robin | 28,000 | Wood x600, Fiber x300, Pine Tar x10, Copper Bar x5 |

- [ ] **5.** Each of the 14 appears in the shop above, at that price, in all four tiers.
- [ ] **6.** The recipe scroll appears beside each one at 1/50th the price (Copper Furnace
      360g, Copper Cask 170g).
- [ ] **7.** The gate works: a save that has NOT learned the vanilla Furnace recipe sees
      no bulk Furnaces in Clint's stock at all. Same shape for the other twelve craftables.
- [ ] **8.** **Buying the recipe scroll actually teaches the recipe** and the machine then
      appears in the crafting menu. This is the one I am least sure of - the unlock field
      in `Data/CraftingRecipes` is "none" because these are shop-taught rather than
      skill-taught, and whether a purchased scroll overrides that is untested.
- [ ] **9.** The crafting recipe asks for exactly the ingredients above, and crafting one
      consumes them.
- [ ] **10.** Wood Chipper has no crafting recipe and is not in the crafting menu at any
      tier, matching vanilla.
- [ ] **11.** Wood Chipper is absent from Robin's stock before winter of year 1, and
      present from then on.
- [ ] **12.** Each machine can be placed indoors and outdoors, and picks up again with a
      pickaxe without losing its contents.

## C. One run per machine

Load the stated input (you need the whole count in one stack, or in hand), and check the
output count and the time. Times are vanilla's and are NOT scaled by capacity - a copper
furnace makes 10 bars in the same 30 minutes a vanilla one makes 1.

- [ ] **13.** **Furnace**: 50 Copper Ore + 10 Coal -> 10 Copper Bar, 30 min. The coal is
      charged per operation and scaled, so it is 10 coal, not 1.
- [ ] **14.** Furnace, the other seven rules: 50 Iron Ore -> 10 Iron Bar (120 min);
      50 Gold Ore -> 10 Gold Bar (300 min); 50 Iridium Ore -> 10 Iridium Bar (480 min);
      50 Radioactive Ore -> 10 Radioactive Bar (560 min); 10 Quartz -> 10 Refined Quartz
      (90 min); 10 Fire Quartz -> **30** Refined Quartz (90 min); 10 Bouquet -> 10 Wilted
      Bouquet (10 min).
- [ ] **15.** **Heavy Furnace** (capacity 2): 50 Copper Ore + 6 Coal -> **10 to 12**
      Copper Bar, 30 min. Vanilla's rule is MinStack 5 / MaxStack 6, so the spread is
      vanilla's and the roll happens once for the batch.
- [ ] **16.** Heavy Furnace Bouquet rule: 2 Bouquet -> 2 Wilted Bouquet. This rule is 1:1
      in vanilla where the ore rules are 5:1, which is why the capacity ladder was shrunk
      rather than a divisor applied.
- [ ] **17.** **Charcoal Kiln**: 100 Wood -> 10 Coal, 30 min.
- [ ] **18.** **Wood Chipper**: 10 Hardwood -> 50 to 100 Wood, 180 min. About one load in
      ten gives 150 to 200 instead, and about one in fifty gives 10 Maple Syrup + 10 Oak
      Resin + 10 Pine Tar. The roll is once per load, not per item, so a bulk chipper is
      lumpier than ten small ones, not more generous.
- [ ] **19.** Wood Chipper: 10 Driftwood -> 50 to 100 Wood, 180 min.
- [ ] **20.** **Mayonnaise Machine**: 10 Egg -> 10 Mayonnaise, 180 min.
- [ ] **21.** Mayonnaise Machine, the other rules: 10 Duck Egg -> 10 Duck Mayonnaise;
      10 Void Egg -> 10 Void Mayonnaise; 10 Dinosaur Egg -> 10 Dinosaur Mayonnaise;
      10 Ostrich Egg -> **100** Mayonnaise. All 180 min.
- [ ] **22.** **Cheese Press**: 10 Milk -> 10 Cheese, 200 min. 10 Goat Milk -> 10 Goat
      Cheese, 200 min.
- [ ] **23.** **Loom**: 10 Wool -> 10 Cloth, 240 min.
- [ ] **24.** **Keg**: 10 of any fruit -> 10 of that Wine, 10,000 min (just under 7 days).
- [ ] **25.** Keg, the other rules: 10 Wheat -> 10 Beer (1,750 min); 10 Hops -> 10 Pale
      Ale (2,250 min); 10 Tea Leaves -> 10 Green Tea (180 min); **50** Coffee Bean -> 10
      Coffee (120 min); 10 Honey -> 10 Mead (600 min); 10 Rice -> **20** Vinegar (600 min);
      10 of a vegetable -> 10 of that Juice (6,000 min).
- [ ] **26.** **Preserves Jar**: 10 of any fruit -> 10 of that Jelly, 4,000 min.
      10 of a vegetable -> 10 of that Pickles, 4,000 min.
- [ ] **27.** Preserves Jar, roe ordering: 10 **Sturgeon** Roe -> 10 Caviar (6,000 min),
      while 10 roe of any other fish -> 10 Aged Roe of that fish (4,000 min). Vanilla
      tells them apart by a context tag on the sturgeon rule, which sits first in the
      list, so this is a rule-order test as much as a recipe test.
- [ ] **28.** **Oil Maker**: 10 Sunflower -> 10 Oil (60 min); 10 Corn -> 10 Oil
      (1,000 min); 10 Sunflower Seeds -> 10 Oil (3,200 min); 10 Truffle -> 10 Truffle Oil
      (360 min).
- [ ] **29.** **Dehydrator**: 50 Grape -> 10 Raisins, ready next morning. 50 of any other
      fruit -> 10 Dried Fruit of it. 50 of an edible mushroom -> 10 Dried Mushrooms.
- [ ] **30.** **Fish Smoker**: 10 of a fish + 10 Coal -> 10 Smoked (that fish), 50 min.
- [ ] **31.** **Bait Maker**: 10 of a fish -> 50 to 100 Bait of that fish, 10 min.
- [ ] **32.** **Cask**: 10 Wine, 14 days -> 10 silver Wine. (The full ladder is section E.)
- [ ] **33.** A partial load is refused with the pack's own message naming the count -
      put 5 items into a copper machine and expect "needs 10", not silence and not a
      single-item operation.
- [ ] **34.** A larger stack takes only what it needs: 15 eggs into a copper Mayonnaise
      Machine consumes 10 and leaves 5.

## D. Quality in, quality out (new, `PreserveQuality` on)

This is the newest feature and the least exercised. Everything here is a change from
vanilla.

- [ ] **35.** 10 **gold** Milk -> 10 **gold** Cheese. (Vanilla would give normal.)
- [ ] **36.** 10 **gold** Grapes -> 10 **gold** Wine from a keg. This is the single
      biggest behavioral change in the pack, because of what it does to the cask - see 44.
- [ ] **37.** 10 gold fruit -> 10 gold Jelly from a jar.
- [ ] **38.** 10 **silver** Egg -> 10 **silver** Mayonnaise.
- [ ] **39.** 10 **normal** Large Egg -> **20 normal** Mayonnaise. Vanilla gives 10 gold.
- [ ] **40.** 10 **gold** Large Egg -> **20 gold** Mayonnaise.
- [ ] **41.** 10 **normal** Large Milk -> **20 normal** Cheese. Same for Large Goat Milk
      and Goat Cheese.
- [ ] **42.** 10 **normal** Golden Egg -> **30 normal** Mayonnaise. Vanilla gives 30 gold,
      so this one is a loss below gold input and a gain above it - deliberate, so that
      golden eggs behave like the third size tier rather than a special case.
- [ ] **43.** 10 **gold** Golden Egg -> **30 gold** Mayonnaise.
- [ ] **44.** 10 **silver** Wool -> exactly **10 silver** Cloth, 240 min. Never 20. The
      loom's roll for a double stack is gone with the option on, replaced by quality,
      which also removes an all-or-nothing coin flip over a whole batch.
- [ ] **45.** 10 gold Ostrich Egg -> 100 gold Mayonnaise. Vanilla already copies quality
      here, so this must be unchanged in both settings.
- [ ] **46.** 10 gold fish -> 10 gold Smoked Fish. Also vanilla's own behavior, carried
      inside the item query rather than by a field, so it must survive the toggle both ways.
- [ ] **47.** Quality carries on machines where nothing has quality today, so there is
      nothing to see unless another mod adds it - but confirm a normal input still gives a
      normal output on the Furnace, Charcoal Kiln, Wood Chipper, Bait Maker, Oil Maker and
      Dehydrator, rather than anything odd.

## D2. `PreserveQuality` turned off must be exactly vanilla

Set it false, restart, and check the four that changed shape. This is the state the audit
compares to vanilla field for field, so a failure here means the pack and the audit
disagree about what vanilla is.

- [ ] **48.** 10 gold Milk -> 10 **normal** Cheese.
- [ ] **49.** 10 Large Milk -> **10 gold** Cheese. Same for Large Goat Milk.
- [ ] **50.** 10 gold Large Egg -> **10 gold** Mayonnaise.
- [ ] **51.** 10 Golden Egg -> **30 gold** Mayonnaise, whatever the egg's quality.
- [ ] **52.** 10 Wool -> 10 **or** 20 Cloth, decided by one roll for the batch, with the
      chance rising with the wool's quality. Iridium wool should always give 20.
- [ ] **53.** 10 gold Grapes -> 10 **normal** Wine.
- [ ] **54.** The toggle works mid-save, both ways, without needing a new game.

## E. The cask, and what quality wine does to it

Cask rules are gated on the quality that goes IN: the silver rule takes normal, the gold
rule takes silver, the iridium rule takes gold. That is vanilla's design and this pack
keeps it, which is why a quality-preserving keg changes the cask so much.

- [ ] **55.** Normal Wine: 14 days -> silver, 14 more -> gold, 28 more -> iridium.
      56 days in total.
- [ ] **56.** **Gold** Wine straight from a keg goes into the cask and matches the
      **iridium** rule directly: 28 days, one cycle, out comes iridium Wine. Two thirds of
      the ladder skipped. Intended, and the thing most worth watching.
- [ ] **57.** **Iridium** Wine is not accepted by the cask at all - no rule matches
      quality 4. Expect it to refuse the item rather than take it and sit there.
- [ ] **58.** Cheese ages 3.5 / 3.5 / 7 days; Beer, Mead, Caviar and Aged Roe 7 / 7 / 14;
      Jelly, Juice and Pickles 8 / 8 / 16; Vinegar 5 / 5 / 10; Pale Ale 8.43 / 8.43 /
      16.86 (12,140 minutes, which is vanilla's 1.66x rate rounded to the clock's
      10-minute step); Wine 14 / 14 / 28.
- [ ] **59.** The output keeps its own name and price: aged Starfruit Wine is still
      Starfruit Wine at Starfruit prices, not generic Wine.
- [ ] **60.** **Coffee** ages, 3.5 / 3.5 / 7 days. Six of the cask's 48 rules are for
      Coffee and Green Tea, which vanilla's cask does not accept at all, and none of them
      has ever run.
- [ ] **61.** **Green Tea** ages, 3.5 / 3.5 / 7 days.
- [ ] **62.** **Wild** Honey (foraged with no flower nearby, preserve id -1) ages and
      keeps its name. If it comes out as something else, the fix is a rule above the honey
      rule matching it specifically - there is a note in `includes/cask.json`.
- [ ] **63.** Aged Roe does NOT age by default (`AgeAgedRoe` is the one `Age*` toggle that
      starts false); set it true and it ages 7 / 7 / 14.
- [ ] **64.** Turning off one `Age*` toggle removes exactly that product's three rules and
      leaves the rest working: set `AgeWine` false and the cask should refuse wine while
      still taking cheese.

## F. Config options

- [ ] **65.** `IngredientScale` 2: Copper Furnace recipe becomes Copper Ore x400, Stone
      x500, Copper Bar x10, and its price 36,000. `IngredientScale` 0.5: Copper Ore x100,
      Stone x125, Copper Bar x2, price 8,700. (8,700 rather than 9,000 because the bar
      count rounds 2.5 down to 2.)
- [ ] **66.** `PriceScale` 2: Copper Furnace costs 36,000 but the recipe ingredients are
      unchanged.
- [ ] **67.** `RequireBars` false: the bar line disappears from every recipe and the
      Copper Furnace drops to 15,000.
- [ ] **68.** `ProcessingSpeed` 2 halves every time in section C except the Dehydrator -
      furnace copper 15 min, loom 120 min. `ProcessingSpeed` 0.25 quadruples them.
- [ ] **69.** `BrewingSpeed` 2 halves keg times (wine 5,000 min); `PreservingSpeed` 2
      halves jar times (jelly 2,000 min); `AgingSpeed` 2 halves cask times (wine to silver
      in 7 days). Each should affect only its own machine.
- [ ] **70.** **The Dehydrator is unaffected by `ProcessingSpeed`**, even at 16. Vanilla
      uses a whole-day timer rather than minutes, so there is nothing for the multiplier
      to divide and it always finishes next morning. Confirm that is what happens rather
      than something strange.
- [ ] **71.** Each `Enable*` toggle set false removes all four tiers of that machine from
      shops and crafting, and the other thirteen keep working.
- [ ] **72.** Options survive a restart and a save reload, and changing one mid-save takes
      effect (Content Patcher reloads on config change).

## G. Sprites

- [ ] **73.** All 56 machines use their own art, at all four tiers, placed and in inventory.
- [ ] **74.** `CaskArt` switches between Stock, Taiyokun and Vivid; `KegArt` and `JarArt`
      between Stock and Vivid. Switching mid-save repaints placed machines.
- [ ] **75.** The second frame animates while working on the **Furnace, Heavy Furnace,
      Charcoal Kiln and Fish Smoker** - 20 edits in total, one per tier. The sheet is
      grown downward to 16x64 by Content Patcher rather than shipped that way, so a
      failure here looks like a smear or the wrong half of the image.
- [ ] **76.** The **Loom** shows its second frame when READY rather than while working,
      matching vanilla.
- [ ] **77.** The Furnace, Heavy Furnace and Fish Smoker glow while working - visible at
      night or indoors. The color is vanilla's own `DarkCyan` at radius 1.5, which looks
      warm in game because of how the lighting layer works, so "orange" is correct and
      "cyan" is a bug.
- [ ] **78.** The other nine machines, which have no second frame, do not flicker or show
      a blank frame while working.

## H. Edge cases

- [x] **79.** **The over-999 test - ANSWERED 2026-11-25, and it is the bad outcome.**
      Iridium Mayonnaise Machine, 100 Ostrich Eggs -> a 1,000 stack, but the output slot
      holds 999 and the last item is lost. The same through Automate, which can only take
      999 out of the slot either. No splitting, no oversized stack. So every output stack
      over 999 in this pack is item loss - see group J.
- [ ] **80.** Iridium Charcoal Kiln takes 990 Wood (capacity 99) and gives 99 Coal.
- [ ] **81.** Nothing scales past a reasonable load: an Iridium Keg wants 100 fruit, which
      fits one slot.

## I. Automate (if installed)

The cask was deliberately left as 48 separate rules partly because of Automate, so these
matter more than they look.

- [ ] **82.** Automate picks up all 56 machines, loads them from a chest and collects from
      them.
- [ ] **83.** **The cask chain terminates.** Wine goes in, ages, and Automate does not
      loop it back in forever: the cask's rules accept input quality 0, 1 and 2 only, so
      iridium output matches nothing and the chain stops on its own. With
      `PreserveQuality` on and a keg feeding it, gold wine enters at the iridium rule and
      the chain is one step shorter, which is the case worth watching.
- [ ] **84.** Automate does not drain a machine mid-operation or double-charge the coal on
      the Furnace, Heavy Furnace or Fish Smoker.

## J. The stack limit option

`RespectStackLimit`, added 2026-11-25 after 79 and the stack-size mod test. On, nothing
can exceed a 999 stack. Off, every machine runs the full ladder and the player is expected
to have raised the limit with another mod. None of it has been run.

### With the option ON (the default)

- [ ] **85.** **Iridium Mayonnaise Machine** holds **99**: 99 Ostrich Eggs -> **990**
      Mayonnaise, all of it collectable. This is the machine that proved the clamp, so it
      is the one that proves the fix.
- [ ] **86.** **Iridium Bait Maker** holds **99**: 99 fish -> 495 to 990 Bait.
- [ ] **87.** **Iridium Charcoal Kiln** holds **99**: 990 Wood -> 99 Coal. Unchanged from
      before the option existed; it was already trimmed for its input side.
- [ ] **88.** **Wood Chipper** holds **5 / 15 / 30 / 49**. At iridium, 49 Hardwood -> 245
      to 490 Wood, or 735 to 980 on the 10% branch. Nothing over 999.
- [ ] **89.** The tooltips show the trimmed numbers and explain them - the iridium
      mayonnaise machine should read "Whips 99 loads at a time" followed by "Trimmed a
      little below the round number so a full load, and everything it produces, fits in a
      single stack."
- [ ] **90.** Prices and recipes follow the smaller capacity, since both are derived from
      it: the copper Wood Chipper at capacity 5 should cost 5,000g rather than 10,000g, and
      the iridium Mayonnaise Machine should ask for 99 Earth Crystal rather than 100.
- [ ] **96.** **Heavy Furnace** holds 2 / 5 / 10 / 20, and its tooltip quotes BARS rather
      than loads - the copper one should read "Smelts 10 bars at a time from 50 ore", not
      2 bars. Its four tooltips were wrong until 2026-11-25, so this is a regression test
      as much as a feature test.

### With the option OFF

Needs a stack-size mod, or these lose items by design.

- [ ] **91.** **Iridium Mayonnaise Machine** holds 100 again: 100 Ostrich Eggs -> a full
      **1,000** Mayonnaise, which with the stack limit raised is collectable in one go.
- [ ] **92.** **Iridium Wood Chipper** holds 100: up to **2,000** Wood on the rare branch.
      The largest single output in the pack.
- [ ] **93.** **Iridium Charcoal Kiln** wants **1,000 Wood in one load**, which cannot be
      filled by hand at a 999 limit at all. Expect to need the stack mod or Automate.
- [ ] **94.** The tooltips show the full numbers and drop the trimmed-number sentence.
- [ ] **95.** Toggling the option mid-save changes both the capacities and the tooltips
      without a new game, and placed machines pick up the new capacity.
- [ ] **97.** **Heavy Furnace runs 10 / 25 / 50 / 100** - super-bulk smelting. The iridium
      tier takes **2,500 ore** in one load and returns 500 to 600 bars for 300 coal; the
      gold tier takes 1,250. Both need a stack limit above 999 to fill by hand at all, and
      the iridium fire quartz rule returns up to 2,000 refined quartz, so a limit of 2,500
      is what makes this state fully usable.
- [ ] **98.** The Heavy Furnace tooltip switches to the other wording: "Five times what
      any other machine of its tier manages", with the bar count five times the capacity -
      500 bars from 2,500 ore at iridium.

---

## Known gaps in this list

- The 56 machines are not individually exercised. Section C covers one tier of each kind;
  the other three tiers differ only by the capacity multiplier, which the audit checks
  arithmetically across 64 config combinations.
- Multiplayer is untested and not covered here.
- Nothing here tests another mod's custom items flowing through these machines.
