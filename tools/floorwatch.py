# floorwatch.py [AutoPalace|AutoOrthos|AutoHeaven|AutoPilgrim] [--set] [--test HH:MM:SS HH:MM:SS]: one report per floor with its anomalies; ends at each
# floor change, or at once on something urgent (run it again each time). The place in the log is kept in a file, so
# nothing falls between two runs of it. --set goes on over the floors and ends at the boss (or on something urgent, or a
# floor that went under 20% HP), with every floor's report so far. --test reports today's floors between two times instead.
import json,os,re,sys,tempfile,time
from collections import Counter
from datetime import datetime as T
from statistics import median
A=os.environ['APPDATA']+'/XIVLauncher/'; NAME=sys.argv[1] if len(sys.argv)>1 and not sys.argv[1].startswith('-') else 'AutoOrthos'; D=A+f'pluginConfigs/{NAME}/'; LOG=D+f'{NAME.lower()}-debug.log'
ST=os.path.join(tempfile.gettempdir(),f'floorwatch-{NAME}.state')
sys.stdout.reconfigure(encoding="utf-8")
LINE=re.compile(r'^(\d{4}-\d\d-\d\d \d\d:\d\d:\d\d\.\d+) \S+ \[(\w+)\] \['+NAME+r'\] (.*)')
usual={}
for l in open(D+'runs.jsonl',encoding='utf-8') if os.path.exists(D+'runs.jsonl') else []:
    if l.strip():
        r=json.loads(l)
        if not r['Died'] and not r['TimedOut']: usual.setdefault(r['Floor'],[]).append(r['Seconds'])
NOTES=[(r'stuck [0-9]+ y from|stuck (around|near)|stepping back from the wall','stuck/back-off'),(r'jumping over','jump'),(r'something solid|a wall in the way|runs into a wall|no path to','wall in the way'),
 (r'every way .* possible traps|crosses a trap','over possible traps'),(r'invulnerability up','INVULNERABILITY'),(r'in one go','BIG HIT'),(r'hits for \d+% of max','measured hit'),
 (r'refused','refused by the game'),(r'on to room','other-room walk'),(r'nothing in sight','nothing in sight'),(r'took too long|gave up|giving up','gave up'),
 (r'coffers off for now','coffers held'),(r'out of that first','overlapping casts'),(r'Still not Well Fed','food failed')]
URGENT=re.compile(r"\[ERR\]|Stopped: |Stopped\b|knocked out|we died|took too long to clear|in one go|last stand|invulnerability up|stuck .*\((5|6)\)|title run ended")
class Floor:
    def __init__(s,n,t): s.n,s.t0,s.last=n,t,t; s.open=None; s.combat=False; s.lines=[]; s.gaps=[]; s.kills=0
def key(m): return re.sub(r'-?\d+([.,]\d+)?','#',re.sub(r'^Floor \d+: ','',m))
def add(f,t,lv,m):
    if m.startswith(('Community stats','Shared knowledge')): return
    g=(t-f.last).total_seconds()
    if g>45 and not f.combat and f.n%10: f.gaps.append((f.last,round(g),f.lines[-1][2][:90] if f.lines else ''))
    f.last=t; f.lines.append((t,lv,m))
    s=re.search(r'\[(Exploring|Boss|Exiting)\] (.*)',m)
    if s: f.combat='fight' in s[2] and 'exploring' not in s[2]
    # VBM clears for the Pylon alone between fights, and everything during one.
    c=re.search(r'AutoDDConfig AutoClear (All|Passage)',m)
    if c: f.combat=c[1]=='All'
    p=re.search(r'Cairn progress (\d+)/(\d+) after (\d+)',m)
    if p:
        f.kills=int(p[3])
        if p[1]==p[2] and not f.open: f.open=t
def report(f,end,done=True):
    s=(end-f.t0).total_seconds(); u=usual.get(f.n,[]); med=median(u) if u else None; an=[]
    if med and s>max(med*1.35,med+45): an.append(f'SLOW {s:.0f}s, usually {med:.0f}s ({len(u)} visits)')
    if f.open and f.n%10 and done and (end-f.open).total_seconds()>70: an.append(f'Pylon open {(end-f.open).total_seconds():.0f}s before leaving (from {f.open:%H:%M:%S})')
    for a,g,m in f.gaps: an.append(f'STANDING? {g}s of silence out of combat from {a:%H:%M:%S}, after: {m}')
    for rx,name in NOTES:
        h=[x for x in f.lines if re.search(rx,x[2])]
        if h and (name not in('refused by the game','measured hit','coffers held') or len(h)>=4): an.append(f'{name} x{len(h)}: {h[0][0]:%H:%M:%S} {h[0][2][:170]}')
    # The lowest HP the log mentions: a floor survived on nothing is worth a look too.
    low=[(int(m[1]),x[0]) for x in f.lines if (m:=re.search(r'\bHP (\d+) ?%',x[2]))]
    global lowest
    lowest=min(low)[0] if low and f.n%10 else 100  # a boss floor has been reported already
    if low and min(low)[0]<30: an.append(f'LOW HP {min(low)[0]}% at {min(low)[1]:%H:%M:%S}')
    for lv in ('ERR','WRN'):
        h=[x for x in f.lines if x[1]==lv]
        if h: an.append(f'{lv} x{len(h)}: {h[0][2][:170]}')
    ign=r'\[Travelling\]|VBM (cfg|halted|released|targeting)|joined the fight|tank pull|on us, target|(?:vnavmesh|Mapping the Realm): |getting (out|behind)|Cairn|\[(Exploring|Boss)\]|Rampart|Reprisal|Vengeance|sprint|Hyper-Potion|no potion|Low Blow|Head Graze|Interject|Floor graph|pulling|took effect|coffers|Path wall|bench'
    for k,c in Counter(key(m) for _,_,m in f.lines if not re.search(ign,m)).items():
        if c>=5: an.append(f'REPEATED x{c}: {k[:150]}')
    print(f'== Floor {f.n}: {s:.0f}s (usually {med:.0f}s)' if med else f'== Floor {f.n}: {s:.0f}s (no earlier visits)',f'{f.t0:%H:%M:%S}-{end:%H:%M:%S}, {f.kills} kills','' if done else '[still on it]')
    print('\n'.join('  ! '+a for a in an) or '  nothing odd')
def loops():
    # The same walk asked for again and again from the same place, in the last 40 s.
    p=A+'dalamud.log'; n=os.path.getsize(p)
    with open(p,'rb') as h: h.seek(max(0,n-400000)); x=h.read().decode('utf-8','replace')
    now=T.now(); c=Counter()
    for m in re.finditer(r'^(\d{4}-\d\d-\d\d \d\d:\d\d:\d\d)\S* .*Executing pathfind (from <.*)$',x,re.M):
        if (now-T.fromisoformat(m[1])).total_seconds()<40: c[m[2]]+=1
    return [k for k,v in c.items() if v>=8]
whole='--set' in sys.argv; lowest=100
test=sys.argv[sys.argv.index('--test')+1:][:2] if '--test' in sys.argv else None
f=None; start=time.time()
def feed(l,lo=None,hi=None):
    global f
    m=LINE.match(l)
    if not m: return None
    t=T.fromisoformat(m[1])
    if lo and not lo<=t<=hi: return None
    msg=m[3]; b=re.match(r'Floor (\d+): (Cairn progress 0/\d+ after 0 kills|Level: |Direct: only what|Clear: )',msg)
    out=None
    # Any line of a later floor counts too: a boss floor doesn't write the usual first line.
    if f and not b: b=re.match(r'Floor (\d+): ',msg); b=b if b and f.n<int(b[1])<=f.n+2 else None
    if b and (f is None or int(b[1])!=f.n):
        if f: report(f,t); out='floor'
        f=Floor(int(b[1]),t)
    if f: add(f,t,m[2],msg)
    if 'boss down' in msg: out='boss'
    elif URGENT.search(f'[{m[2]}] {msg}'): out=out or 'urgent'
    return out
if test:
    d=T.now().strftime('%Y-%m-%d '); lo,hi=(T.fromisoformat(d+x) for x in test)
    for l in open(LOG,encoding='utf-8',errors='replace'): feed(l,lo,hi)
    sys.exit()
# Live: from the start of the current floor for the context, urgent only for what's new since the last time.
try: seen=int(open(ST).read())
except Exception: seen=None
size=os.path.getsize(LOG)
if seen is None or seen>size: seen=size
h=open(LOG,'rb'); h.seek(max(0,seen-3_000_000)); buf=h.read(seen-h.tell()).decode('utf-8','replace')
import io,contextlib
with contextlib.redirect_stdout(io.StringIO()):
    for l in buf.splitlines(): feed(l)
fired=set(); rest=b''; quiet=time.time()
while True:
    data=h.read()
    if data: quiet=time.time()
    rest+=data; *ls,rest=rest.split(b'\n'); hit=None
    for l in ls:
        s=l.decode('utf-8','replace').rstrip(); r=feed(s)
        if r: hit=hit if hit in('urgent','boss') else r
        if r in('urgent','boss'): print('>>',r.upper(),s[11:260])
    if hit=='floor' and whole and lowest>=20:
        sys.stdout.flush(); open(ST,'w').write(str(h.tell()-len(rest))); hit=None
    if hit:
        # What follows in the next seconds belongs to the same event.
        if hit!='floor':
            time.sleep(6); report(f,T.now(),False)
        open(ST,'w').write(str(h.tell()-len(rest))); sys.exit()
    if f:
        on=(T.now()-f.t0).total_seconds(); u=usual.get(f.n,[]); lim=max(300,1.6*median(u)) if len(u)>4 else 540  # a few visits say nothing of what is usual
        if f.n%10==0: lim=max(lim,900)
        why=None
        if on>lim: why=f'LONG FLOOR: {on:.0f}s'
        elif time.time()-quiet>(75 if not f.combat else 150) and f.n%10: why=f'SILENT for {time.time()-quiet:.0f}s'
        elif (lp:=loops()): why='SAME WALK again and again: '+lp[0][:150]
        k=why and why[:9]+str(f.n)
        mark=ST+'.'+(re.sub(r'\W','',k) if k else '')
        # Said once per floor.
        if why and not (os.path.exists(mark) and time.time()-os.path.getmtime(mark)<1200):
            open(mark,'w').close(); print('>>',why); report(f,T.now(),False); print(*[x[2][:200] for x in f.lines[-6:]],sep='\n')
            open(ST,'w').write(str(h.tell()-len(rest))); sys.exit()
    time.sleep(3)
