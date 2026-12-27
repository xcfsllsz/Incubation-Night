"""One-line or selected-batch recording for Incubation. Only the requested text
and direction go to the official Beijing DashScope WebSocket. Never log headers.
Requires Python 3.11+ and websockets>=14. Raw files stay outside Unity."""
from pathlib import Path
import argparse, os, asyncio, json, uuid, wave, re, hashlib, sys, time
from websockets.asyncio.client import connect
root=Path(__file__).resolve().parent
takes=root/'Recordings'/'Booth'
plan=root/'Performance.json'
model="qwen-audio-3.1-tts-flash"
def load_key():
    if os.name=='nt':
        import winreg
        try:
            with winreg.OpenKey(winreg.HKEY_CURRENT_USER, 'Environment') as env:
                return winreg.QueryValueEx(env, 'DASHSCOPE_API_KEY')[0].strip()
        except OSError:pass
    return os.getenv('DASHSCOPE_API_KEY','').strip()
def read():
    return json.loads(plan.read_text(encoding='utf-8-sig'))
def key_for(row):
    text=json.dumps([row[k] for k in ('voice','reading','rate','pitch','direction')]+[model],ensure_ascii=False)
    return hashlib.sha256(text.encode()).hexdigest()[:12]
def path_for(row):
    return takes/(row['id']+'-'+key_for(row)+'.wav')
def event(task,action,payload):
    head=dict(action=action,task_id=task,streaming='duplex')
    return json.dumps(dict(header=head,payload=payload),ensure_ascii=False)
async def record(row,secret):
    path=path_for(row)
    if path.exists():return True
    task=uuid.uuid4().hex
    data=bytearray()
    tag=row['id']
    head={'Authorization':'Bearer '+secret}
    try:
        async with connect('wss://dashscope.aliyuncs.com/api-ws/v1/inference',additional_headers=head,open_timeout=16,close_timeout=3) as ws:
            options=dict(text_type='PlainText',voice=row['voice'],format='pcm',sample_rate=24000,
                         instruction=row['direction'],rate=row['rate'],pitch=row['pitch'])
            await ws.send(event(task,'run-task',dict(task_group='audio',task='tts',function='SpeechSynthesizer',
                model=model,parameters=options,input={})))
            while True:
                packet=await asyncio.wait_for(ws.recv(),35)
                if isinstance(packet,bytes):
                    data.extend(packet)
                    continue
                msg=json.loads(packet)
                h=msg.get('header',{})
                stage=h.get('event')
                if stage=='task-started':
                    await ws.send(event(task,'continue-task',dict(input=dict(text=row['reading']))))
                    await ws.send(event(task,'finish-task',dict(input={})))
                elif stage=='task-failed':
                    code=re.sub('[^a-zA-Z._0-9]','',str(h.get('error_code','unknown')))[:60]
                    print(tag,'failed',code,flush=True)
                    return False
                elif stage=='task-finished':break
    except Exception as ex:
        print(tag,'failed',type(ex).__name__,getattr(getattr(ex,'response',None),'status_code',''),flush=True)
        if hasattr(ex,"rcvd"):
            close=ex.rcvd
            print('Close code',getattr(close,'code','none'), 'cause',type(ex.__cause__).__name__,
                  'response',re.sub(r'[^a-zA-Z0-9_ ]',' ',str(getattr(close,'reason','')).replace(secret,'[private]'))[:60],flush=True)
        return False
    if len(data)<4800 or len(data)%2: return False
    part=path.with_suffix('.tmp')
    with wave.open(str(part),'wb') as wav:
        wav.setparams((1,2,24000,0,'NONE','not compressed'))
        wav.writeframes(data)
    part.replace(path)
    print(tag,round(len(data)/48000,3),'s',flush=True)
    return True
async def run(rows):
    key=load_key()
    if not key:raise SystemExit('DASHSCOPE_API_KEY is missing')
    takes.mkdir(parents=True,exist_ok=True)
    sem=asyncio.Semaphore(3)
    async def do(row):
        async with sem:
            return await record(row,key)
    rows=[r for r in rows if not path_for(r).exists() and not r.get('local')]
    print('Requesting',len(rows),'unrecorded lines,',sum(len(r['reading']) for r in rows),'characters.',flush=True)
    results=await asyncio.gather(*(do(r) for r in rows))
    remaining=[r['id'] for r,ok in zip(rows,results) if not ok]
    print('Unresolved',remaining)
    return int(bool(remaining))
def tests():
    rows=[]
    for v in ['longniuniu','longjielidou','longhuohuo','longke']:
        rows.append(dict(id='test_'+v,voice=v+'_v3.1',reading='质量合格。谢谢监护人。',pitch=.97,rate=.97,direction='男孩平时在家里对大人说话，认真礼貌，声音干净自然，情绪很平淡，像在汇报结果。每句话都轻轻收住。只读原句。'))
    return rows
if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('ids',nargs='+',help='cue IDs, all, or auditions')
    args=parser.parse_args()
    if args.ids==['auditions']:rows=tests()
    else:
        rows=read()
        if args.ids!=['all']:
            selected=set(args.ids)
            rows=[r for r in rows if r['id'] in selected]
            if len(rows)!=len(selected):parser.error('Unknown cue id')
    sys.exit(asyncio.run(run(rows)))

