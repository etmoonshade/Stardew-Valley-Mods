# Player-visible text

Every string a player can read, grouped by where they read it. The strings are
read straight out of `i18n/default.json`, so this file cannot drift from what the
mod shows; the groupings and the notes are written by hand.

To change any of it, edit `i18n/default.json` at the key given. The C# carries an
English fallback for every key as well, used only when a key is missing
entirely, so a changed string wants changing in both places or the fallback
becomes a stale second opinion.

A `{{token}}` is filled in at runtime. Tokens may be moved or repeated within a
string but must not be deleted: a token dropped from a string takes a live
number out of the game and replaces it with nothing.

`tools/validate` enforces the structure - that every key the code asks for exists,
that nothing here is unreachable, and that every `{{token}}` a string quotes is one
its call site actually supplies. It has no opinion whatever about the wording.

Regenerate this file after editing: `python tools/text_review.py`.

## The machines themselves

Item names and tooltips, written into `Data/BigCraftables` and
`Data/CraftingRecipes`. This is the text on the item, in the shop, in the
crafting menu and under the cursor - the most-read text in the mod.

`machine.tiered` builds all 56 item names. `{{tier}}` comes from the four
keys above it and `{{machine}}` from the game's own name for the machine
being scaled up, so a translation reorders the two here once rather than
fourteen times.

**`tier.copper`**

```
Copper
```

**`tier.iron`**

```
Iron
```

**`tier.gold`**

```
Gold
```

**`tier.iridium`**

```
Iridium
```

**`machine.tiered`**

> tokens: `{{tier}}`, `{{machine}}`

```
{{tier}} {{machine}}
```

**`machine.Furnace.description`**

> tokens: `{{input}}`, `{{fuel}}`, `{{output}}`

```
Smelts {{input}} ore with {{fuel}} coal to produce {{output}} bars at a time.
```

**`machine.HeavyFurnace.description`**

> tokens: `{{input}}`, `{{fuel}}`, `{{output}}`

```
Smelts {{input}} ore with {{fuel}} coal to produce {{output}} bars at a time. More coal-efficient than a normal furnace.
```

**`machine.WoodChipper.description`**

> tokens: `{{count}}`

```
Put in {{count}} pieces of hardwood to process it into regular wood.
```

**`machine.CharcoalKiln.description`**

> tokens: `{{input}}`, `{{output}}`

```
Processes {{input}} pieces of wood into {{output}} chunks of charcoal.
```

**`machine.BaitMaker.description`**

> tokens: `{{count}}`

```
Processes {{count}} fish at a time to make bait to help catch more of that fish.
```

**`machine.CheesePress.description`**

> tokens: `{{count}}`, `{{count}}`

```
Turns {{count}} milk into {{count}} pieces of cheese.
```

**`machine.MayonnaiseMachine.description`**

> tokens: `{{count}}`, `{{count}}`

```
Makes {{count}} mayonnaise from {{count}} eggs at a time.
```

**`machine.OilMaker.description`**

> tokens: `{{count}}`

```
Makes {{count}} bottles of oil at a time.
```

**`machine.Dehydrator.description`**

> tokens: `{{count}}`

```
A bulk dehydrator that dries {{count}} loads at once.
```

**`machine.FishSmoker.description`**

> tokens: `{{input}}`, `{{fuel}}`

```
A bigger fish smoker that can handle {{input}} fish at once. Requires {{fuel}} coal.
```

**`machine.Loom.description`**

> tokens: `{{count}}`

```
A loom with... extra wheels or something? Spins {{count}} pieces of wool at once.
```

**`machine.Cask.description`**

> tokens: `{{count}}`, `{{count}}`

```
Ages {{count}} products at a time - {{count}} times the capacity of a normal cask.
```

**`machine.Keg.description`**

> tokens: `{{count}}`, `{{count}}`

```
Brews {{count}} items at a time - {{count}} times the capacity of a normal keg.
```

**`machine.PreservesJar.description`**

> tokens: `{{count}}`

```
Makes pickles & jam, {{count}} at a time.
```

## Appended to a machine's tooltip

One of these is added to the end of the description above when the stack
limit has cut that tier. Only one can apply at a time, and neither applies
to most tiers.

**`msg.stackNote`**

```
Trimmed slightly to allow for a full load to be processed within stack limits (input or output).
```

**`msg.stackLadder`**

```
Scaled down to allow full loads to be processed in all machines within stack limits (input or output).
```

## Red message over the player's head

Shown in the game world when a machine is handed too little to run a batch.
This is the only text here that interrupts the player, so it is the one
place where length really costs something.

**`msg.needsCount`**

> tokens: `{{count}}`

```
Requires {{count}} similar items.
```

**`msg.needsFuel`**

> tokens: `{{count}}`

```
Requires {{count}} coal to process the load.
```

## Config menu: the front page

What you see on opening the mod's settings.

**`config.intro`**

```
Options below. Headers are clickable.
```

**`config.page.machines`**

```
Machine Toggles
```

**`config.page.machines.tooltip`**

```
Allows turning individual bulk machine types on and off. Doesn't affect vanilla.
```

**`config.page.appearance`**

```
Appearance
```

**`config.page.appearance.tooltip`**

```
Allows you to choose art packs.
```

**`config.page.difficulty`**

```
Difficulty
```

**`config.page.difficulty.tooltip`**

```
Change recipe requirements, overall prices, and batch sizes.
```

**`config.page.machineOptions`**

```
Machine Options
```

**`config.page.machineOptions.tooltip`**

```
Options, of course. Per-machine speeds, overall bulk processing speed, the keep-quality toggle, and let the casks work anywhere.
```

**`config.page.products`**

```
Cask Products
```

**`config.page.products.tooltip`**

```
Allows turning individual products on and off for bulk casks. Use this if you think aging smoked fish is silly or something.
```

## Config menu: Machine Toggles

One row per machine. The row LABEL is not from here either - it is the
game's own untiered name for the machine. See the note at the end.

**`config.machines.intro`**

```
Turning a machine off disables both recipes and shop purchases. Does *not* affect machines already in inventory or placed.
```

**`config.machine.from`**

> tokens: `{{source}}`

```
From {{source}}
```

## Config menu: Appearance

One row per machine that has a choice of artwork. `notInstalled` marks a
style the config names but that is no longer on disk; `noneInstalled`
replaces the whole page when no art pack is installed at all.

**`config.appearance.intro`**

```
The mod ships with a couple of options for artwork, but adding art for a machine will add it here so you can pick it.
```

**`config.appearance.notInstalled`**

> tokens: `{{style}}`

```
{{style}} (not installed)
```

**`config.appearance.noneInstalled`**

```
No alternative art is installed - either redownload the mod to get the built-in choices, or go find (or make) an art pack.
```

## Config menu: Difficulty

Costs, prices and batch sizes. `stackNote` is a live figure read from the
game, so the number must stay a token.

**`config.IngredientScale.name`**

```
Crafting cost
```

**`config.IngredientScale.description`**

```
Multiplier for every ingredient cost. 0.5x is half price, 2x is double price.
```

**`config.PriceScale.name`**

```
Shop price
```

**`config.PriceScale.description`**

```
Multiplies what the shops charge. 0.5x is half price, 2x is double price.
```

**`config.RequireBars.name`**

```
Recipes need metal bars?
```

**`config.RequireBars.description`**

```
By default, recipes also need metal bars equivalent to half the tier. Turn this off to get it closer to vanilla (where you only pay the materials you'd spend to make <x> of each machine).
```

**`config.BatchLimit.name`**

```
Batch size limit
```

**`config.BatchLimit.description`**

```
Detect: Detects the stack size limit and sets machine capacity accordingly.
Clamp to 999: Forces the vanilla input/output stack size limit, regardless of settings.
No output limit: Ignores stack size for output - output above the max stack size is *lost*. An input limit of the detected stack size is still enforced, since you can't insert more than one stack into a machine.
```

**`config.BatchLimit.values.detect`**

```
Detect
```

**`config.BatchLimit.values.vanilla`**

```
Clamp to 999
```

**`config.BatchLimit.values.unlimited`**

```
No output limit (may lose items)
```

**`config.difficulty.stackNote`**

> tokens: `{{size}}`

```
Reminder that stack sizes *below* vanilla's 999 aren't supported. If you're playing with a stack size below that, why are you using this mod?

The game currently reports a maximum stack of {{size}}.
```

## Config menu: Machine Options

Speed, quality and cask locations, then a per-machine speed row for each of
the fourteen. `speed.effective` is the tooltip under every one of those rows.

**`config.ProcessingSpeed.name`**

```
All machines
```

**`config.ProcessingSpeed.description`**

```
2x doubles speed, 0.5x halves speed. Note that the calculation on the dehydrator (in-game and in the menu) can be screwy, since it calculates the time until the next morning and *then* applies the speed multiplier.
```

**`config.PreserveQuality.name`**

```
Keep input quality
```

**`config.PreserveQuality.description`**

```
Toggles whether the quality of the product is kept. With this on, quality in == quality out. Without it, it follows vanilla's rules.
```

**`config.CaskLocations.name`**

```
Where casks work
```

**`config.CaskLocations.description`**

```
This setting does *not* affect vanilla casks, and I'm not adding that. There's a mod out there for that if you want it.

Anywhere: Place your casks where you want! Town, Ginger Island, wherever.
Cellar only: Vanilla settings, only allows placing casks in areas marked as a cellar (e.g. your cellar, SVE's windery).
```

**`config.CaskLocations.values.anywhere`**

```
Anywhere
```

**`config.CaskLocations.values.vanillarules`**

```
Cellar only
```

**`config.speed.perMachine`**

```
Per Machine
```

**`config.speed.perMachine.intro`**

```
Multipliers stack multiplicatively (of course). So 4x overall speed and 4x machine speed is 16x, not 8x.
```

**`config.speed.effective`**

> tokens: `{{speed}}`

```
Currently {{speed}}x overall.
```

## Config menu: Cask Products

One row per product a bulk cask will age. `product.days` is the tooltip
under every row. The row LABELS are not in this file at all any more -- they
are the game's own item names, read off each product's input. See the
section at the end.

**`config.products.intro`**

```
Hover each entry to see how long it'll take to process in the cask.
```

**`config.product.days`**

> tokens: `{{days}}`

```
{{days}} days per quality step. Iridium takes twice the number of days.
```

## Text that is NOT in this file

Three kinds of player-visible text do not come from `i18n/default.json`, each
for a different reason.

**Machine row labels in the config menu.** The Machine Toggles, Appearance
and Per Machine pages -- 42 rows -- label each row with the game's own
untiered name for the machine the definition derives from, read through
`ItemRegistry.GetData(DeriveFrom).DisplayName`. They used to read `Name` out
of `machines/*.json`, which meant all 42 were English whatever the language,
because the only name key carried a tier and a config row wants the machine
without one.

That removed the fourteen `machine.<Id>.name` keys as well. Each held nothing
but English word order -- "{{tier}} Furnace" -- so they are now one shared
`machine.tiered`. A `machine.<Id>.name` key still WINS where one exists, which
is how the example content pack names its own machine, and a
`machine.<Id>.base` key overrides just the untiered part. This mod ships
neither. `machine.PreservesJar.base` set to "Jar" is how to get "Copper Jar"
back instead of the game's own "Copper Preserves Jar".

**Every row label in Cask Products.** All twenty-six -- the twenty this mod
adds and the six it reads out of vanilla's cask data -- name themselves from
their own input item, through `ItemRegistry.GetData(...).DisplayName`. That is
the same field `Object.GetObjectDisplayName` reads before it wraps a flavour
around it, so a row says exactly what the player's inventory says, in the
player's language, and says the base name rather than one flavour of it.

This replaced twenty keys that duplicated names the game had already
translated. It also fixed the six inherited products, which had no key to
duplicate and so were hard-coded English -- Wine, Beer, Cheese, Goat Cheese,
Mead, Pale Ale -- in every language. A `product.<Id>.name` key still WINS
where one exists, which is how a content pack renames a row or names a
product it declared by context tag instead of an item id. This mod ships
none.

**"Casks can only be placed in a cellar."** Not this mod's string at all. When
the cask location setting is set to the vanilla rules, the refusal reuses the
game's own `Strings\Objects:CaskNoCellar`, so it is already translated
everywhere and matches what the vanilla cask says word for word.

Console and log output is not player text and is not listed here.
