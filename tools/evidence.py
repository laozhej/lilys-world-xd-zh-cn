"""Select non-sensitive evidence only. Never package player logs or the game installation."""
from pathlib import Path
from collections import Counter
from datetime import datetime,timezone
import hashlib,os,shutil,json,csv,re
base=Path(__file__).resolve().parents[1]
os.chdir(base)
ck=base/'.private/test/game/checks'
version='0.4.0'
out=base/'evidence'/version
shots=base/'release'/f'LilyCN-{version}-实机截图'
out.mkdir(exist_ok=True,parents=True)
shots.mkdir(exist_ok=True,parents=True)
modes=['qaShip3','focusShip2','qaShip2','qaShip4','qaShip5','qaShip-en2','qaShip-en4','pocShipRestart','pocShip','facesY2K','facesenglish','facesplain']
modes+=['layoutShipplain2','layoutShipplain4','layoutpagesShip2','layoutpagesShip4','storeEnglish','layoutMore2']
modes+=['proofShip2','proofplain2','feedback2','feedback4','feedbackplain2','feedbackplain4']
# 0.3.0 in-game language keys: simulated key steps in two scenes, then real key messages.
modes+=['keys2','keys4','keysreal2']
# 0.4.0 Chinese-only clues, assist mode and typed Chinese answers; ime2 types with a real input method.
modes+=['assist2','assist4','assistpagesA2','assistpagesB2','assistpagesA4','assistlogin2','assistlogin4','ime2']
def lines(p):return p.read_text(encoding='utf-8-sig',errors='replace').splitlines()
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
tested={n:digest(Path('out')/n) for n in ('LilyCN.dll','zh-CN.json')}
for n in ('LilyCN-Pixel.ttf','LilyCN-Ink.ttf','LilyCN-Pop.ttf','Font-Licenses.txt'):
    tested[n]=digest(Path('faces')/n)
checks=[]
results={}
for mode in modes:
    bep=lines(ck/(mode+'-bep.log'))
    plain=lines(ck/(mode+'-player.log'))
    assertions=lines(ck/(mode+'-assert.log'))
    assert json.loads((ck/(mode+'-payload.json')).read_text(encoding='utf-8-sig'))==tested,mode
    assert any(f'Loading [Lily CN {version}]' in line for line in bep),mode
    assert assertions and all(a.strip().startswith("PASS ") for a in assertions),mode
    if mode=='qaShip2':
        required={'console-hack','console-interrupted','invitation-private','invitation-name',
                  'restart-FakeSettingsParent','restart-Quiz'}
        assert required.issubset({x.split()[1] for x in assertions}),mode
    if mode.startswith('proof'):
        required={'settings-inside','settings-readable','warning-paragraphs','title-StudyGuideButton',
                  'title-NotesButton','task-NotesButton','task-other-documents','task-notes-again',
                  'task-notes-switch','handles-aligned','inbox-date-column','voice-title-0','voice-title-1',
                  'voice-switch-0','voice-switch-1','music-original','diary-title','date-zh-CN',
                  'date-en-US','date-fr-FR','date-now','date-en','faq-gap','member-email-again'}
        assert required.issubset({x.split()[1] for x in assertions}), mode
    if mode in ('keys2','keys4'):
        required={'keys-listener','keys-boot-peek','keys-button-during-peek','keys-button-kept','keys-survives-load',
                  'keys-peek','keys-peek-display','keys-switch-ignored-while-peeking','keys-release','keys-timing',
                  'keys-switch-english','keys-switch-chinese','keys-focus-loss','keys-rapid','keys-rapid-switch',
                  'page-peek','page-release'}
        if mode=='keys2':required|={'chat-history-bubble','chat-peek','chat-release','chat-history-round-trip',
                                    'chat-arrived-during-peek','seclink-peek','seclink-release'}
        assert required.issubset({x.split()[1] for x in assertions}), mode
    if mode=='keysreal2':
        required={'real-listener','real-peek-down','real-peek-up','real-switch-en','real-switch-cn','real-assist-on','real-assist-off'}
        assert required.issubset({x.split()[1] for x in assertions}), mode
    needed={'assist2':{'assist-labels','assist-round-trip','assist-press','assist-notice','assist-notice-gone','assist-during-peek','assist-in-english','assist-saved','assist-restore',
                       'clue-calculator','clue-playlist','playlist-one-line','clue-maze','clue-chat','clue-chat-back','answers-shown'},
            'assist4':{'assist-labels','screenshot0-plain','screenshot0-assist','screenshot0-english','screenshot1-plain','screenshot1-other-picture'},
            'assistlogin2':{'login-studyguide','login-secretfolder','recovery-opened','clue-recovery','login-whitmore'},
            'assistlogin4':{'login-bfftest','clue-bfftest-password','login-lily'},
            'ime2':{'ime-password','ime-password-enter','ime-chat','ime-chat-enter','ime-laptop','ime-laptop-enter'}}
    assert needed.get(mode,set()).issubset({x.split()[1] for x in assertions}),mode
    if mode.startswith('assistpages'):assert 'pages-clues' in {x.split()[1] for x in assertions},mode
    assert any('PROBE END' in line for line in bep)
    fail=[x for x in bep+plain if re.search(r'^\[Error\s+:|^\[Fatal\s+:|^\w+Exception:|Failed to register command|was not found in the .*font asset|unable to add the character|Can not play a disabled audio|unhandled exception',x,re.I)]
    assert not fail,(mode,fail[:3])
    assert not any(x.startswith('[Info   :Private QA] Truncated ') for x in bep)
    findings=[line for line in bep if line.startswith('[Info   :   Lily CN]') or re.match(r'^\[Info   :Private QA\] (mode=|Audit |boot lang=|Phone actual |PROBE END|TypeAudit |Visible Palster page:|PASS )',line)]
    assert not any(re.search(r'\\AppData\\|[CDEF]:\\Users\\|\\Steam\\|SteamID',x,re.I) for x in findings)
    name=os.environ.get('USERNAME','')
    assert not name or not any(name.casefold() in x.casefold() for x in findings)
    # Keep a newline after each run to simplify review of mixed Chinese/English logs.
    checks.extend(findings+[''])
    results[mode]=dict(assertions=len(assertions),unexpected=len(fail),completed=True,original_bepinex_sha256=digest(ck/(mode+'-bep.log')),original_player_sha256=digest(ck/(mode+'-player.log')))
(out/'game-tests.log').write_text('\n'.join(checks),encoding='utf-8-sig')
bindings={}
counts={}
for path in ['qaShip2-1','qaShip2-2','qaShip4-4','qaShip5-5','qaShip2-prefab']:
    v=Counter()
    for line in lines(ck/(path+'-audit.tsv')):
        k,result,visible=line.split('\t')
        assert k not in bindings and result in ('direct','unchanged','prefab')
        bindings[k]=[result,visible]
        v[result]+=1
    counts[path]=dict(v)
with open('out/coverage.csv',encoding='utf-8-sig',newline='') as f:
    expected={r['key']:r for r in csv.DictReader(f) if r['source']=='handoff'}
assert expected.keys()==bindings.keys() and len(expected)==4652
for key,row in expected.items():
    assert (bindings[key][0]=='unchanged') == (not row['zh'] or row['zh']==row['en'])
(out/'tmp-audit.json').write_text(json.dumps(bindings,ensure_ascii=False,indent=1),encoding='utf-8')
report=lines(Path('out/installer-report.log'))
assert version in report[0] and all(s.startswith('PASS ') for s in report[1:])
assert any('Clean uninstall restored isolated baseline (246 file hashes)' in s for s in report)
shutil.copyfile('out/installer-report.log',out/'installer-report.log')
control=Path('out/qa040/baseline-check.json')
saved=json.loads(control.read_text(encoding='utf-8-sig'))
assert saved['languageUnchanged'] and not saved['changedSaveFiles'] and not saved['changedFiles']
# When the game is not installed on the test machine there is no live patch to compare.
assert not saved['gameInstalled'] or saved['installedPatchUnchanged'] and saved['originalFiles']==246
shutil.copyfile(control,out/control.name)
release=lines(Path('.private/installQA/release-test.log'))
assert any('1 plugin to load' in s for s in release)
assert any(f'Loading [Lily CN {version}]' in s for s in release)
assert sum('Typography ' in s and 'family=' in s for s in release)==3
assert any('scene=1 language=' in s for s in release)
assert not any(re.search(r'^\[(?:Error|Fatal)\s+:|Exception:',x) for x in release)
release=[s for s in release if '[Info   :   Lily CN]' in s or 'plugin to load' in s or 'Loading [Lily CN' in s]
(out/'standalone.log').write_text('\n'.join(release)+'\n',encoding='utf-8')
stock=lines(ck/'stockEn-player.log')
compare=[x.strip() for x in stock if re.search(r'at (ButtonManager|VoicePlayIris|VolumeControl)\.|^Failed to register command wait|^IndexOutOfRangeException:|^NullReferenceException:',x)]
assert any('VoicePlayIris.Start' in x for x in compare)
compare+=['Stars control without LilyCN']+[x.strip() for x in lines(ck/'stockFaces-player.log') if 'at QuizManager.Awake' in x]
(out/'control.log').write_text('Control without LilyCN. Selected warnings and stack frames.\n'+'\n'.join(compare)+'\n',encoding='utf-8')
snapshots=['pocShip-boot','pocShip-disclaimer','qaShip2-scene2','qaShip2-dialogue','qaShip2-seclink','qaShip2-palster','qaShip2-calculator','qaShip2-video','qaShip4-video','qaShip2-AudioPlayer','qaShip2-VoicePlayIris','focusShip2-message','qaShip3-scene3','qaShip3-credits','qaShip-en2-dialogue','qaShip5-reset-cn','facesY2K-boot','facesY2K-desktop','facesY2K-blog','facesY2K-posts','facesY2K-maze','facesY2K-stars','facesenglish-posts','facesplain-maze','facesplain-posts','facesenglish-maze','facesplain-blog','facesenglish-blog']
for name in ['facesplain','facesY2K','facesenglish']:
    for sample in ['blog','posts','maze','desktop','stars']:
        if name+'-'+sample not in snapshots:snapshots.append(name+'-'+sample)
layout={}
profiles={}
for scene in (2,4):
    info={}
    for mode in ('layoutBefore','layoutpagesShip','layoutShipplain'):
        prefix=mode+str(scene)
        if mode=='layoutBefore':
            assert any('Loading [Lily CN 1.1.0]' in x for x in lines(ck/(prefix+'-bep.log')))
        snapshots.append(prefix+'-desktop')
        if mode=='layoutpagesShip':snapshots.append(prefix+'-english')
        rows=json.loads((ck/(prefix+'-all-layout.json')).read_text(encoding='utf-8-sig'))
        icons=[r for r in rows if r['icon']]
        assert len(icons)==(16 if scene==2 else 8)
        if mode!='layoutBefore':
            assert not any(r['trunc'] for r in rows)
            cards=[r for r in rows if '/FindRealPeople/' in r['path'] and r['path'].endswith('/Name/BasicInfo')]
            assert len(cards)==6 and all(len(r['lines'])==3 and r['ink']<=r['w']+1 for r in cards),prefix
            profiles[prefix]=dict(cards=len(cards),lines=3,max_height=round(max(r['ih'] for r in cards),2))
            for r in icons:
                assert len(r['lines'])==1 and abs(r['dx'])<2,r['path']
                if r['raw']=='Holes.png':
                    assert r['align']=='TopLeft' and r['wrap'] and r['font']=='SourceCodePro-Bold SDF'
                else:
                    assert r['align']=='Center' and not r['wrap'],r['path']
        info[mode]=dict(samples=len(rows),truncated=sum(r['trunc'] for r in rows),
            active_icons=sum(r['active'] for r in icons),
            icons={r['path']:dict(label=r['raw'],active=r['active'],lines=len(r['lines']),offset=round(r['dx'],3),size=r['sz']) for r in icons})
    layout[scene]=info
for page in ['call','iris','irisw','alex','medabout','license','therapy','vent','patient']:
    snapshots.append('layoutpagesShip2-'+page)
for page in ['missing','help','simon','record']:snapshots.append('layoutpagesShip4-'+page)
samples={
    'evelyn':['就读院校|俄亥俄州立大学','现居加利福尼亚州伍德兰希尔斯','任职单位|未知'],
    'eric':['就读院校|查普曼大学','任职单位|North Technologies'],
    'business':['搜索企业名称或档案编号'], 'lookup':['请输入执业编号'],
    'article':['Drill 学院学生 Simon Boyd 最后一次被人见到'],
    'shadow':['终极阴影练习'], 'therapyabout':['Hope Therapy Center 是最棒的'],
}
for page,phrases in samples.items():
    key='layoutpagesShip4-'+page
    file=ck/(key+'-layout.json')
    assert min(file.stat().st_mtime,(ck/(key+'.png')).stat().st_mtime)>=(ck/'layoutpagesShip4-payload.json').stat().st_mtime
    rows=json.loads(file.read_text(encoding='utf-8-sig'))
    for phrase in phrases:
        row=next(r for r in rows if phrase in r['raw'] and r['active'])
        assert not row['trunc'],(page,phrase)
        if '伍德兰希尔斯' in phrase:
            assert len(row['lines'])==3 and row['ih']<=row['h']+1,row
    snapshots.append(key)
(out/'revision-layout.json').write_text(json.dumps(dict(profiles=profiles,pages=samples),ensure_ascii=False,indent=2),encoding='utf-8')
for page in ['bin','archive','result','music','career']:snapshots.append('layoutMore2-'+page)
# 0.2.2 player report: the same pages and popups after the fix.
for shot in ['quizwarning','surgery','flavor-door','rage-5','past-2','past-4','visdev-0','learned-1','llfaq','business','job-0','paper-2']:
    snapshots.append('feedback2-'+shot)
snapshots.append('feedback4-seraphine')
for shot in ['cn','peek','switch-en','page-cn','page-peek','page-back','chat-cn','chat-peek','chat-back','seclink-cn','seclink-peek']:
    snapshots.append('keys2-'+shot)
for shot in ['page-cn','page-peek']:snapshots.append('keys4-'+shot)
snapshots.append('keysreal2-real-peek')
for shot in ['assist2-calculator','assist2-playlist-song','assist2-maze','assist2-chat','assist4-screenshot0','assistlogin2-recovery','assistpagesA2-bloghome','assistpagesA2-blogabout','assistpagesA2-blogposts@-0','assistpagesA2-bloghint','assistpagesB2-irisposts@-0','assistpagesB2-job@-0']:
    base_name,_,part=shot.partition('@')
    for wording in ('plain','assist'):snapshots.append(base_name+'-'+wording+part)
snapshots.append('keysreal2-real-assist-on')
(out/'layout-audit.json').write_text(json.dumps(layout,ensure_ascii=False,indent=1),encoding='utf-8')
preview=Path('tools/preview.html').read_text(encoding='utf-8').replace('1.2.0',version)
(shots/'preview.html').write_text(preview,encoding='utf-8')
for s in snapshots:
    p=ck/(s+'.png')
    assert p.stat().st_size>100000
    shutil.copyfile(p,shots/p.name)
from proof_gallery import build
build(ck,shots,out)
meta=dict(version=version,tested=datetime.now(timezone.utc).isoformat(),runs=results,total_assertions=sum(m['assertions'] for m in results.values()),tmp=counts,sha256=tested)
(out/'results.json').write_text(json.dumps(meta,indent=2),encoding='utf-8')
print(meta['total_assertions'],meta['tmp'],meta['sha256'])

