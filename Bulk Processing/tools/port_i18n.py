"""Port i18n/default.json from the Content Patcher naming to the C# naming.

One-time, like port_definitions.py, and for the same reason: the strings are carried
across by a script so a typo cannot creep in between the two versions.

What changes:

  cask.copper.name, cask.iron.name, ...   ->  machine.Cask.name, with a {{tier}} token
  cask.description                        ->  machine.Cask.description, unchanged
  config.EnableCask.name, ...             ->  dropped; the menu is generated now, so the
                                              per-machine labels come from the definition

56 per-tier name keys become 14 parameterised ones, which is the same collapse the
descriptions already went through in the data version.


HISTORICAL. This ran once, during the port, and the file it writes is now maintained by
hand in this repository. It is kept so the port can be audited rather than taken on
trust, and it needs the retired Content Patcher pack sitting beside this repo to run at
all.

usage: python port_i18n.py [<content patcher pack>] [<this repo>]
"""
import collections
import io
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(HERE)

LEGACY = sys.argv[1] if len(sys.argv) > 1 else os.path.join(REPO, '..', '[CP] Bulk Processing')
ROOT = sys.argv[2] if len(sys.argv) > 2 else REPO

SOURCE = os.path.join(LEGACY, 'i18n', 'default.json')
TARGET = os.path.join(ROOT, 'i18n', 'default.json')

TIERS = ['Copper', 'Iron', 'Gold', 'Iridium']

# Definition id -> the prefix the old file used. Everything matches on lowercase except
# the preserves jar, which the data version calls "jar".
PREFIXES = {
    'Furnace': 'furnace',
    'HeavyFurnace': 'heavyfurnace',
    'WoodChipper': 'woodchipper',
    'CharcoalKiln': 'charcoalkiln',
    'BaitMaker': 'baitmaker',
    'CheesePress': 'cheesepress',
    'MayonnaiseMachine': 'mayonnaisemachine',
    'OilMaker': 'oilmaker',
    'Dehydrator': 'dehydrator',
    'FishSmoker': 'fishsmoker',
    'Loom': 'loom',
    'Cask': 'cask',
    'Keg': 'keg',
    'PreservesJar': 'jar',
}

# The ten products this mod adds. The six vanilla handles are read from the game at
# runtime, and their names fall back to a humanised id, so they are not listed.
PRODUCTS = [
    ('Caviar', 'Caviar'),
    ('Coffee', 'Coffee'),
    ('GreenTea', 'Green Tea'),
    ('GingerAle', 'Ginger Ale'),
    ('Honey', 'Honey'),
    ('Jelly', 'Jelly'),
    ('Juice', 'Juice'),
    ('Pickles', 'Pickles'),
    ('Vinegar', 'Vinegar'),
    ('AgedRoe', 'Aged Roe'),
]

# The menu's own strings. These duplicate the English fallbacks in ConfigMenu.cs on
# purpose: the fallbacks keep a half-finished translation readable, and these give a
# translator something to work from.
MENU = [
    ('config.intro',
     'Bulk versions of fourteen machines, in four tiers each. Everything below can be changed mid-save.'),
    ('config.page.machines', 'Machine toggles'),
    ('config.page.machines.tooltip', 'Which machines this mod adds.'),
    ('config.page.appearance', 'Appearance'),
    ('config.page.appearance.tooltip', 'The artwork each machine uses.'),
    ('config.page.difficulty', 'Difficulty'),
    ('config.page.difficulty.tooltip', 'Costs, prices and batch sizes.'),
    ('config.page.speed', 'Machine speed'),
    ('config.page.speed.tooltip', 'How fast machines work, and what quality they return.'),
    ('config.page.products', 'Cask products'),
    ('config.page.products.tooltip', 'What a bulk cask will age.'),
    ('config.machines.intro',
     'Turning a machine off removes it from shops and recipes. Any already placed stays '
     'where it is, so switch one off only if you have none out.'),
    ('config.appearance.intro',
     'Stock is this pack\'s own artwork. Other entries are folders under assets, here or '
     'in any art pack you have installed. Only machines with more than one option are '
     'listed.'),
    # Only machines with a real choice are listed on the appearance page, so there is no
    # per-machine "nothing installed" tooltip and no computed list of which machines have
    # artwork. Both are gone; this is the one line left for the empty case.
    ('config.appearance.noneInstalled',
     'No alternative artwork is installed, so there is nothing to choose. Art packs add '
     'folders under assets, and any machine they cover will appear here.'),
    ('config.products.intro',
     'Each product climbs one quality step at a time. The six the game\'s own cask handles '
     'are read from its data rather than listed here, so a new one in a game update appears '
     'on its own.'),
    ('config.IngredientScale.name', 'Crafting cost'),
    ('config.IngredientScale.description', 'Multiplies every ingredient count. 0.5 is half price.'),
    ('config.PriceScale.name', 'Shop price'),
    ('config.PriceScale.description', 'Multiplies what the shops charge.'),
    ('config.RequireBars.name', 'Recipes need metal bars'),
    ('config.RequireBars.description',
     'Each tier asks for half its capacity in its own metal. Turning this off drops the '
     'bars from the recipe and from the price.'),
    # Named after what each one DOES. The old Auto / Always / Never read as a yes-or-no
    # when it is not one: "Always" sounded like "always obey the real stack size" and
    # meant the opposite, always assume 999 whatever the game reports.
    ('config.BatchLimit.name', 'Batch size limit'),
    ('config.BatchLimit.description',
     'How big a load a machine may take. Anything a batch produces beyond one stack is '
     'lost, so capacity is trimmed to fit whichever limit you pick here.'),
    ('config.BatchLimit.values.detect', 'Detect'),
    ('config.BatchLimit.values.vanilla', 'Clamp to 999'),
    ('config.BatchLimit.values.unlimited', 'No limit (may lose items)'),
    # {{size}} is read from the game at display time. Keep the token.
    ('config.difficulty.stackNote',
     'The game currently reports a maximum stack of {{size}}.'),
    ('config.ProcessingSpeed.name', 'All machines'),
    ('config.ProcessingSpeed.description',
     '2 means twice as fast. The dehydrator is unaffected, because it finishes next '
     'morning however much is in it.'),
    ('config.speed.perMachine', 'Per machine'),
    ('config.speed.perMachine.intro',
     'These multiply the figure above, so 1 means no change. An overall speed of 2 with a '
     'furnace at 0.5 leaves the furnace at vanilla speed while everything else is doubled.'),
    ('config.PreserveQuality.name', 'Keep input quality'),
    ('config.PreserveQuality.description',
     'Outputs come out at the quality that went in. With this off, machines behave exactly '
     'as vanilla\'s do.'),
    ('config.CaskLocations.name', 'Where casks work'),
    ('config.CaskLocations.description',
     'Anywhere, or the cellar and any room a mod marks as a cask room - which is what '
     'vanilla allows.'),
    ('config.CaskLocations.values.anywhere', 'Anywhere'),
    ('config.CaskLocations.values.vanillarules', 'Cellar only'),
]


def main():
    # i18n/default.json is maintained by hand now; the descriptions have been rewritten
    # since the port and re-running this would silently undo them. Historical scripts that
    # overwrite live files should be hard to run by accident.
    if os.path.exists(TARGET) and '--force' not in sys.argv:
        raise SystemExit(
            'refusing to overwrite %s, which is maintained by hand now. '
            'Pass --force if you really mean to redo the port.' % TARGET)

    old = json.load(io.open(SOURCE, encoding='utf-8'))
    out = collections.OrderedDict()

    for tier in TIERS:
        out['tier.' + tier.lower()] = tier

    missing = []
    for machine_id, prefix in PREFIXES.items():
        # One parameterised name in place of four per-tier ones. The old file spells the
        # four out; they are identical apart from the tier word, which is checked here
        # rather than assumed.
        base = None
        for tier in TIERS:
            key = '%s.%s.name' % (prefix, tier.lower())
            value = old.get(key)
            if value is None:
                missing.append(key)
                continue
            stripped = value[len(tier):].strip() if value.startswith(tier) else None
            if stripped is None:
                missing.append(key + ' (does not start with the tier name)')
            elif base is None:
                base = stripped
            elif base != stripped:
                missing.append('%s disagrees: %r vs %r' % (key, stripped, base))

        out['machine.%s.name' % machine_id] = '{{tier}} %s' % (base or machine_id)

        description = old.get(prefix + '.description')
        if description is None:
            missing.append(prefix + '.description')
        else:
            out['machine.%s.description' % machine_id] = description

    for product_id, name in PRODUCTS:
        out['product.%s.name' % product_id] = name

    for key in ('msg.needsCount', 'msg.needsFuel', 'msg.stackNote'):
        if key in old:
            out[key] = old[key]
        else:
            missing.append(key)

    for key, value in MENU:
        out[key] = value

    io.open(TARGET, 'w', encoding='utf-8', newline='\n').write(
        json.dumps(out, indent=4, ensure_ascii=True) + '\n')

    print('%d keys written to %s (from %d)' % (len(out), TARGET, len(old)))
    if missing:
        print('\nNOT PORTED - check these by hand:')
        for item in missing:
            print('  ' + item)


if __name__ == '__main__':
    main()
