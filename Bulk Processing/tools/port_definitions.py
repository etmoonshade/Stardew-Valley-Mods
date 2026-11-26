"""Port the machine table out of the Content Patcher generator into machine definitions.

A ONE-TIME conversion, kept so the port can be audited rather than taken on trust. The
eleven generated machines come from the SPECS table in tools/gen_machines.py, read out of
the file rather than retyped; the three hand-written ones - cask, keg, preserves jar - are
below, with the figures taken from their include files and noted against each.

Once the C# version is the live one this script has no further job: the definitions are
small enough to edit by hand, which is the whole point of them.


HISTORICAL. This ran once, during the port, and the file it writes is now maintained by
hand in this repository. It is kept so the port can be audited rather than taken on
trust, and it needs the retired Content Patcher pack sitting beside this repo to run at
all.

usage: python port_definitions.py [<content patcher pack>] [<this repo>]
"""
import io
import json
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(HERE)

# The retired Content Patcher pack, which is where the machine table is read FROM. It is
# a sibling folder rather than a parent now, since this project moved out from under it.
LEGACY = sys.argv[1] if len(sys.argv) > 1 else os.path.join(REPO, '..', '[CP] Bulk Processing')
ROOT = sys.argv[2] if len(sys.argv) > 2 else REPO

OUT = os.path.join(ROOT, 'machines')
GEN = os.path.join(LEGACY, 'tools', 'gen_machines.py')

FORMAT = '1.0'

# Vanilla big-craftable ids for the three machines gen_machines.py does not cover.
HAND_WRITTEN = [
    dict(
        Id='Cask', Name='Cask', DeriveFrom='(BC)163',
        Recipe={'(O)388': 20, '(O)709': 1},
        Vendor={'Shop': 'Carpenter', 'Condition': 'PLAYER_HAS_CRAFTING_RECIPE Current Cask'},
        BubbleColor='#bfbf00bf',
        Aging={'InheritVanilla': True, 'Products': 'EXTRAS'},
        Notes=(
            'The one machine whose rules are not a multiplication of vanilla\'s. Vanilla '
            'handles six products through Cask.OutputCask in code, and those six are read '
            'out of its own machine data rather than listed here - see InheritVanilla. '
            'The ten below are this mod\'s additions.'),
    ),
    dict(
        Id='Keg', Name='Keg', DeriveFrom='(BC)12',
        # 334 and 335 are vanilla's own copper and iron bar, per unit of capacity. They are
        # listed as ingredients rather than folded into the tier bars by hand, because the
        # recipe is built as a dictionary now and a repeated id adds instead of colliding.
        Recipe={'(O)388': 30, '(O)725': 1, '(O)334': 1, '(O)335': 1},
        Vendor={'Shop': 'Saloon', 'Condition': 'PLAYER_HAS_CRAFTING_RECIPE Current Keg'},
        BubbleColor='#bfbfbfbf',
        Notes=(
            'Vanilla\'s keg recipe contains a copper bar and an iron bar, which collide '
            'with the tier bars at the copper and iron tiers. A crafting recipe cannot '
            'name the same ingredient twice, so the data version folds those two tiers '
            'together by hand and explains it in a comment; here the two counts are added.'),
    ),
    dict(
        Id='PreservesJar', Name='Preserves Jar', SpriteName='Jar', DeriveFrom='(BC)15',
        Recipe={'(O)388': 50, '(O)390': 40, '(O)382': 8},
        Vendor={'Shop': 'Saloon', 'Condition': 'PLAYER_HAS_CRAFTING_RECIPE Current Preserves Jar'},
        BubbleColor='#81a2acbf',
        Notes=None,
    ),
]

# The cask products vanilla does not handle. Days per quality step, with the last step
# doubled by the output method. Taken from includes/cask.json, where they are written as
# minutes: 5040 is 3.5 days, 10080 is 7, 11520 is 8, 12140 is 8.43, 20160 is 14.
CASK_EXTRAS = [
    ('Caviar', '(O)445', 7.0, True, 'Caviar, 7 days a step.'),
    ('Coffee', '(O)395', 3.5, True, 'Coffee, 3.5 days a step.'),
    ('GreenTea', '(O)614', 3.5, True, 'Green Tea, 3.5 days a step.'),
    ('GingerAle', '(O)903', 3.5, True, 'Ginger Ale, 3.5 days a step.'),
    ('Honey', '(O)340', 3.5, True, 'Honey keeps its flower; the clone carries the preserve id.'),
    ('Jelly', '(O)344', 8.0, True, 'Jelly, 8 days a step.'),
    ('Juice', '(O)350', 8.0, True, 'Juice, 8 days a step.'),
    ('Pickles', '(O)342', 8.0, True, 'Pickles, 8 days a step.'),
    ('Vinegar', '(O)419', 5.0, True, 'Vinegar, 5 days a step.'),
    ('AgedRoe', '(O)447', 7.0, False,
     'Off by default: the only product whose vanilla counterpart is already an aging '
     'product of another machine, so turning it on is a balance decision.'),
]

# The heavy furnace runs the SAME 10 / 25 / 50 / 100 ladder as everything else. It was
# trimmed to 2 / 5 / 10 / 20 in the Content Patcher version because its iridium tier wants
# 2,500 ore in one load, which cannot be filled by hand at a 999 stack - but that is the
# stack limit's job now, and it computes the trim from the limit actually in force. With a
# stack-size mod the full ladder works, which is what was wanted: super-bulk smelting,
# 500 bars from 2,500 ore.
HEAVY_FURNACE_LADDER = None

# ...but 2 / 5 / 10 / 20 is still the right ladder when a 999 stack forces a trim. The
# generic trim would allow 39 per tier there, giving 10 / 25 / 39 / 39 - two tiers the
# same and a number nobody chose.
HEAVY_FURNACE_CLAMPED = {'Copper': 2, 'Iron': 5, 'Gold': 10, 'Iridium': 20}

# No declared tooltip tokens any more. The ore, the coal and the bar range are measured
# off the machine's own rules at build time - see MachineOperation - which is the only way
# a tooltip cannot drift from what the machine does.


def read_specs():
    """Pull the SPECS literal out of gen_machines.py without running the rest of it."""
    source = io.open(GEN, encoding='utf-8').read()
    start = source.index('SPECS = [')
    depth = 0
    for i in range(start, len(source)):
        if source[i] == '[':
            depth += 1
        elif source[i] == ']':
            depth -= 1
            if depth == 0:
                end = i + 1
                break
    namespace = {}
    exec(compile(source[start:end], 'SPECS', 'exec'), namespace)
    return namespace['SPECS']


def machine_id(display):
    return display.replace(' ', '')


def qualify(item_id):
    return item_id if item_id.startswith('(') else '(O)' + item_id


def from_spec(spec):
    out = {
        'Id': machine_id(spec['display']),
        'Name': spec['display'],
        'DeriveFrom': '(BC)' + spec['key'],
    }

    if spec['recipe']:
        out['Recipe'] = {qualify(item): count for item, count in spec['recipe']}

    if spec.get('flat_price'):
        out['FlatPrice'] = spec['flat_price']

    shop, _vendor_name = spec['vendor']
    out['Vendor'] = {'Shop': shop, 'Condition': spec['gate']}
    if not spec['recipe']:
        out['Vendor']['SellsRecipe'] = False

    out['BubbleColor'] = spec['color']

    if out['Id'] == 'HeavyFurnace':
        if HEAVY_FURNACE_LADDER:
            out['Capacity'] = dict(HEAVY_FURNACE_LADDER)
        out['CapacityWhenClamped'] = dict(HEAVY_FURNACE_CLAMPED)

    if spec.get('note'):
        out['Notes'] = re.sub(r'\s+', ' ', spec['note']).strip()

    return out


def from_hand(entry):
    out = dict(entry)
    aging = out.get('Aging')
    if aging and aging.get('Products') == 'EXTRAS':
        aging['Products'] = [
            {
                'Id': pid,
                'Input': item,
                'DaysPerStep': days,
                'EnabledByDefault': on,
                'Notes': note,
            }
            for pid, item, days, on, note in CASK_EXTRAS
        ]
    return {key: value for key, value in out.items() if value is not None}


def write(definition):
    path = os.path.join(OUT, definition['Id'].lower() + '.json')
    document = {'Format': FORMAT, 'Machines': [definition]}
    text = json.dumps(document, indent=4, ensure_ascii=True)
    io.open(path, 'w', encoding='utf-8', newline='\n').write(text + '\n')
    return path


def main():
    if not os.path.isdir(OUT):
        os.makedirs(OUT)

    written = []
    for spec in read_specs():
        written.append(write(from_spec(spec)))
    for entry in HAND_WRITTEN:
        written.append(write(from_hand(entry)))

    for path in sorted(written):
        print(os.path.basename(path))
    print('%d definitions' % len(written))


if __name__ == '__main__':
    main()
