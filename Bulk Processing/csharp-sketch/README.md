# C# sketch: the cask

A sketch, not a mod. It compiles against the real game and SMAPI assemblies so the API
shapes are checked by the compiler rather than by eye, but **nothing here has been run**,
and it is not loadable: it targets net10.0 because that is the only targeting pack
installed on this machine, while a Stardew 1.6 mod targets net6.0 through
`Pathoschild.Stardew.ModBuildConfig`.

It exists to answer one question with code instead of estimates - what would the cask
look like in C#, and is it actually cleaner?

```
cd csharp-sketch
dotnet build
```

## What it answers

### 1. Vanilla's cask cannot be reused, and that is now settled

The hope was to inherit stock behaviour and add the extras. The mechanism for that is
vanilla's own output method, named in `Data/Machines` as
`StardewValley.Objects.Cask, Stardew Valley: OutputCask`. Read with `tools/ilpeek`
against the installed 1.6.15 assembly, it opens:

```
ldarg.0
isinst    StardewValley.Objects.Cask
brtrue.s  IL_0014
ldnull
ret                                  <- not a Cask, no output
```

and immediately after:

```
callvirt  StardewValley.Objects.Cask::IsValidCaskLocation
brtrue.s  IL_0033
ldstr     "Strings\Objects:CaskNoCellar"
...
ldnull
ret
```

`IsValidCaskLocation` returns true only in a `Cellar` or a map carrying the `CanCaskHere`
property. So borrowing vanilla's cask means bulk casks that work in the cellar and
nowhere else - a regression from what the pack does today, not an improvement. The same
restriction is what `IsCustomCask` would have brought through Extra Machine Configs.

**The inheritance worth having is of the data, not the behaviour.** Vanilla's six cask
rules each carry an `AgingMultiplier` in their `CustomData`: Cheese 4, GoatCheese 4,
Wine 1, Mead 2, PaleAle 1.66, Beer 2. Days per quality step is `14 / multiplier`, and
multiplied out those are **exactly** the times `includes/cask.json` spells out by hand -
cheese 3.5 days, pale ale 8.4337. Reading that list makes "everything stock handles" a
query rather than a list we maintain, and a seventh product in a game update arrives on
its own. That is in `CaskProducts.cs` and it is about thirty lines.

### 2. The rule count collapses

| | data version | sketch |
|---|---|---|
| cask rules | 48 (16 products x 3 quality steps) | 16 (one per product) |
| lines | 982 in `includes/cask.json`, plus 4 Include entries | 304 lines of code, 572 with comments |
| hand-maintained product list | 16 products, each with 3 rules written out | 10 extras; the other 6 are read from vanilla |

The three-rules-per-product shape was forced by `MinutesUntilReady` being a per-rule
field when the time needed to vary per quality step. An output method returns the figure
through `overrideMinutesUntilReady`, so the ladder becomes a `switch` and the gate
becomes a comparison.

Those numbers are not like for like, and the comparison flatters C# in one way and the
data version in another: the JSON carries its own extensive commentary, and the sketch
does not yet do `Data/BigCraftables`, recipes, shops, sprites or the config menu.

### 3. The cellar restriction becomes a feature instead of an obstacle

The follow-up question was whether the location rule could be patched off with a toggle.
It can - but it is the wrong tool, and `tools/ilpeek` says why in two findings:

- `Cask.OutputCask` returns null unless the machine is a `Cask`, and a `Cask` is only
  ever constructed by a hardcoded `newobj StardewValley.Objects.Cask::.ctor` inside
  `Object.placementAction`, a 3,600-instruction method. Making our machines Casks needs
  a Harmony patch of its own, before the location one.
- Even with both patches, `OutputCask` produces vanilla's output at vanilla's rate for a
  single item. A bulk machine wants capacity items at a scaled time, so we would be
  fighting the behaviour we patched our way into inheriting.

Since our own output method has no restriction to remove, the restriction becomes
something we **add** when asked. `CaskLocations.cs` is five lines of logic and no
patching: `Anywhere` by default, matching what the pack does today, or `VanillaRules`,
which is vanilla's own test read off the IL - a `Cellar`, or any map with the
`CanCaskHere` property.

Using the map property rather than a list of location names means a mod that adds a cask
room is picked up without this pack knowing it exists. **Unverified**: SVE is not
installed here, so whether its winery sets `CanCaskHere` is an assumption. If it does
not, the fix is one more clause.

### 4. The stack limit stops being a question for the player

`RespectStackLimit` exists in the CP pack because a content pack cannot find out how big
a stack is - the limit comes from `Item.maximumStackSize()` in code, and Content Patcher
has no token that reads it. So the pack asks the player, and someone running a
stack-size mod who misses the option loses items.

`Config.cs` defaults to `Auto` and reads the real limit, with `On`/`Off` kept as
overrides. **Unverified**: that depends on the other mod having patched the method before
this runs, and it has not been tested. It is the single clearest thing C# buys here, and
also the clearest thing to test first.

The same change removes the seven duplicated `Include` entries the data version needs to
express two capacity ladders, because a capacity becomes arithmetic rather than a choice
between two literals.

## What it does not answer

- **Automate.** Automate 1.6+ drives everything through `Data/Machines`, so it sees the
  same rules either way and nothing here improves on the CP pack. The reason the sketch
  declares real `OutputRules` and sets `HasInput`/`HasOutput` explicitly is to avoid the
  *regression* that the inheritance route causes, not to fix a current problem. What C#
  adds is a fallback the pack does not have: Automate's own API for registering a custom
  machine, if testing ever needs it.
- **Save migration.** Item ids would have to stay byte-identical with the CP pack's, or
  every placed machine in an existing save becomes an Error Item.
- **Everything except the cask.** No big craftables, recipes, shop stock, sprites, or
  GMCM registration - and the GMCM submenus that prompted all this live in that last one.
- **Whether any of it runs.** Not once.

## The honest read

The cask is the best case for a rewrite, because it is the one machine whose rules are
not a straight multiplication of vanilla's, and it still only comes out about three times
smaller. The other thirteen machines are already generated mechanically and verified
against vanilla; moving them into C# would trade one correct implementation for another.

What is genuinely better in C#: the stack limit answering itself, the cask's product list
being read rather than kept, and the GMCM menu being whatever we want. What is genuinely
worse: a DLL to recompile when the game breaks binary compatibility, and a migration that
has to be exactly right on ids.
