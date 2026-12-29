"""Create the runtime JSON from the reviewed workbooks. All text comparisons are ordinal."""
import csv,hashlib,json,os,re,sys
from collections import Counter,defaultdict
from pathlib import Path
from format_checks import key as row_key,TOKEN,expected_tokens,protected_source
root=Path(__file__).resolve().parents[1]
os.chdir(root)
Path("out").mkdir(exist_ok=True)
src=Path(os.environ.get("LILY_REA","D:/Documents/Some game REAs/lily-world-XD-rea"))
partial="--partial" in sys.argv
def read(path):
    with open(path,encoding="utf-8-sig",newline="") as f:return list(csv.DictReader(f))
def save(path,rows):
    with open(path,"w",encoding="utf-8-sig",newline="") as f:
        w=csv.DictWriter(f,fieldnames=list(rows[0]));w.writeheader();w.writerows(rows)
def sha(s):return hashlib.sha256(s.encode('utf-8')).hexdigest()
def require(b,msg):
    if not b:raise ValueError(msg)
edits=json.loads(Path('data/layout.json').read_text(encoding='utf-8'))
unverified=set(edits)
checks=Counter()
def validate(key,en,zh):
    require(zh.strip() and '\ufffd' not in zh,('blank/encoding',key))
    deleted=edits.get(key,{}).get('remove',[])
    a,b=expected_tokens(protected_source(key,en),deleted),TOKEN.findall(zh)
    require(a==b,('markup',key,a[:48],b[:48]))
    unverified.discard(key)
    checks['reviewed_breaks_removed']+=len(deleted)
    checks['rich_tags']+=sum(t.startswith('<') for t in a)
    checks['linebreaks']+=sum(t[0] in '\n\r' for t in a)
    checks['protected']+=sum(t[0] in '[{' for t in a)
# The workbooks hold the bilingual wording shown in assist mode. clues.csv lists the
# fragments that differ in the default Chinese-only wording. swap() returns the default
# text; the pair goes into the catalog so the plugin can show the bilingual one.
clues=defaultdict(list)
for r in read('data/clues.csv'):clues[r['id']].append((r['assist'],r['plain']))
clue_total=sum(map(len,clues.values()))
used,assist,makers=set(),{},defaultdict(set)
PUZZLE_EMOJI=re.compile(r'<sprite name="(?:alien|party|watermelon)">')
def markup(s):return TOKEN.findall(PUZZLE_EMOJI.sub('',s))
def swap(key,zh,whole=True):
    plain=zh
    for a,b in clues.get(key,()):
        require(a!=b and plain.count(a)==1,('clue fragment',key,plain.count(a),a[:40]))
        plain=plain.replace(a,b)
    if key in clues:
        require(plain!=zh and markup(plain)==markup(zh),('clue markup',key))
        used.add(key)
        if whole:
            require(assist.setdefault(plain,zh)==zh,('two assist texts',key))
    if whole:makers[plain].add(key)
    return plain
def original(name,book,n):
    rs=read(f'data/{name}.csv')
    base=read(src/f'handoff_{book}.csv')
    require(len(base)==len(rs)==n,('length',name,len(rs)))
    for i,(x,y) in enumerate(zip(rs,base)):
        require(all(x[k]==v for k,v in y.items() if k!='zh'),('different source',name,i))
    return rs
c={'schema':1,'repairMissingBindings':True,'i2':{},'yarn':{},'subs':{},'texts':{},'keys':{},'ui':{}}
stats={}
i2=original('i2','i2_terms',367)
eng={}
for r in i2:
    key=r['term']
    require(key not in c['i2'],('term',key))
    if r['term_type']!='0':
        require(not r['zh'],('translated resource',r['idx']));continue
    validate(row_key('i2',r),r['en'] or key,r['zh'])
    zh=swap(row_key('i2',r),r['zh'])
    c['i2'][key]=zh
    if r['en']:eng[r['en']]=zh
stats['i2']={'text':len(c['i2']),'english':sum(bool(r['en']) and r['term_type']=='0' for r in i2),'unchanged':sum((r['en'] or r['term'])==r['zh'] for r in i2 if r['term_type']=='0')}
# Match both the exact text and the owning control. An application name,
# a login field and a track name can share the same English word.
context=read('data/context.csv')
context_paths=set()
c['contexts']=[]
for r in context:
    if r['ref']:
        table,idx=r['ref'].split(':')
        require(table=='i2' and i2[int(idx)]['en']==r['en'] and not r['zh'],r['id'])
        r['zh']=i2[int(idx)]['zh']
    validate(row_key('context',r),r['en'],r['zh'])
    pair=(r['suffix'],r['en'])
    require(r['suffix'].startswith('/') and pair not in context_paths,pair)
    context_paths.add(pair)
    # Song titles share words with other labels, so a context keeps its own pair.
    zh=swap(row_key('context',r),r['zh'],False)
    c['contexts'].append(dict(suffix=r['suffix'],en=r['en'],zh=zh,**({'assist':r['zh']} if zh!=r['zh'] else {})))
stats['contexts']=len(context)
for r in original('yarn','yarn_lines',739):
    d=c['yarn'].setdefault(r['project'],{})
    k=r['line_id']
    require(k not in d and k.startswith('line:'),('line',k))
    validate(row_key('yarn',r),r['en'],r['zh'])
    for p in ['Me:', 'Them:', 'Friend:']:
        require(r['en'].startswith(p)==r['zh'].startswith(p),('speaker',k))
    d[k]=swap(row_key('yarn',r),r['zh'])
    # Chat bubbles and reply buttons show a line without its speaker prefix.
    if d[k]!=r['zh']:
        for p in ['Me:','Them:','Friend:']:
            if d[k].startswith(p):assist[d[k][len(p):].lstrip()]=r['zh'][len(p):].lstrip()
stats['yarn']={k:len(v) for k,v in c['yarn'].items()}
for name,book,n in [('video','video_subtitles',232),('phone','phone_voicemail',18),('code','code_subtitles',152)]:
    for r in original(name,book,n):
        if name=='code':
            k=r['class'];idx=int(r['idx']);a,b,en=r['startTime'],r['endTime'],r['text']
        else:
            k='/'.join([name,r['scene'],r['object_path_id']]);idx=int(r['index']);a,b,en=r['start'],r['end'],r['en']
        validate(row_key(name,r),en,r['zh'])
        d=c['subs'].setdefault(k,[])
        if name!='code':require(idx==len(d),('order',k,idx))
        d.append(dict(id=idx,start=float(a.rstrip('f')),end=float(b.rstrip('f')),source=sha(en),zh=swap(row_key(name,r),r['zh'])))
    stats[name]=n
tmp=read('data/tmp_source.csv')
work=sum((read(f'data/tmp_{x}.csv') for x in [0,450,820]),[])
require(len(tmp)==len(work)==1195,'TMP count')
for n,(s,r) in enumerate(zip(tmp,work)):
    require(all(r[k]==v for k,v in s.items()) and int(r['id'])==n,('TMP source',n))
more=[]
if not partial or Path('data/extra.csv').exists():
    more=read('data/extra.csv')
    original_more=read('data/extra_source.csv')
    require(len(more)==len(original_more)==126,'extra count')
    for n,(s,r) in enumerate(zip(original_more,more)):
        require(all(r[k]==v for k,v in s.items()),('extra source',n))
decisions={}
for r in work+more:
    en=r['en']; k=r['kind']
    if k=='i2':
        original_row=i2[int(r['exact_i2_idx'])]
        require(en==original_row['en'],r['id'])
        r['zh']=original_row['zh']
    if k in ('text','i2'):
        source_key=row_key('extra' if 'ref' in r else 'tmp',r)
        validate(source_key,en,r['zh'])
        # Rows that reuse an i2 term follow that term's clue pair.
        eng[en]=swap(row_key('i2',original_row) if k=='i2' else source_key,r['zh'])
    else:
        require(k in ('keep','dynamic') and not r['zh'],('kind',r['id']))
        eng.pop(en,None)
    decisions[en]=(r['id'],k)
stats['tmp_distinct']=dict(Counter(r['kind'] for r in work))
stats['extra_distinct']=dict(Counter(r['kind'] for r in more))
original_map=json.loads((src/'nonlocalized_tmp_texts.json').read_text(encoding='utf-8-sig'))
units={(scene,str(pid)):en for scene,items in original_map.items() for pid,en in items}
scan=read('.private/scan.csv')
for suffix,_ in context_paths:
    require(any(r['path'].endswith(suffix) for r in scan),('unresolved control',suffix))
all_rows=[];audit=Counter();seen=set()
for r in scan:
    scene,pid,en=r['scene'],r['pid'],r['en']
    if not en.strip():continue
    obj=scene+':'+pid
    origin='localize'
    if (scene,pid) in units:
        require(units[(scene,pid)]==en and not r['loc'],('TMP scan',obj))
        seen.add(obj)
        origin='handoff'
    elif scene=='level3':origin='final'
    elif r['enabled']=='0':origin='disabled'
    elif not r['term']:origin='empty'
    elif r['term'] not in c['i2']:origin='missing'
    kind=decisions.get(en,('', 'i2' if en in eng else 'keep'))[1]
    zh=eng.get(en,'')
    if origin=='handoff':audit[kind]+=1
    if zh and zh!=en:
        sig=sha(en)
        text=c['texts'].setdefault(sig,dict(zh=zh,refs=[]))
        require(text['zh']==zh,'conflict')
        text['refs'].append(obj)
        c['keys'][obj]=r['path']
        if any(x in en for x in ('[date]','[adminname]','[admin name]')):text['template']=en
    entry=decisions.get(en,('',''))[0]
    matches=[x for x in context if x['en']==en and r['path'].endswith(x['suffix'])]
    if matches:
        require(len(matches)==1,('ambiguous context',obj))
        kind,entry='context',matches[0]['id']
        zh=next(x['zh'] for x in c['contexts'] if x['suffix']==matches[0]['suffix'] and x['en']==en)
    all_rows.append({'key':obj,'path':r['path'],'source':origin,'decision':kind,'id':entry,'term':r['term'],'en':en,'zh':zh})
require(len(units)==len(seen)==4652,'incomplete TMP path set')
stats['tmp_instances']=dict(audit)
stats['surfaces']=dict(Counter(r['source'] for r in all_rows))
stats['tmp_bound']=len(c['keys'])
save('out/coverage.csv',all_rows)
Path('out/audit.json').write_text(json.dumps([r for r in all_rows if r['source']=='handoff'],ensure_ascii=False),encoding='utf-8')
if not partial or Path('data/ui.csv').exists():
    for r in read('data/ui.csv'):
        validate(row_key('ui',r),r['en'],r['zh'])
        require(r['id'] not in c['ui'],r['id'])
        c['ui'][r['id']]={'en':r['en'],'zh':swap(row_key('ui',r),r['zh']),'scope':r['scope']}
stats['ui']=len(c['ui'])
for r in read("data/hints.csv"):
    validate(row_key('hints',r),r['en'],r['zh'])
    c['ui'][r['id']]={'en':r['en'],'zh':r['zh'],'scope':r['scope']}
stats['hints']=len(c['ui'])-stats['ui']
for r in read('data/dynamic.csv'):
    validate(row_key('dynamic',r),r['en'],r['zh'])
    c['ui'][r['id']]={'en':r['en'],'zh':r['zh'],'scope':r['scope']}
stats['dynamic']=len(c['ui'])-stats['ui']-stats['hints']
require(not unverified,('unknown layout edits',unverified))
# Extra Chinese words accepted by typed puzzles. Chat keys must be words from
# the game's own SetCorrectAnswers/StripForCorrectAnswers lists.
yarn_lists={'chat':set(),'strip':set()}
for n in (4411,4412,4413,4414):
    program=bytes.fromhex(json.loads((src/f'yarnproject_{n}.json').read_text(encoding='utf-8'))['compiledYarnProgram']).decode('utf-8','replace')
    for cmd,words in re.findall(r'(SetCorrectAnswers|StripForCorrectAnswers) "([^"]*)"',program):
        yarn_lists['chat' if cmd=='SetCorrectAnswers' else 'strip'].update(w.strip().lower() for w in words.split(',') if w.strip())
c['answers']=[]
answer_ids=set()
for r in read('data/answers.csv'):
    aliases=[a.strip() for a in r['zh'].split('|') if a.strip()]
    require(r['id'] not in answer_ids and r['scope'] in ('chat','strip','login','help') and r['en'].strip() and aliases,('answer',r['id']))
    require(all(re.search(r'\w',a) and '[' not in a and ',' not in a for a in aliases),('answer alias',r['id']))
    if r['scope'] in yarn_lists:require(r['en'].strip().lower() in yarn_lists[r['scope']],('answer not in game list',r['id']))
    answer_ids.add(r['id'])
    c['answers'].append({'scope':r['scope'],'en':r['en'].strip(),'zh':aliases})
stats['answers']=len(c['answers'])
# The plugin finds the assist text by the whole default text, so no other record may
# produce the same text.
require(used==set(clues),('unused clues',set(clues)-used))
for plain,keys in makers.items():
    if plain in assist:require(keys<=used,('default text shared with',keys-used,plain[:40]))
c['clues']=assist
stats['clues']={'pairs':clue_total,'records':len(clues),'texts':len(assist),'contexts':sum('assist' in x for x in c['contexts'])}
def strings(o):
    if isinstance(o,str):yield o
    elif isinstance(o,list):
        for x in o:yield from strings(x)
    elif isinstance(o,dict):
        for x in o.values():yield from strings(x)
letters=Counter(t for v in strings({k:c[k] for k in c if k!='keys'}) for t in v if 0x3000<=ord(t)<=0x9fff or 0xff01<=ord(t)<=0xffef or t in '—–…·“”‘’《》「」')
c['glyphs']=''.join(t for t,_ in letters.most_common())
stats['warm_chars']=len(c['glyphs'])
stats['checks']=dict(checks)
path=Path("out/zh-CN.json")
path.write_text(json.dumps(c,ensure_ascii=False,indent=1),encoding='utf-8',newline='\n')
stats['json_sha256']=hashlib.sha256(path.read_bytes()).hexdigest()
Path('out/coverage.json').write_text(json.dumps(stats,indent=2,ensure_ascii=False),encoding='utf-8')
print(json.dumps(stats,ensure_ascii=False))

