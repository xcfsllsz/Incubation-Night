"""Prepare the night shift project and Windows distributions. --check writes nothing."""
import argparse
import csv
import hashlib
import io
import json
import os
from pathlib import Path
import re
import tempfile
import wave
import zipfile

root = Path(__file__).resolve().parents[1]
work = root / 'Workshop'
bank = root / 'Assets/Resources/Dialogue'
report = root / 'Notices/Dialogue.tsv'
out = root / 'Release'
player = root / 'Build/Incubation'
scenes = ('Overture', 'Residence', 'Causeway', 'Repository', 'Ward', 'Transit')
tools = (
    'night.txt', 'Performance.json', 'master.py', 'voice_release.py', 'voices.html',
    'score.py', 'queue_takes.py', 'crayon.py', 'package.py', 'Run-Windows.ps1', 'verify_run.py', 'night_gallery.py',
)
notices = (
    '使用说明.txt', '来源说明.txt', '环境实录.txt', '脚步录音.txt', '物件拟音.txt',
    'Dialogue.tsv', 'Inventory.tsv', 'NotoSansSC/OFL.txt', 'NotoSansSC/Source.txt',
    'NotoSerifSC/OFL.txt', 'NotoSerifSC/Source.txt', 'LoFiHorror/LICENSE.txt',
    'LoFiHorror/README.txt', 'LoFiHorror/Source.txt', 'GameSoundEffects800/README.txt',
    'GameSoundEffects800/LICENSES.txt', 'GameSoundEffects800/Source.txt',
)
# Match values, not variable names. Never print a match, even on failure.
sensitive = re.compile(
    rb'(?i)\b(?:sk-[\w.-]{16,}|gh[pors]_[\w]{24,}|github_pat_\w{24,}|AKIA[A-Z0-9]{16})'
    rb'|-----BEGIN [\w ]*PRIVATE KEY-----|Bearer[ \t]+[\w.-]{16,}'
    rb'|(?:api[_-]?key|access[_-]?token|password|client[_-]?secret)["\x27]?[ \t]*[:=][ \t]*["\x27]?[\w.-]{8,}'
)
local_path = re.compile(rb'(?i)\b[A-Z]:[/\\]|/(?:home|Users)/[^/ \r\n]+/')
forbidden_dirs = {'proof', 'recordings', '__pycache__', 'temp', 'logs', 'obj', 'library', 'venv',
                  'node_modules', 'usersettings', 'backup', 'cache', 'streamingassets'}
forbidden_ext = {'.log', '.pdb', '.mdb', '.bak', '.tmp', '.pyc', '.key', '.pem', '.pfx', '.p12',
                 '.env', '.jks', '.keystore', '.zip', '.7z', '.user', '.dmp', '.dump'}


def require(condition, message):
    if not condition:
        raise ValueError(message)


def walk(base):
    def allow(name):
        s = name.lower()
        return (not s.startswith(('.', '~')) and s not in forbidden_dirs
                and 'donotship' not in s and 'dontship' not in s)

    for folder, dirs, files in os.walk(base):
        dirs[:] = [d for d in dirs if allow(d) and (Path(folder) / d).resolve() == Path(folder) / d]
        for filename in files:
            path = Path(folder) / filename
            if allow(filename) and path.suffix.lower() not in forbidden_ext and not path.is_symlink():
                yield path


def read_checked(path):
    require(path.is_file() and path.resolve() == path and path.stat().st_size, f'Missing or linked: {path.name}')
    data = path.read_bytes()
    require(not sensitive.search(data) and not local_path.search(data),
            f'Check credentials or local paths in {path.name}')
    return data


def check_dialogue():
    plan = json.loads((work / 'Performance.json').read_text('utf-8-sig'))
    raw = (work / 'night.txt').read_text('utf-8-sig').splitlines()
    script = [line.split('|')[:3] for line in raw if line.strip()]
    sheet = json.loads((bank.parent / 'Cues.json').read_text('utf-8-sig'))
    for rows in (plan, sheet['lines']):
        require([[r['id'], r['role'], r['text']] for r in rows] == script,
                'night.txt, Performance.json and Cues.json must agree')
    require({r['chapter'] for r in plan} == set(range(1, 9))
            and all(re.fullmatch(r'n[1-8][0-9]{2}', r['id']) and r['chapter'] in range(1,9) for r in plan),
            'Expected seven chapters and epilogue')
    require(not (bank.parent / 'Records.json').exists(), 'Unexpected previous dialogue sheet in Resources')
    ids = {r['id'] for r in plan}
    require(len(ids) == len(plan), 'Duplicate cue IDs')
    with report.open(encoding='utf-8-sig', newline='') as f:
        checks = list(csv.DictReader(f, delimiter='\t'))
    table = {row['ID']: row for row in checks}
    available = {p.stem for p in bank.iterdir() if p.suffix.lower() == '.wav'}
    require(len(table) == len(checks) and set(table) == available <= ids,
            'Dialogue.tsv and Dialogue/*.wav must cover the same current cues')
    for row in plan:
        key = row['id']
        if key not in available:
            continue
        data = (bank / (key + '.wav')).read_bytes()
        entry = table[key]
        with wave.open(io.BytesIO(data), 'rb') as wav:
            frames = wav.getnframes()
            require(wav.getparams()[:3] == (1, 2, 24000) and frames > 0 and len(wav.readframes(frames)) == frames * 2,
                    f'Expected complete 24 kHz mono PCM: {key}')
        require(entry['Role'] == row['role'] and entry['SHA256'] == hashlib.sha256(data).hexdigest()
                and entry['Sec'] == f'{frames / 24000:.3f}', f'Remaster changed take {key}')
    print(f'Dialogue: {len(available)}/{len(plan)} WAVs, checked against script and inventory')
    return plan, len(ids - available)


def public_plan(plan):
    # Older production files carry unused remote audition settings.
    public = [{k: r[k] for k in ('id', 'chapter', 'role', 'text', 'reading', 'direction')} for r in plan]
    model = 'Qwen3-TTS-12Hz-1.7B-VoiceDesign'
    for row, original in zip(public, plan):
        source = original.get('voice', '')
        row['voice'] = source if source.startswith(model) else model
    data = json.dumps(public, ensure_ascii=False, indent=2).encode('utf-8')
    require(not sensitive.search(data) and not local_path.search(data), 'Check Performance.json')
    return data


def project_files(plan):
    names = ['README.md', '.gitignore', 'Packages/manifest.json', 'Packages/packages-lock.json']
    names.extend('Workshop/' + name for name in tools)
    names.extend(path.relative_to(root).as_posix() for path in (root / 'Workshop').glob('verify_*.py')
                 if path.name not in tools)
    names.extend(path.relative_to(root).as_posix() for path in walk(root / 'ProjectSettings')
                 if path.suffix in ('.asset', '.policy', '.json') or path.name == 'ProjectVersion.txt')
    files = {name: read_checked(root / name) for name in names if name != 'Workshop/Performance.json'}
    files['Workshop/Performance.json'] = public_plan(plan)
    paths = {'Assets/InputSystem_Actions.inputactions', 'Assets/Editor/Edition.cs'}
    paths.update('Assets/Scenes/' + name + '.unity' for name in scenes)
    for folder, pattern in (('Runtime', '*.cs'), ('Settings', '*.asset')):
        paths.update(p.relative_to(root).as_posix() for p in (root / 'Assets' / folder).glob(pattern))
    resources = {'Cues.json', 'Director.prefab', 'Slate.ttf', 'Ink.ttf', 'Lit.mat', 'Glow.mat',
                 'Drawing.png', 'Contact.shader', 'GuardianVelvet.shader', 'RingCity.shader',
                 'RingRain.shader', 'RingDeck.shader', *(f'Torn{i}.png' for i in range(6))}
    for path in walk(bank.parent):
        if path.suffix == '.meta':
            continue
        rel = path.relative_to(bank.parent)
        audio = (rel.parent.as_posix() in ('Air', 'Foley', 'Objects', 'Steps') and path.suffix in ('.wav', '.ogg'))
        speech = rel.parent.as_posix() == 'Dialogue' and path.suffix == '.wav'
        require(audio or speech or rel.as_posix() in resources, f'Unexpected Unity resource: {rel}')
        resources.add(rel.as_posix())
    paths.update('Assets/Resources/' + name for name in resources)
    # Preserve Unity GUIDs, including the folder metadata, without taking orphaned import files.
    for name in list(paths):
        paths.add(name + '.meta')
        for folder in Path(name).parents:
            if folder == Path('Assets'):
                break
            paths.add(folder.as_posix() + '.meta')
    for name in sorted(paths):
        path = root / name
        require(path.is_file() and path.resolve() == path and path.stat().st_size, f'Missing asset or metadata: {name}')
        files[name] = path if path.suffix in ('.wav', '.ogg', '.ttf', '.png') else read_checked(path)
    for name in ('ProjectSettings/ProjectVersion.txt', 'ProjectSettings/EditorBuildSettings.asset',
                 'Assets/Runtime/Ward.cs', 'Assets/Runtime/NightShift.cs', 'Assets/Runtime/RainGame.cs',
                 'Assets/Runtime/Recall.cs', 'Assets/Runtime/Clinical.cs', 'Assets/Runtime/Review.cs'):
        require(name in files, f'Missing {name}')
    build = files['ProjectSettings/EditorBuildSettings.asset']
    require(all(f'Assets/Scenes/{s}.unity'.encode() in build for s in scenes), 'Run Incubation/Prepare scenes')
    return files


def windows_files(player=player):
    files = {}
    for path in walk(player):
        rel = path.relative_to(player)
        if len(rel.parts) == 1:
            if path.name not in ('Incubation.exe', 'UnityCrashHandler64.exe', 'UnityPlayer.dll',
                                 'WinPixEventRuntime.dll', 'baselib.dll', 'D3DCompiler_47.dll',
                                 'concrt140.dll', 'dstorage.dll', 'dstoragecore.dll',
                                 'msvcp140.dll', 'msvcp140_1.dll', 'msvcp140_2.dll',
                                 'msvcp140_atomic_wait.dll', 'msvcp140_codecvt_ids.dll',
                                 'vcruntime140.dll', 'vcruntime140_1.dll', 'vcruntime140_threads.dll'):
                continue
        elif rel.parts[0] not in ('D3D12', 'Incubation_Data', 'MonoBleedingEdge'):
            continue
        ext = path.suffix.lower()
        if ext in ('.ps1', '.py', '.bat', '.cmd', '.cs', '.html', '.tsv', '.md', '.csv', '.yaml', '.yml'):
            continue
        if ext in ('.json', '.xml', '.config', '.ini', '.txt', '.info'):
            require(not sensitive.search(path.read_bytes()), f'Check credentials in {rel}')
        files[rel.as_posix()] = path
    for name in ('Incubation.exe', 'UnityPlayer.dll', 'dstoragecore.dll', 'dstorage.dll', 'msvcp140.dll',
                 'vcruntime140.dll', 'vcruntime140_1.dll', 'Incubation_Data/Managed/Assembly-CSharp.dll',
                 'MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll'):
        require(name in files and files[name].stat().st_size, f'Missing Windows build file: {name}')
    # Unity can store built-in assets in one LZ4 archive or in separate data files.
    packed = 'Incubation_Data/data.unity3d'
    loose = ('Incubation_Data/globalgamemanagers', 'Incubation_Data/resources.assets')
    require((packed in files and files[packed].stat().st_size)
            or all(n in files and files[n].stat().st_size for n in loose), 'Missing Windows assets')
    # The managed assembly contains type names as UTF-8 and string literals as UTF-16LE.
    managed = files['Incubation_Data/Managed/Assembly-CSharp.dll'].read_bytes()
    require(all(t in managed for t in (b'Ward', b'Intervene', b'Outage', b'AccessArchive', b'OnDuty', b'Pursuit', b'Custody', b'BindAnnals')),
            'Rebuild the Windows player from the night shift project')
    require(not sensitive.search(managed.replace(b'\0', b'')), 'Check managed assembly for credentials')
    require((player / 'Notices/Dialogue.tsv').read_bytes() == report.read_bytes(),
            'Windows voice inventory is stale. Rebuild the player.')
    return files


def package(label, files, check, pending):
    files.update({'Notices/' + name: read_checked(root / 'Notices' / name) for name in notices})
    if pending:
        note = f'试玩版尚有 {pending} 条对白待录，相关台词请阅读字幕。'
        for key in ('README.md', 'Notices/使用说明.txt'):
            if key in files:
                files[key] = (note + '\n\n').encode('utf-8') + files[key]
        label += '-Preview'
    if check:
        print(f'{label}: {len(files)} files checked, no ZIP written')
        return
    out.mkdir(exist_ok=True)
    target = out / f'Incubation-{label}.zip'
    with tempfile.TemporaryDirectory(dir=out) as folder:
        tmp = Path(folder) / target.name
        with zipfile.ZipFile(tmp, 'w', zipfile.ZIP_DEFLATED, compresslevel=5) as z:
            for name, source in sorted(files.items()):
                if isinstance(source, bytes):
                    z.writestr('Incubation/' + name, source)
                else:
                    z.write(source, 'Incubation/' + name)
        with zipfile.ZipFile(tmp) as z:
            require(z.testzip() is None and set(z.namelist()) == {'Incubation/' + name for name in files},
                    'ZIP verification failed')
        with tmp.open('rb') as f:
            digest = hashlib.file_digest(f, 'sha256').hexdigest()
        checksum = tmp.with_suffix('.zip.sha256')
        checksum.write_text(f'{digest}  {target.name}\n', encoding='ascii')
        tmp.replace(target)
        checksum.replace(target.with_suffix('.zip.sha256'))
    print(label, target.stat().st_size, digest)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('targets', nargs='*', metavar='project|win')
    parser.add_argument('--check', action='store_true', help='inspect release inputs without creating any ZIPs')
    parser.add_argument('--allow-pending', action='store_true', help='permit a clearly marked preview with missing voices')
    parser.add_argument('--parallel-player', action='store_true', help='package the side-by-side build made with -parallelPlayer')
    args = parser.parse_args()
    targets = set(args.targets or ('project', 'win'))
    if targets - {'project', 'win'}:
        parser.error('Expected project and/or win')
    plan, pending = check_dialogue()
    require(not pending or args.allow_pending, f'{pending} takes pending. A full release requires all voices.')
    if 'project' in targets:
        package('Unity6', project_files(plan), args.check, pending)
    if 'win' in targets:
        package('Win64', windows_files(root / 'Build/Night-3.0/Incubation' if args.parallel_player else player), args.check, pending)


if __name__ == '__main__':
    try:
        main()
    except (OSError, ValueError, KeyError, wave.Error, EOFError) as error:
        raise SystemExit(str(error)) from None



