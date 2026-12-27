from pathlib import Path
import json
root=Path(__file__).resolve().parent
src=root/'Recordings'
jobs=src/'jobs'
plan=json.loads((root/'Performance.json').read_text('utf-8-sig'))
byid={r['id']:r for r in plan}
refs={'广播':'n101','终端':'n104','我':'n103','003':'n205','录音·她':'n202','009':'n306','医生':'n404','助手':'n418','样本 B':'n405','017':'n504'}
def task(k,ids,ref=None,seed=25):
    if not ids:return
    if (jobs/(k+'.done')).exists():return
    data=dict(seed=seed,temperature=.77,instruct='',rows=[[tag,byid[tag]['reading'],byid[tag]['direction']] for tag in ids])
    if ref:data['reference']=ref
    temp=jobs/(k+'.temp')
    temp.write_text(json.dumps(data,ensure_ascii=False),'utf8')
    temp.replace(jobs/(k+'.json'))
for num,offset in enumerate([0,4,5,8]):
    group=list(refs.values())[offset:[4,5,8,10][num]]
    if all(v in byid for v in group):task(f'A{num}',group,seed=(324,109,891,131)[num])
if 'n830' in byid:task('Bedside',['n830'],seed=639)
for i,(role,ref) in enumerate(refs.items()):
    if i>=5:i+=1  # Preserve later characters' batch IDs and seeds after retiring the husband track.
    if ref not in byid:continue
    keys=[r['id'] for r in plan if r['role']==role and r['id']!=ref]
    for b in range(0,len(keys),6):
        tags=keys[b:b+6];task(f'G{i:02d}_{b:02d}_{len(tags)}',tags,ref,242+i*101+b)
