from pathlib import Path
import json
root=Path(__file__).resolve().parent
model="Qwen3-TTS-12Hz-1.7B-VoiceDesign"
tones={
'广播':'城市电台应急播音，镇定、清晰，有紧迫感，避免夸张，普通话。',
'终端':'平稳、客观、中性的系统提示语，停顿分明。',
'我':'二十多岁的中国青年男医生，中音偏轻，正常生活里对身边的人讲话，声音贴近，松弛自然，口语连读，语调克制，尾字落下。',
'003':'五十八岁的男人，带有年纪的沙哑、疲惫，深夜在病房里低声和医生说话，真实生活口语，压住悲伤。',
'录音·她':'三十多岁的女人随口和熟人聊天，温暖真实的普通话。',
'录音·他':'四十多岁普通男人，和妻子日常聊天，放松，带点笑意，口语化。',
'009':'五十多岁的退休女性，柔和，随和，有些不好意思，病房里轻声交谈，像聊天。',
'医生':'成熟男性，五十岁医生说普通话，温和，客观，声线自然平稳。',
'助手':'年轻的女研究员，轻声说话，利落，真实生活化。',
'样本 B':'四十岁男子，病床上与医生聊天，家常口语，平实、稍带沙哑。',
'017':'请使用低柔温润的成熟女中音。像四五十岁的母亲在深夜床边轻声和孩子说话，关心，克制，自然。'}
# Cue IDs survive scene edits. These are the first lines heard in each act.
starts={'n101':1,'n201':2,'n301':3,'n504':4,'n601':5,'n701':6,'n740':7,'n820':8}
chapter=0
rows=[]
for line in (root/'night.txt').read_text(encoding='utf-8-sig').splitlines():
    if not line.strip():continue
    k,role,txt,*more=line.split('|')
    d=tones[role]
    if more:d+=more[0]
    say=txt.lstrip('…').replace('003','零零三').replace('009','零零九').replace('017','零一七').replace('0712','零七一二').replace('014','零一四').replace('052','零五二')
    chapter=starts.get(k,chapter)
    rows.append(dict(id=k,chapter=chapter,role=role,text=txt,reading=say,voice=f'{model} / 本机 / {role}',direction=d+'只说给定的原句。'))
assert len({r['id'] for r in rows})==len(rows)
(root/'Performance.json').write_text(json.dumps(rows,ensure_ascii=False,indent=2),encoding='utf-8')
print(len(rows),sum(len(r['reading']) for r in rows))
