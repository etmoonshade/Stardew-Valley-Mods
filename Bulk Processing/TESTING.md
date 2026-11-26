# Bulk Processing (C#) - in-game test list

Rewritten for the C# build. The Content Patcher version's list is in git history at
`0b047b5` if it is ever needed; roughly a third of it tested things that no longer exist
(Include entries, `HasFile` fallbacks, token expansion) and another third is unchanged.

**Status key**

- `[ ]` not tested
- `[x]` confirmed, with a note saying when and how
- `[!]` tested and FAILED, with the finding

Everything is at default config unless an item says otherwise. Numbers are continuous so
they can be quoted; section letters are just for navigation.

**What the build is**

Fourteen machine kinds x four tiers = 56 machines. 52 recipes (the Wood Chipper is
purchase-only in vanilla, so it has none), 108 shop entries, 76 sprite files in the
default art style, and three machines with alternative artwork.

---

## A. Loading

- [x] **1.** No errors or warnings from `Epsilon.BulkProcessing` in the SMAPI log.
      *Confirmed 2026-11-25: an 85,000-line log with SVE, Free Love, Farm Rearranger,
      Skill Rings and a dozen Content Patcher packs editing the same assets produced zero
      ERROR or WARN lines from this mod.*
- [x] **2.** One DEBUG line names every machine that loaded.
      *Confirmed 2026-11-25: `Loaded 14 machines: BaitMaker, Cask, CharcoalKiln,
      CheesePress, Dehydrator, FishSmoker, Furnace, HeavyFurnace, Keg, Loom,
      MayonnaiseMachine, OilMaker, PreservesJar, WoodChipper.`*
- [x] **3.** No "API instance with a non-public type" warning.
      *Confirmed 2026-11-25: absent from the log after the fix in `4a1921c`.*
- [ ] **4.** A DEBUG line reports the shop stock: `Stocked 56 machines and 52 recipes
      across the shops.` **Not at startup.** The game loads `Data/Shops` lazily, the first
      time a shop is opened, so this can be minutes into a session - in the 2026-11-25 log
      the other three assets were edited at 19:43:10 and Data/Shops at 19:47:27. Open any
      shop to make it appear. The counts should be exactly those: 14 kinds x 4 tiers, and
      13 x 4 recipes because the Wood Chipper is purchase-only in vanilla.
- [x] **5.** GMCM shows five clickable sub-pages rather than one scroll: Machine Toggles,
      Appearance, Difficulty, Machine Speed, Cask Products.
      *Confirmed 2026-11-25.*
- [ ] **6.** Every GMCM label and description reads as English prose, not a raw i18n key.
- [ ] **7.** Nothing about vanilla machines changed: an ordinary Furnace still takes 5
      copper ore and 1 coal for 1 bar in 30 minutes.

## B. Buying and crafting

- [x] **8.** With the vanilla recipe NOT known, no bulk version appears in the shop.
      *Confirmed 2026-11-25: Clint and Robin both showed nothing with neither recipe
      unlocked. This is the gate working, and it is the more important half of it.*
- [x] **9.** With the vanilla recipe known, the bulk versions appear.
      *Confirmed 2026-11-25: Robin's and Clint's stock both correct for what was
      unlocked.*
- [ ] **10.** Each machine appears TWICE - the machine and its recipe - except the Wood
      Chipper, which has no recipe entry.
- [ ] **11.** Prices across tiers are in exact ratio **1 : 2.5 : 5 : 10**, matching the
      capacity ladder.
- [ ] **12.** Each recipe costs exactly 1/50th of its machine.
- [ ] **13.** Wood Chipper prices are exactly **10,000 / 25,000 / 50,000 / 100,000**. It
      is priced at a flat 1,000g per unit of capacity rather than from materials, so these
      are checkable without knowing any item values.
- [ ] **14.** The Wood Chipper is gated on `ANY "YEAR 2" "SEASON winter"` - absent before
      winter of year one, present from then on.
- [ ] **15.** Crafting a machine consumes exactly what the recipe lists.
- [ ] **16.** The Keg recipe shows copper and iron bars folded into single entries, not
      listed twice. Vanilla's keg recipe already contains both, and the tier bar is added
      to the existing count.
- [ ] **17.** Vendors are: Clint (Furnace, Heavy Furnace, Charcoal Kiln), Robin (Cask,
      Loom, Wood Chipper), Gus (Keg, Preserves Jar, Oil Maker), Pierre (Cheese Press,
      Mayonnaise Machine, Dehydrator), Willy (Bait Maker, Fish Smoker).

## C. One run per machine

One tier of each kind is enough; the other three differ only by the capacity multiplier.
For each: the tooltip's number is what it actually accepts, and the output is that number.

- [ ] **18.** Furnace: ore in, bars out, one coal per unit of capacity.
- [ ] **19.** Heavy Furnace: **the ladder is 2 / 5 / 10 / 20**, not 10 / 25 / 50 / 100,
      because vanilla's heavy furnace is already a 5x furnace. Its tooltip quotes ORE
      (five times capacity), not bars - check the two agree.
- [ ] **20.** Charcoal Kiln: ten wood per coal, so ten times capacity goes in.
- [ ] **21.** Bait Maker.
- [ ] **22.** Cheese Press, and it increments both CheeseMade and GoatCheeseMade (those
      come from vanilla's own entry, inherited rather than restated).
- [ ] **23.** Mayonnaise Machine.
- [ ] **24.** Oil Maker.
- [ ] **25.** Dehydrator: finishes next morning however much is in it.
- [ ] **26.** Fish Smoker.
- [ ] **27.** Loom.
- [ ] **28.** Wood Chipper: the rare rule fires on a 2% roll per OPERATION, not per item,
      so a bulk chipper is lumpier rather than more generous.
- [x] **29.** Keg.
      *Confirmed 2026-11-25.*
- [x] **30.** Preserves Jar, including roe to caviar.
      *Confirmed 2026-11-25.*
- [x] **31.** Cask.
      *Confirmed 2026-11-25, aging jelly.*

## D. Quality in, quality out (`PreserveQuality` on, the default)

- [ ] **32.** Gold input gives gold output on an ordinary machine.
- [ ] **33.** Mixed-quality stacks behave sanely rather than erroring.
- [ ] **34.** **Large Egg** gives TWO mayonnaise at the input's own quality, where vanilla
      gives one gold one. The reward became quantity so that it stops fighting quality.
- [ ] **35.** **Large Milk** likewise, two cheese at input quality.
- [ ] **36.** **Golden Egg** gives THREE at the input's own quality - vanilla's own data
      already says `MinStack: 3`, so only the fixed gold quality changed. Note the
      crossover: at gold input this matches vanilla, below it you trade quality for
      quantity, above it you gain.
- [ ] **37.** The Fish Smoker still passes quality through via its own item query, not via
      our flag - it is one of only two places vanilla does this.

## E. `PreserveQuality` off must be exactly vanilla

- [ ] **38.** Outputs come out at normal quality regardless of input.
- [ ] **39.** Large Egg goes back to ONE gold mayonnaise; Large Milk to one gold cheese;
      Golden Egg to three gold mayonnaise.
- [ ] **40.** The Loom's random double-stack roll comes BACK. With quality pass-through on
      it is removed, because its per-quality chances work out to the same multipliers the
      quality tiers give, and an all-or-nothing roll on a bulk batch is worse.

## F. The cask

- [ ] **41.** Normal wine climbs to silver in 14 days, silver to gold in 14 more, gold to
      iridium in 28. The last step is twice the others - that is vanilla's shape, read off
      `Cask.GetDaysForQuality` (56 / 42 / 28 / 0).
- [ ] **42.** Iridium input is REFUSED rather than accepted and sat on.
- [ ] **43.** Quality skips 3, which the game does not use: 0 to 1 to 2 to 4.
- [ ] **44.** A flavoured product keeps its flavour. Starfruit Wine comes out Starfruit
      Wine with the right price, not generic wine. This is the one that relies on
      `getOne()` copying `preserve` and `preservedParentSheetIndex`.
- [ ] **45.** The six products vanilla's own cask handles all work, and are NOT listed
      anywhere in this mod's files - they are read out of vanilla's machine data.
- [x] **46.** Jelly ages.
      *Confirmed 2026-11-25.*
- [ ] **47.** The other extras: Caviar, Coffee, Green Tea, Ginger Ale, Honey, Juice,
      Pickles, Vinegar.
- [ ] **48.** Aged Roe is OFF by default and works when switched on.
- [ ] **49.** Turning a product off removes it from the machine without affecting the rest.
- [ ] **50.** Output stack equals capacity: a Copper Cask returns 10.

## G. Config options

- [ ] **51.** `IngredientScale` 2 doubles every recipe ingredient and the shop price with
      it; 0.5 halves them. Watch for rounding where a bar count lands on .5.
- [ ] **52.** `PriceScale` 2 doubles shop prices and leaves recipe ingredients alone.
- [ ] **53.** `RequireBars` off drops the bar line from every recipe AND the bar value
      from every price.
- [ ] **54.** `All machines` speed 2 halves every time in section C.
- [ ] **55.** **Per-machine speed multiplies the overall figure.** Overall 2 with the
      Furnace at 0.5 leaves the Furnace at vanilla speed while everything else is doubled.
      Each machine's tooltip shows the effective figure.
- [ ] **56.** The slider range reaches **16**, not 8.
- [ ] **57.** The Dehydrator is unaffected by any speed setting, even at 16. Vanilla uses
      a whole-day timer, so there is nothing for the multiplier to divide. Confirm it
      still finishes next morning rather than doing something strange.
- [ ] **58.** Cask speed works - it goes through the same per-machine setting, applied
      inside the output method rather than as a rule modifier.
- [ ] **59.** Each machine toggle set off removes all four tiers from shops and crafting,
      and the other thirteen keep working.
- [ ] **60.** `CaskLocations` = `VanillaRules` restricts casks to the cellar; `Anywhere`
      (the default) does not.
- [ ] **61.** **SVE's winery with `VanillaRules`.** The check is vanilla's own - a Cellar
      or any map setting `CanCaskHere` - so the winery should work without this mod naming
      it. SVE is installed on the test machine. If it fails, the fix is one more clause.
- [ ] **62.** Changing any option mid-save takes effect without a restart.
- [ ] **63.** A save with nothing changed does NOT rebuild. The log should stay quiet
      rather than printing `Settings changed; machines rebuilt.`
- [ ] **64.** Options survive a restart.
- [ ] **65.** **Three CP options are gone**, replaced by per-machine speed: `BrewingSpeed`,
      `PreservingSpeed` and `AgingSpeed`. Anyone moving from the Content Patcher version
      loses those settings silently, because the two mods keep their config in different
      files. Decide whether that needs saying on the mod page.

## H. Sprites and art styles

- [ ] **66.** All 56 machines use their own art, at all four tiers, placed and in
      inventory.
- [ ] **67.** The appearance page lists **only Cask, Keg and Preserves Jar** - the three
      with more than one style. The other eleven are absent rather than present with a
      one-item dropdown.
- [ ] **68.** Cask offers Stock, Taiyokun and Vivid; Keg and Preserves Jar offer Stock and
      Vivid.
- [ ] **69.** Switching a style mid-save repaints placed machines.
- [ ] **70.** The second frame animates while working on the Furnace, Heavy Furnace,
      Charcoal Kiln and Fish Smoker, and while READY on the Loom. The two frames are
      stacked into one 16x64 texture in code, so a mismatch shows as a machine drawing the
      wrong half.
- [ ] **71.** Both frames come from the SAME style when a fallback happens - never one
      style's idle frame with another's working frame.

## I. The stack limit

- [x] **72.** `Detect` reads a raised limit from a stack-size mod.
      *Confirmed 2026-11-25: reported 9999. This was the single clearest thing the C#
      version was supposed to buy over the data version, and the one that depended on
      winning a load-order race against the other mod's Harmony patch.*
- [ ] **73.** With `Detect` and a 9,999 limit, every machine runs its full ladder and no
      tooltip mentions trimming.
- [ ] **74.** With `Detect` and NO stack-size mod, capacity is trimmed so that no single
      operation exceeds 999 on either side, and the trimmed tiers say so in the tooltip.
      Check the tooltip number against what the machine actually accepts - they are
      computed from the same figure, so a disagreement means the derivation is wrong.
- [x] **75.** `Clamp to 999` forces the 999 behaviour even with a stack-size mod
      installed. *Confirmed 2026-11-25: the Iridium Charcoal Kiln came out at capacity 99,
      990 wood in for 99 coal, with the trimmed-number note in its tooltip.*
- [ ] **76.** `No limit` runs the full ladder even without one, and **loses the surplus** -
      that is the documented consequence, not a bug. A 1,000-item output on a 999 stack
      gives 999.
- [ ] **77.** Switching between the three modes mid-save re-tunes the ladders and the
      tooltips together.
- [ ] **78.** The Difficulty page reports the detected stack size, and it matches what a
      stack-size mod is set to.

## J. Automate

- [ ] **79.** Automate drives every machine. It reads `Data/Machines`, so it should see
      the same rules the player does.
- [ ] **80.** A chest feeding a bulk machine supplies a full batch rather than one item.
- [ ] **81.** Output is pulled correctly, including a stack larger than 999 under `No limit`
      (expect the same loss as by hand - item **76**).
- [ ] **82.** The cask works under Automate, including the location check. Automate must
      not get a red "needs a cellar" message spammed at it - that path is suppressed while
      probing and while loading automatically.

## K. Content pack extension

- [ ] **83.** Drop `examples/[BP] Example Extension` into Mods. It should add the
      Slime Egg-Press and extend the Cask with two products, with no change to this mod.
- [ ] **84.** The log reports it by name: `Bulk Processing - Example Extension 1.0.0 added
      1 machine: SlimeEggPress; extended Cask.`
- [ ] **85.** The Slime Egg-Press gets an enable toggle in GMCM without anything being
      added to this mod.
- [ ] **86.** It ships no artwork, so it should log an ERROR per tier and wear the vanilla
      Slime Egg-Press sprite. That is the intended lesson, not a defect.
- [ ] **87.** The pack's `Mead2` product appears alongside vanilla's Mead; its `Beer`
      entry REPLACES vanilla's rather than duplicating it.
- [ ] **88.** Its own i18n is used for the new machine's name, from the pack's folder
      rather than this mod's.
- [ ] **89.** Removing the pack again leaves the fourteen machines working and only
      orphans a config key.

## L. Error paths

- [ ] **90.** Rename one `assets/Stock/*.png` and confirm an ERROR naming the expected
      path, with the machine falling back to the vanilla sprite rather than breaking.
- [ ] **91.** Corrupt one `machines/*.json` and confirm the mod logs it and carries on
      with the other thirteen rather than failing to load.
- [ ] **92.** A definition naming a shop that does not exist logs a WARN about unreachable
      stock.

## M. Save and reload

- [ ] **93.** A machine mid-operation survives a save and reload with its remaining time
      and held item intact.
- [ ] **94.** Placed machines survive a config change that re-tunes capacity. A machine
      already holding a batch should not lose it.
- [ ] **95.** **Item ids match the Content Patcher version byte for byte**
      (`Epsilon.BulkProcessing_CopperFurnace` and so on), so a save made with one loads
      with the other. Test by swapping the two builds over the same save. If this fails,
      every placed machine becomes an Error Item and the mod cannot ship as an update.
- [ ] **96.** Uninstalling leaves a recoverable save rather than a crash.

---

## Known gaps

- The 56 machines are not individually exercised. Section C covers one tier of each kind;
  the others differ only by the capacity multiplier.
- Multiplayer is untested and not covered here.
- Nothing here tests another mod's custom items flowing through these machines.
- Several items need a save further along than the test save, or a specific day or season
  (the Wood Chipper's winter gate, item **14**; the full recipe set for section B).
- Item **95** is the one that decides whether this can ship as an update to the Content
  Patcher version at all, and it has not been attempted.
