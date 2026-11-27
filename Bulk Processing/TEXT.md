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

**`machine.Furnace.name`**

> tokens: `{{tier}}`

```
{{tier}} Furnace
```

**`machine.Furnace.description`**

> tokens: `{{input}}`, `{{fuel}}`, `{{output}}`

```
Smelts {{input}} ore with {{fuel}} coal to produce {{output}} bars at a time.
```

**`machine.HeavyFurnace.name`**

> tokens: `{{tier}}`

```
{{tier}} Heavy Furnace
```

**`machine.HeavyFurnace.description`**

> tokens: `{{input}}`, `{{fuel}}`, `{{output}}`

```
Smelts {{input}} ore with {{fuel}} coal to produce {{output}} bars at a time. A heavy furnace is five ordinary furnaces in one, so it wants five times the ore and burns less coal for it.
```

**`machine.WoodChipper.name`**

> tokens: `{{tier}}`

```
{{tier}} Wood Chipper
```

**`machine.WoodChipper.description`**

> tokens: `{{count}}`, `{{count}}`

```
Chips {{count}} loads at a time - {{count}} times the capacity of a normal wood chipper.
```

**`machine.CharcoalKiln.name`**

> tokens: `{{tier}}`

```
{{tier}} Charcoal Kiln
```

**`machine.CharcoalKiln.description`**

> tokens: `{{count}}`, `{{count}}`

```
Burns {{count}} loads at a time - {{count}} times the capacity of a normal charcoal kiln.
```

**`machine.BaitMaker.name`**

> tokens: `{{tier}}`

```
{{tier}} Bait Maker
```

**`machine.BaitMaker.description`**

> tokens: `{{count}}`, `{{count}}`

```
Grinds {{count}} loads at a time - {{count}} times the capacity of a normal bait maker.
```

**`machine.CheesePress.name`**

> tokens: `{{tier}}`

```
{{tier}} Cheese Press
```

**`machine.CheesePress.description`**

> tokens: `{{count}}`, `{{count}}`

```
Presses {{count}} loads at a time - {{count}} times the capacity of a normal cheese press.
```

**`machine.MayonnaiseMachine.name`**

> tokens: `{{tier}}`

```
{{tier}} Mayonnaise Machine
```

**`machine.MayonnaiseMachine.description`**

> tokens: `{{count}}`, `{{count}}`

```
Whips {{count}} loads at a time - {{count}} times the capacity of a normal mayonnaise machine.
```

**`machine.OilMaker.name`**

> tokens: `{{tier}}`

```
{{tier}} Oil Maker
```

**`machine.OilMaker.description`**

> tokens: `{{count}}`, `{{count}}`

```
Presses {{count}} loads at a time - {{count}} times the capacity of a normal oil maker.
```

**`machine.Dehydrator.name`**

> tokens: `{{tier}}`

```
{{tier}} Dehydrator
```

**`machine.Dehydrator.description`**

> tokens: `{{count}}`, `{{count}}`

```
Dries {{count}} loads at a time - {{count}} times the capacity of a normal dehydrator.
```

**`machine.FishSmoker.name`**

> tokens: `{{tier}}`

```
{{tier}} Fish Smoker
```

**`machine.FishSmoker.description`**

> tokens: `{{input}}`, `{{fuel}}`

```
Smokes {{input}} fish with {{fuel}} coal at a time, keeping the quality that went in.
```

**`machine.Loom.name`**

> tokens: `{{tier}}`

```
{{tier}} Loom
```

**`machine.Loom.description`**

> tokens: `{{count}}`, `{{count}}`

```
Weaves {{count}} loads at a time - {{count}} times the capacity of a normal loom.
```

**`machine.Cask.name`**

> tokens: `{{tier}}`

```
{{tier}} Cask
```

**`machine.Cask.description`**

> tokens: `{{count}}`, `{{count}}`

```
Ages {{count}} products at a time - {{count}} times the capacity of a normal cask.
```

**`machine.Keg.name`**

> tokens: `{{tier}}`

```
{{tier}} Keg
```

**`machine.Keg.description`**

> tokens: `{{count}}`, `{{count}}`

```
Brews {{count}} items at a time - {{count}} times the capacity of a normal keg.
```

**`machine.PreservesJar.name`**

> tokens: `{{tier}}`

```
{{tier}} Jar
```

**`machine.PreservesJar.description`**

> tokens: `{{count}}`, `{{count}}`

```
Preserves {{count}} items at a time - {{count}} times the capacity of a normal preserves jar.
```

## Appended to a machine's tooltip

One of these is added to the end of the description above when the stack
limit has cut that tier. Only one can apply at a time, and neither applies
to most tiers.

**`msg.stackNote`**

```
Trimmed a little below the round number so a full load, and everything it produces, fits in a single stack.
```

**`msg.stackLadder`**

```
On its smaller ladder, because a full load on the normal one would not fit in a single stack.
```

## Red message over the player's head

Shown in the game world when a machine is handed too little to run a batch.
This is the only text here that interrupts the player, so it is the one
place where length really costs something.

**`msg.needsCount`**

> tokens: `{{count}}`

```
This needs {{count}} of the same item at once.
```

**`msg.needsFuel`**

> tokens: `{{count}}`

```
This needs {{count}} coal to run a full load.
```

## Config menu: the front page

What you see on opening the mod's settings.

**`config.intro`**

```
Bulk versions of fourteen machines, in four tiers each. Everything below can be changed mid-save.
```

**`config.page.machines`**

```
Machine Toggles
```

**`config.page.machines.tooltip`**

```
Which machines this mod adds.
```

**`config.page.appearance`**

```
Appearance
```

**`config.page.appearance.tooltip`**

```
The artwork each machine uses.
```

**`config.page.difficulty`**

```
Difficulty
```

**`config.page.difficulty.tooltip`**

```
Costs, prices and batch sizes.
```

**`config.page.machineOptions`**

```
Machine Options
```

**`config.page.machineOptions.tooltip`**

```
How fast machines work, what quality they return, and where casks work.
```

**`config.page.products`**

```
Cask Products
```

**`config.page.products.tooltip`**

```
What a bulk cask will age.
```

## Config menu: Machine Toggles

One row per machine. The row LABEL is the machine's `Name` from
`machines/*.json`, not from here - see the note at the end.

**`config.machines.intro`**

```
Turning a machine off removes it from shops and recipes. Any already placed stays where it is, so switch one off only if you have none out.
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
Stock is this pack's own artwork. Other entries are folders under assets, here or in any art pack you have installed. Machines with only one option are left out, except where the style you chose is no longer installed - those stay so you can change them back.
```

**`config.appearance.notInstalled`**

> tokens: `{{style}}`

```
{{style}} (not installed)
```

**`config.appearance.noneInstalled`**

```
No alternative artwork is installed, so there is nothing to choose. Art packs add folders under assets, and any machine they cover will appear here.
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
Multiplies every ingredient count. 0.5 is half price.
```

**`config.PriceScale.name`**

```
Shop price
```

**`config.PriceScale.description`**

```
Multiplies what the shops charge.
```

**`config.RequireBars.name`**

```
Recipes need metal bars
```

**`config.RequireBars.description`**

```
Each tier asks for half its capacity in its own metal. Turning this off drops the bars from the recipe and from the price.
```

**`config.BatchLimit.name`**

```
Batch size limit
```

**`config.BatchLimit.description`**

```
Anything a batch produces beyond one stack is lost, so capacity is trimmed to fit whichever limit you pick. This governs the output only: a load is always held to one stack, because the game will not accept more than that in one go.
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
2 means twice as fast. Every machine, the dehydrator included - at 16 that one is ready in about an hour instead of next morning.
```

**`config.PreserveQuality.name`**

```
Keep input quality
```

**`config.PreserveQuality.description`**

```
Outputs come out at the quality that went in. With this off, machines behave exactly as vanilla's do.
```

**`config.CaskLocations.name`**

```
Where casks work
```

**`config.CaskLocations.description`**

```
Anywhere, or the cellar and any room a mod marks as a cask room - which is what vanilla allows.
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
These multiply the figure above, so 1 means no change. An overall speed of 2 with a furnace at 0.5 leaves the furnace at vanilla speed while everything else is doubled.
```

**`config.speed.effective`**

> tokens: `{{speed}}`

```
Currently {{speed}}x overall.
```

## Config menu: Cask Products

One row per product a bulk cask will age. `product.days` is the tooltip
under every row; the names below it are the row labels.

**`config.products.intro`**

```
Each product climbs one quality step at a time. The six the game's own cask handles are read from its data rather than listed here, so a new one in a game update appears on its own.
```

**`config.product.days`**

> tokens: `{{days}}`

```
{{days}} days per quality step, doubled for the last one.
```

**`product.Caviar.name`**

```
Caviar
```

**`product.Coffee.name`**

```
Coffee
```

**`product.GreenTea.name`**

```
Green Tea
```

**`product.GingerAle.name`**

```
Ginger Ale
```

**`product.Honey.name`**

```
Honey
```

**`product.Jelly.name`**

```
Jelly
```

**`product.Juice.name`**

```
Juice
```

**`product.Pickles.name`**

```
Pickles
```

**`product.Vinegar.name`**

```
Vinegar
```

**`product.AgedRoe.name`**

```
Aged Roe
```

## Text that is NOT in this file

Three kinds of player-visible text do not come from `i18n/default.json`, each
for a different reason.

**Machine row labels in the config menu.** The Machine Toggles, Appearance and
Per Machine pages label each row with the machine's `Name` from its definition
in `machines/*.json` -- "Heavy Furnace", "Mayonnaise Machine". That is
deliberate: the name has to come from the definition so that a machine added by
someone else's content pack gets a label without this mod knowing it exists.
The consequence is that those 42 rows are English regardless of language,
because `machine.<Id>.name` carries a tier ("{{tier}} Furnace") and a config row
wants the machine without one. An untiered key per machine would fix it.

**Six of the Cask Products rows.** Vanilla's own six aged products are read out
of the game's cask data rather than listed here, which is what lets a seventh in
a game update appear on its own. They therefore have no `product.<Id>.name` key,
and fall back to a spelled-out form of the rule id: Wine, Beer, Cheese, Goat
Cheese, Mead, Pale Ale. Correct English, hard-coded. The game already has those
six names translated as items, so reading the display name off the input item
would translate them without adding a key -- see the open question in the
session notes.

**"Casks can only be placed in a cellar."** Not this mod's string at all. When
the cask location setting is set to the vanilla rules, the refusal reuses the
game's own `Strings\Objects:CaskNoCellar`, so it is already translated
everywhere and matches what the vanilla cask says word for word.

Console and log output is not player text and is not listed here.
