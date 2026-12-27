"""Offline listening copy and lossless handoff. Run master.py first."""
import argparse
import base64
import csv
import hashlib
import io
import json
from pathlib import Path
import zipfile

from master import bank, cues, decode, fs, read_plan, report, root, subtitles, work, write_changed

out = root / 'Release'
roles = {
    '广播': '应急广播', '终端': '病区终端', '我': '我 · 支援医生',
    '003': '003 · 患者', '录音·她': '录音 · 妻子', '录音·他': '录音 · 003',
    '009': '009 · 退休教师', '医生': '旧片 · 医生', '助手': '旧片 · 助手',
    '样本 B': '旧片 · 样本 B', '017': '017 · 监护员',
}
notes = """《潜伏期》夜班篇　中文对白

本机使用 Qwen3-TTS-12Hz-1.7B-VoiceDesign 生成虚构角色的普通话对白。
每个角色由文字描述设定声线，后续台词使用该角色先前生成的合成语音维持声线。
应急广播、夫妻录音与旧片对白已分别做过音色处理。尾声保留轻声对白。
音频为 24 kHz、16 位单声道 PCM WAV，按剧情编号命名。
台词表按剧本顺序列出所有分支。校验表只列出已有音频，响度为发声段 RMS。
"""


def package(require_all=False):
    plan = read_plan()
    if not cues.exists() or cues.read_bytes() != subtitles(plan) or not report.exists():
        raise SystemExit('Dialogue metadata is missing or outdated. Run Workshop/master.py first.')
    checked = report.read_bytes()
    inventory = list(csv.DictReader(io.StringIO(checked.decode('utf-8-sig')), delimiter='\t'))
    by_id = {r['ID']: r for r in inventory}
    recorded = {r['id'] for r in plan if (bank / (r['id']+'.wav')).is_file()}
    if len(by_id) != len(inventory) or set(by_id) != recorded:
        raise SystemExit('WAV inventory changed. Run Workshop/master.py first.')
    if require_all and len(recorded) != len(plan):
        raise SystemExit(f'{len(plan)-len(recorded)} takes still pending. Previous package kept.')
    out.mkdir(exist_ok=True)
    target = out / 'Incubation-Voices.zip'
    page = out / '潜伏期·配音试听.html'
    template = (work / 'voices.html').read_text(encoding='utf-8-sig')
    if template.count('/*voice-bank*/[]') != 1 or template.count('<!--voice-summary-->') != 1:
        raise ValueError('Voice template markers changed')
    table = io.StringIO()
    tsv = csv.writer(table, delimiter='\t')
    tsv.writerow(['编号','文件','章','角色','秒','字幕','朗读稿','声线来源','状态'])
    media = []
    archive = io.BytesIO()
    with zipfile.ZipFile(archive, 'w', zipfile.ZIP_DEFLATED, compresslevel=5) as package:
        # Fixed timestamps keep the handoff reproducible when the same bank
        # is repackaged on another workstation.
        def add(name, data):
            entry = zipfile.ZipInfo('Dialogue/' + name)
            package.writestr(entry, data, compress_type=zipfile.ZIP_DEFLATED, compresslevel=5)

        for row in plan:
            key = row['id']
            role = roles[row['role']]
            filename = key + '.wav'
            item = dict(id=key, ch=row['chapter'], role=role, s=0., line=row['text'], wav='')
            if key in recorded:
                data = (bank / filename).read_bytes()
                seconds = len(decode(data)) / 2 / fs
                check = by_id[key]
                if (hashlib.sha256(data).hexdigest() != check['SHA256'] or check['Role'] != row['role']
                        or check['Sec'] != f'{seconds:.3f}'):
                    raise ValueError(f'Changed take {key}. Re-run Workshop/master.py.')
                item.update(s=seconds, wav=base64.b64encode(data).decode('ascii'))
                add(filename, data)
            media.append(item)
            ready = key in recorded
            tsv.writerow([key, filename if ready else '', row['chapter'], role, by_id[key]['Sec'] if ready else '',
                          row['text'], row['reading'], row['voice'], '已完成' if ready else '待录'])
        add('台词表.tsv', table.getvalue().encode('utf-8-sig'))
        add('校验表.tsv', checked)
        add('配音说明.txt', (notes + f'已完成 {len(recorded)} / {len(plan)} 条。\n').encode('utf-8-sig'))
    with zipfile.ZipFile(archive) as pack:
        names = {f'Dialogue/{k}.wav' for k in recorded} | {'Dialogue/台词表.tsv','Dialogue/校验表.tsv','Dialogue/配音说明.txt'}
        if len(names) != len(pack.namelist()) or set(pack.namelist()) != names or pack.testzip() is not None:
            raise ValueError('Voice pack integrity check failed')
    total = sum(m['s'] for m in media)
    minutes, seconds = divmod(round(total), 60)
    summary = f'{len(recorded)} / {len(plan)} 条已录　·　{minutes} 分 {seconds} 秒'
    payload = json.dumps(media, ensure_ascii=False, separators=(',',':')).replace('<', '\\u003c')
    player = template.replace('<!--voice-summary-->', summary).replace('/*voice-bank*/[]', payload)
    data = archive.getvalue()
    write_changed(target, data)
    write_changed(out / (target.name+'.sha256'),
                  (hashlib.sha256(data).hexdigest()+'  '+target.name+'\n').encode('ascii'))
    write_changed(page, player.encode('utf8'))
    print(f'Voice ZIP and offline player: {len(recorded)}/{len(plan)} WAVs, {total:.2f} s')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--require-all', action='store_true', help='refuse to publish an incomplete package')
    package(parser.parse_args().require_all)
