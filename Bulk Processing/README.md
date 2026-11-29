# Bulk Processing

Adds tiered processing for a number of machines. Comes in Copper, Iron, Gold, and Iridium versions of each machine.

The headline machines are the casks, kegs, and jars - they're the whole reason I started remaking this mod (an all-in-one combination of my own "Expanded Casks" mod, plus recreating the functionality of the existing (but old) Upgraded Casks/Upgraded Jars mods). What it actually adds is tiered versions of 14 different processing machines.

At maximum, the machines process 10/25/50/100 times as much as the base machine, but keep in mind that you'll need a stack size mod to take full advantage of some machines. The mod auto-scales the machines to fit your stack size in a way that lets you use all the machines.

Note that this mod does *not* affect the baseline machines - all features are strictly limited to the machines added by this mod.

Side note: It's also a framework, even if I didn't originally plan it that way. See the example mod.

## Requirements
* SMAPI 4.5.2 or later
* Stardew Valley 1.6.15 or later (probably)
* Generic Mod Config Menu (optional, but lets you tweak the options in-game).

## What machines?
* Bait Maker
* Cask
  * You can age a lot of stuff in the cask. I didn't quite go as far as allowing you to age cloth or bars, but I think I included most other things I could think of. All of them can be toggled on and off.
* Charcoal Kiln
* Cheese Press
* Dehydrator
* Fish Smoker
  * Fun fact - the fish smoker in vanilla *also* keeps the input quality. So if you turn that feature off in the mod, you still get it on this machine since the toggle matches vanilla. #notabug
* Furnace
* Heavy Furnace
  * Processes 4/10/20/39 ore per cycle at vanilla stack. This is already a bulk machine - the vanilla baseline is 25 ore per cycle, and 39 loads (975 ore) at Iridium tier maxes your ability to input with a stack size of 999. Still more coal-efficient, and it multiplies the output a bit like the original.
* Keg
* Loom
* Mayonnaise Machine
  * Similar caveat as with the fish smoker - the Ostrich Egg -> Mayo recipe specifically passes the input quality through in vanilla, so that behavior's maintained even with the mod feature off.
* Oil Maker
* Preserves Jar
* Wood Chipper
  * Processes 5/12/25/49 items per cycle at vanilla stack size. 49 is the max because more than that may cause the output to overflow if the wood chipper rolls its 20x output option.

## Install Instructions
Unzip the folder and copy the "Bulk Processing" folder to your Stardew Valley\mods folder.

If installing any extra content packs for the mod, they *also* go in Stardew Valley\mods, *not* inside the folder above.

## Features
### Art Packs
Drop in a bundle of art named for the various machines, and it'll automatically allow you to choose it in the menu.

### Individual Toggles
Most things in the mod can be toggled or configured via GMCM. All products can be enabled/disabled for casks, individual machines can be turned on and off, recipe costs and machine speed are tweakable, etc. Explore the GMCM menu for the various options.

### BP Casks Work Anywhere
This is set as the default option - you can place the casks anywhere on your farm, in buildings, etc. It's made a toggle so you can limit them to "vanilla" cask locations like the cellar. Note: I tested the option with SVE's winery, and they work there with the option toggled too, so presumably any mod that gives you a place that should allow you to place casks should work.

### Pass-Through Input Quality
Another toggle. This one means that silver in == silver out, iridium in == iridium out, etc. Note that there's a machine that *does this in vanilla* - the fish smoker - so the option won't affect that function of it. Similarly, Ostrich eggs pass their quality through even on vanilla Mayo machines.

### Automatic Detection of Stack Size
Machine capacity scales linearly. All machines are written at 10x/25x/50x/100x capacity, and they get scaled down based on the maximum stack size in game. For most machines at the vanilla stack size of 999, this means that Iridium tier is 99 or 100x. For the Heavy Furnace and the Wood Chipper, they're scaled to 4/10/20/39 and 5/12/25/49 respectively. The capacity of the machines scales based on the detected stack size though - at 2500, all machines included in the mod are at max capacity.

### Tested
Kinda silly that this is a "feature" in this day and age, but y'know, AI coded. If you really want to see the test cases I ran through and my comments, they're in TESTING.md on the Github. tl;dr, it's not crap, promise.

## Known Issues
* Casks do *not* continuously process. I probably could have done this with code patching, but I really didn't want to deal with the added complexity. You'll have to pull items out and re-insert them to continue aging them (this is why the **Automate** mod is a good thing with this one).
  * In a similar vein, you can't break a cask to get the product back, since it acts like a standard machine.
* This mod isn't really going to do you much good if you have a mod that *lowers* stack size. Some of the machines might work and they should scale down, but I haven't really planned for it or tested it - your mileage may vary, use at your own risk. But also, really, I suspect the Venn diagram of "people who use this mod" and "people who don't like big numbers in their game" looks like two circles. :V
* This mod should pick up recipe changes added by Content Patcher mods, but if a mod uses its own SMAPI code to add a machine recipe, it *may* not pick it up. If this really becomes an issue, let me know the mod and I might try to fix it.
* The **Lookup Anything** mod appears to cache a machine's information until the next day at least, so if you're messing around with options, they might not show up in LA. Give the game a restart or sleep on it, and it should sort itself.

## Modding the Mod

### Art Packs

#### Art Pack Directory Structure
Note that an art pack goes *as its own mod in the Stardew Valley mods folder*. See the downloadable example mod (which is just a renamed copy of the "Vivid" art style - it doesn't add anything).

```
  [BP] Art Pack Name
  |_ manifest.json
  |_ assets
     |_ Style Name
        |_ (tier1) (machine).png
        |_ (tier2) (machine).png
        |_ (tier3) (machine).png
        |_ (tier4) (machine).png
```

4 tiers - Copper, Iron, Gold, Iridium. The mod detects the art based on the exact order of tokens above - "Copper Cask", "Gold Preserves Jar", etc.

The example mod has a README.md to help guide you through the process of making an art pack, if you want to.

Note that art packs do *not* support overwriting each other, and that includes the built-in art. It's probably possible, but it's just weird to handle - just use a different name.

### Adding/Modifying Machines
Similar to art packs, machine mods go in the main Stardew Valley mods folder.

See the example mod under optional files. It'll let you modify existing machines or add new stuff.

## Credits and Thanks
The built-in Stock and Vivid art styles are recolors/edits of vanilla assets - copyright for those remain with ConcernedApe.
Taiyokun (https://www.nexusmods.com/stardewvalley/users/92060238) kindly provided the additional Cask art style shipped with the mod under the same license terms as the base mod.
Thanks to TheFox536 (https://www.nexusmods.com/stardewvalley/users/793781) for the mod that inspired this whole thing.
Further thanks to CyanFire (https://next.nexusmods.com/profile/CyanFire) for their questions and comments about the previous mod, which inspired improvements to this one.

## AI Disclosures
* AI was used to write all the code in this mod.
* AI was used to generate initial testing cases, though I added some as I playtested. And of course, I did all the testing myself since AI is kinda bad at playing a game.
* AI was *not* used for any art assets. All the art was either created by a person, or edited/recolored from vanilla by me. I guess I'm technically a person too.
* AI generated a lot of the text in the configs, but anything player-facing was rewritten by me since AI wording is weird (and way too wordy most of the time). Any phrasing in configuration comments and other modder-facing resources were checked for accuracy and clarity.

## The Table
Okay, I'll admit, I wrote the rest of this page, but I made Claude do the table lol

This is a table of the multipliers and output for each machine *on a vanilla stack size.* With a large enough stack size, *all* machines have the 10/25/50/100 tiered multipliers.

| Machine            | Copper | Iron | Gold | Iridium | One vanilla operation      |
|--------------------|-------:|-----:|-----:|--------:|----------------------------|
| Bait Maker         |     10 |   25 |   50 |      99 | 1 fish, 5-10 bait out      |
| Cask               |     10 |   25 |   50 |     100 | 1                          |
| Charcoal Kiln      |     10 |   25 |   50 |      99 | 10 wood                    |
| Cheese Press       |     10 |   25 |   50 |     100 | 1                          |
| Dehydrator         |     10 |   25 |   50 |     100 | 5                          |
| Fish Smoker        |     10 |   25 |   50 |     100 | 1                          |
| Furnace            |     10 |   25 |   50 |     100 | 5 ore + 1 coal             |
| Heavy Furnace      |      4 |   10 |   20 |      39 | 25 ore + 3 coal            |
| Keg                |     10 |   25 |   50 |     100 | 1, or 5 for coffee         |
| Loom               |     10 |   25 |   50 |     100 | 1                          |
| Mayonnaise Machine |     10 |   25 |   50 |      99 | 1 egg, 10 mayo for ostrich |
| Oil Maker          |     10 |   25 |   50 |     100 | 1                          |
| Preserves Jar      |     10 |   25 |   50 |     100 | 1                          |
| Wood Chipper       |      5 |   12 |   25 |      49 | 1, up to 20 wood out       |

## Source Code
https://github.com/etmoonshade/Stardew-Valley-Mods/tree/main/Bulk%20Processing
