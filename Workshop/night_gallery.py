"""Build a short, spoiler-free offline gallery from our own Unity test captures."""
import argparse,base64,json
from pathlib import Path
root=Path(__file__).resolve().parents[1]
parser=argparse.ArgumentParser(description=__doc__)
source=parser.add_mutually_exclusive_group()
source.add_argument('--parallel-player',action='store_true')
source.add_argument('--shots',type=Path,help='Directory with the main rehearsal screenshots')
args=parser.parse_args()
shots=args.shots or root/('Proof/Night-3.1' if args.parallel_player else 'Proof')/'main/Proof'
res=root/'Assets/Resources'
def data(path,kind):
    return 'data:'+kind+';base64,'+base64.b64encode(path.read_bytes()).decode('ascii')
script={c['id']:c for c in json.loads((res/'Cues.json').read_text(encoding='utf-8-sig'))['lines']}
titles=[
    ('01_Rain','第七个雨天','n101'),
    ('01_City','连廊上的心声','n116'),
    ('01_Baseline','夜班报到','n104'),
    ('01_Link','003 观察窗','n209'),
    ('UI_tape','003 号床交班记录','n201'),
    ('02_Coat','003 惦记的那件外套','n229'),
    ('UI_trace3','窗边分机 · 反应比对','n211'),
    ('03_Yesterday','009 昨天备课时的发现','n319'),
    ('UI_receipts','夹在画稿里的八封信','n318'),
    ('03_Teacher','009 观察窗','n314'),
    ('04_Recognition','017 观察窗','n504'),
    ('05_Keepsakes','铁盒里的画和红外套','n602'),
    ('07_Unit','政府收容机','n733')]
pages=[]
for id,label,n in titles:
    c=script[n]
    pages.append(dict(title=label,actor=c['role'],text=c['text'],image=data(shots/(id+'.jpg'),'image/jpeg'),voice=data(res/'Dialogue'/(n+'.wav'),'audio/wav')))
page='''<!doctype html>
<html lang="zh-CN"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>潜伏期 · 夜班　｜　实机画面与中文对白</title><style>
*{box-sizing:border-box}body{margin:0;background:#061116;color:#f4eddd;font:15px/1.6 "Microsoft YaHei",sans-serif}
main{max-width:min(1260px,145vh);margin:auto;padding:2vh 3vw}header,footer,nav,section,aside{display:flex;align-items:center;justify-content:space-between;gap:12px}
header{padding:0 0 1.6vh}strong{font:600 clamp(19px,2.1vw,30px) serif;letter-spacing:.1em}
small{color:#9fb9b8;letter-spacing:.12em}b{color:#f7b170;font-size:12px;letter-spacing:.12em}
figure{margin:0;background:#0b242d;position:relative;overflow:hidden}
#screen{display:block;width:100%;aspect-ratio:16/9;object-fit:contain}section{padding:1.45vh 22px;min-height:84px;border-left:3px solid #e4aa71}
h2{margin:0;font:500 clamp(17px,1.5vw,25px) serif}
p{margin:0;padding-left:18px;border-left:1px solid #33505a;flex:1}
#actor{white-space:nowrap;color:#a6ddd2;margin-right:14px}
button{background:#112f39;color:inherit;border:1px solid #365260;cursor:pointer;font:inherit;padding:10px 18px;white-space:nowrap}
button:hover,button:focus-visible{border-color:#efb478;color:#ffc58a}#listen{border:none;color:#092529;background:#9ad2c5;min-width:130px}
nav{margin:1.8vh 0;gap:1%}nav button{width:10.222%;border:none;position:relative;padding:0;opacity:.62}
nav button[aria-current=true]{opacity:1;outline:2px solid #f4b77d}nav img{width:100%;display:block}nav button:hover{opacity:1}
footer button{font-size:21px;line-height:16px}footer{padding-top:2px}footer b{letter-spacing:.04em}
@media(max-width:740px){section{align-items:flex-start;flex-direction:column;padding:16px}p{padding:0;border:none}header aside{display:none}nav{margin:18px 0}footer small{max-width:42%}aside{gap:5px}button{padding:9px}}
</style></head>
<body><main><header><strong>潜伏期 · 夜班</strong><aside><b>INCUBATION</b><small>第七环区　/　传染病医院</small></aside><small>实机画面与对白选段</small></header>
<figure><img id="screen" alt=""><section><h2 id="scene"></h2><p><span id="actor"></span><span id="speech"></span></p><button id="listen">▷　试听对白</button></section></figure>
<nav aria-label="实机画面选择"></nav>
<footer><small>方向键切换画面，空格试听</small><aside><button id="prev" aria-label="上一张">←</button><b id="count"></b><button id="next" aria-label="下一张">→</button></aside></footer></main>
<script>const pages=DATA;const $=id=>document.getElementById(id),speaker=new Audio(),nav=document.querySelector('nav');
let index=0;pages.forEach((p,i)=>{let b=document.createElement('button'),img=document.createElement('img');img.src=p.image;img.alt=b.title=p.title;b.append(img);b.onclick=()=>show(i);nav.append(b)});
function show(i){index=(i+pages.length)%pages.length;let p=pages[index];speaker.pause();speaker.src=p.voice;$('screen').src=p.image;$('screen').alt=p.title;$('scene').textContent=p.title;$('actor').textContent=p.actor;$('speech').textContent=p.text;$('count').textContent=String(index+1).padStart(2,'0')+' / '+String(pages.length).padStart(2,'0');
Array.from(nav.children).forEach((b,j)=>b.setAttribute('aria-current',j===index?'true':'false'))}
speaker.onplay=()=>$('listen').textContent='Ⅱ　暂 停';speaker.onpause=()=>$('listen').textContent='▷　试听对白';
$('listen').onclick=()=>speaker.paused?speaker.play():speaker.pause();$('prev').onclick=()=>show(index-1);$('next').onclick=()=>show(index+1);
window.onkeydown=e=>{if(e.code==='ArrowRight')show(index+1);if(e.code==='ArrowLeft')show(index-1);if(e.code==='Space'){e.preventDefault();$('listen').click()}};show(0);
</script></body></html>'''
path=root/'Release/潜伏期·夜班实机预览.html'
path.write_text(page.replace('DATA;',json.dumps(pages,ensure_ascii=False)+';'),encoding='utf-8')
print(path.name,len(pages),path.stat().st_size)
