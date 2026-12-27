"""Check the logged letter shots of a Windows rehearsal. Requires Pillow.

    python Workshop/verify_paper.py main alternate
    python Workshop/verify_paper.py Night-3.1/main Night-3.1/alternate
    python Workshop/verify_paper.py main --page-only

Only shots recorded in the current trace are used. Check contrast, page
order and each letter's indent and line lengths. Proofread wording by eye.
"""
from pathlib import Path
from PIL import Image, ImageChops
import argparse
import re
import sys


DOCUMENTS = 'order tape receipts locker match preaccess review consentCopy past1 past2 past3 past4 reverse'.split()
PARTS = 'receipts_1book receipts_2book receipts_3book past2_back past2_2 past3_2 past4_2'.split()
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


def playback_panel(path):
    # The projection controls have their own background and short status
    # labels. Check contrast in the middle, away from HUD and letterboxing.
    with Image.open(path) as src:
        w, h = src.size
        need(w >= 960 and h >= 540, f'{path.name} too small')
        inside = src.convert('L').crop((w // 5, h // 5, w * 4 // 5, h * 4 // 5))
        hist = inside.histogram()
        need(sum(hist[:100]) > .01 * sum(hist) and sum(hist[155:]) > .003 * sum(hist),
             f'{path.name} missing playback panel or text')


def check_blackout(folder):
    # No caption for the repeated question. The answer is a single centred
    # white line. Allow antialiasing and JPEG ringing around the strokes.
    with Image.open(folder / '08_Black.jpg') as src:
        w, h = src.size
        need(w >= 960 and h >= 540, 'blackout capture too small')
        need(all(peak <= 8 for _, peak in src.convert('RGB').getextrema()),
             'the repeated question must be heard over an empty black screen')
    with Image.open(folder / '08_Final.jpg') as src:
        need(src.size == (w, h), 'final shot size changed')
        r, g, b = src.convert('RGB').split()
        need(all(ImageChops.difference(a, z).getextrema()[1] <= 12 for a, z in ((r, g), (g, b), (r, b))),
             'the final answer must be neutral white on black')
        gray = src.convert('L')
        need(sum(gray.histogram()[155:]) > w * h * .0003, 'final answer missing or too dim')
        box = gray.point(lambda value: 255 if value > 32 else 0).getbbox()
        need(box, 'missing final answer')
        x0, y0, x1, y1 = box
        need(abs(x0 + x1 - w) < .08 * w and abs(y0 + y1 - h) < .08 * h
             and .10 * w < x1 - x0 < .65 * w and .015 * h < y1 - y0 < .09 * h,
             'expected one centred answer with no other visible UI')


def check_paragraph(name, pixels, w, h):
    # Stop at the blank space before the signature, stamp or illustration.
    scale = min(w / 1600, h / 900)
    left = round(w / 2 - 368 * scale)
    step = 47
    rows = []
    for y0 in range(181 + step, 501 if name == 'UI_receipts.jpg' else 650, step):
        middle = h / 2 + (y0 - 450) * scale
        band = range(round(middle - 16 * scale), round(middle + 16 * scale))
        ink = [x for x in range(round(738 * scale))
               if any(pixels[left + x, y] < 135 for y in band)]
        if not ink:
            break
        rows.append((ink[0] / scale, ink[-1] / scale))
    need(len(rows) >= 2 and rows[0][0] > 36, f'{name} missing body or first-line indent')
    need(all(start < 28 for start, _ in rows[1:]), f'{name} has an extra paragraph')
    need(all(end > 638 for _, end in rows[:-1]), f'{name} wraps before the paper margin')
    need(rows[-1][1] > 80, f'{name} has a stranded word on its final line')


def check_school_drawings(src):
    # The reader spots a sprig that has passed the snail's nose. Check both
    # printed panels after scaling and JPEG compression, not the source art.
    w, h = src.size
    scale = min(w / 1600, h / 900)
    pixels = src.convert('RGB').load()
    for panel in range(2):
        green = []
        for x in range(160, 270):
            col = round(w / 2 + (x + 369 * (panel - 1)) * scale)
            for y in range(102, 143):
                r, g, b = pixels[col, round(h / 2 + (51 + y) * scale)]
                if g > r + 10 and g > b + 5:
                    green.append(x)
        need(len(green) > 35, f'panel {panel + 1} missing the sprig')
        center = sum(green) / len(green)
        need(center < 210 if panel else center > 220,
             f'panel {panel + 1} sprig on wrong side of the nose')


def paper(path):
    # Pick bright columns of substantial height. Ignore a few bright HUD
    # elements, then look for dark ink inside the actual sheet margins.
    with Image.open(path) as src:
        w, h = src.size
        need(w >= 960 and h >= 540, f'{path.name} too small')
        if path.name == 'UI_receipts.jpg':
            check_school_drawings(src)
        pixels = src.convert('L').load()
    if path.name in SHOTS or path.name == 'Copy.jpg':
        check_paragraph(path.name, pixels, w, h)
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
    if path.name == '07_Pencil.jpg':
        # The small original on the lightbox has narrower type than the journal copy.
        # Check both short labels separately so neither can stand in for a body line.
        scale = min(w / 1600, h / 900)
        def ink(left, top, right, bottom):
            return sum(pixels[x, y] < 135
                       for x in range(round(w / 2 + (left - 800) * scale), round(w / 2 + (right - 800) * scale))
                       for y in range(round(h / 2 + (top - 450) * scale), round(h / 2 + (bottom - 450) * scale))) / scale**2
        need(ink(490, 150, 570, 188) > 70, 'missing greeting on the drawing')
        need(ink(542, 209, 1098, 248) > 600 and ink(496, 270, 982, 308) > 600,
             'incomplete pencil message on the drawing')
        need(ink(490, 320, 1100, 470) < 25, 'unexpected extra line on the drawing')
        need(ink(1053, 492, 1112, 536) > 45, 'missing 017 signature on the drawing')
    elif path.name == 'UI_reverse.jpg':
        # The note on the drawing has a salutation and two lines of prose.
        # Its three-digit signature is too narrow for the full-row detector.
        scale = min(w / 1600, h / 900)
        signature = sum(pixels[x, y] < 135
                        for x in range(round(w / 2 + 304 * scale), round(w / 2 + 361 * scale))
                        for y in range(round(h / 2 + 230 * scale), round(h / 2 + 268 * scale)))
        need(lines >= 3 and signature > 45 * scale**2, 'drawing note or 017 signature missing')
    else:
        need(lines >= 4, f'{path.name} found only {lines} likely lines of text')
    print(f'{path.stem.removeprefix("UI_")}({dx}x{dy}, ~{lines} rows)')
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

    playback = ['USE caseA', 'PANEL clearance', 'VOICE n721', 'SHOT 07_Consent.jpg']
    withdrawal = [
        'ACCESS WITHDRAW', 'VOICE n725', 'SHOT 07_Sealed.jpg',
        'USE history', *document('found31'), *playback, 'SIGNATURE RESET',
    ] if alt else []
    return [
        'CHAPTER 1', *document('order'), 'PANEL intake', *voices(104), 'PANEL handover',
        *voices(209), 'CHAPTER 2', *document('tape', 'dial'),
        'CLINIC cure3', 'VOICE n225', 'CHAPTER 3',
        *document('receipts', '1book', '2book'), 'CLINIC cure9',
        'CHAPTER 4', *document('locker'), *document('match', 'dial'),
        'CHAPTER 5', 'SHOT 05_Tin.jpg', *document('keepsake'), 'SHOT 05_Marks.jpg',
        *voices(610, 618), 'CHAPTER 6', 'CLINIC cure17',
        *voices(711, 712, 730, 731, 809, 732, 733), 'CHAPTER 7',
        'PURSUIT BEGIN', 'PURSUIT SEALED', 'PURSUIT CLEAR', 'PURSUIT EXIT',
        'VOICE n740', 'USE history', 'VOICE n741', *document('found31'), *voices(746, 316, 718),
        *playback, *withdrawal, 'ACCESS SIGNED', 'VOICE n723', 'SHOT 07_Signed.jpg',
        *voices(*range(404, 420), 726, 743), 'USE verify', 'VOICE n420',
        *document('past4', 2), *voices(421, 744, 745), 'USE history', 'PANEL signout', 'VOICE n112',
        'SHOT 07_SignOut.jpg', *voices(113, 727),
        *document('imprint'), *voices(611, 612, 613), 'SHOT 07_Pencil.jpg',
        'CHAPTER 8', 'USE history', *voices(820, 810, 811, 821),
        'SHOT 08_Capture.jpg', 'SHOT 08_Lens.jpg', 'SHOT 08_Bed.jpg',
        'VOICE n830', 'SHOT 08_Question.jpg', 'VOICE n831', 'SHOT 08_Before.jpg',
        'TREATMENT 0712', 'SHOT 08_Treatment.jpg', 'VOICE n830', 'SHOT 08_Black.jpg',
        'VOICE n832', 'SHOT 08_Final.jpg', 'ROUTE CURED', 'ENDING',
    ]


def check_sequence(events, alt):
    expected = expected_sequence(alt)
    # Include both routes' markers to catch an unexpected withdrawal, old
    # episode, or an extra page when the normal run should have none.
    tracked = set(expected_sequence(True)) | {'PANEL maintenance', 'PANEL comparison', 'PANEL leave', 'PANEL reverse'}
    # These inserts remain available via Tab and in the dedicated page test.
    # Normal runs should go straight from the jacket to the projection.
    tracked.update('PANEL ' + name for name in ('preaccess', 'review', 'consentCopy', 'past1', 'past2', 'past3'))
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
    for shot in ('UI_found31.jpg', 'UI_keepsake.jpg', 'UI_imprint.jpg'):
        if shot in shots:
            illustration(folder / shot)
    pairs = [('receipts_1book', 'receipts_2book'), ('past2', 'past2_back')]
    if pages_only and 'Copy.jpg' in shots:
        # InspectPages visits the receipt and all three ledger entries too.
        expected = SHOTS if events[0].startswith('START ALT') else SHOTS - {'UI_past2_back.jpg'}
        missing = expected - set(shots)
        need(not missing, f'missing paper views: {sorted(missing)}')
        signatures['Copy'] = paper(folder / 'Copy.jpg')
        pairs.append(('order', 'Copy'))
    # No two historical sheets should be the same letter, even across files.
    pairs.extend((a, b) for i, a in enumerate(ANNALS) for b in ANNALS[i + 1:])
    for a, b in pairs:
        if a in signatures and b in signatures:
            left, right = signatures[a], signatures[b]
            need(len(left) == len(right), f'screen dimensions changed from {a} to {b}')
            different = sum(x != y for x, y in zip(left, right)) / len(left)
            if b in ('past2_back', 'Copy'):
                # JPEG compression may change a few antialiased stroke edges.
                need(different < .005, f'{b} did not match the original {a}')
            else:
                need(different > .01, f'unchanged sheet after turn {a} to {b}')
    player = folder.parent / 'Player.log'
    if player.exists():
        need('Too many lines on ' not in player.read_text(encoding='utf8', errors='ignore'),
             'text overflow reported by Compose')
    if pages_only:
        print(f'PASS {route}, {len(signatures)} paper views')
        return
    need(events[-1].startswith('EXIT 0 '), 'incomplete rehearsal')
    alt = events[0].startswith('START ALT')
    if folder.parent.name in ('main', 'alternate'):
        need(alt == (folder.parent.name == 'alternate'), 'wrong rehearsal for this directory')
    check_sequence(events, alt)
    check_blackout(folder)
    for screen in ['07_Consent', '07_Signed', *(['07_Sealed'] if alt else [])]:
        need(screen + '.jpg' in shots, 'missing ' + screen)
        playback_panel(folder / (screen + '.jpg'))
    for screen in ('07_SignOut', '07_Pencil'):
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
