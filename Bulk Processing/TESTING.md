# Bulk Processing (C#) - in-game test list

Rewritten for the C# build. The Content Patcher version's list is in git history at
`0b047b5` if it is ever needed; roughly a third of it tested things that no longer exist
(Include entries, `HasFile` fallbacks, token expansion) and another third is unchanged.

**Status key**

- `[ ]` not tested
- `[x]` confirmed, with a note saying when and how
- `[!]` tested and FAILED, with the finding
- `[-]` CANNOT be checked here, with a note saying what would be needed

The last one is not a quiet failure and must not be counted as one. An item that needs a
mod nobody has installed, or that describes a limitation rather than a behaviour, has no
answer to give - and recording it as a failure makes the list claim something is broken
when nothing is. The page has an N/A button for the same reason.

Everything is at default config unless an item says otherwise. Numbers are continuous so
they can be quoted; section letters are just for navigation.

**What the build is**

Fourteen machine kinds x four tiers = 56 machines. 52 recipes (the Wood Chipper is
purchase-only in vanilla, so it has none), 108 shop entries, 76 sprite files in the
default art style, and three machines with alternative artwork.

No Harmony. Everything is data written into `Data/Machines`, `Data/BigCraftables`,
`Data/CraftingRecipes` and `Data/Shops`; nothing patches game code, and nothing else in
the game is modified.

---

## A. Loading

- [x] **1.** ^no-errors-or-warnings No errors or warnings from `Epsilon.BulkProcessing` in the SMAPI log.
      *Confirmed 2026-11-25: an 85,000-line log with SVE, Free Love, Farm Rearranger,
      Skill Rings and a dozen Content Patcher packs editing the same assets produced zero
      ERROR or WARN lines from this mod.*
- [x] **2.** ^one-debug-line-names One DEBUG line names every machine that loaded.
      *Confirmed 2026-11-25: `Loaded 14 machines: BaitMaker, Cask, CharcoalKiln,
      CheesePress, Dehydrator, FishSmoker, Furnace, HeavyFurnace, Keg, Loom,
      MayonnaiseMachine, OilMaker, PreservesJar, WoodChipper.`*
- [x] **3.** ^no-api-instance-non No "API instance with a non-public type" warning.
      *Confirmed 2026-11-25: absent from the log after the fix in `4a1921c`.*
- [x] **4.** ^debug-line-reports-shop A DEBUG line reports the shop stock: `Stocked 56 machines and 52 recipes
      across the shops.` **Not at startup.** The game loads `Data/Shops` lazily, the first
      time a shop is opened, so this can be minutes into a session - in the 2026-11-25 log
      the other three assets were edited at 19:43:10 and Data/Shops at 19:47:27. Open any
      shop to make it appear. The counts should be exactly those: 14 kinds x 4 tiers, and
      13 x 4 recipes because the Wood Chipper is purchase-only in vanilla.
      *Confirmed 2026-11-25: appeared as soon as a shop was opened.*
- [x] **5.** ^gmcm-shows-five-clickable GMCM shows five clickable sub-pages rather than one scroll: Machine Toggles,
      Appearance, Difficulty, Machine Options, Cask Products.
      *Confirmed 2026-11-25.*
- [x] **6.** ^every-gmcm-label-description Every GMCM label and description reads as English prose, not a raw i18n key.
      (Machine row labels no longer come from i18n at all - see item **119**.)
- [x] **7.** ^nothing-about-vanilla-machines Nothing about vanilla machines changed: an ordinary Furnace still takes 5
      copper ore and 1 coal for 1 bar in 30 minutes.

## B. Buying and crafting

- [x] **8.** ^vanilla-recipe-not-known With the vanilla recipe NOT known, no bulk version appears in the shop.
      *Confirmed 2026-11-25: Clint and Robin both showed nothing with neither recipe
      unlocked. This is the gate working, and it is the more important half of it.*
- [x] **9.** ^vanilla-recipe-known-bulk With the vanilla recipe known, the bulk versions appear.
      *Confirmed 2026-11-25: Robin's and Clint's stock both correct for what was
      unlocked.*
- [x] **10.** ^each-machine-appears-twice Each machine appears TWICE - the machine and its recipe - except the Wood
      Chipper, which has no recipe entry.
- [x] **11.** ^prices-across-tiers-exact Prices across tiers are in exact ratio **1 : 2.5 : 5 : 10**, matching the
      capacity ladder.
- [x] **12.** ^each-recipe-costs-exactly Each recipe costs exactly 1/50th of its machine.
- [x] **13.** ^wood-chipper-prices-exactly Wood Chipper prices are exactly **10,000 / 25,000 / 50,000 / 100,000**. It
      is priced at a flat 1,000g per unit of capacity rather than from materials, so these
      are checkable without knowing any item values.
- [x] **14.** ^wood-chipper-gated-any The Wood Chipper is gated on `ANY "YEAR 2" "SEASON winter"` - absent before
      winter of year one, present from then on. *Confirmed 2026-11-26 at Y1 Winter 28:
      it appeared after sleeping. Worth noting which half of the ANY that proves - the
      SEASON branch, in year one. The YEAR 2 branch is what makes it permanent from then
      on and is not what was observed.*
- [x] **15.** ^crafting-machine-consumes-exactly Crafting a machine consumes exactly what the recipe lists.
- [x] **16.** ^keg-recipe-shows-copper The Keg recipe shows copper and iron bars folded into single entries, not
      listed twice. Vanilla's keg recipe already contains both, and the tier bar is added
      to the existing count.
- [x] **17.** ^vendors-clint-furnace-heavy Vendors are: Clint (Furnace, Heavy Furnace, Charcoal Kiln), Robin (Cask,
      Loom, Wood Chipper), Gus (Keg, Preserves Jar, Oil Maker), Pierre (Cheese Press,
      Mayonnaise Machine, Dehydrator), Willy (Bait Maker, Fish Smoker).

## C. One run per machine

One tier of each kind is enough; the other three differ only by the capacity multiplier.
For each: the tooltip's number is what it actually accepts, and the output is that number.

- [x] **18.** ^furnace-ore-bars-out Furnace: ore in, bars out, one coal per unit of capacity.
- [x] **19.** ^heavy-furnace-ladder-2 Heavy Furnace: the **same 10 / 25 / 50 / 100 ladder** as everything else.
      Vanilla's rule is 25 ore and 3 coal to 5 or 6 bars, so that means **250 / 625 /
      1,250 / 2,500 ore in** and **50 / 125 / 250 / 500 bars out** - up to 60 / 150 / 300 /
      600, which is vanilla's own MinStack 5 / MaxStack 6 spread rolled once per batch. Its
      tooltip quotes ore, coal and bars, none of which is the capacity, so check all of
      them against what the machine takes and returns. At a 999 stack it comes out at
      **4 / 10 / 20 / 39**: at 25 ore an operation, 39 whole operations fit inside a stack
      and a fortieth would want 1,000, so 39 is the ceiling and the rest of the ladder is
      scaled to it. That makes it
      **975 ore and 117 coal in, 195 to 234 bars out**. The full ladder needs 2,500 ore in
      one load, which is the point of it, and `No limit` does NOT buy it. See item **79**.
      *Was confirmed 2026-11-25 at 2 / 5 / 10 / 20. Reopened 2026-11-28: the ladder changed,
      so the old confirmation says nothing about these numbers. See section V.*
      (The key still reads `-2` from the old wording. Keys do not change once assigned.)
- [x] **20.** ^ladder-collapse-threshold One answer to a stack limit, not two.
      `CapacityLadder.Ladder` needs one number per machine, **the ceiling** - how many whole
      operations fit inside a stack - and scales every tier by `ceiling / 100`, rounded away
      from zero. Then a floor of **2 / 3 / 4 / 5**, so a tier always holds more than the tier
      below it. That is the whole derivation, with no machine-specific cases anywhere and no
      bands.

      *Rewritten 2026-11-28.* It used to scale only in fifths of 10 / 25 / 50 / 100 and shave
      the top tier where that was all it took, which is the band table this item used to
      carry. Gone, along with `ShaveFloor` and the shaved-or-reduced distinction inside the
      arithmetic. See section Y.

      The ceiling is the stack limit divided by the bigger side of one vanilla operation,
      so at a vanilla 999 stack:

      | machine | binding side of an operation | ceiling | ladder |
      |---|---|---|---|
      | Heavy Furnace | 25 ore in | 39 | **4 / 10 / 20 / 39** |
      | Wood Chipper | 20 chips out | 49 | **5 / 12 / 25 / 49** |
      | Bait Maker | 10 bait out | 99 | 10 / 25 / 50 / **99** |
      | Mayonnaise Machine | 10 mayonnaise out | 99 | 10 / 25 / 50 / **99** |
      | Charcoal Kiln | 10 wood in | 99 | 10 / 25 / 50 / **99** |
      | the other nine | 5 or fewer | 199 or more | 10 / 25 / 50 / 100 |

      **The Heavy Furnace and the Wood Chipper are the two to test**, because they are the
      only two whose bottom tier moves at all. They also move independently as the stack
      grows, which is the thing a single-machine check would miss: at a 1,080 stack the
      chipper is 5 / 14 / 27 / 54 and the furnace is 4 / 11 / 22 / 43.

      The tooltip still has two notes and the wrong one is worse than none, but which one
      shows is now read straight off the ladder. A machine whose **bottom** tier came down
      says it was scaled down at every tier; a machine that only lost its top says it was
      trimmed to fit. So the Heavy Furnace and the Wood Chipper say the first at all four
      tiers, and the three 99s say the second at iridium and nothing at all at the other
      three.
      *Was confirmed 2026-11-25 against a band table that no longer holds. Reopened
      2026-11-28 when the shave moved, and rewritten the same day for the scaling change.*
- [x] **21.** ^furnace-tooltips-measured The furnace, heavy furnace and fish smoker
      tooltips name the ore, the **coal** and the output range, and all three match what
      the machine does. They are measured off the machine's rules rather than written
      down, so a mismatch means the measurement is wrong, not the text.
- [x] **22.** ^charcoal-kiln-ten-wood Charcoal Kiln: ten wood per coal, so ten times capacity goes in.
- [x] **23.** ^bait-maker Bait Maker.
- [x] **24.** ^cheese-press-increments-both Cheese Press, and it increments both CheeseMade and GoatCheeseMade (those
      come from vanilla's own entry, inherited rather than restated).
- [x] **25.** ^mayonnaise-machine Mayonnaise Machine.
- [x] **26.** ^oil-maker Oil Maker.
- [x] **27.** ^dehydrator-finishes-next-morning Dehydrator: finishes next morning however much is in it.
- [x] **28.** ^fish-smoker Fish Smoker.
- [x] **29.** ^loom Loom.
- [x] **30.** ^wood-chipper-rare-rule Wood Chipper: the rare rule fires on a 2% roll per OPERATION, not per item,
      so a bulk chipper is lumpier rather than more generous.
- [x] **31.** ^keg Keg.
      *Confirmed 2026-11-25.*
- [x] **32.** ^preserves-jar-including-roe Preserves Jar, including roe to caviar.
      *Confirmed 2026-11-25.*
- [x] **33.** ^cask Cask.
      *Confirmed 2026-11-25, aging jelly.*

## D. Quality in, quality out (`PreserveQuality` on, the default)

- [x] **34.** ^gold-input-gives-gold Gold input gives gold output on an ordinary machine.
- [x] **35.** ^mixed-quality-stacks-behave Mixed-quality stacks behave sanely rather than erroring.
- [x] **36.** ^large-egg-gives-two **Large Egg** gives TWO mayonnaise at the input's own quality, where vanilla
      gives one gold one. The reward became quantity so that it stops fighting quality.
- [x] **37.** ^large-milk-likewise-two **Large Milk** likewise, two cheese at input quality.
- [x] **38.** ^golden-egg-gives-three **Golden Egg** gives THREE at the input's own quality - vanilla's own data
      already says `MinStack: 3`, so only the fixed gold quality changed. Note the
      crossover: at gold input this matches vanilla, below it you trade quality for
      quantity, above it you gain.
- [x] **39.** ^fish-smoker-still-passes The Fish Smoker still passes quality through via its own item query
      (`FLAVORED_ITEM SmokedFish DROP_IN_ID DROP_IN_QUALITY`), not via our flag. It is one
      of exactly two places vanilla does this; the other is item **40**'s ostrich egg, and
      those two are the whole list - a sweep of all 39 vanilla `Data/Machines` entries
      finds `CopyQuality: true` on one rule in the game.

## E. `PreserveQuality` off must be exactly vanilla

- [x] **40.** ^outputs-come-out-normal Outputs come out at normal quality regardless of input, with ONE exception
      that is not a defect: an **Ostrich Egg** still gives iridium mayonnaise from an
      iridium egg. Vanilla's own `Default_OstrichEgg` sets `CopyQuality: true` - the only
      rule in the whole of `Data/Machines` that does - and this mod never strips a vanilla
      one, because "exactly vanilla" has to include vanilla's own pass-through. That rule
      is also why the Mayonnaise Machine tops out at 99 rather than 100: it hands back ten
      mayonnaise per egg, so ten per capacity step is what has to fit in a stack.
- [x] **41.** ^large-egg-goes-back Large Egg goes back to ONE gold mayonnaise; Large Milk to one gold cheese;
      Golden Egg to three gold mayonnaise.
- [x] **42.** ^loom-s-random-double The Loom's random double-stack roll comes BACK. With quality pass-through on
      it is removed, because its per-quality chances work out to the same multipliers the
      quality tiers give, and an all-or-nothing roll on a bulk batch is worse.

## F. The cask

- [x] **43.** ^normal-wine-climbs-silver Normal wine climbs to silver in 14 days, silver to gold in 14 more, gold to
      iridium in 28. The last step is twice the others - that is vanilla's shape, read off
      `Cask.GetDaysForQuality` (56 / 42 / 28 / 0).
- [x] **44.** ^iridium-input-refused-rather Iridium input is REFUSED rather than accepted and sat on.
- [x] **45.** ^quality-skips-3-which Quality skips 3, which the game does not use: 0 to 1 to 2 to 4.
- [x] **46.** ^flavoured-product-keeps-flavour A flavoured product keeps its flavour. Starfruit Wine comes out Starfruit
      Wine with the right price, not generic wine. This is the one that relies on
      `getOne()` copying `preserve` and `preservedParentSheetIndex`.
- [x] **47.** ^six-products-vanilla-s The six products vanilla's own cask handles all work, and are NOT listed
      anywhere in this mod's files - they are read out of vanilla's machine data.
- [x] **48.** ^jelly-ages Jelly ages.
      *Confirmed 2026-11-25.*
- [x] **49.** ^other-extras-caviar-coffee The other extras: Caviar, Coffee, Green Tea, Ginger Ale, Honey, Juice,
      Pickles, Vinegar.
- [x] **50.** ^aged-roe-off-default Aged Roe is ON by default, like the other nineteen added products, and ages
      properly. It used to be off; the note in `machines/cask.json` says why that was
      inconsistent. *Confirmed 2026-11-26, re-checked after the default was flipped: on
      without being switched on, and it ages.* (The key still reads `-off-default` from
      the old wording. Keys do not change once assigned.)
- [x] **51.** ^turning-product-off-removes Turning a product off removes it from the machine without affecting the rest.
- [x] **52.** ^output-stack-equals-capacity Output stack equals capacity: a Copper Cask returns 10.

## G. Config options

- [x] **53.** ^ingredientscale-2-doubles-every `IngredientScale` 2 doubles every recipe ingredient and the shop price with
      it; 0.5 halves them. Watch for rounding where a bar count lands on .5.
- [x] **54.** ^pricescale-2-doubles-shop `PriceScale` 2 doubles shop prices and leaves recipe ingredients alone.
- [x] **55.** ^requirebars-off-drops-bar `RequireBars` off drops the bar line from every recipe AND the bar value
      from every price.
- [x] **56.** ^all-machines-speed-2 `All machines` speed 2 halves every time in section C.
- [x] **57.** ^per-machine-speed-multiplies **Per-machine speed multiplies the overall figure.** Overall 2 with the
      Furnace at 0.5 leaves the Furnace at vanilla speed while everything else is doubled.
      Each machine's tooltip shows the effective figure.
- [x] **58.** ^slider-range-reaches-16 The slider range reaches **16**, not 8.
- [x] **59.** ^dehydrator-unaffected-any-speed The Dehydrator DOES respond to the speed setting. The key says otherwise
      because keys never change once assigned, and this item used to claim the opposite.
      *Confirmed 2026-11-26.* At speed 1 a vanilla Dehydrator and all four bulk ones
      loaded at 4:30pm showed the same remaining time; at 16 the bulk ones showed one
      hour.

      Those are the figures the game's own arithmetic gives. Vanilla sets the timer from
      `DaysUntilReady: 1` through `Utility.CalculateMinutesUntilMorning`, which is
      `(minutes from now until 2:00am) + 400` - at 4:30pm, 970 minutes. The day has only
      570 minutes of play left in it, and the extra 400 is the overnight catch-up that
      lands the machine at 6am, so an unmodified Dehydrator can never finish on the day it
      was loaded whatever time that is. Then `Object.OutputMachine` runs the result
      through `ApplyQuantityModifiers` with the machine's `ReadyTimeModifiers` - which is
      where the speed option lives - unconditionally, day-based rules included. 970 / 16
      is 60.625, truncated to 60.

      What this is NOT is a machine that waits for the next morning. The timer is a plain
      minute count assigned once at load, so anything that moves the clock runs it down.
      Advancing and rewinding the clock will finish a vanilla Dehydrator the same day, and
      that is the game, not this mod.
- [x] **60.** ^cask-speed-works-goes Cask speed works - it goes through the same per-machine setting, applied
      inside the output method rather than as a rule modifier.
- [x] **61.** ^each-machine-toggle-set Each machine toggle set off removes all four tiers from shops and crafting,
      and the other thirteen keep working.
- [x] **62.** ^casklocations-vanillarules-restricts-casks `CaskLocations` = `VanillaRules` restricts casks to the cellar; `Anywhere`
      (the default) does not.
- [x] **63.** ^sve-s-winery-vanillarules **SVE's winery with `VanillaRules`.** The check is vanilla's own - a Cellar
      or any map setting `CanCaskHere` - so the winery should work without this mod naming
      it. SVE is installed on the test machine. If it fails, the fix is one more clause.
- [x] **64.** ^changing-any-option-mid Changing any option mid-save takes effect without a restart.
      *Confirmed 2026-11-26. A caveat was raised here that the stack-size setting appeared
      not to rebuild the machines; that was item 80, and it is settled. The rebuild does
      happen - what looked like a stale machine was Lookup Anything's own once-a-day recipe
      cache. Item 80 has the detail.*
- [x] **65.** ^save-nothing-changed-does A save with nothing changed does NOT rebuild. The log should stay quiet
      rather than printing `Settings changed; machines rebuilt.`
- [x] **66.** ^options-survive-restart Options survive a restart.
- [x] **67.** ^three-cp-options-gone **Three CP options are gone**, replaced by per-machine speed: `BrewingSpeed`,
      `PreservingSpeed` and `AgingSpeed`. Anyone moving from the Content Patcher version
      loses those settings silently, because the two mods keep their config in different
      files. Decide whether that needs saying on the mod page.

## H. Sprites and art styles

- [x] **68.** ^all-56-machines-use All 56 machines use their own art, at all four tiers, placed and in
      inventory.
- [x] **69.** ^appearance-page-lists-only The appearance page lists **only Cask, Keg and Preserves Jar** - the three
      with more than one style. The other eleven are absent rather than present with a
      one-item dropdown.
- [x] **70.** ^cask-offers-stock-taiyokun Cask offers Stock, Taiyokun and Vivid; Keg and Preserves Jar offer Stock and
      Vivid.
- [x] **71.** ^switching-style-mid-save Switching a style mid-save repaints placed machines.
- [x] **72.** ^second-frame-animates-while The second frame animates while working on the Furnace, Heavy Furnace,
      Charcoal Kiln and Fish Smoker, and while READY on the Loom. The two frames are
      stacked into one 16x64 texture in code, so a mismatch shows as a machine drawing the
      wrong half. That list is not a choice this mod made: it is exactly the five vanilla
      entries setting `ShowNextIndexWhileWorking` or `ShowNextIndexWhenReady`, which are
      plain fields on the machine data and come through the clone. Nothing to do with
      `LoadEffects` or `WorkingEffects` - see section O.
- [x] **73.** ^both-frames-come-same Artwork falls back one rung at a time, and every rung says so. Reworded
      2026-11-26: the old wording only claimed both frames come from the same style, which
      was always true and was never what failed.

      The rule, in order. The style the player chose is used if it has a base sprite for
      this machine and tier; otherwise `Stock`; otherwise the machine wears the vanilla
      sprite of the thing it scales. Whichever wins supplies BOTH frames - a fallback can
      never pair one style's idle frame with another's working frame. Where the winner has
      no `(working)` or `(ready)` file the first frame is repeated, which is correct: nine
      of the fourteen never draw the second frame at all.

      Deliberately NOT falling back further on a missing second frame. Preferring a style
      that has both would mean swapping which artwork the player sees because one file is
      missing, which is stranger than a machine that does not animate - and the author is
      being told either way. The art is what marks a machine as a bulk machine, so keeping
      it beats animating something that looks vanilla.

      Four things to see, three of them new:

      - remove `assets/Stock/Copper Furnace (working).png` -> ERROR naming it, because the
        Furnace sets `ShowNextIndexWhileWorking` and the game will draw a second frame
      - remove `assets/Stock/Copper Keg (working).png` -> SILENCE, because a keg never
        draws one. The validator should agree with both, failing the first and passing the
        second
      - pick a style for a machine it does not cover, or remove an art pack after choosing
        it -> WARN naming the style asked for, the style used, and the file it wanted
      - make a `(working)` file a different size from its base -> WARN with both sizes.
        The smaller is left-aligned and the rest left transparent rather than stretched
      - remove a base sprite from every style -> ERROR, and the machine wears the vanilla
        sprite rather than breaking

## I. The stack limit

- [x] **74.** ^detect-reads-raised-limit `Detect` reads a raised limit from a stack-size mod.
      *Confirmed 2026-11-25: reported 9999. This was the single clearest thing the C#
      version was supposed to buy over the data version, and the one that depended on
      winning a load-order race against the other mod's Harmony patch.*
- [x] **75.** ^detect-9-999-limit With `Detect` and a 9,999 limit, every machine runs its full ladder and no
      tooltip mentions trimming.
- [x] **76.** ^detect-no-stack-size With `Detect` and NO stack-size mod, capacity is trimmed so that no single
      operation exceeds 999 on either side, and the trimmed tiers say so in the tooltip.
      Check the tooltip number against what the machine actually accepts - they are
      computed from the same figure, so a disagreement means the derivation is wrong.
- [x] **77.** ^clamp-999-forces-999 `Clamp to 999` forces the 999 behaviour even with a stack-size mod
      installed. *Confirmed 2026-11-25: the Iridium Charcoal Kiln came out at capacity 99,
      990 wood in for 99 coal, with the trimmed-number note in its tooltip.*
- [x] **78.** ^no-limit-runs-full `No limit` lifts the ceiling on the OUTPUT and **loses the surplus** -
      that is the documented consequence, not a bug. The clearest case is the Wood Chipper
      at 20 chips an operation: `Detect` holds it to 5 / 12 / 25 / 49 at a 999 stack, while
      `No limit` gives it 10 / 25 / 50 / 100, so an iridium batch rolls 2,000 chips into a
      999 stack and keeps 999. *The `Detect` figure was 4 / 10 / 20 / 40 when this was
      confirmed and is 5 / 12 / 25 / 49 from 2026-11-28. What was confirmed is that the
      surplus is lost under `No limit`, which is unchanged.*
- [x] **79.** ^no-limit-still-cannot `No limit` still cannot be LOADED past one stack, because the game will not
      take it. The loading side is clamped in every mode, so at a vanilla 999 stack a Heavy
      Furnace is 4 / 10 / 20 / 39 and an Iridium Charcoal Kiln is 99 under `No limit` just as
      under `Detect`. **This is the bug reported on 2026-11-26**: before the fix an iridium
      Heavy Furnace under `No limit` asked for 2,500 ore in a single load and could not be
      fed at all - not by hand, and not by Automate, however much ore was in the chest.
      Check both machines, and check that switching to `No limit` does not change either
      ladder at a vanilla stack. *The figure was 2 / 5 / 10 / 20 when this was confirmed and
      is 4 / 10 / 20 / 39 from 2026-11-28. What was confirmed here is that the Heavy Furnace
      does not move between modes, and that is unchanged - only the ladder it fails to move
      from is different.*
- [x] **80.** ^switching-between-three-modes Switching between the three modes mid-save re-tunes the ladders and the
      tooltips together. *Confirmed 2026-11-26. The mod itself rebuilds correctly - the
      tooltip and the amount the machine actually takes both follow the new ladder at once.
      Lookup Anything goes on showing the old recipe until the next day, which is Lookup
      Anything's own cache and not a missed rebuild. See the note below.*

      LOOKUP ANYTHING SHOWS A STALE RECIPE UNTIL THE NEXT DAY, and it is worth knowing
      before you read an F1 page as evidence. Lookup Anything builds every recipe once per
      game day - `GameHelper.Recipes` is a `Lazy<RecipeModel[]>`, and the only thing that
      resets it is `ModEntry.OnDayStarted`. Nothing in it watches for an invalidated
      `Data/Machines` or `Data/CraftingRecipes`. So after a mid-day settings change its
      Recipes field still reads the old capacity while the item description, which it reads
      live, already reads the new one, and the page disagrees with itself. Sleeping clears
      it; so does reloading the save, because SMAPI raises `DayStarted` on a save load too.
      There is no API and no documented way to ask it to refresh - checked against
      Pathoschild/StardewMods on 2026-11-26.

      READ THIS BEFORE RETESTING. Most mode switches are *supposed* to change nothing, so
      "nothing changed" is not evidence either way. Which machine moves, and when:

      | | Detect | Clamp to 999 | No limit |
      |---|---|---|---|
      | **at a 999 stack** | | | |
      | Wood Chipper | 5/12/25/49 | 5/12/25/49 | **10/25/50/100** |
      | Bait Maker, Mayonnaise | 10/25/50/99 | 10/25/50/99 | **10/25/50/100** |
      | Heavy Furnace | 4/10/20/39 | 4/10/20/39 | 4/10/20/39 |
      | Charcoal Kiln | 10/25/50/99 | 10/25/50/99 | 10/25/50/99 |
      | the other nine | 10/25/50/100 | 10/25/50/100 | 10/25/50/100 |
      | **at a 9,999 stack** | | | |
      | Heavy Furnace | 10/25/50/100 | **4/10/20/39** | 10/25/50/100 |
      | Wood Chipper | 10/25/50/100 | **5/12/25/49** | 10/25/50/100 |
      | Bait Maker, Mayonnaise, Kiln | 10/25/50/100 | **10/25/50/99** | 10/25/50/100 |
      | the other nine | 10/25/50/100 | 10/25/50/100 | 10/25/50/100 |

      So at a 999 stack, `Detect` and `Clamp to 999` are the same setting by definition, and
      the Heavy Furnace does not move in ANY mode - it is pinned by the loading cap, which
      no setting lifts. The probe that cannot be missed there is the **Wood Chipper**, which
      goes 5 / 12 / 25 / 49 to 10 / 25 / 50 / 100 and back, which is roughly a doubling. At
      a 9,999 stack it is the Heavy Furnace under `Clamp to 999`.

      These figures are the validator's, not estimates: the same rows are asserted in
      `tools/validate` and fail the build if the code disagrees.

      The log now prints the limits in force and one line per ladder that actually moved, so
      the question "did it rebuild" is answerable from the log whether or not anything
      visibly changed. A rebuild with no ladder lines means it rebuilt and nothing moved;
      no line at all means it did not rebuild.
- [x] **81.** ^difficulty-page-reports-detected The Difficulty page reports the detected stack size, and it matches what a
      stack-size mod is set to.

## J. Automate

- [x] **82.** ^automate-drives-every-machine Automate drives every machine. It reads `Data/Machines`, so it should see
      the same rules the player does.
- [x] **83.** ^chest-feeding-bulk-machine A chest feeding a bulk machine supplies a full batch rather than one item.
- [x] **84.** ^output-pulled-correctly-including Output is pulled correctly, including a stack larger than 999 under `No limit`
      (expect the same loss as by hand - item **78**).
- [x] **85.** ^cask-works-under-automate The cask works under Automate, including the location check. Automate must
      not get a red "needs a cellar" message spammed at it - that path is suppressed while
      probing and while loading automatically.

## K. Content pack extension

- [x] **86.** ^drop-examples-bp-example Drop `examples/[BP] Example Extension` into Mods. It should add the
      Slime Egg-Press and extend the Cask with three products, with no change to this mod.
- [x] **87.** ^log-reports-name-bulk The log reports it by name: `Bulk Processing - Example Extension 1.0.0 added
      1 machine: SlimeEggPress; extended Cask.`
- [x] **88.** ^slime-egg-press-gets The Slime Egg-Press gets an enable toggle in GMCM without anything being
      added to this mod. *Confirmed 2026-11-26: the toggle works.*

      It read as FAILING until 2026-11-28 for something it does not test - two "Mod
      Options" buttons stacked on the vanilla Options page, noticed in the same session.
      That has its own item now, **146**. Two reasons to move it: a passing test was
      wearing a failing mark, and the reasoning behind it sat in a part of this item that
      the generated page never displayed, so the one place it was written down was the one
      place nobody was reading.
- [x] **89.** ^ships-no-artwork-so It ships no artwork, so it should log an ERROR per tier and wear the vanilla
      Slime Egg-Press sprite. That is the intended lesson, not a defect.
- [x] **90.** ^pack-s-mead2-product The pack's `Mead2` product appears alongside vanilla's Mead; its `Beer`
      entry REPLACES vanilla's rather than duplicating it. The first half of this cannot
      work as written - two rules cannot share one input - so item **116** is the
      demonstration that was wanted here, using an input nothing else claims.

      *Confirmed 2026-11-26, with the answer to "alongside".* `Mead2` does take effect, and
      the way to see it is to turn vanilla's own **Mead** product OFF and `Mead2` on: honey
      then ages at the pack's faster rate. So adding a second rule for an input something
      else already claims is not broken, it just cannot win while the first rule is
      enabled - which is the per-product toggle doing exactly what it is for. Worth saying
      on the record because "add doesn't work" was the first reading, and it is not true;
      what is true is that it is non-obvious to set up. Mead ages in 7 days against beer's
      3, which is what made the difference visible.
- [x] **91.** ^own-i18n-used-new Its own i18n is used for the new machine's name, from the pack's folder
      rather than this mod's.
- [x] **92.** ^removing-pack-again-leaves Removing the pack again leaves the fourteen machines working and only
      orphans a config key.

## L. Error paths

- [x] **93.** ^rename-one-assets-stock Rename one `assets/Stock/*.png` and confirm an ERROR naming the expected
      path, with the machine falling back to the vanilla sprite rather than breaking.
- [x] **94.** ^corrupt-one-machines-json Corrupt one `machines/*.json` and confirm the mod logs it and carries on
      with the other thirteen rather than failing to load.
- [x] **95.** ^definition-naming-shop-does A definition naming a shop that does not exist logs a WARN about unreachable
      stock.

## M. Save and reload

- [x] **96.** ^machine-mid-operation-survives A machine mid-operation survives a save and reload with its remaining time
      and held item intact.
- [x] **97.** ^placed-machines-survive-config Placed machines survive a config change that re-tunes capacity. A machine
      already holding a batch should not lose it.
- [-] **98.** ^item-ids-match-content Item ids match the Content Patcher build
      (`Epsilon.BulkProcessing_CopperFurnace` and so on), so swapping the two over one
      save keeps the placed machines. **Convenience only.** This ships as a new mod and
      the Content Patcher build was never released, so the only save this protects is the
      test one. Worth a minute if the two builds are both to hand; not worth arranging.
- [x] **99.** ^uninstalling-leaves-recoverable-save Uninstalling leaves a recoverable save rather than a crash.

## N. Other mods' data

A bulk machine is a copy of whatever `Data/Machines` says about its base at the moment the
copy is taken, so a rule another mod adds to one of the fourteen is inherited for nothing -
but only if that mod's edit has already landed. That is why all four of our edits run at
`AssetEditPriority.Late`. These items check it holds.

- [x] **100.** ^sve-goose-egg-makes With Stardew Valley Expanded installed, a **Goose Egg** in a bulk Mayonnaise
      Machine gives **Goose Mayonnaise**, not ordinary mayonnaise, and the count scales with
      the tier. *Reported failing 2026-11-26 at the default edit priority; this is the
      retest.* The quick check is the log, which must now show
      `Content Patcher edited Data/Machines (for the 'Stardew Valley Expanded' content
      pack)` BEFORE `Bulk Processing edited Data/Machines`. Before the fix it showed them
      the other way round, and we copied a Mayonnaise Machine that had no goose rule yet.
      *Partly confirmed 2026-11-26: Lookup Anything now lists Goose Mayonnaise on all four
      tiers, which it can only do if the rule reached our copy. The output itself is still
      to check.* Looking a Goose Egg up will show TWO recipes per machine - the goose rule
      and the generic `any egg` one - because Lookup Anything lists every rule an item's
      tags satisfy, not the one that will actually fire. Unmodded vanilla does the same for
      an Ostrich Egg. Read the machine, not the list.
- [x] **101.** ^vanilla-mayonnaise-machine-unchanged The vanilla Mayonnaise Machine is unchanged - SVE's goose egg still works in
      the one-at-a-time machine. Running late must not disturb what we do not own.
- [-] **102.** ^any-other-mod-added Any other mod-added rule on the fourteen behaves the same way. SVE is only
      the case to hand; a pack adding a fruit to the Keg or an ore to the Furnace is the
      same mechanism and needs no work here. *Cannot be checked on this install: SVE is
      the only mod here that adds a rule to one of the fourteen, and item 100 already
      covers it. Becomes testable the day a second such mod is installed for its own
      sake - do not install one just for this.*
- [-] **103.** ^rule-whose-output-comes A rule whose output comes from a C# `OutputMethod` is the one thing that
      cannot be scaled: the called method decides the stack itself, so a full batch would
      produce one operation's worth. *Not a test - there is nothing to run. No vanilla
      rule among the fourteen does this (the cask's six do, which is why the cask has its
      own builder and never reaches MachineBuilder), and no mod is known to. It is here
      so the symptom is recognisable if it ever turns up: a full batch handing back one
      operation's worth.*

## O. Presentation is vanilla's

Nothing is added to how a machine looks or sounds. An extra bubble effect used to be, and
was removed on 2026-11-26 after a review: the game plays only the FIRST entry in
`LoadEffects` and in `WorkingEffects` whose condition passes, and all fourteen bases
already have a `LoadEffects`, so an appended second one was unreachable on all 56 machines
and reachable on only 36 while working. These items are the check that removing it took
nothing else with it.

- [x] **104.** ^each-machine-looks-and Each machine looks and sounds exactly like the one it derives from. A bulk
      Furnace roars and shows its fire; a bulk Keg bubbles in the colour of what is in it;
      a bulk Preserves Jar does its own thing. No machine plays a sound its vanilla
      version does not - in particular none of them should play `Ship` unless vanilla
      does, which the Cask, Keg, Cheese Press, Loom, Mayonnaise Machine and Preserves Jar
      all do.
- [x] **105.** ^bulk-wood-chipper-does The bulk Wood Chipper does NOT wobble while working. Vanilla sets
      `WobbleWhileWorking: false` on it alone, and this mod used to force it true on
      everything. The other thirteen do wobble, because vanilla says so. *Confirmed
      2026-11-26.*

      It does look wrong, and it is not just the wobble. The Wood Chipper has no
      `WobbleWhileWorking`, no `ShowNextIndexWhileWorking` and no `WorkingEffects` - so a
      chipper grinding away for 180 minutes is pixel-for-pixel a chipper doing nothing.
      Seven other entries in `Data/Machines` also have no working feedback, and every one
      of them has a reason: the Soda Machine and Coffee Maker finish instantly, the Bee
      House, Tapper and Heavy Tapper are multi-day outdoor things nobody watches, and the
      Solar Panel has no timer at all. The Wood Chipper is the only machine in the game
      that runs a real intra-day timer and shows nothing for it, which makes it look like
      an oversight rather than a decision.

      Left alone regardless. Giving it a wobble would be this mod changing a vanilla
      machine's presentation to suit an opinion, which is the thing the whole of section
      O exists to stop. If it is ever worth fixing it is worth fixing for the vanilla
      chipper too, and that is a one-line content pack, not this.
- [x] **106.** ^exactly-one-debug-line Exactly ONE debug line appears saying a stack roll was dropped, and it names
      the **Loom**. Quality pass-through replaces the Loom's random double, and across all
      fourteen vanilla bases that is the only output with a `StackModifiers` at all. A
      second line means a game update gave another machine a roll that this mod is now
      silently taking away, and the code needs a look rather than the log.


## P. An art pack coming and going

Removing an art pack a machine was set to used to strand the setting. The machine quietly
wore Stock - correct - but the row that would have let the player say so had gone with the
pack, because the Appearance page lists only machines with more than one option and there
was now one. The config outlived the artwork and there was no way back to it.

- [x] **107.** ^art-pack-removed-still Set a machine to an art style, then remove that style's folder entirely.
      The machine must STILL appear on the Appearance page, with its dropdown showing
      `<style> (not installed)`, and picking Stock must work. The log should carry the
      WARN naming the style asked for, the style used and the file it wanted.
- [x] **108.** ^art-pack-put-back-setting Put the folder back without touching the setting. The machine should return
      to that style on its own. This is the point of marking the stale value rather than
      quietly rewriting it to Stock: the commonest reason a folder is missing for one
      startup is an art pack being updated, and a mod that erases the choice would make
      that a silent loss.
- [x] **109.** ^machine-one-style-still A machine with exactly one style and no stale setting is still LEFT OUT of
      the page. The fix must not turn the Appearance page into fourteen dropdowns holding
      one value each.
---

## Q. Text the player reads

Three config tooltips used to be hard-coded English with no translation key: the pack a
machine came from, a cask product's days per quality step, and a machine's effective
speed. Each now has a key with the live value as a token. The failure mode if a token name
is wrong is that the player reads a literal `{{days}}`, so the point of this item is to
look at the words.

- [x] **110.** ^three-config-tooltips-read Open the config menu and read three tooltips. On **Cask Products**, every
      row's tooltip should START with a number - a real one, not a literal
      `{{days}}`. What that number should BE is item **122**. On **Machine Options -> Per Machine**,
      every row's tooltip should read "Currently 1x overall." and should change when the
      overall speed above it moves. With the example content pack installed, the
      Slime Egg-Press row on **Machine Toggles** should have the tooltip "From Bulk
      Processing - Example Extension".

## R. Ten new cask products, and a bar in the example pack

Added 2026-11-27, taking this mod's cask additions from ten to twenty. All ten are foods
this pack's own machines make that the cask previously refused: Dried Fruit, Dried
Mushrooms and Raisins out of the Dehydrator, Smoked Fish out of the Fish Smoker, four
Mayonnaises out of the Mayonnaise Machine, and Oil and Truffle Oil out of the Oil Maker.
Nothing about any of them has been run, and they are the first products added since the
C# rewrite.

The line the list now follows is artisan food - anything one of these machines turns food
into. That is a scope rule rather than a culinary one, and it is the honest way to put it:
a cask does not ferment dried fruit, it raises its star rating, and that mechanic does not
care what went in. Cloth is out because of the "food" in the rule and copper bars because
of the "artisan food". The example pack ages a copper bar on purpose - item **116** - to
show that the framework has no such rule and that the line is editorial.

Most of the ten are low risk, behaving like Jelly: a flavoured artisan good whose source
item rides in `preservedParentSheetIndex`. The ones that differ in a way worth watching
are called out in their own items below.

- [x] **111.** ^dried-fruit-ages-in-cask Dehydrate five of something, put the Dried Fruit in a bulk cask and let it
      climb. Four things to watch:

      | | expected |
      |---|---|
      | accepted at all | the cask takes it; a normal cask still refuses it |
      | the ladder | 8 days normal to silver, 8 silver to gold, **16** gold to iridium |
      | the flavour | Starfruit Dried Fruit stays Starfruit, at the right price |
      | the config row | **Cask Products** has a row reading "Dried Fruit", and turning it off makes the cask refuse the item entirely |

      The 8 days is Jelly's rate and the two sit next to each other in the menu, so a
      wrong number shows up as the two rows disagreeing. Vanilla's dehydrator sets
      `CopyQuality` false on all three of its rules, so dried fruit always arrives at
      normal quality and the whole ladder is reachable from one batch.

- [x] **112.** ^dried-mushrooms-raisins-age The other two dehydrator products, in one pass. Dry a stack of mushrooms
      and a stack of grapes, then age both.

      | | expected |
      |---|---|
      | Dried Mushrooms | accepted, 8 days a step, and the clone keeps the mushroom - Morel Dried Mushrooms stay Morel |
      | Raisins | accepted, 8 days a step, and the price climbs 600 / 750 / 900 / 1200 |
      | the config rows | **Cask Products** has a row reading "Dried Mushrooms" and one reading "Raisins", both on |

      Raisins are the one product on the whole list with no preserve id - a flat 600g
      object - so they are the clean test that the quality multiplier alone is doing the
      work. If raisins age but dried mushrooms lose their mushroom, the fault is in the
      clone, not in the rule. Watch the ids here: the item is `DriedMushrooms` plural,
      while the dehydrator's rule names the preserve type `DriedMushroom` singular.

- [x] **113.** ^smoked-fish-ages-in-cask Smoked Fish, which is the only product here whose own machine already
      passes quality through. Two halves, and the second is the point:

      | | expected |
      |---|---|
      | a normal fish | smoke it, cask takes the Smoked Fish, 7 days a step, flavour and price follow the fish |
      | an **iridium** fish | the Fish Smoker returns iridium Smoked Fish, and the bulk cask **refuses it** |

      The refusal is correct, not a bug: the aging rule gates on `ITEM_QUALITY Input 0 2`,
      the same gate every other product uses, so an item that arrives already iridium has
      nowhere to climb. The thing to confirm is that it refuses rather than accepting it
      and sitting there forever, or accepting it and producing something at a lower
      quality than went in. 7 days is Caviar's and Aged Roe's rate, so all three fish
      rows in the menu should read the same number.

- [x] **114.** ^oil-and-truffle-oil Both oils, 5 days a step - Vinegar's rate, so all three of those rows in
      the menu should read the same number.

      | | expected |
      |---|---|
      | Oil | accepted, and the price climbs 100 / 125 / 150 / 200 |
      | Truffle Oil | accepted, and the price climbs 1065 / 1331 / 1597 / 2130 |
      | the config rows | **Cask Products** has a row for each, both on |

      Oil is the only product on the whole list that is not an artisan good - category 0,
      not -26. Nothing in the aging code reads the category, so this is the item that
      confirms that: if Oil is refused while Truffle Oil is accepted, something does read
      it and the assumption is wrong.

- [x] **115.** ^four-mayonnaises-age All four Mayonnaises, 3.5 days a step - Cheese's rate, cheese being
      vanilla's own case of an animal product that a single-purpose machine turns into a
      preserve.

      | | base | iridium |
      |---|---|---|
      | Mayonnaise | 190 | 380 |
      | Duck Mayonnaise | 375 | 750 |
      | Void Mayonnaise | 275 | 550 |
      | Dinosaur Mayonnaise | 800 | 1600 |

      These are four separate objects rather than one flavoured item, so each needs a rule
      of its own and each gets a config row of its own. A copy-paste error would show up
      as one of the four being refused while the others work, or as two rows reading the
      same name. 3.5 is not a new rate to prove out - Coffee, Green Tea, Ginger Ale and
      Honey have all used it since before the rewrite.

- [x] **116.** ^example-pack-ages-copper The example pack's `CopperBar` product. Install the pack, then put a
      Copper Bar in a bulk cask.

      | | expected |
      |---|---|
      | accepted | the cask takes it, 2 days a step |
      | the name | the config row reads "Copper Bar", out of the PACK's i18n, not this mod's |
      | without the pack | a bulk cask refuses a copper bar again |

      This is the clean version of what item **90** was trying to show. Mead2 shares
      vanilla's mead input and so can never win it, which makes it a poor demonstration of
      "added"; a copper bar is an input nothing else claims. It is also the proof that the
      artisan-food line in `machines/cask.json` is this mod's editorial choice and not a
      limit in the framework - and it reads as an absurd thing to do, which is the point.

## S. Product names come from the game

Changed 2026-11-27. Every row in **Cask Products** is now labelled with the game's own
name for the item it accepts, read off the product's input through
`ItemRegistry.GetData(...).DisplayName`. `i18n/default.json` no longer contains a single
`product.<Id>.name` key - twenty of them went away, and the six inherited products gained
a translation they never had.

- [x] **117.** ^product-names-come-from Open **Cask Products** and read the rows.

      | | expected |
      |---|---|
      | the twenty added rows | each reads exactly what that item reads in the inventory |
      | the six inherited rows | Wine, Beer, Cheese, Goat Cheese, Mead, Pale Ale - the same words as before, but now from the item |
      | the Dried Fruit row | says "Dried Fruit", **not** "Starfruit Dried Fruit" |
      | a content pack's row | the example pack's Copper Bar row still reads "Copper Bar" |

      *That last row changed source on 2026-11-29 and has not been looked at since.* The
      example pack used to carry `product.CopperBar.name` spelling out "Copper Bar", which
      won over the item and so was English in every language; the key is gone, so the row is
      now labelled from `Input` - the game's own name for `(O)334`. Identical in English,
      which is why this is a note rather than a reopening, and it is re-checked under items
      **120** and **121**, which are open and cover the same menus.

- [x] **118.** ^product-rows-translated The point of the change: switch the game to another language and look at the
      same page. All twenty-six rows should be translated, the six inherited ones
      included. Before this, those six were hard-coded English in every language and no
      i18n file could have fixed them - the keys did not exist and the names were built
      by spelling out the rule id.

      Worth checking one flavoured row in that language too. The base name is what a
      config row wants, because the row governs every flavour at once;
      `ParsedItemData.DisplayName` is that base name, and
      `Object.GetObjectDisplayName` is the thing that wraps a flavour around it. If a row
      ever reads like a specific flavour, the wrong one of those two is being used.

      *Confirmed 2026-11-29 in French. No longer n/a - the switch back turned out to be
      recoverable - and the Cask Products rows came out French, the six inherited ones
      included.* Briefly marked failed on the same day, which was this item being read as
      being about machine names; those are items **119** and **121**.

      Read as a page rather than row by row, which is weaker evidence than a checklist but
      not much weaker for what this item catches: the six inherited rows are Wine, Beer,
      Cheese, Goat Cheese, Mead and Pale Ale, and six English words sitting among twenty
      French ones is exactly what a glance does notice.

      *The flavoured-row check in the second paragraph is covered too, by luck - there was
      starfruit in a dehydrator at the time, so the flavoured item existed in the save, and
      the Dried Fruit row still read as the base name in French rather than as the flavoured
      one.* That is the condition that would expose `Object.GetObjectDisplayName` being used
      where `ParsedItemData.DisplayName` is wanted, so the pair of methods is right in
      another language as well as in English.

      Worth reading next to item **121**, because the pair of them locate that bug. Every
      name resolved while a menu is being drawn came out right, on this page and on the
      machine config rows alike. The only one that came out English is the one baked into
      `Data/BigCraftables` at load time. One call site, not a systemic problem with how this
      mod reads names from the game.

## T. Machine names come from the game too

Changed 2026-11-27, the same trick as section S applied to machines. The fourteen
`machine.<Id>.name` keys are gone. A machine's untiered name is now the game's own name
for the vanilla machine its definition derives from, and the tiered name is assembled from
that plus the tier by one shared `machine.tiered` key - `"{{tier}} {{machine}}"` - so a
translation can reorder the two once instead of fourteen times.

**Read this before testing in English.** When the lookup fails, the fallback is the
machine's `Name` out of `machines/*.json`, which is the same English word. So in English a
total failure of this change is invisible on every one of the fourteen machines. Item
**121** is the one that can actually tell. Item **120** names the single English-visible
difference, and that one is a long-standing name mistake being corrected rather than
anything this change introduced.

- [x] **119.** ^config-rows-read-untiered All 42 config rows - Machine Toggles, Appearance, Per Machine - are
      labelled with the untiered machine name.

      | | expected |
      |---|---|
      | all fourteen | the same words as before: Furnace, Heavy Furnace, Wood Chipper, Charcoal Kiln, Bait Maker, Cheese Press, Mayonnaise Machine, Oil Maker, Dehydrator, Fish Smoker, Loom, Cask, Keg, Preserves Jar |
      | no tier anywhere | no row says "Copper" anything |
      | the example pack's row | still "Slime Egg-Press" |

      Nothing should move here in English. These rows already read `Name` from the
      definition, which has always said "Preserves Jar"; what changed is only where the
      words come from.

      Row order is still sorted on the English `Name` from the definition, not on the
      label, so in another language the rows will not be in that language's alphabetical
      order. That is deliberate for now - it keeps the order the same for everyone.

- [x] **120.** ^item-names-still-tiered The 56 item names in the shop, the crafting menu and under the cursor still
      read tier-then-machine.

      | | expected |
      |---|---|
      | twelve kinds | unchanged: "Copper Furnace", "Iridium Keg", and so on |
      | the Preserves Jar | now "Copper Preserves Jar", where it used to be "Copper Jar" |
      | the recipe name | the crafting recipe shows the same name as the item |
      | the example pack | "Copper Slime Egg-Press" - now assembled from vanilla's name, not the pack's own key |

      The Preserves Jar is the one place this change is visible in English, and it is a
      fix rather than a side effect. `machine.PreservesJar.name` said "{{tier}} Jar" while
      the definition's own `Name` said "Preserves Jar", so the item on screen disagreed
      with its own internal name AND with its own config row - the Machine Toggles page
      has read "Preserves Jar" the whole time. Deleting that key settled the disagreement
      in favour of what the game and the definition both already said.

      The sprites have since caught up. They were filed as "Copper Jar.png" through
      `SpriteName`, which was the last thing still saying "Jar"; on 2026-11-28 the eight
      files were renamed to "Copper Preserves Jar.png" and the override dropped, so every
      machine's art is now named after its own `Name` with no exception.
      `machine.PreservesJar.base` would override the displayed word again if it were ever
      wanted - it does not touch the filenames; nothing sets it.

      *Confirmed again 2026-11-29, after the recipe-name row changed source.* The fix for
      item **121** writes the recipe's sixth field empty, so `CraftingRecipe` takes the
      produced item's `ParsedItemData.DisplayName` instead of a copy this mod wrote. The two
      names are now one string rather than two that have to agree, and the table still
      holds - which is the point of having re-run it rather than reasoning that it must.

      **The example pack lost its name keys the same day**, so watch its two rows here as
      well. `machine.SlimeEggPress.name` read "{{tier}} Slime Egg-Press" and
      `product.CopperBar.name` read "Copper Bar"; both won over a name the game already
      translates, which made them English in every language - the same mistake as the one
      item **121** is about, shipped in the thing content-pack authors copy. Both are
      deleted, with the reasoning in the pack's own machine files. English output is
      unchanged, so the Egg-Press should still read "Copper Slime Egg-Press" and the Copper
      Bar row "Copper Bar"; they are now assembled rather than spelled out.

- [x] **121.** ^machine-names-translated The point of the change, and the only test that can really fail. Switch the
      game to another language and look at both surfaces.

      | | expected |
      |---|---|
      | the 42 config rows | all in that language |
      | the 56 item names | all in that language, tier word included |
      | word order | whatever `machine.tiered` says in that language's file; with no translation for it, tier-then-machine |

      If these come out English while the rest of the menu is translated, the vanilla
      lookup is returning nothing and the English `Name` fallback is doing the work. The
      most likely cause is load order: the `Data/BigCraftables` editor runs *during* that
      asset's load, so it reads vanilla's entry out of the dictionary it is editing rather
      than asking the item registry, which cannot answer that early. If only the item
      names are English and the config rows are fine, that specific path is what broke.

      ***FAILED 2026-11-29, in French.*** The switch back turned out to be recoverable
      after all, so this stopped being unanswerable. The two surfaces disagree, which is
      the exact split the paragraph above says to look for:

      | surface | in French? |
      |---|---|
      | the config rows | largely yes - the machine half of the name comes out French |
      | the item names in game | no - "Gold Heavy Furnace", English throughout |

      **The tier word staying English is correct and is not part of this failure.**
      `tier.gold` comes from this mod's own i18n and there is no `fr.json`, so it falls
      back to English; a name reading "Gold <machine in French>" is the intended behaviour
      until somebody translates the file. What fails is the machine half being English on
      the item while being French in the menu.

      **The name on the item is baked once and never rebuilt.**
      `ContentInjector.EditBigCraftables` writes `DisplayName` by calling
      `Text.MachineName(..., source?.DisplayName)`, and `Text.BaseMachineName` resolves
      vanilla's `[LocalizedText Strings\BigCraftables:...]` token through
      `TokenParser.ParseText` at that moment - so the string is frozen in whatever language
      was current when `Data/BigCraftables` last loaded. The config rows never freeze: GMCM
      composes them live each time the menu opens, which is why they followed the switch.
      `Data/CraftingRecipes` carries the same baked name in its sixth field, so the crafting
      menu is expected to be English too - worth looking at, it has not been checked.

      Nothing here invalidates on a language change. `ModEntry` subscribes to three events,
      `AssetRequested`, `GameLaunched` and `SaveLoaded`, and SMAPI has a fourth that fits
      exactly: `helper.Events.Content.LocaleChanged`, confirmed present in this install's
      `StardewModdingAPI.dll`. `Data/BigCraftables` is not a localised asset - the
      per-language text sits behind the token - so nothing else has any reason to reload it.

      **Restarted with French already selected, 2026-11-29: still "Gold Heavy Furnace".**
      So it is not a stale asset. The name is wrong even when French was current for the
      whole load, which makes it the load-order cause this item predicted rather than a
      missing invalidation. Whether `TokenParser.ParseText` hands back the English string
      that early, or hands back nothing and the chain falls through `Game1.bigCraftableData`
      - null during the load - to the English `definition.Name`, is not settled and does not
      need to be. Both are the same mistake of resolving the name too early.

      **The crafting menu is wrong the same way, confirmed 2026-11-29.** Expected, because
      `Data/CraftingRecipes` carries its own copy of the name in the sixth field and
      `EditRecipes` bakes it from the same call.

      **The fix is to stop resolving it at all**, in both places. Both halves are read off
      the game's IL rather than assumed, with `tools/ilpeek`:

      - `BigCraftableDataDefinition.GetData` passes `DisplayName` and `Description` through
        `TokenParser.ParseText` as it builds the `ParsedItemData`. So a `DisplayName`
        written as `Gold [LocalizedText Strings\BigCraftables:HeavyFurnace]`, with the token
        left intact inside the composed name, is resolved by the game at display time in
        whatever language is current, every time it is asked. `machine.tiered` still decides
        the word order, because the token is only what fills `{{machine}}`.
      - `CraftingRecipe`'s constructor calls the sixth field `tokenizableDisplayName` in its
        own parse error, and branches on it: non-blank goes through
        `TokenParser.ParseText`, and **blank falls back to the produced item's
        `ParsedItemData.DisplayName`**. So the recipe does not need a name at all. Leaving
        that field empty is better than writing a token into it: the recipe then cannot
        disagree with the item, because there is only one string instead of two copies that
        can drift.

      Only those two editors should change. Every other caller wants a finished string and
      already gets one, since it passes no `vanillaDisplayName` and runs after the load,
      through the item registry - which is why the config rows and item **118**'s product
      rows were right all along.

      A second freeze is latent behind the same wall, and is worth fixing in the same pass
      rather than being found later. The parts of these strings that come from THIS mod's
      i18n - the tier word, the descriptions, the capacity notes - are resolved by
      `helper.Translation` at edit time and written into the asset, so they would freeze on
      a mid-session language change exactly the way the machine name was thought to. With no
      `fr.json` they are English either way, so nothing shows it yet. That one does want
      `Content.LocaleChanged` and an invalidate, and it would not have fixed what was seen
      here.

      ***Confirmed 2026-11-29 in French, after the fix. All three rows of the table pass,
      the crafting menu included.*** The item name, the recipe name and the config rows now
      agree with each other and with the language. Reopened and re-run the same day, which
      is the only reason this reads as confirmed rather than as the failure above it. The
      three changes that did it:

      | where | what changed |
      |---|---|
      | `Text.BaseMachineName` | a raw vanilla name is returned with its tokens intact instead of through `TokenParser.ParseText` |
      | `ContentInjector.EditRecipes` | the recipe's sixth field is written empty, so the recipe takes the item's own name |
      | `ModEntry` | `Content.LocaleChanged` invalidates the four written assets |

      Nothing here was testable outside the game, and the validator cannot reach any of it:
      it compiles the definition layer only and never loads the game, so it cannot resolve a
      token or build an asset. What it did gain is the one data-level guard this fix needs -
      `machine.tiered` must use both `{{machine}}` and `{{tier}}`, as a hard check rather
      than the warning the other keys get, because that key is shared by all fourteen
      machines and `{{machine}}` is now what carries vanilla's token into the asset. A
      translation that drops it would break every item name in that language only.

## U. The product tooltip follows the speed setting

Changed 2026-11-27. Every row on **Cask Products** reports the days a quality step
actually takes at the player's current speed, instead of the number written in
`machines/cask.json`. It goes through `AgingOutput.MinutesForStep`, the same function the
machine itself calls, and reads the same combined `SpeedFor` that `ContentInjector` writes
into the rule - so there is no second copy of the arithmetic to drift.

- [x] **122.** ^product-tooltip-follows-speed Open **Cask Products**, read a tooltip, change the speed, read it again.
      Both multipliers should move it: overall speed on **Machine Options**, and the Cask's
      own row under **Per Machine**.

      | days a step at 1x | 2x | 4x | 16x |
      |---|---|---|---|
      | 8 - Jelly, Dried Fruit, Raisins, Pickles, Juice | 4 | 2 | 0.5 |
      | 3.5 - Coffee, Green Tea, Ginger Ale, Honey, the four Mayonnaises | 1.75 | 0.88 | 0.22 |
      | 14 - Wine, inherited from vanilla | 7 | 3.5 | 0.88 |

      Three things beyond the arithmetic:

      - **Both multipliers at 2x should read as 4x worth**, because `SpeedFor` multiplies
        them together. The Per Machine tooltip already says the combined figure out loud,
        so the two pages can be checked against each other.
      - **"Iridium takes twice the number of days" stays true at every setting**, because
        the doubling happens before the speed division. An 8-day product at 2x reads 4, and
        its last step really is 8.
      - **The figure has to match the machine.** Put the product in a cask at a non-default
        speed and check the ready time against what the tooltip claimed. This is the part
        no static check can reach: the tooltip and the rule call the same function with the
        same multiplier, so they should agree, but nothing here proves the rule was rebuilt
        with the speed the menu is currently showing.

      The 0.88 and 0.22 are the game's ten-minute clock showing through.
      `MinutesForStep` rounds to a multiple of ten minutes because a machine that finishes
      at 6:03am is not ready until 6:10, so at high speeds the day figure stops being
      exact. That is the machine's real behaviour and not a display artefact.

---

## V. The Heavy Furnace's bigger ladder

Changed on 2026-11-28. The Heavy Furnace runs **4 / 10 / 20 / 39** where it used to run
2 / 5 / 10 / 20: at 25 ore an operation, 39 whole operations fit inside a 999 stack, and the
old rule gave up half the machine rather than accept a fortieth it could not fill.

Still the right figures after the scaling change later the same day - see section Y - and
that is worth knowing before retesting. The 39 arrived by shaving two fifths and now arrives
by scaling straight to the ceiling; the two agree, so nothing here needs redoing for it
except the note item **127** asks about and the chipper figure in item **128**.

Items **19**, **20**, **79** and **80** carry the same numbers and item 19 is the one to do
first.

- [x] **123.** ^heavy-furnace-39-tooltip An Iridium Heavy Furnace is capacity **39**. Its tooltip should read
      **975 ore**, **117 coal** and **195 to 234 bars** - the 5-to-6 spread is vanilla's own
      MinStack/MaxStack rolled once for the batch, so a single run lands somewhere in it
      rather than at either end.
- [x] **124.** ^heavy-furnace-975-loads **It loads.** This is the whole point of the change and the one thing
      that would make it a mistake. Hand it a stack of 999 copper ore: it should take 975
      and leave **24** in the slot. A stack of exactly 975 should work too, and 974 should
      be refused with vanilla's invalid-count message.
- [x] **125.** ^heavy-furnace-automate-feeds Automate can feed it, which is the shape of the 2026-11-26 bug. Automate
      offers one stack at a time and 975 fits inside 999, so an Iridium Heavy Furnace on a
      chest full of ore should run unattended. Nothing in the mod talks to Automate; this
      works or does not purely because of the load count.
- [x] **126.** ^heavy-furnace-lower-tiers The other three tiers scale off the same figures: **100 / 250 / 500 ore
      in**, **12 / 30 / 60 coal**, **20-24 / 50-60 / 100-120 bars out**. The Gold tier at 20
      is exactly what the whole machine used to top out at, which makes it an easy
      sanity-check against anything remembered from an earlier build.
- [x] **127.** ^heavy-furnace-which-note The tooltip note says it was **scaled down at every tier**, not that
      it was **trimmed to fit**. What picks the note is now the bottom tier: this machine's
      copper tier is 4 where the definition asked for 10, so the whole thing came down and
      the note has to say so, because that is the fact explaining the other three tiers as
      well. The trimmed note is still correct for the Bait Maker, Mayonnaise Machine and
      Charcoal Kiln, whose copper tiers are untouched and whose iridium alone sits at 99 - so
      both notes are reachable and worth seeing side by side. Check all four tiers of the
      furnace: every one should carry the scaled-down note, not the iridium alone.
- [x] **128.** ^ladder-change-touches-nothing-else **What else moved**, and this is the item that catches an
      over-general fix. The Bait Maker, Mayonnaise Machine and Charcoal Kiln must still be
      10 / 25 / 50 / **99**, and the other nine still full at 10 / 25 / 50 / 100. The Wood
      Chipper is the one exception and it moved for its own reason: the shave change left it
      alone at 4 / 10 / 20 / 40, and the scaling change the same day took it to
      5 / 12 / 25 / **49** - see section Y. So a chipper still reading 40 means the scaling
      change did not land, and anything other than those two figures means something else is
      wrong.
- [x] **129.** ^heavy-furnace-existing-save An Iridium Heavy Furnace **already placed in a save** picks up 39 when
      the save loads, without being rebuilt - the capacity lives in `Data/Machines`, not in
      the placed object. One that is mid-operation when the save is reloaded should finish
      the batch it started and only then ask for the new count. Worth doing deliberately:
      load ore into one, save and quit, reload, and watch it complete.
- [x] **130.** ^heavy-furnace-price-ratio The craft and the price follow the capacity, because both are per unit of
      it. The Iridium craft is **1,560 Copper Ore, 3,900 Stone and 117 Iron Bar** - the
      stone needs four inventory slots, which is fine, since crafting counts across the
      whole inventory and only loading was ever held to a single stack. Clint's prices
      across the four tiers should stay in the ratio **4 : 10 : 20 : 39**.

---

## W. The Preserves Jar's art is named after the Preserves Jar

Its four sprites were filed as "Copper Jar.png" through the definition's `SpriteName`, a
leftover from when the machine itself was called a Copper Jar. The name changed and the
files did not, so thirteen machines took their art from their own `Name` and one did not -
an exception an art pack author had no way to guess. On 2026-11-28 the eight files, four in
`Stock` and four in `Vivid`, were renamed to "Copper Preserves Jar.png" and the override
dropped. `SpriteName` itself stays, as something a content pack may declare; nothing in
this pack does.

The validator proves the files exist under the names the lookup now builds, and that the
lookup still honours a declared `SpriteName`. What it cannot prove is that the game draws
them, which is what these two items are for. Items **68**, **69** and **70** were confirmed
against the old filenames; nothing about those three changed except the jar, which is
covered here rather than by re-walking 56 machines.

- [x] **131.** ^jar-art-still-loads All four Preserves Jars still wear their own art, placed and in inventory,
      and the SMAPI log is silent about them. A missed rename shows up as the jar wearing
      vanilla's Preserves Jar sprite with an ERROR per tier naming
      `assets/Stock/<Tier> Preserves Jar.png` - which is the loud failure, so the log is
      the fast check.
- [x] **132.** ^jar-still-on-appearance-page The Preserves Jar is **still on the Appearance page**, offering Stock and
      Vivid. This is the half that a half-done rename would break quietly: the page lists
      only machines with more than one style, so renaming `Stock` and forgetting `Vivid`
      would leave the jar drawing correctly from Stock and silently dropping off the page
      with the player's choice stranded. Switch it to Vivid and back, and check that placed
      jars repaint both ways.

---

## X. The example art pack

`examples/[BP] Example Art Pack` is the companion to `[BP] Example Extension`: the same
content-pack mechanism, used for artwork instead of machines. A manifest, a folder under
`assets/`, and twelve PNGs copied from this mod's own `Vivid` - no JSON, since an art pack
has no data to declare. Its own README is the teaching document.

Its style is named **Vivid Example** rather than `Vivid` deliberately, and that is the
point of items **135** and **136**. Validate the three together:

```
dotnet tools/validate/bin/Debug/net10.0/validate.dll . "examples/[BP] Example Extension" "examples/[BP] Example Art Pack"
```

- [x] **133.** ^art-pack-drops-in Drop it into Mods beside this mod. "Vivid Example" appears in the Appearance
      dropdown for the **Cask, Keg and Preserves Jar**, and the art is the same as Vivid's
      because it is a copy of it. Pick it on all three and check placed machines repaint.
- [x] **134.** ^art-pack-only-three The other eleven machines are **unaffected**: no "Vivid Example" in their
      dropdowns, and the nine with no alternatives at all still have no dropdown. A style
      is offered only for the machines it has sprites for, and this one covers three.
- [x] **135.** ^art-pack-collides-when-renamed Rename the pack's style folder from `Vivid Example` to
      `Vivid` and the pack goes **completely dead, in silence**. This mod is scanned before
      any content pack and the first source offering a file wins, so every sprite in the
      pack is ignored while `Vivid` stays in the dropdown, put there by this mod. Nothing
      is logged, because from the mod's side the file WAS found.

      That is the documented behaviour rather than a bug - a pack replacing a sprite should
      have to name its own style, so the player makes a visible choice - but it is the one
      rule in the art system that costs an afternoon to rediscover, which is why the pack's
      README leads with it and `tools/validate` now fails on it. Confirm both halves: that
      the art does not appear, and that the validator catches it when pointed at both
      folders. Rename it back afterwards.
- [x] **136.** ^art-pack-second-frames Nothing here exercises a second frame, because the Cask, Keg and Preserves
      Jar do not animate. An art pack covering the Furnace, Heavy Furnace, Charcoal Kiln,
      Fish Smoker or Loom needs the `(working)` or `(ready)` file too, and leaving it out
      is an ERROR in the log with the filename it wanted - section H item **73** covers
      that path from this mod's own assets. Worth doing once from a PACK rather than from
      the mod: copy a Furnace set into the pack's style, delete the `(working)` file, and
      check the error still names the pack's path.
- [x] **137.** ^art-pack-removed-cleanly Remove the pack with a machine still set to "Vivid Example". The row must
      stay on the Appearance page marked `(not installed)` and the machine must wear Stock
      rather than vanilla's sprite. Put the pack back and the setting should take effect
      again untouched. Same rule as items **107** and **108**, from a content pack instead
      of a folder inside this mod.

---

## Y. Capacity scales continuously

Changed on 2026-11-28, the same day as section V and after it. `CapacityLadder.Ladder` used
to scale the ladder in fifths of 10 / 25 / 50 / 100 and shave the top tier where that was
all it took. It now scales every tier by one factor - the ceiling over the top tier, rounded
away from zero - and floors the result at 2 / 3 / 4 / 5 so a tier always holds more than the
tier below it. `ShaveFloor`, the fifths and the shaved-or-reduced distinction are gone from
the arithmetic.

**Thirteen of the fourteen do not move**, the Heavy Furnace included, which is item **142**.
The Wood Chipper moves, and the example pack's Slime Egg-Press stops being a flat line.

The validator's band table went with the scheme, because scaling by one factor has no bands
left to pin. What replaced it is a property sweep over every ceiling from 5 to 2,000 - the
ladder climbs, fits under the ceiling, honours its floor, never exceeds what was asked for,
and never buys less machine for more room - plus explicit rows for the figures in this file.
So a number written here that disagrees with the code fails the build rather than sitting
quietly.

- [x] **138.** ^chipper-49 An Iridium Wood Chipper is capacity **49**, not 40. Its tooltip, what it
      accepts and what it returns should all say 49. The other three tiers are **5 / 12 /
      25** and are deliberately not round numbers - they are 49/100 of the normal ladder,
      rounded.
- [x] **139.** ^chipper-49-loads **It loads and it does not overflow.** Hand it a stack of 999 hardwood:
      it should take 49 and leave **950**. Then collect a batch - 49 operations at up to 20
      wood each is at most **980**, inside a 999 stack, so nothing should be lost. That 980
      is the number the ceiling was computed from, so anything lost here means the ceiling
      is wrong rather than the rounding.
- [x] **140.** ^chipper-price-follows The price followed the capacity, because it is per unit of it. The
      Wood Chipper is purchase-only from Robin with no recipe, so this is a shop price at
      1,000g per unit: the Iridium one should now be **49,000g** against the old 40,000g.
      Check the other three tiers moved in proportion - 5,000 / 12,000 / 25,000.
- [x] **141.** ^slime-press-climbs The example pack's Slime Egg-Press is **2 / 3 / 5 / 9**, and its four
      tiers are four different numbers. Under the old scheme it was 9 / 9 / 9 / 9 - four
      tiers that cost different amounts to build and did identical work - which is most of
      why this change happened. Needs `[BP] Example Extension` installed. Its sprites are
      deliberately absent, so expect the four art errors in the log and vanilla's own Slime
      Egg-Press picture.
- [x] **142.** ^scaling-touches-thirteen **Thirteen machines did not move.** The Heavy Furnace must still be
      4 / 10 / 20 / **39**, the Bait Maker, Mayonnaise Machine and Charcoal Kiln still
      10 / 25 / 50 / **99**, and the other nine still 10 / 25 / 50 / **100**. The furnace is
      the interesting one: its 39 used to be two fifths shaved by one and is now the ceiling
      taken directly, so the same number arrives by a different route and the whole of
      section V still stands.
- [x] **143.** ^scaling-with-stack-mod With a stack-size mod the ladders climb smoothly rather than in jumps,
      which is the visible difference from the old scheme. At a **1,080** stack the Wood
      Chipper should be **5 / 14 / 27 / 54** and the Heavy Furnace **4 / 11 / 22 / 43**. At
      **2,500** all fourteen should be at the full 10 / 25 / 50 / 100, and that figure is
      exact rather than round - at 2,499 the Heavy Furnace alone drops to 10 / 25 / 50 / 99,
      because it needs 25 x 100 in one load. The README quotes the 2,500, and it quotes it as
      "all machines included in the mod" on purpose: the example pack's Slime Egg-Press is
      still only 3 / 6 / 13 / 25 there and does not reach full capacity until a 10,000 stack.
- [x] **144.** ^floor-not-exercised **Nothing in this pack reaches the floor**, which is worth stating rather
      than discovering. The smallest ladder here is the Heavy Furnace's 4 / 10 / 20 / 39,
      well clear of 2 / 3 / 4 / 5, and the floor does not lift a single tier until a machine
      wants **67 items an operation** - at which point a 999 stack leaves a ceiling of 14 and
      the copper tier would otherwise round to 1. So the floor only exists for content packs,
      the Slime Egg-Press included. Four distinct tiers survive up to 199 items an operation;
      past that they tie, which ARCHITECTURE.md lists as a known limit. The validator pins
      the floor against synthetic ladders for exactly this reason - with nothing shipped
      exercising it, removing it would otherwise pass every check in the suite.

      *Confirmed 2026-11-29, and the "nothing reaches it" above holds only at a 999 stack.
      Stack Size Changer can lower the stack BELOW 999, which reaches the floor from the
      other direction and makes this testable after all. At a **500** stack the Slime
      Egg-Press is exactly **2 / 3 / 4 / 5** - the floor showing through, with every scaled
      value under it. At **400** it is **2 / 3 / 4 / 4**: the ceiling is 400 / 100 = 4,
      below the floor's top rung of 5, so the terminal clamp wins and the top two tiers
      tie. That is the first time the clamp-below-the-floor branch has been seen outside
      the validator's synthetic ladders, and it behaved as designed.*

      *Accepted rather than fixed. The choice at that point is between two machines that
      cost different amounts and do identical work, and a machine that cannot be used at
      all - and this mod takes the first, so everything stays usable even where a tier ends
      up pointless to build. A stack that low is also outside what the mod claims to
      support.*
- [x] **145.** ^chipper-existing-save An Iridium Wood Chipper **already placed in a save** picks up 49 when
      the save loads, the same way item **129** checks the Heavy Furnace. One that is
      mid-operation when the save is reloaded should finish the batch it started and only
      then ask for the new count.

---

## Z. The doubled Mod Options button

Split out of item **88** on 2026-11-28, when the database's answers were copied into this
file. It had been marked failing there, which made a test of the example pack's config
toggle carry a symptom that has nothing to do with the example pack - and hid the
reasoning, because everything below an item's first blank line was being dropped from the
generated page at the time.

Seen once, on 2026-11-26. Intermittent, and it would not reproduce on the previous build
either.

- [-] **146.** ^doubled-mod-options-button Two "Mod Options" buttons stacked on the vanilla Options page. The
      button is GMCM's, not this mod's, and the known cause is another mod stashing and
      replacing `GameMenu`, which makes GMCM insert its button a second time. Checked that
      it cannot be us, two ways:

      - the mod contains no menu symbol at all - no `activeClickableMenu`, no `GameMenu`,
        no `IClickableMenu`, no `MenuChanged` handler and no Harmony. Three SMAPI events
        (`AssetRequested`, `GameLaunched`, `SaveLoaded`) and one `api.Register`.
      - the only indirect route would be the ~60 `InvalidateCache` calls `Rebuild` fires
        from inside GMCM's own Save callback, with a menu open. SMAPI's
        `CoreAssetPropagator` contains the word "menu" zero times, so propagation cannot
        construct or replace one.

      Say the conclusion honestly: this mod SHOULD NOT be able to cause this, and no
      mechanism was found on two separate readings. But since it cannot be reproduced in
      any context, it cannot be ruled out 100%. "We looked and found nothing" is weaker
      than it sounds. The same note is on `ConfigMenu.Register`, which is where anyone
      chasing this next would look first.

      **Marked n/a on 2026-11-29: it will not reproduce, so there is no test to run.** It
      has not come back even intermittently, which makes "remove this mod and look"
      impractical rather than merely slow - with nothing to observe, a clean Options page
      says nothing about a symptom seen once. So this closes as n/a and not as passed: "it
      did not happen again" is a different answer from "it does not happen", and only one
      of them is worth recording. If it ever does return, the reasoning above is the
      starting point, and the first move is still to look with Bulk Processing disabled and
      nothing else changed - several mods in that install replace menus wholesale.

---

## AA. Changing language without restarting

New on 2026-11-29, with the fix for item **121**. `ModEntry.OnLocaleChanged` throws away the
four written assets when the player switches language, which is the only thing that makes a
switch take effect without a restart - the names in `Data/BigCraftables` carry vanilla's
token now and resolve per draw, but the derived `ParsedItemData` is cached until the asset it
came from is invalidated.

- [x] **147.** ^language-switch-no-restart Switch the game's language with a save loaded, then look at a bulk machine
      without restarting. Its name should change language on the spot. The quickest look is
      a machine in inventory, since the cursor name redraws immediately.

      Before the fix this needed a restart and did not work even then, which is what item
      **121** found. The restart part is now the easy half: what this item adds is that the
      switch alone is enough.

      *Confirmed 2026-11-29: the name changes language on the spot, no restart.*

- [x] **148.** ^locale-change-logs-once One DEBUG line per switch, naming both languages: `Language changed from en
      to fr; reloaded the text assets.` It is there to make the handler's firing visible at
      all - an invalidation has no symptom of its own when it works, and a handler that
      never ran would look exactly like one that ran and found nothing to do.

      Two switches should give two lines, not one and not sixty. The sixty would mean
      `Rebuild` is being called instead, which is the heavier path and the wrong one: no
      capacity depends on the language.

      *Confirmed 2026-11-29.*

- [-] **149.** ^own-strings-follow-language The strings this mod translates ITSELF - the tier words, the machine
      descriptions, the capacity notes - should follow a mid-session switch too. This is
      what the handler is actually for: unlike the machine name, these come from
      `helper.Translation` at the moment the asset is edited, so nothing in the data can
      resolve them later.

      *Marked n/a 2026-11-29: unobservable with only `i18n/default.json` in the mod.* Every
      language falls back to the same English string, so a correct switch and a frozen one
      look identical. It becomes testable the day a translation arrives, and that is the day
      it would have become a bug report, which is why the handler went in now rather than
      then.

---

## Known gaps

- The 56 machines are not individually exercised. Section C covers one tier of each kind;
  the others differ only by the capacity multiplier.
- Multiplayer is untested and not covered here.
- French has now been checked, and it found one real bug - see item **121**. The switch
  back turned out to be recoverable after all, so this stopped being a gap in the testing.
  Everything resolved as a menu is drawn came out French, product rows and machine config
  rows alike; the item names in game stay English even on a clean start in French, because
  that one string is baked into `Data/BigCraftables` at load time, and the crafting menu is
  wrong the same way from its own baked copy in `Data/CraftingRecipes`. Only French has
  been looked at, and only the surfaces those two items name.
- Only one other mod's data is exercised, in section N, and only the one recipe. Nothing
  here covers a large mod list or a mod that adds machines of its own.
- Several items need a save further along than the test save, or a specific day or season
  (the Wood Chipper's winter gate, item **14**; the full recipe set for section B).
- Nothing here depends on upgrading from an older release, because there is not one.
  This ships as a new mod with a new id, and the Content Patcher build never left this
  machine.
