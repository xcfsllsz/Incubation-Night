"""Check the logged letter shots of a Windows rehearsal. Requires Pillow.

    python Workshop/verify_paper.py main alternate
    python Workshop/verify_paper.py Night-3.0/main Night-3.0/alternate
    python Workshop/verify_paper.py main --page-only

Only shots recorded in the current trace are used. This is a contrast and
sequence check. It cannot verify the spelling or measure typographic quality.
"""
from pathlib import Path
from PIL import Image
import argparse
import re
import sys


DOCUMENTS = 'order roster tape receipts locker match letter preaccess review past1 past2 past3 past4 reverse'.split()
PARTS = 'receipts_1book receipts_2book letter_2 letter_back letter_3 past2_2 past3_2 past4_2'.split()
SHOTS = {'UI_' + name + '.jpg' for name in DOCUMENTS + PARTS}
ANNALS = 'preaccess past1 past2 past2_2 past3 past3_2 past4 past4_2'.split()
ROOT = Path(__file__).resolve().parents[1] / "Proof"


def need(ok, why):
    if not ok:
        raise ValueError(why)


def illustration(path):
    # The sealed jacket and the crayon drawing aren't ordinary prose pages.
    # Their centre must contain both light paper stock and darker detail.
    with Image.open(path) as src:
        w, h = src.size
        need(w >= 960 and h >= 540, f'{path.name} too small')
        inside = src.convert('L').crop((w * 34 // 100, h // 4, w * 66 // 100, h * 6 // 10))
        hist = inside.histogram()
        need(sum(hist[160:]) > .40 * sum(hist), f'{path.name} missing sheet')
        need(sum(hist[:120]) > .01 * sum(hist), f'{path.name} blank image')


def paper(path):
    # Pick bright columns of substantial height. Ignore a few bright HUD
    # elements, then look for dark ink inside the actual sheet margins.
    with Image.open(path) as src:
        w, h = src.size
        need(w >= 960 and h >= 540, f'{path.name} too small')
        pixels = src.convert('L').load()
    cols = [x for x in range(0, w, 4)
            if sum(pixels[x, y] > 162 for y in range(0, h, 5)) >= h * .45 / 5]
    need(len(cols) * 4 >= .3 * w, f'{path.name} missing bright sheet')
    x0, x1 = cols[0], cols[-1]
    dx = x1 - x0
    rows = [y for y in range(0, h, 2)
            if sum(pixels[x, y] > 162 for x in cols) > .57 * len(cols)]
    need(len(rows) * 2 >= .50 * h, f'{path.name} paper too short')
    y0, y1 = rows[0], rows[-1]
    dy = y1 - y0
    left, right = x0 + dx // 15, x1 - dx // 15
    counts = [sum(pixels[x, y] < 135 for x in range(left, right, 2))
              for y in range(y0 + dy // 12, y1 - dy // 12)]
    # Estimate rows of text. Suppress isolated stains, ruling and edges.
    threshold = (right - left) / 2 * .024
    bands = ''.join('1' if threshold < n < (right - left) * .32 else '0'
                    for n in counts)
    bands = re.sub(r'(?<=1)0{1,3}(?=1)', '1', bands)
    lines = len(re.findall('1{5,}', bands))
    need(lines >= 4, f'{path.name} found only {lines} likely lines of text')
    print(f'{path.stem[3:]}({dx}x{dy}, ~{lines} rows)')
    # The story sheet is opaque. Compare its interior independently of any
    # movement, cursor or button highlighting behind/below the paper.
    return bytes(pixels[x, y] < 135
                 for y in range(h // 5, h * 7 // 10, 2)
                 for x in range(w * 28 // 100, w * 72 // 100, 2))


def expected_sequence(alt):
    # Check the panel, every physical turn and the corresponding screenshot.
    # A repeated shot must not disguise an earlier, unauthorized disclosure.
    def document(name, *turns):
        yield 'PANEL ' + name
        yield f'SHOT UI_{name}.jpg'
        for page in turns:
            yield f'LEAF {name} {page}'
            yield f'SHOT UI_{name}_{page}.jpg'

    def voices(*ids):
        return [f'VOICE n{i}' for i in ids]

    query = ['VOICE n718', 'PANEL clearance', *voices(719, 720, 721, 722), 'SHOT 07_Consent.jpg']
    withdrawal = [
        'ACCESS WITHDRAW', 'VOICE n725', 'SHOT 07_Sealed.jpg',
        *document('review'), *query, 'SIGNATURE RESET',
    ] if alt else []
    return [
        'CHAPTER 1', *document('order'), *voices(109, 112, 113, 104),
        *document('roster'), 'CHAPTER 2', *document('tape', 'dial'),
        'CLINIC cure3', 'VOICE n225', 'CHAPTER 3',
        *document('receipts', '1book', '2book'), 'CLINIC cure9',
        'CHAPTER 4', *document('locker'), *document('match', 'dial'),
        'CHAPTER 5', *document('letter', 2, *(['back', 2] if alt else []), 3),
        *voices(604, 610, 618), 'CHAPTER 6', 'CLINIC cure17',
        *voices(711, 712, 730, 731, 809, 732, 733), 'CHAPTER 7',
        'PURSUIT BEGIN', 'PURSUIT SEALED', 'PURSUIT CLEAR', 'PURSUIT EXIT',
        'VOICE n740', *document('preaccess'), *voices(316, 402, 403), 'CLINIC calibrate',
        *document('found31'), *voices(741, 742),
        *query, *withdrawal, 'ACCESS SIGNED', *voices(723, 724), 'SHOT 07_Signed.jpg',
        *document('past1'), *voices(*range(404, 420), 726),
        *document('past2', 2), *document('past3', 2), 'VOICE n420',
        *document('past4', 2), *voices(421, 112, 113, 727),
        *document('imprint'), *voices(611, 612, 613, 614), 'SHOT 07_Pencil.jpg', *voices(705, 615),
        'CHAPTER 8', *voices(820, 810, 811, 821, 822, 823),
        'CLINIC cure712', *voices(*range(824, 830)), 'ROUTE CURED', 'ENDING',
    ]


def check_sequence(events, alt):
    expected = expected_sequence(alt)
    # Include both routes' markers to catch an unexpected withdrawal, old
    # episode, or an extra page when the normal run should have none.
    tracked = set(expected_sequence(True)) | {'PANEL maintenance', 'PANEL comparison', 'PANEL leave', 'PANEL reverse'}
    actual = []
    for event in events:
        fields = event.split()
        if not fields:
            continue
        kind = fields[0]
        marker = ' '.join(fields[:3 if kind == 'LEAF' else 2])
        if kind == 'ENDING':
            marker = kind
        if marker in tracked or kind in ('LEAF', 'ACCESS', 'ROUTE', 'CHAPTER'):
            actual.append(marker)
    for i, marker in enumerate(expected):
        found = actual[i] if i < len(actual) else 'end of run'
        need(found == marker, f'paper sequence step {i + 1}: expected {marker}, found {found}')
    need(len(actual) == len(expected), f'unexpected trailing events: {actual[len(expected):]}')


def verify(route, pages_only):
    folder = ROOT / route / 'Proof'
    trace = (folder / 'Rehearsal.log').read_text(encoding='utf-8-sig')
    events = re.findall(r'^\[Rehearsal\]\s+[\d.,]+s\s+[\d.,]+g\s+(.+)$', trace, re.M)
    need(events and events[0].startswith('START'), 'no rehearsal')
    shots = [line.split()[1] for line in events if line.startswith('SHOT ')]
    first = [name for name in shots if name in SHOTS]
    need(first, 'no logged document screenshots')
    signatures = {}
    for shot in dict.fromkeys(first):
        signatures[Path(shot).stem[3:]] = paper(folder / shot)
    for shot in ('UI_found31.jpg', 'UI_imprint.jpg'):
        if shot in shots:
            illustration(folder / shot)
    pairs = [('letter', 'letter_2'), ('letter_2', 'letter_3'),
             ('receipts_1book', 'receipts_2book'), ('letter', 'letter_back')]
    # No two historical sheets should be the same letter, even across files.
    pairs.extend((a, b) for i, a in enumerate(ANNALS) for b in ANNALS[i + 1:])
    for a, b in pairs:
        if a in signatures and b in signatures:
            left, right = signatures[a], signatures[b]
            need(len(left) == len(right), f'screen dimensions changed from {a} to {b}')
            different = sum(x != y for x, y in zip(left, right)) / len(left)
            if b == 'letter_back':
                need(different < .005, 'reread did not return to original letter')
            else:
                need(different > .01, f'unchanged sheet after turn {a} to {b}')
    if pages_only:
        return
    need(events[-1].startswith('EXIT 0 '), 'incomplete rehearsal')
    alt = events[0].startswith('START ALT')
    if folder.parent.name in ('main', 'alternate'):
        need(alt == (folder.parent.name == 'alternate'), 'wrong rehearsal for this directory')
    check_sequence(events, alt)
    player = folder.parent / 'Player.log'
    if player.exists():
        need('Too many lines on ' not in player.read_text(encoding='utf8', errors='ignore'),
             'text overflow reported by Compose')
    for screen in ['07_Consent', '07_Signed', '07_Pencil', *(['07_Sealed'] if alt else [])]:
        need(screen + '.jpg' in shots, 'missing ' + screen)
        paper(folder / (screen + '.jpg'))
    print(f'PASS {route}, {len(signatures)} paper views and the archive sequence')


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('route', nargs='+')
    p.add_argument('--page-only', action='store_true', help='inspect available shots on an unfinished run')
    a = p.parse_args()
    result = 0
    for r in a.route:
        try:
            verify(r, a.page_only)
        except (OSError, ValueError, IndexError) as e:
            print(f'FAIL {r}: {e}', file=sys.stderr)
            result = 1
    sys.exit(result)
