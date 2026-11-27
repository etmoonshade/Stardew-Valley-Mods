"""Generate TEXT.md: every string a player can see, grouped by where they see it.

Run after changing any wording:

    python tools/text_review.py

Strings are read verbatim from i18n/default.json so TEXT.md cannot drift from what
the mod actually shows. The grouping and the "where" notes below are hand-written,
and a key this file does not mention lands in a "Not placed" section at the end
rather than going missing, so the groupings cannot fall behind the mod quietly.

This generates a document for a person to read. Whether the keys and tokens
themselves hold up is tools/validate's job, not this one's.
"""
import io
import json
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

with io.open(os.path.join(ROOT, "i18n", "default.json"), encoding="utf-8") as f:
    T = json.load(f)

# (heading, where-note, [keys])
SECTIONS = [
    (
        "The machines themselves",
        "Item names and tooltips, written into `Data/BigCraftables` and\n"
        "`Data/CraftingRecipes`. This is the text on the item, in the shop, in the\n"
        "crafting menu and under the cursor - the most-read text in the mod.",
        [
            "tier.copper", "tier.iron", "tier.gold", "tier.iridium",
            "machine.Furnace.name", "machine.Furnace.description",
            "machine.HeavyFurnace.name", "machine.HeavyFurnace.description",
            "machine.WoodChipper.name", "machine.WoodChipper.description",
            "machine.CharcoalKiln.name", "machine.CharcoalKiln.description",
            "machine.BaitMaker.name", "machine.BaitMaker.description",
            "machine.CheesePress.name", "machine.CheesePress.description",
            "machine.MayonnaiseMachine.name", "machine.MayonnaiseMachine.description",
            "machine.OilMaker.name", "machine.OilMaker.description",
            "machine.Dehydrator.name", "machine.Dehydrator.description",
            "machine.FishSmoker.name", "machine.FishSmoker.description",
            "machine.Loom.name", "machine.Loom.description",
            "machine.Cask.name", "machine.Cask.description",
            "machine.Keg.name", "machine.Keg.description",
            "machine.PreservesJar.name", "machine.PreservesJar.description",
        ],
    ),
    (
        "Appended to a machine's tooltip",
        "One of these is added to the end of the description above when the stack\n"
        "limit has cut that tier. Only one can apply at a time, and neither applies\n"
        "to most tiers.",
        ["msg.stackNote", "msg.stackLadder"],
    ),
    (
        "Red message over the player's head",
        "Shown in the game world when a machine is handed too little to run a batch.\n"
        "This is the only text here that interrupts the player, so it is the one\n"
        "place where length really costs something.",
        ["msg.needsCount", "msg.needsFuel"],
    ),
    (
        "Config menu: the front page",
        "What you see on opening the mod's settings.",
        [
            "config.intro",
            "config.page.machines", "config.page.machines.tooltip",
            "config.page.appearance", "config.page.appearance.tooltip",
            "config.page.difficulty", "config.page.difficulty.tooltip",
            "config.page.machineOptions", "config.page.machineOptions.tooltip",
            "config.page.products", "config.page.products.tooltip",
        ],
    ),
    (
        "Config menu: Machine Toggles",
        "One row per machine. The row LABEL is the machine's `Name` from\n"
        "`machines/*.json`, not from here - see the note at the end.",
        ["config.machines.intro", "config.machine.from"],
    ),
    (
        "Config menu: Appearance",
        "One row per machine that has a choice of artwork. `notInstalled` marks a\n"
        "style the config names but that is no longer on disk; `noneInstalled`\n"
        "replaces the whole page when no art pack is installed at all.",
        [
            "config.appearance.intro",
            "config.appearance.notInstalled",
            "config.appearance.noneInstalled",
        ],
    ),
    (
        "Config menu: Difficulty",
        "Costs, prices and batch sizes. `stackNote` is a live figure read from the\n"
        "game, so the number must stay a token.",
        [
            "config.IngredientScale.name", "config.IngredientScale.description",
            "config.PriceScale.name", "config.PriceScale.description",
            "config.RequireBars.name", "config.RequireBars.description",
            "config.BatchLimit.name", "config.BatchLimit.description",
            "config.BatchLimit.values.detect",
            "config.BatchLimit.values.vanilla",
            "config.BatchLimit.values.unlimited",
            "config.difficulty.stackNote",
        ],
    ),
    (
        "Config menu: Machine Options",
        "Speed, quality and cask locations, then a per-machine speed row for each of\n"
        "the fourteen. `speed.effective` is the tooltip under every one of those rows.",
        [
            "config.ProcessingSpeed.name", "config.ProcessingSpeed.description",
            "config.PreserveQuality.name", "config.PreserveQuality.description",
            "config.CaskLocations.name", "config.CaskLocations.description",
            "config.CaskLocations.values.anywhere",
            "config.CaskLocations.values.vanillarules",
            "config.speed.perMachine", "config.speed.perMachine.intro",
            "config.speed.effective",
        ],
    ),
    (
        "Config menu: Cask Products",
        "One row per product a bulk cask will age. `product.days` is the tooltip\n"
        "under every row; the names below it are the row labels.",
        [
            "config.products.intro",
            "config.product.days",
            "product.Caviar.name", "product.Coffee.name", "product.GreenTea.name",
            "product.GingerAle.name", "product.Honey.name", "product.Jelly.name",
            "product.Juice.name", "product.Pickles.name", "product.Vinegar.name",
            "product.AgedRoe.name",
        ],
    ),
]


def tokens_in(value):
    out = []
    i = 0
    while True:
        a = value.find("{{", i)
        if a < 0:
            break
        b = value.find("}}", a)
        if b < 0:
            break
        out.append(value[a + 2:b].strip())
        i = b + 2
    return out


lines = []
lines.append("# Player-visible text")
lines.append("")
lines.append("Every string a player can read, grouped by where they read it. The strings are")
lines.append("read straight out of `i18n/default.json`, so this file cannot drift from what the")
lines.append("mod shows; the groupings and the notes are written by hand.")
lines.append("")
lines.append("To change any of it, edit `i18n/default.json` at the key given. The C# carries an")
lines.append("English fallback for every key as well, used only when a key is missing")
lines.append("entirely, so a changed string wants changing in both places or the fallback")
lines.append("becomes a stale second opinion.")
lines.append("")
lines.append("A `{{token}}` is filled in at runtime. Tokens may be moved or repeated within a")
lines.append("string but must not be deleted: a token dropped from a string takes a live")
lines.append("number out of the game and replaces it with nothing.")
lines.append("")
lines.append("`tools/validate` enforces the structure - that every key the code asks for exists,")
lines.append("that nothing here is unreachable, and that every `{{token}}` a string quotes is one")
lines.append("its call site actually supplies. It has no opinion whatever about the wording.")
lines.append("")
lines.append("Regenerate this file after editing: `python tools/text_review.py`.")
lines.append("")

covered = set()

for heading, note, keys in SECTIONS:
    lines.append("## " + heading)
    lines.append("")
    lines.append(note)
    lines.append("")
    for key in keys:
        if key not in T:
            lines.append("- `%s` -- **MISSING FROM i18n**" % key)
            continue
        covered.add(key)
        value = T[key]
        toks = tokens_in(value)
        lines.append("**`%s`**" % key)
        if toks:
            lines.append("")
            lines.append("> tokens: " + ", ".join("`{{%s}}`" % t for t in toks))
        lines.append("")
        lines.append("```")
        lines.append(value)
        lines.append("```")
        lines.append("")

missed = [k for k in T if k not in covered]
if missed:
    lines.append("## Not placed by this file")
    lines.append("")
    lines.append("Keys in `default.json` that the groupings above do not mention. If any appear")
    lines.append("here the groupings have fallen behind the mod.")
    lines.append("")
    for k in missed:
        lines.append("- `%s` -- `%s`" % (k, T[k]))
    lines.append("")

lines.append("## Text that is NOT in this file")
lines.append("")
lines.append("Three kinds of player-visible text do not come from `i18n/default.json`, each")
lines.append("for a different reason.")
lines.append("")
lines.append("**Machine row labels in the config menu.** The Machine Toggles, Appearance and")
lines.append("Per Machine pages label each row with the machine's `Name` from its definition")
lines.append("in `machines/*.json` -- \"Heavy Furnace\", \"Mayonnaise Machine\". That is")
lines.append("deliberate: the name has to come from the definition so that a machine added by")
lines.append("someone else's content pack gets a label without this mod knowing it exists.")
lines.append("The consequence is that those 42 rows are English regardless of language,")
lines.append("because `machine.<Id>.name` carries a tier (\"{{tier}} Furnace\") and a config row")
lines.append("wants the machine without one. An untiered key per machine would fix it.")
lines.append("")
lines.append("**Six of the Cask Products rows.** Vanilla's own six aged products are read out")
lines.append("of the game's cask data rather than listed here, which is what lets a seventh in")
lines.append("a game update appear on its own. They therefore have no `product.<Id>.name` key,")
lines.append("and fall back to a spelled-out form of the rule id: Wine, Beer, Cheese, Goat")
lines.append("Cheese, Mead, Pale Ale. Correct English, hard-coded. The game already has those")
lines.append("six names translated as items, so reading the display name off the input item")
lines.append("would translate them without adding a key -- see the open question in the")
lines.append("session notes.")
lines.append("")
lines.append("**\"Casks can only be placed in a cellar.\"** Not this mod's string at all. When")
lines.append("the cask location setting is set to the vanilla rules, the refusal reuses the")
lines.append("game's own `Strings\\Objects:CaskNoCellar`, so it is already translated")
lines.append("everywhere and matches what the vanilla cask says word for word.")
lines.append("")
lines.append("Console and log output is not player text and is not listed here.")
lines.append("")

out = os.path.join(ROOT, "TEXT.md")
with io.open(out, "w", encoding="utf-8", newline="\n") as f:
    f.write("\n".join(lines))

body = "\n".join(lines)
try:
    body.encode("ascii")
    ascii_ok = "ASCII clean"
except UnicodeEncodeError as ex:
    ascii_ok = "NON-ASCII: %s" % ex

print("wrote TEXT.md: %d lines, %d of %d keys placed, %s"
      % (len(lines), len(covered), len(T), ascii_ok))
if missed:
    print("UNPLACED KEYS: %r" % missed)
