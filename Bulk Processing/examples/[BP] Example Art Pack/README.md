# Bulk Processing - Example Art Pack

A worked example of the other half of the extension story. Its companion,
`[BP] Example Extension`, adds machines with JSON. This one adds an **art style**, with no
JSON at all: a manifest, a folder, and some PNGs.

Drop it into `Mods` beside Bulk Processing and "Vivid Example" appears in the Appearance
page's dropdown for the Cask, the Keg and the Preserves Jar.

## What is in it

    [BP] Example Art Pack
      |_ manifest.json
      |_ assets
         |_ Vivid Example
            |_ Copper Cask.png
            |_ Iron Cask.png
            |_ ... and so on, twelve files

That is the whole mechanism. Nothing lists the files and nothing lists the style; the mod
scans `assets/` in itself and in every pack declaring it, so a style exists because its
folder does.

The manifest is an ordinary SMAPI content pack manifest. The only line that matters here is

    "ContentPackFor": { "UniqueID": "Epsilon.BulkProcessing" }

## Naming the style

**The folder name under `assets/` is the name the player sees**, verbatim, in the
Appearance dropdown. Rename the folder and you have renamed the style.

It must not collide with a style Bulk Processing already ships - `Stock`, `Taiyokun` or
`Vivid`. The mod scans itself before any content pack and the first source offering a file
wins, so a pack folder called `Vivid` would be shadowed completely: every sprite in it
would be ignored, silently, because the mod's own `Vivid` answered first. That is why this
example is called **Vivid Example** rather than `Vivid`, and it is the one rule here that
will waste an afternoon if you do not know it.

That is deliberate rather than a limitation. A pack that wants to replace a sprite names
its style something of its own and the player picks it, which is a visible choice; a
silent override is not.

## Naming the files

Each file is `<Tier> <Machine>.png`. The four tiers are `Copper`, `Iron`, `Gold` and
`Iridium`, in that order of progression, and the machine part is the machine's own name:

    Bait Maker       Dehydrator      Heavy Furnace   Mayonnaise Machine
    Cask             Fish Smoker     Keg             Oil Maker
    Charcoal Kiln    Furnace         Loom            Preserves Jar
    Cheese Press                                     Wood Chipper

For a machine added by another content pack, it is that definition's `Name` - or its
`SpriteName`, if it declares one, which is how a pack can file its art under something
shorter than a long display name, or point two machines at one set of sprites.

**Match the capitalisation.** Windows will forgive you and Linux and macOS will not.

Each sprite is **16x32**, the same as a vanilla big craftable.

## Second frames

Five machines change appearance while they are busy, and want a second file beside the
first:

| machine | second file |
|---|---|
| Furnace, Heavy Furnace, Charcoal Kiln, Fish Smoker | `<Tier> <Machine> (working).png` |
| Loom | `<Tier> <Machine> (ready).png` |

The mod stacks the two into one 16x64 texture for the game. Leave the second one out and
the first is repeated, so the machine looks identical busy and idle - the log says so, with
the exact filename it wanted, but nothing on screen will.

Which machines animate is not Bulk Processing's choice: it is `ShowNextIndexWhileWorking`
and `ShowNextIndexWhenReady` on the vanilla machine being scaled, and it comes along with
the clone. The other nine never draw a second frame, so do not make one.

This pack covers the Cask, Keg and Preserves Jar, none of which animate, so it ships
twelve files and no second frames.

## You do not have to cover everything

This pack covers three machines out of fourteen, and that is a normal thing to ship.

- A style is offered **only for the machines it has art for**. "Vivid Example" appears in
  the Cask, Keg and Preserves Jar dropdowns and nowhere else.
- A machine with only one option gets no dropdown at all, rather than one holding a single
  value.
- If a style covers a machine but misses one of its tiers, that tier falls back to `Stock`
  and the log warns, naming the file it looked for. Both frames always come from the same
  style, so a fallback cannot mix one style's idle frame with another's working frame.
- If the player has a machine set to this style and then removes the pack, the setting is
  not lost: the row stays, marked `(not installed)`, and the machine wears `Stock` until
  the pack comes back.

## About this art

The twelve PNGs are copied from Bulk Processing's own `Vivid` style. They are Epsilon's
work, licensed `CC-BY-NC-SA-4.0`, and the artwork underneath them is ConcernedApe's.

They are here so the example runs out of the box, not as a starting point to publish.
Replace them with your own before you post anything.
