# Bulk Processing

A SMAPI mod for Stardew Valley 1.6 that adds bulk versions of fourteen processing
machines, in four tiers each - Copper, Iron, Gold and Iridium. A bulk machine takes a
larger batch in one go and returns the whole batch at once, so a Gold Keg brews fifty
items where vanilla's brews one.

Nothing about vanilla's behaviour is restated. Each bulk machine is a clone of whatever
`Data/Machines` currently says about the machine it scales, with every count multiplied by
its tier capacity. A furnace retuned in a game update is picked up without anyone noticing
it happened, and so is a rule another mod adds - Stardew Valley Expanded's Goose Egg makes
Goose Mayonnaise in a bulk Mayonnaise Machine for the same reason a duck egg makes duck
mayonnaise.

It targets net6.0 through `Pathoschild.Stardew.ModBuildConfig`, so `bin/Debug/net6.0` is a
mod folder SMAPI can load as it is.

## Building and deploying

```
dotnet build                  # compile only
.\tools\deploy.ps1            # clean build, copy to the test folder, verify
```

**Deploy with the script, not by hand.** It builds `--no-incremental` and then compares
hashes, which is the only version of that check worth anything: an incremental build of
unchanged sources was observed to produce a different binary from a clean one, while two
clean builds are byte-identical. Comparing `bin\` against the deployed folder straight
after a copy only proves the copy worked - they are the same file.

Deployment to the Mods folder is deliberately off (`EnableModDeploy=false`). The game
install on this machine is not where this gets tested, and an automatic copy would assert
that the deployed folder matches this one when the copy that matters is carried to another
computer by hand.

`TESTING.md` is the in-game checklist - 109 items, because most of what this mod does
cannot be proven by compiling it. `tools/testbench` renders it as a tickable page.

## The shape of it

Three layers, and only the middle one is new thinking.

**The data** (`machines/*.json`, 349 lines) says what each machine is scaled FROM and what
is true about the bulk version. It never restates vanilla's rules.

**The builders** (`Framework/MachineBuilder.cs`, `Framework/AgingBuilder.cs`) read
vanilla's live `Data/Machines` entry, clone it, and multiply every count by the tier
capacity.

**The injectors** (`Framework/ContentInjector.cs`) put the results into `Data/Machines`,
`Data/BigCraftables`, `Data/CraftingRecipes`, `Data/Shops` and the sprite assets.

### Layout

```
Framework/      the mod
Api/            what other C# mods can call
machines/       the 14 machine definitions - the data
assets/         sprite styles, one folder each
i18n/           translations, maintained by hand
examples/       two worked content packs - one adds machines, one adds art
tools/          deploy.ps1, validate, testbench, text_review.py, ilpeek
TESTING.md      the in-game checklist; tools/testbench renders it as a tickable page
TEXT.md         every string a player can see, and where they see it
```

## How it works

### There is nothing to transcribe, so there is nothing to verify

The rules a bulk machine runs on are vanilla's own objects, cloned at runtime. The class of
bug that a transcription invites - a count copied wrong, a rule that drifts when the game
is patched - cannot occur, because no count is ever copied.

What is left to check is the definitions themselves, and `tools/validate` does that against
the mod's **own** classes and validator rather than a copy of them, so it cannot drift from
what the mod will accept. Every check was mutation-tested: days written as minutes, a
sprite name that no longer matches the files, an unqualified `DeriveFrom`, a tooltip token
nothing supplies, a machine that animates but ships only one frame, a duplicate id, a
translation key the code looks up and the file does not have, an entry in the file nothing
looks up, and a string asking for a token nothing supplies are each caught.

It wants running **twice**, because neither run is a superset of the other:

```
dotnet tools/validate/bin/Debug/net10.0/validate.dll bin/Debug/net6.0
dotnet tools/validate/bin/Debug/net10.0/validate.dll .
```

The first is 256 checks. A built mod folder has the DLL, so the two checks that read it for
API visibility can run. The second is 425, because the source tree has `Framework/`, so the
translation checks can read the key lookups out of it. Each run says which checks it had to
skip and why. `tools/deploy.ps1` does both and fails on either.

### Other people can add machines

`machines/` is read from this mod and from every content pack declaring
`"ContentPackFor": { "UniqueID": "Epsilon.BulkProcessing" }`. Nothing lists the files. Two
definitions sharing an `Id` are merged under one rule: a value that is present replaces, a
collection is added to.

`examples/[BP] Example Extension` is a worked example that adds a cask product, replaces
one of vanilla's, and adds a whole new machine, in 77 lines of JSON and no code.
`examples/[BP] Example Art Pack` is its companion and adds an art style instead, with no
JSON at all. Validate the three together:

```
dotnet tools/validate/bin/Debug/net10.0/validate.dll . "examples/[BP] Example Extension" "examples/[BP] Example Art Pack"
```

That run reports **four failures on purpose**: the extension example ships no artwork, and
a machine without Stock art at all four tiers wears the face of the machine it scales,
which is the one case where a player cannot tell a bulk machine from an ordinary one. The
mod logs an error per tier at startup for the same reason. Add the four PNGs and it passes.

A pack may add machines, art, or both, so the validator takes a folder with `assets/` and
no `machines/` as an art pack rather than an error. The first folder is the mod itself and
still has to have its definitions.

The config menu follows along. A machine that showed up in a content pack gets its enable
toggle, its speed row and its artwork dropdown, because the menu is drawn from whatever
loaded rather than from a list.

Art works the same way. A style is a folder under `assets/`, in this mod or in any pack,
holding PNGs named `<Tier> <Machine>.png`, where `<Machine>` is the definition's own
`Name` - no exceptions, which is the point. A definition may override it with
`SpriteName`, for a display name that is awkward in a filename or for two machines sharing
one set of sprites, and nothing in this pack does: the preserves jar was the last to, and
the files were renamed instead so that the rule an art pack author has to learn is one
sentence long. `SpriteNaming.NameFor` is the single place that resolves it, and
`tools/validate` pins the fall-through because no shipped definition exercises it any
more.

The appearance page lists **only machines with more than one style to choose between** - a
dropdown holding one value is not a setting, and fourteen of them with three worth opening
invites clicking through all of them to find out which. A machine set to a style that is no
longer installed keeps its row anyway, marked `(not installed)`, because otherwise removing
an art pack strands the setting with no way back.

`examples/[BP] Example Art Pack` is the worked example, and it is a manifest plus twelve
PNGs - no JSON, since an art pack has no data to declare. Its style is called **Vivid
Example** rather than `Vivid` on purpose: this mod is scanned before any content pack and
the first source offering a file wins, so a pack folder sharing a name with one shipped
here is shadowed completely and silently. The pack's own README says so, because it is the
one rule in the art system that costs an afternoon to rediscover.

Every rung of the art fallback says something in the log. A chosen style that has nothing
for one machine falls back to Stock with a warning naming the file it looked for; a machine
that animates but ships only a first frame gets an error, because repeating the frame
leaves it looking identical working and idle; and Stock falling through too is an error
rather than a quiet substitution, because it means a file is missing rather than a setting
being unusual.

### The cask

One rule per product rather than one per quality step, because the per-step time comes back
through `overrideMinutesUntilReady` rather than being baked into a rule. Twenty-six rules
cover what would otherwise take seventy-eight.

The six products vanilla handles are not listed anywhere here. They are read out of
vanilla's own cask entry, where each rule carries an `AgingMultiplier` in `CustomData`, and
days per step is 14 divided by it. A seventh in a game update appears on its own.

Flavour survives without anything being said about it. `Object.GetOneCopyFrom` copies
`preserve` and `preservedParentSheetIndex` along with price and name - confirmed by reading
its IL - so cloning the input keeps a Starfruit Wine a Starfruit Wine.

### The numbers compute themselves

- **The stack limit.** `StackLimit.Detect()` asks the game how big a stack is and the
  capacity ladder is fitted to it, so a stack-size mod raises the ceiling without anything
  being configured. Fitting is one move: `CapacityLadder.Ladder` scales every tier by the
  same factor, the ceiling over the top tier, rounded away from zero the way the recipes
  built from it are rounded. A machine whose ceiling is 49 comes out 5 / 12 / 25 / 49. The
  only shaping on top of that is a floor of 2 / 3 / 4 / 5, so a tier always holds more than
  the tier below it.

  This replaced a scheme that scaled only in fifths - the one family of factors that keeps
  10 / 25 / 50 / 100 whole - and then shaved the top tier where that was all it took. It
  went on 2026-11-28, because round numbers were costing real capacity and a whole README
  section to explain: the wood chipper sat at 40 with a ceiling of 49, a machine wanting
  more than 55 items an operation got no ladder at all, and no setting of the shave floor
  could recover either without flattening the gold-to-iridium step. `CapacityLadder.Ladder`
  carries the full accounting.
- **The per-operation size** that trimming depends on is measured from vanilla's rules
  rather than written down, so a machine someone else adds is covered without them knowing
  the rule exists.
- **Loading and output are trimmed separately**, because they are not the same kind of
  problem. A batch that produces more than a stack loses the surplus, which a player may
  choose to accept - that is what the batch-size setting lifts. A batch that *asks* for
  more than a stack cannot be started at all: the game takes the whole input count from
  the one stack being handed to the machine and refuses anything short of it
  (`MachineDataUtility.CanApplyOutput`). So the loading side is held to the real stack
  size in every mode, and no setting can lift it.
- **Ingredients are a dictionary**, so a tier whose metal is already in the vanilla recipe
  folds by addition. Vanilla's keg recipe has a copper and an iron bar in it, and a
  crafting recipe cannot name the same ingredient twice.
- **The heavy furnace tooltip** quotes ore, coal and bars, none of which is the capacity -
  the ore is twenty-five times it, which is five times what a plain furnace asks at the same
  capacity. No definition in the pack writes any of those numbers down: they are read off
  vanilla's own trigger and output counts for the machine being cloned, so a tooltip cannot
  drift from the ladder, and the `DescriptionTokens` field that would let a definition
  declare a ratio of its own is unused by all fourteen.
- **Edit order.** `Data/Machines` is edited at `AssetEditPriority.Late` so that every
  default-priority editor, Content Patcher included, has already had its say before the
  clone is taken. That one asset is late; the other three are at default priority, because
  they are written rather than read and being late buys them nothing.

### The config menu

Machine Toggles, Appearance, Difficulty, Machine Options and Cask Products are clickable
sub-pages through `AddPage` and `AddPageLink` rather than headers in one long scroll, and
each one opens with a paragraph saying what it is for.

Everything on it can be changed mid-save. Turning a machine off removes it from shops and
recipes but leaves any already placed where it is.

## What is inherited, and what that costs

- **Automate** drives everything through `Data/Machines`, so it sees the same rules a bulk
  machine runs on. Nothing special is done for it: its `AutomationFactory` takes any object
  with a `Data/Machines` entry, and it never reads `HasInput` or `HasOutput`.
- **Presentation is vanilla's and nothing is added to it.** A bulk furnace roars and shows
  its fire, a bulk keg bubbles in the colour of what is in it, and a bulk wood chipper does
  not wobble - because that is what vanilla says for each of them. An extra particle effect
  was tried and removed: the game plays only the FIRST matching entry in `LoadEffects` and
  `WorkingEffects`, so one appended to vanilla's could never run on load and ran on only
  nine of the fourteen while working. The marker for a bulk machine is its artwork.
- **A DLL to recompile** when the game breaks binary compatibility.
- **The item ids are load-bearing from first release.** `Tiers.ItemId` builds them as
  `Epsilon.BulkProcessing_CopperFurnace` and so on. Change that spelling after anyone else
  has installed this and every placed machine in their save becomes an Error Item.

## What this mod will not do

**It does not patch game code.** There is no Harmony anywhere in it; every machine is data
written into `Data/Machines`, `Data/BigCraftables`, `Data/CraftingRecipes` and `Data/Shops`,
and nothing else is touched. That is worth saying out loud because it is the difference
between a mod that can be ruled out of a crash report at a glance and one that cannot.
SMAPI marks a mod that patches code, and people reading a log work down that list first.

The one place it costs something is the cask. Setting Cask Locations to Anywhere frees the
four bulk casks, and the vanilla cask standing beside them still insists on a cellar, which
looks like an oversight and is not: lifting that restriction means patching
`Cask.IsValidCaskLocation`, and that one convenience is not worth what it does to the
paragraph above. The Casks Anywhere mod already does exactly this and does it well. Use
that.

## Known incompatibilities

**A mod that lowers the maximum stack size below vanilla's 999.** The capacity ladder is
scaled to fit whatever limit the game reports and floored at 2 / 3 / 4 / 5, so each tier
holds more than the one beneath it. The floor and the limit conflict once a machine's ceiling
falls under 5, and then tiers land on the same number and the upgrades stop meaning anything.
The heavy furnace needs a stack below 125 to reach that, the wood chipper below 100.

Observed rather than only reasoned about, with Stack Size Changer set below vanilla. The
example pack's Slime Egg-Press wants 100 slime an operation, which puts it in reach first:
at a 500 stack its ceiling is 5 and the ladder is exactly the floor, 2 / 3 / 4 / 5, and at
400 the ceiling is 4 and it comes out 2 / 3 / 4 / 4, the floor's top rung clamped. Both are
what the validator pins for those ceilings. TESTING.md item 143 has the run.

Left alone deliberately. Someone who lowers their stack size below vanilla is unlikely to
want a bulk-processing mod in the first place. Note what the alternative is NOT: refusing to
build a machine that cannot be scaled sensibly would stop injecting a big craftable somebody
may already have placed, which turns it into an Error Item in their save. A ladder with ties
in it is the less destructive answer, and that is why the clamp exists rather than a refusal.
If a reason to support this properly ever turns up, the place to do it is the floor and clamp
at the end of `CapacityLadder.Ladder`.

The same arithmetic bites from the other end, and a content pack can walk into it at an
ordinary stack size - though it now takes a much hungrier machine than it used to. A
machine's ceiling is the stack size divided by what one operation needs, so four distinct
tiers survive up to 199 items per operation at vanilla's 999. The example pack's Slime
Egg-Press, at 100 slime an operation, is inside that and comes out 2 / 3 / 5 / 9; under the
fifths scheme it was 9 / 9 / 9 / 9, which is most of why that scheme went. A machine wanting
200 or more is where the tiers tie again, and a definition that would rather pick its own
numbers than be scaled can declare `Capacity` per tier.

**A mod-added rule whose output comes from a C# `OutputMethod`.** Everything else about
another mod's rule scales, because scaling a rule means multiplying numbers in data. A rule
that hands the decision to a C# method does not: the method decides the output stack itself,
so a full batch would come back with one operation's worth. No vanilla rule on any of the
fourteen does this, and none is known in a mod, but the shape is worth recognising if a
machine ever returns a suspiciously small output.

**Lookup Anything shows the old recipe until the next day.** Change a setting that moves a
capacity ladder and the machine retunes immediately - the tooltip and the amount it actually
takes are both correct - but Lookup Anything's F1 page goes on listing the old ingredient
and output counts. It builds every recipe once per game day and resets that only on
`DayStarted`, so nothing tells it that `Data/Machines` and `Data/CraftingRecipes` have
changed under it. The same page shows the new description, read live, so it ends up
disagreeing with itself. Sleeping clears it, and so does reloading the save.

The same page also lists a machine twice where two rules both match the item - an SVE Goose
Egg shows the goose rule and the generic `any egg` rule, one above the other. Only the first
matching rule can ever fire, but Lookup Anything lists every rule whose trigger the item
satisfies. Its one de-duplication pass covers a numeric category shadowed by an exact item
id and nothing else, so a context tag like `egg_item` slips through. Unmodded vanilla does
it too: look up an Ostrich Egg and the Mayonnaise Machine appears twice.

Nothing to fix on this side, and nothing to fix either with: Lookup Anything has no mod API
and no documented way to drop its cache, and reaching into it with Harmony to invalidate a
display cache would be well out of proportion to a figure that is right again after one
night's sleep. The duplicate listing could in principle be suppressed by adding negated
context tags to the generic rules, so that `egg_item` became `egg_item` and NOT every item a
more specific rule already claims - but that means editing real machine behaviour to tidy
another mod's window, recomputing it for every rule any other mod adds, and failing closed
if a tag is ever wrong. A machine that silently refuses an egg is a far worse bug than a
line listed twice.

## Text and translation

Every string a player can read is in `i18n/default.json`, and `TEXT.md` lists all of them
grouped by where they appear, so the wording can be reviewed without reading the code.

The validator checks that file against the lookups in the source: a key the code asks for
and the file does not have, an entry nothing looks up, and a string quoting a `{{token}}`
that its call site does not supply are all failures. It checks **structure only** and never
wording - the text is there to be rewritten, and nothing in the build has an opinion about
what it says.

Three kinds of player-visible text deliberately come from somewhere else: the machine row
labels in the config menu, which come from each definition's `Name` so that a content
pack's machine gets a label; vanilla's six aged cask products, which are read out of the
game's cask data so a seventh appears on its own; and the cask-location refusal, which
reuses the game's own `Strings\Objects:CaskNoCellar`. `TEXT.md` says what each of those
costs.

The C# carries an English fallback for every key, used only when a key is missing entirely,
so a half-finished translation shows English rather than a bare key. Live values always go
in as `{{tokens}}` rather than being baked into a fallback: a tokenless key would let a
translator silently replace a live figure with a fixed sentence.

## What is believed rather than known

**Shop prices** are recomputed from `Data/Objects` rather than being written down. The
scaling is tested, but the resulting prices have never been checked item by item against a
table built by hand, so a systematic error in the derivation would not have been caught by
anything so far.

## License

Everything here - the C# source, the machine definitions, the translations and the
artwork - is under **CC-BY-NC-SA 4.0**. The full text is in `LICENSE`, verbatim from
Creative Commons; `CREDITS.md` says who made what.

The NonCommercial term is the point of the choice rather than an afterthought. Charging
for access to a mod, in any form, turns a passion project into a product, and this one is
not available on those terms to anyone.

One license over both halves is deliberate, and it is worth knowing the tradeoff: a CC
license is not written for software - it says nothing about patents, and nothing about
source versus compiled distribution - and GitHub will not show a recognized license badge
for it, because its detection only covers licenses that permit commercial use. Neither
costs anything here. Nothing in this repository is heading for a commercial codebase; the
risk being guarded against is a paywalled reupload.
