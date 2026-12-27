"""Incremental offline postproduction for the night shift.

Run with Python, NumPy and SciPy. The local recording process commits each
take with an atomic rename. Only completed WAVs are read here. The game
always receives all subtitles, including lines awaiting a recording.
"""
import argparse
import csv
import hashlib
import io
import json
from pathlib import Path
import re
import tempfile
import wave
import numpy as np

work = Path(__file__).resolve().parent
root = work.parent
takes = work / 'Recordings'
bank = root / 'Assets/Resources/Dialogue'
cues = bank.parent / 'Cues.json'
report = root / 'Notices/Dialogue.tsv'
fs = 24000


def read_plan():
    plan = json.loads((work / 'Performance.json').read_text('utf-8-sig'))
    rows = [s.split('|')[:3] for s in (work / 'night.txt').read_text('utf-8-sig').splitlines() if s.strip()]
    if rows != [[r['id'], r['role'], r['text']] for r in plan]:
        raise ValueError('night.txt changed. Refresh Performance.json first.')
    if len({r['id'] for r in plan}) != len(plan) or not plan:
        raise ValueError('Missing script or duplicate cue ID')
    for line in plan:
        key = line['id']
        if not re.fullmatch(r'n[1-8][0-9]{2}', key) or line['chapter'] not in range(1,9):
            raise ValueError(f'Invalid cue ID or chapter: {key}')
    return plan


def write_changed(path, data):
    # Keep intermediate files away from the Unity asset importer.
    if path.is_file() and path.read_bytes() == data:
        return False
    path.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.NamedTemporaryFile(dir=work, delete=False) as f:
        temp = Path(f.name)
        f.write(data)
    try:
        temp.replace(path)
    finally:
        temp.unlink(missing_ok=True)
    return True


def subtitles(plan):
    lines = [{k: r[k] for k in ('id', 'role', 'text')} for r in plan]
    return json.dumps({'lines': lines}, ensure_ascii=False, indent=2).encode('utf8')


def decode(data):
    with wave.open(io.BytesIO(data)) as f:
        if f.getparams()[:3] != (1, 2, fs) or f.getcomptype() != 'NONE':
            raise ValueError('Expected 24 kHz, mono, 16-bit PCM')
        raw = f.readframes(f.getnframes())
        if len(raw) != 2 * f.getnframes() or len(raw) < fs * .2:
            raise ValueError('Empty or incomplete WAV')
        return raw


def encode(x):
    buffer = io.BytesIO()
    with wave.open(buffer, 'wb') as f:
        f.setparams((1, 2, fs, 0, 'NONE', 'not compressed'))
        f.writeframes(np.rint(x * 32767).astype('<i2').tobytes())
    return buffer.getvalue()


def blocks(x, size):
    return np.mean(np.square(x[:len(x) // size * size].reshape(-1, size)), axis=1)


def trim(x):
    # Keep quiet consonants and breaths. Never collapse the pauses inside a line.
    frame = fs // 100
    levels = np.sqrt(blocks(x, frame))
    threshold = np.clip(np.percentile(levels, 95) * .009, .00016, .0016)
    active = np.flatnonzero(levels > threshold)
    if not len(active) or levels.max() < .003:
        raise ValueError('Silent take')
    start = max(0, (active[0] - 6) * frame)
    end = (active[-1] + 13) * frame
    return x[start:end].copy()


def db(x):
    return 20 * np.log10(max(1e-10, x))


def gain(dbfs):
    return 10 ** (dbfs / 20)


def band(x, lo, hi):
    from scipy import signal
    return signal.sosfilt(signal.butter(3, [lo, hi], 'bandpass', fs=fs, output='sos'), x)


def bell(x, hz, amount, q=.85):
    from scipy import signal
    w = 2 * np.pi * hz / fs
    a, s, c = gain(amount / 2), np.sin(w) / (2 * q), -2 * np.cos(w)
    return signal.lfilter([1 + s*a, c, 1 - s*a], [1 + s/a, c, 1 - s/a], x)


def level(x):
    # Gate 40 ms blocks relative to the voice. A long pause or a short click
    # should have little effect on how loud the next sentence sounds.
    power = blocks(band(x, 100, 8500), fs // 25)
    gate = max(np.percentile(power, 95) * .012, 1e-10)
    voiced = power[power > gate]
    if not len(voiced):
        raise ValueError('No speech after processing')
    return db(np.sqrt(voiced.mean()))


def archive(x, key, film):
    # Give the pocket recorder a little wow. The clinical film is steadier
    # and brighter. The game's own projector ambience plays separately.
    x = band(x, 155 if film else 200, 6400 if film else 5200)
    x = bell(x, 1680 if film else 1320, 1.45)
    pos = np.arange(len(x))
    t = pos / fs
    wobble = (.00021 if film else .00064) * np.sin(2 * np.pi * .73 * t)
    x = np.interp(pos + fs * wobble, pos, x)
    x = np.tanh(x * 1.55) / 1.55
    noise = np.random.default_rng(int(key[1:])).normal(size=len(x))
    return x + band(noise, 1450, 7200) * gain(-61 if film else -56)


def mix(row, raw):
    key, role = row['id'], row['role']
    x = trim(np.frombuffer(raw, dtype='<i2').astype(float) / 32768)
    x = band(x, 65, 10500)
    x *= gain(-20 - level(x))
    target = -19.8
    if role == '广播':
        dry = np.tanh(1.85 * bell(band(x, 270, 4800), 2120, 2.4)) / 1.85
        x = np.pad(dry, (0, int(.12 * fs)))
        for delay, strength in ((.037, .135), (.084, .072), (.116, .039)):
            off = int(delay * fs)
            x[off:off+len(dry)] += dry * strength
        target = -20.6
    elif role == '终端':
        x = bell(band(x, 155, 7600), 2450, 1.55)
        target = -20.3
    elif role in ('录音·她', '录音·他', '助手', '医生', '样本 B'):
        x = archive(x, key, row['chapter'] == 7)
        target = -20.1
    elif role == '017':
        x = bell(bell(x, 235, 1.95), 4900, -1.35, 1.1)
    elif role == '我':
        target = -20.6
    if key in ('n810', 'n811', 'n812'):
        # Close voices, no room sound in the blackout.
        target = -24.8
    x *= gain(target - level(x))
    # Soft knee only at transient peaks. Keep 1.5 dB headroom in PCM.
    knee, ceiling = gain(-4.5), gain(-1.5)
    loud = np.abs(x) > knee
    x[loud] = np.sign(x[loud]) * (knee + (ceiling-knee) *
        np.tanh((np.abs(x[loud])-knee) / (ceiling-knee)))
    x[:96] *= np.linspace(0, 1, 96)
    x[-240:] *= np.linspace(1, 0, 240)
    return encode(x)


def master(force=False):
    plan = read_plan()
    write_changed(cues, subtitles(plan))
    previous = {}
    if report.exists():
        with report.open(encoding='utf-8-sig', newline='') as f:
            previous = {r['ID']: r for r in csv.DictReader(f, delimiter='\t')}
    sheet = io.StringIO()
    tsv = csv.writer(sheet, delimiter='\t')
    tsv.writerow(['ID', 'Role', 'Sec', 'RMS (dBFS)', 'Peak (dBFS)', 'SHA256', 'Render input SHA256'])
    changed, mixed, count, seconds, errors = 0, 0, 0, 0., []
    revision = hashlib.sha256(Path(__file__).read_bytes())
    for row in plan:
        key = row['id']
        source, dest = takes / (key + '.wav'), bank / (key + '.wav')
        try:
            old = previous.get(key, {})
            fingerprint = old.get('Render input SHA256', '')
            data = dest.read_bytes() if dest.is_file() else None
            if source.is_file():
                # A re-take may have the same length or timestamp. A subtitle
                # edit, however, shouldn't trigger 121 new Unity imports.
                raw = source.read_bytes()
                digest = revision.copy()
                digest.update(f"{key}/{row['role']}/{row['chapter']}".encode('utf8'))
                digest.update(raw)
                if (force or digest.hexdigest() != fingerprint or data is None
                        or hashlib.sha256(data).hexdigest() != old.get('SHA256')):
                    data = mix(row, decode(raw))
                    changed += write_changed(dest, data)
                    mixed += 1
                fingerprint = digest.hexdigest()
            if data is None:
                continue
            x = np.frombuffer(decode(data), dtype='<i2').astype(float) / 32768
            rms, peak = level(x), db(np.abs(x).max())
            if peak > -1 or abs(rms + 20) > 7:
                raise ValueError(f'Unsafe level {rms:.2f} RMS / {peak:.2f} peak')
            tsv.writerow([key, row['role'], f'{len(x)/fs:.3f}', f'{rms:.2f}', f'{peak:.2f}',
                          hashlib.sha256(data).hexdigest(), fingerprint])
            count += 1
            seconds += len(x) / fs
        except (ValueError, wave.Error, OSError, EOFError) as exc:
            errors.append(f'{key}: {exc}')
    write_changed(report, sheet.getvalue().encode('utf-8-sig'))
    print(f'{len(plan)} cues, {count} WAVs ({mixed} mixed, {changed} changed), {seconds:.2f} s, {len(plan)-count} pending')
    if errors:
        raise SystemExit('\n'.join(errors))
    return count == len(plan)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--force', action='store_true', help='process every available source')
    parser.add_argument('--require-all', action='store_true', help='fail if any line is still pending')
    args = parser.parse_args()
    if not master(args.force) and args.require_all:
        raise SystemExit('Some WAVs are still pending.')
