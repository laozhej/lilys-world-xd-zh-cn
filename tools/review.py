"""Build a local, searchable proof copy and data for the reader's Excel copy."""
from collections import Counter,defaultdict
import base64,csv,json,hashlib,os,re
from pathlib import Path
from format_checks import key,BREAK,TOKEN,expected_tokens,protected_source
from review_md import export as export_markdown

root=Path(__file__).resolve().parents[1]
os.chdir(root)
def rows(p):
    with open(p,'r',encoding='utf-8-sig',newline='') as f:return list(csv.DictReader(f))
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def sha(s):return hashlib.sha256(s.encode('utf-8')).hexdigest()
def clean(s):
    return re.sub(r'</?(?:b|i|s|u|align|size|color|font|link|mark|line-height|cspace|voffset|alpha|indent|nobr)(?:=[^<>]*)?>|\[/?color(?:=[^\]]*)?\]','',s,flags=re.I).replace('**','')
edits=load('data/layout.json')
previous_revisions=load('data/revisions.json')
revisions021=load('data/revisions-0.2.1.json')
revisions022=load('data/revisions-0.2.2.json')
revisions031=load('data/revisions-0.3.1.json')
revisions=load('data/revisions-0.4.0.json')
version='0.4.0'
# Rows that exist only since this version, shown as new rather than revised.
added_rows=('ui:shot_journal',)+tuple('context:'+a+b for a in ('music_','selected_') for b in ('reading','excellent','date','dress','red','exposure','solved'))
added_notes={'ui:shot_journal':'Web Watch 记录里的英文截图，中文下盖上译文。内容与 extra:19 相同。',
    'context:callnow_pro':'CallNow $50 套餐原版误写作 Plus，按控件路径单独译为“专业版”以区分 $10 档“升级版”。',
    'context:quiz_next':'测验切题按钮单独译为“下一题”，与找回密码页的“下一步”分开处理。'}
cat=load('out/zh-CN.json')
# The workbooks hold the assist-mode wording. Show readers the default text and list
# the assist wording beside it. bilingual() maps a catalog text back to the workbook.
clue_rows=defaultdict(list)
for r in rows('data/clues.csv'):clue_rows[r['id']].append((r['assist'],r['plain'],r['note']))
def bilingual(shown):return cat['clues'].get(shown,shown)
i2=rows('data/i2.csv')
source=rows('out/coverage.csv')
paths,terms=defaultdict(list),defaultdict(list)
for r in source:
    paths[r['en']].append(r)
    if r['term']:terms[r['term']].append(r)
def place(refs):
    best=sorted(refs,key=lambda r:('IconsCanvas/' not in r['path'],len(r['path'])))[0]['path']
    if 'IconsCanvas/' in best and 'ScaryText' not in best:return '桌面图标'
    if 'Recyclebinparent/' in best:return '回收站'
    if 'SettingsParent/' in best or 'ChangeLanguageButtons/' in best:return '设置'
    if 'Websitecontainer/' in best:return '网页 / '+best.split('Websitecontainer/')[-1].split('/')[0]
    if best.startswith('Canvases/'):return best.split('/')[1]
    if best.startswith('Canvas/BG/'):return '片尾'
    return ' / '.join(best.split('/')[-3:-1])[:65]
pairs=[]
names={'i2':'界面词条','tmp':'场景与网页','extra':'补充界面','yarn':'剧情对话','video':'视频字幕','phone':'语音信箱','code':'录音字幕','ui':'动态界面','hints':'谜题提示','dynamic':'动态片段','display':'显示规则与内置文本'}
projects={'SeclinkChat':'SecLink','SteamChatProject':'Steam 聊天','PhoneChatProgram':'手机聊天','AlexSeclink':'SecLink / Alex'}
names['context']='分场景用语'
context_rows=rows('data/context.csv')
assert len(context_rows)==len(cat['contexts'])
for file in ['tmp_0','tmp_450','tmp_820','extra','i2','ui','dynamic','hints','yarn','video','phone','code','display','context']:
    name='tmp' if file.startswith('tmp_') else file
    for r in rows('data/'+file+'.csv'):
        if name=='i2' and r['term_type']!='0':continue
        k=key(name,r)
        e=r.get('en') or r.get('term') or r.get('text')
        z=r['zh'];location='';notes=[];refs=[];mode='译文'
        if name=='i2':
            refs=terms[r['term']]
            location=place(refs) if refs else '语言表'
            assert z==bilingual(cat['i2'][r['term']])
            if not r['en']:
                mode='英文栏为空'
                notes.append('原版英文栏为空，左列列出词条键。实际显示可能使用场景原文。')
        elif name in ('tmp','extra'):
            refs=[x for x in paths[e] if x['decision']!='context']
            if not refs and paths[e]:
                refs=paths[e];notes.append('实际显示由“分场景用语”中的同名条目决定。')
            assert refs,(k,e[:44])
            location=place(refs)
            if r['kind']=='i2':
                idx=r['exact_i2_idx'];z=i2[int(idx)]['zh']
                notes.append('沿用 i2:'+idx+' 的译文。')
            if r['kind']=='dynamic':
                mode='动态占位';notes.append('运行时赋值，右列仅展示原始占位。')
            if r['kind'] in ('keep','dynamic'):z=e
            if z!=e:assert bilingual(cat['texts'][sha(e)]['zh'])==z,(k,z[:24])
        elif name=='context':
            location=r['scope']
            if k in ('context:restart_title','context:restart_button'):
                notes.append('电脑设置仍用“重启”，与测验结局的“重新开始”分开处理。')
            refs=[x for x in source if x['path'].endswith(r['suffix'])]
            if r['ref']:
                z=i2[int(r['ref'].split(':')[1])]['zh']
                notes.append('与 '+r['ref']+' 共用同一条译文。')
            assert any(x['suffix']==r['suffix'] and x['en']==e and x.get('assist',x['zh'])==z for x in cat['contexts']),k
            if not refs:notes.append('运行时写入的标题，控件初始为空。')
        elif name=='yarn':
            location=projects[r['project']]
            assert bilingual(cat['yarn'][r['project']][r['line_id']])==z
        elif name in ('code','phone','video'):
            if name=='code':obj=r['class'];n=int(r['idx'])
            else:obj='/'.join((name,r['scene'],r['object_path_id']));n=int(r['index'])
            v=next(x for x in cat['subs'][obj] if x['id']==n)
            assert v['source']==sha(e) and bilingual(v['zh'])==z
            location=(obj if name=='code' else '场景 '+r['scene'][-1]+' / '+r['object_path_id'])+f"  {v['start']:g}–{v['end']:g} 秒"
            if name=='code' and n==132:notes.append('原版时间顺序异常，后条从 68.4 秒开始。沿用原始时间。')
        elif name=='display':
            location=r['scope'];notes.append(r['note'])
            mode='内置译文' if location.startswith('Console') else '显示规则'
        else:
            location=r['scope']
            assert dict(cat['ui'][r['id']],zh=bilingual(cat['ui'][r['id']]['zh']))==dict(en=e,zh=z,scope=location)
        if not e or not z:raise ValueError(k)
        if e==z and mode=='译文':mode='保留原文'
        if k=='tmp:378':notes.append('原版 $10 与 $50 套餐均写作 Plus。此处用于 $10 档（升级版），$50 档由 context:callnow_pro 单独译为“专业版”。')
        if k=='tmp:82':notes.append('原版为故意重复的视觉效果。')
        change=edits.get(k,{})
        revision=revisions.get(k,{})
        if revision:notes.append(revision['note']+'。')
        elif k in added_notes:notes.append(added_notes[k])
        elif k in revisions031:notes.append('0.3.1 修订，'+revisions031[k]['note']+'。')
        elif k in revisions022:notes.append('0.2.2 修订，'+revisions022[k]['note']+'。')
        elif k in revisions021:notes.append('0.2.1 校对修订，'+revisions021[k]['note']+'。')
        elif k in previous_revisions:notes.append('内测版 1.2.1 调整，'+previous_revisions[k]['note']+'。')
        elif change:notes.append('0.2.0 排版调整，'+change['note']+'。')
        if name!='display':
            checked=protected_source(k,e)
            assert expected_tokens(checked,change.get('remove',[]))==TOKEN.findall(z),k
            assert all(z.count(a)==z.count(b) for a,b in ['“”','《》','（）','「」','【】']),k
            for pattern in (r'</?[A-Za-z][^<>\r\n]*>|<#[a-fA-F0-9]+>',r'[A-Za-z0-9_.+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}',r'\\n|\\t|\\r|%[ds]|\{[^{}\r\n]*\}|\[[^\[\]\n]*\]'):
                assert re.findall(pattern,checked)==re.findall(pattern,z),(k,pattern)
        assert not re.search(r'[\x00-\x08\x0b\x0c\x0e-\x1f\uFFFD]',z),k
        # Everything above checked the workbook text. From here on show the default text.
        assist=z
        pairs_here=clue_rows.get(k) or (clue_rows.get('i2:'+r['exact_i2_idx']) if r.get('kind')=='i2' else None) or []
        for a,b,n in pairs_here:
            assert z.count(a)==1,(k,a)
            z=z.replace(a,b)
        if pairs_here:notes.append('解谜线索（'+pairs_here[0][2]+'）。默认只显示中文，按 F6 开启辅助模式后显示英文原词。')
        where=[x['key']+' '+x['path'] for x in refs]
        entry=dict(id=k,group='桌面图标' if location=='桌面图标' else names[name],location=location,mode=mode,
            en=e,zh=z,file=file+'.csv',note=' '.join(notes),refs=where,old=revision.get('previous',''),
            added=k in added_rows,assist=assist if pairs_here else '',
            clues=[dict(assist=a,plain=b,note=n) for a,b,n in clue_rows.get(k,())],
            removed=len(change.get('remove',[])),term=r.get('term',''))
        pairs.append(entry)
assert len(pairs)==len({v['id'] for v in pairs})==3031+len(context_rows)
assert all(k in {v['id'] for v in pairs} for k in added_rows)
assert set(revisions)=={v['id'] for v in pairs if v['old'] and v['old']!=v['zh']}
assert sum(v['removed'] for v in pairs)==load('out/coverage.json')['checks']['reviewed_breaks_removed']
first=['tmp:72','tmp:66','tmp:1018']
pairs.sort(key=lambda x:first.index(x['id']) if x['id'] in first else 3 if x['group']=='桌面图标' else 4)
print(len(pairs),Counter(v['group'] for v in pairs),Counter(v['mode'] for v in pairs))
print('edits',len(revisions),'breaks',sum(v['removed'] for v in pairs),'retained multiline',sum(bool(BREAK.search(v['zh'])) for v in pairs))
data=json.dumps(pairs,ensure_ascii=False,separators=(',',':'))
Path('out/review.json').write_text(data,encoding='utf-8')
export_markdown(pairs)
template=Path('tools/review.html')
if template.exists():
    target=Path(f'release/LilyCN-{version}-英中对照.html')
    target.parent.mkdir(exist_ok=True)
    html=template.read_text(encoding='utf-8')
    assert html.count('__LILY_ROWS__')==1
    pictures={}
    shots=Path(f'release/LilyCN-{version}-实机截图')
    if not (shots/'layoutpagesShip4-english.png').exists():shots=Path('evidence')
    for scene in ('2','4'):
        pictures[scene]=[base64.b64encode((shots/(p+scene+'-'+k+'.png')).read_bytes()).decode('ascii')
                         for p,k in [('layoutpagesShip','desktop'),('layoutBefore','desktop'),('layoutpagesShip','english')]]
    html=html.replace('__LILY_PICS__',json.dumps(pictures))
    target.write_text(html.replace('__LILY_ROWS__',data.replace('<',r'\u003c').replace('>',r'\u003e').replace('&',r'\u0026')),encoding='utf-8')
    print(target,target.stat().st_size)
