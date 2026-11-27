# Bulk Processing

A SMAPI C# mod. It replaces the Content Patcher pack of the same name, which was retired
before it was ever released and is not published anywhere. Item ids are identical between
the two, so a save made with either loads with the other (untested; see `TESTING.md` item
98), which matters only to the one test save that has seen both.

This is a working build, not a sketch. It targets net6.0 through
`Pathoschild.Stardew.ModBuildConfig`, so `bin/Debug/net6.0` is a mod folder SMAPI can
load as it is. **It has still never been run** - compiling is not evidence that it works,
and the testing list applies to it exactly as it applies to the Content Patcher version.

```
dotnet build                 # compile only
.	ools\deploy.ps1           # clean build, copy to the test folder, verify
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

## The shape of it

Three layers, and only the middle one is new thinking.

**The data** (`machines/*.json`, 386 lines) says what each machine is scaled FROM and what
is true about the bulk version. It never restates vanilla's rules.

**The builders** (`Framework/MachineBuilder.cs`, `Framework/AgingBuilder.cs`) read
vanilla's live `Data/Machines` entry, clone it, and multiply every count by the tier
capacity.

**The injectors** (`Framework/ContentInjector.cs`) put the results into `Data/Machines`,
`Data/BigCraftables`, `Data/CraftingRecipes`, `Data/Shops` and the sprite assets.

### Against the Content Patcher version

| | data version | this |
|---|---|---|
| machine data | 5,766 lines of generated includes | 386 lines of definitions |
| wiring | 1,571-line content.json, 67 Include entries | none; the folder is the list |
| translations | 244 lines | 82 lines |
| build tooling | 2,851 lines of Python | 2,058 lines of C#, which IS the mod |
| patches | 110 EditData + 24 sprite | 5 asset handlers |

Those are not like for like. The Python is a build-time generator and audit that does not
ship; the C# is the mod itself. The honest summary is that the same behaviour is described
in about a fifteenth of the data, and the code that replaces the generator is roughly the
size of the generator was.

## What actually got better

### 1. There is no transcription, so there is nothing to verify

The data version's loop is: a Python script reads vanilla's rules and writes them out as
JSON with the counts multiplied; a second Python script reads that JSON back and compares
it to vanilla field by field, because a transcription can go wrong. 760 of the 2,851 lines
are that second script.

Here the rules are vanilla's own objects, cloned at runtime. A furnace retuned in a game
update is picked up without anyone noticing it happened, and so is another mod's edit to
it. The class of bug the audit exists to catch cannot occur.

What is left to check is the definitions themselves, and `tools/validate` does that
against the mod's **own** classes and validator - not a copy of them, so it cannot drift
from what the mod will accept. It is 188 checks over the 14 definitions, and it was
mutation-tested: days written as minutes, a sprite name that no longer matches the files,
an unqualified `DeriveFrom`, a tooltip token nothing supplies, and a duplicate id are each
caught.

### 2. Other people can add machines

`machines/` is read from this mod and from every content pack declaring
`"ContentPackFor": { "UniqueID": "Epsilon.BulkProcessing" }`. Nothing lists the files.
Two definitions sharing an `Id` are merged under one rule: a value that is present
replaces, a collection is added to.

`examples/[BP] Example Extension` is a worked example that adds a cask product, replaces
one of vanilla's, and adds a whole new machine, in 40 lines of JSON and no code. Validate
the pair together:

```
dotnet tools/validate/bin/Debug/net10.0/validate.dll . "examples/[BP] Example Extension"
```

### Layout

```
Framework/      the mod
Api/            what other C# mods can call
machines/       the 14 machine definitions - the data
assets/         sprite styles, one folder each
i18n/           translations, maintained by hand
examples/       a worked content pack
tools/          deploy.ps1, validate, testbench, ilpeek, and the one-time porting scripts
TESTING.md      the in-game checklist; tools/testbench renders it as a tickable page
```

That run reports **four failures on purpose**: the example ships no artwork, and a machine
without Stock art at all four tiers wears the face of the machine it scales, which is the
one case where a player cannot tell a bulk machine from an ordinary one. The mod logs an
error per tier at startup for the same reason. Add the four PNGs and it passes.

The config menu follows: a machine that showed up in a content pack gets its enable toggle
because the menu is drawn from whatever loaded. The data version could never have accepted
a third-party machine, because its 52 config options are hand-declared in content.json and
that machine could not have had one.

Art works the same way. A style is a folder under `assets/`, in this mod or in any pack.
The appearance page lists **only machines with more than one style to choose between** - a
dropdown holding one value is not a setting, and fourteen of them with three worth opening
invites clicking through all of them to find out which. The chosen style falls back to
Stock, and Stock falling through too is an error rather than a quiet substitution, because
it means a file is missing rather than a setting being unusual.

### 3. The cask stops being a special case in the wrong way

One rule per product instead of three, because the per-step time comes back through
`overrideMinutesUntilReady` rather than being baked into a rule. 48 rules become 16.

The six products vanilla handles are not listed anywhere here. They are read out of
vanilla's own cask entry, where each rule carries an `AgingMultiplier` in `CustomData`, and
days per step is 14 divided by it. A seventh in a game update appears on its own.

The `FLAVORED_ITEM` queries are gone too. `Object.GetOneCopyFrom` copies `preserve` and
`preservedParentSheetIndex` along with price and name - confirmed by reading its IL - so
cloning the input keeps a Starfruit Wine a Starfruit Wine without anything being said
about it.

### 4. The numbers compute themselves

- **The stack limit.** `StackLimit.Detect()` asks the game how big a stack is and the
  capacity is trimmed to fit. The data version has to put the question to the player and
  carry two hardcoded capacity ladders selected by seven duplicated Include entries,
  because a content pack cannot read `Item.maximumStackSize()`.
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
- **The keg's bar collision** disappears. Vanilla's keg recipe already has a copper and an
  iron bar, and a recipe cannot name an ingredient twice; the data version folds two tiers
  together by hand and explains it in a comment. Ingredients are a dictionary here, so the
  fold is addition.
- **The heavy furnace tooltip.** Its description quotes ore, which is five times capacity.
  The data version hardcodes four numbers that silently stopped matching when the ladder
  changed. Here the definition declares the RATIO and the number is computed.
- **Another mod's rules come along for free.** A bulk machine is a clone of whatever
  `Data/Machines` says about its base, so a rule some other mod adds there is inherited
  with its counts multiplied, without this mod knowing that mod exists. Stardew Valley
  Expanded's Goose Egg makes Goose Mayonnaise in a bulk Mayonnaise Machine for the same
  reason a duck egg makes duck mayonnaise. The one thing that has to be right is the
  order: all four edits run at `AssetEditPriority.Late` so that every default-priority
  editor, Content Patcher included, has already had its say before the clone is taken.

### 5. The config menu has pages

`AddPage` and `AddPageLink`, which Content Patcher's GMCM bridge does not call - so
Machine Toggles, Appearance, Difficulty, Machine Options and Cask Products are clickable
sub-pages rather than headers in one scroll. `AddParagraph` works too, so the free
explanatory text that had nowhere to live in the data version is now just text.

## What is unchanged, and what is worse

- **Automate.** Automate 1.6+ drives everything through `Data/Machines`, so it sees the
  same rules either way. Nothing special is done for it: its `AutomationFactory` takes any
  object with a `Data/Machines` entry, and it never reads `HasInput` or `HasOutput`.
- **Presentation is inherited and nothing is added to it.** A bulk furnace roars and
  shows its fire, a bulk keg bubbles in the colour of what is in it, and a bulk wood
  chipper does not wobble - because that is what vanilla says for each of them. An extra
  particle effect used to be laid over the top; it was removed once it turned out the
  game plays only the FIRST matching entry in `LoadEffects` and `WorkingEffects`, so a
  second one appended to vanilla's could never run on load and ran on only nine of the
  fourteen while working. The marker for a bulk machine is its artwork.
- **A DLL to recompile** when the game breaks binary compatibility. A content pack usually
  survives a game update because Content Patcher absorbs it.
- **Save migration**, from first release onwards. The item ids are built by
  `Tiers.ItemId` as `Epsilon.BulkProcessing_CopperFurnace` and so on, and that spelling
  becomes load-bearing the day anyone else installs this: change it afterwards and every
  placed machine in their save becomes an Error Item. Before then it is free, because
  this ships as a new mod rather than an update - the Content Patcher build was never
  released, so no save outside this machine contains these ids.
- **The assets are duplicated.** `assets/` here is a copy of the Content Patcher pack's.
  That pack is now retired, so the copy beside it can go whenever you are sure.

## What this mod will not do

**It does not patch game code.** There is no Harmony anywhere in it; every machine is
data written into `Data/Machines`, `Data/BigCraftables`, `Data/CraftingRecipes` and
`Data/Shops`, and nothing else is touched. That is worth saying out loud because it is
the difference between a mod that can be ruled out of a crash report at a glance and one
that cannot. SMAPI marks a mod that patches code, and people reading a log work down that
list first.

The one place it costs something is the cask. Setting Cask Locations to Anywhere frees
the four bulk casks, and the vanilla cask standing beside them still insists on a cellar,
which looks like an oversight and is not: lifting that restriction means patching
`Cask.IsValidCaskLocation`, and that one convenience is not worth what it does to the
paragraph above. The Casks Anywhere mod already does exactly this and does it well. Use
that.

## Known incompatibilities

**A mod that lowers the maximum stack size below vanilla's 999.** The capacity ladders
are scaled in fifths to fit whatever limit the game reports, and below about 500 there is
no whole fifth of 10 / 25 / 50 / 100 that fits the heavy furnace - so its tiers collapse
onto the same number and the upgrades stop meaning anything. The wood chipper does the
same below 400.

Left alone deliberately. Someone who lowers their stack size below vanilla is unlikely to
want a bulk-processing mod in the first place, and handling it would mean inventing
ladders nobody asked for. If a reason to support it ever turns up, the place to do it is
StackLimit.Ladder.

The same arithmetic bites from the other end, and a content pack can walk into it at a
perfectly ordinary stack size. A machine's ceiling is the stack size divided by what one
operation needs, so a machine wanting 100 items per operation - the Slime Egg-Press, in
the example pack - tops out at 9 with vanilla's 999, and all four of its tiers collapse
onto 9. Nothing is wrong and nothing is lost; the upgrades just stop meaning anything,
and the only ways out are a bigger stack or a smaller ladder. Worth knowing before
writing a definition for a hungry machine.

**A mod-added rule whose output comes from a C# `OutputMethod`.** Everything else about
another mod's rule scales, because scaling a rule means multiplying numbers in data. A
rule that hands the decision to a C# method does not: the method decides the output stack
itself, so a full batch would come back with one operation's worth. No vanilla rule on
any of the fourteen does this, and none is known in a mod, but the shape is worth
recognising if a machine ever returns a suspiciously small output.

**Lookup Anything shows the old recipe until the next day.** Change a setting that moves
a capacity ladder and the machine retunes immediately - the tooltip and the amount it
actually takes are both correct - but Lookup Anything's F1 page goes on listing the old
ingredient and output counts. It builds every recipe once per game day and resets that
only on `DayStarted`, so nothing tells it that `Data/Machines` and `Data/CraftingRecipes`
have changed under it. The same page shows the new description, read live, so it ends up
disagreeing with itself. Sleeping clears it, and so does reloading the save.

The same page also lists a machine twice where two rules both match the item - an SVE
Goose Egg shows the goose rule and the generic `any egg` rule, one above the other. Only
the first matching rule can ever fire, but Lookup Anything lists every rule whose trigger
the item satisfies. Its one de-duplication pass covers a numeric category shadowed by an
exact item id and nothing else, so a context tag like `egg_item` slips through. Unmodded
vanilla does it too: look up an Ostrich Egg and the Mayonnaise Machine appears twice.

Nothing to fix on this side, and nothing to fix either with: Lookup Anything has no mod
API and no documented way to drop its cache, and reaching into it with Harmony to
invalidate a display cache would be well out of proportion to a figure that is right again
after one night's sleep. The duplicate listing could in principle be suppressed by adding
negated context tags to the generic rules, so that `egg_item` became `egg_item` and NOT
every item a more specific rule already claims - but that means editing real machine
behaviour to tidy another mod's window, recomputing it for every rule any other mod adds,
and failing closed if a tag is ever wrong. A machine that silently refuses an egg is a far
worse bug than a line listed twice.

## Untested assumptions

These are the places where something is believed rather than known, in rough order of how
much rides on them:

1. **`maximumStackSize()` reports a stack-size mod's raised limit.** This is the single
   clearest thing the C# version buys and it depends on the other mod having patched the
   method before this reads it. Test it first.
2. **Nothing here has been loaded.** Every behaviour below the compiler is unverified.
3. **The sprite composition.** Two 16x32 frames are stacked into one 16x64 texture in code,
   where the data version does it with `EditImage` patches.
4. **SVE's winery** is assumed to set the `CanCaskHere` map property, which is what makes
   the `VanillaRules` cask location setting cover it. SVE is not installed on the build
   machine, but it IS installed on the test machine - its content pack shows up editing
   Data/Shops in the logs - so this is now checkable rather than merely assumed. Switch
   `CaskLocations` to `VanillaRules` and put a cask in the winery.
5. **Shop prices** are recomputed from `Data/Objects` rather than from Content Patcher's
   token arithmetic. They should land on the same numbers; they have not been compared
   against the data version's output.

## The porting scripts

`tools/port_definitions.py` and `tools/port_i18n.py` are one-time conversions, kept so the
port can be audited rather than taken on trust. The eleven generated machines come from the
`SPECS` table in the Content Patcher pack's `tools/gen_machines.py`, read out of the file
rather than retyped; the
three hand-written ones carry their figures with a note on each. The i18n port collapsed 56
per-tier name keys into 14 parameterised ones and checked, rather than assumed, that all
four tiers of each machine agreed.

Once this is the live version, neither script has a job: the definitions are small enough
to edit by hand, which is the whole point of them.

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
