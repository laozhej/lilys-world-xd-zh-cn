"""Select non-sensitive evidence only. Never package player logs or the game installation."""
from pathlib import Path
from collections import Counter
from datetime import datetime,timezone
import hashlib,os,shutil,json,csv,re
base=Path(__file__).resolve().parents[1]
os.chdir(base)
ck=base/'.private/test/game/checks'
out=base/'evidence'
out.mkdir(exist_ok=True)
modes=['qaShip3','focusShip2','qaShip2','qaShip4','qaShip5','qaShip-en2','qaShip-en4','pocShipRestart','pocShip','facesY2K','facesenglish','facesplain']
modes+=['layoutShipplain2','layoutShipplain4','layoutpagesShip2','layoutpagesShip4','storeEnglish','layoutMore2']
def lines(p):return p.read_text(encoding='utf-8-sig',errors='replace').splitlines()
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
checks=[]
results={}
for mode in modes:
    bep=lines(ck/(mode+'-bep.log'))
    plain=lines(ck/(mode+'-player.log'))
    assertions=lines(ck/(mode+'-assert.log'))
    assert any('Loading [Lily CN 1.2.0]' in line for line in bep),mode
    assert assertions and all(a.strip().startswith("PASS ") for a in assertions),mode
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
for p in ['installer-report.log','baseline-check.json']:
    shutil.copyfile('out/'+p,out/p)
release=lines(Path('.private/installQA/release-test.log'))
assert any('1 plugin to load' in s for s in release)
assert any('Lily CN 1.2.0' in s for s in release)
assert sum('Typography ' in s and 'family=' in s for s in release)==3
assert any('scene=1 language=' in s for s in release)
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
            assert all(len(r['lines'])==1 and abs(r['dx'])<2 and r['align']=='Center' for r in icons)
        info[mode]=dict(samples=len(rows),truncated=sum(r['trunc'] for r in rows),
            active_icons=sum(r['active'] for r in icons),
            icons={r['path']:dict(label=r['raw'],active=r['active'],lines=len(r['lines']),offset=round(r['dx'],3),size=r['sz']) for r in icons})
    layout[scene]=info
for page in ['call','iris','irisw','alex','medabout','license','therapy','vent','patient']:
    snapshots.append('layoutpagesShip2-'+page)
for page in ['missing','help','simon','record']:snapshots.append('layoutpagesShip4-'+page)
for page in ['bin','archive','result','music','career']:snapshots.append('layoutMore2-'+page)
(out/'layout-audit.json').write_text(json.dumps(layout,ensure_ascii=False,indent=1),encoding='utf-8')
shutil.copyfile('tools/preview.html',out/'preview.html')
for s in snapshots:
    p=ck/(s+'.png')
    assert p.stat().st_size>100000
    shutil.copyfile(p,out/p.name)
meta=dict(tested=datetime.now(timezone.utc).isoformat(),runs=results,total_assertions=sum(m['assertions'] for m in results.values()),tmp=counts,sha256={n:digest(Path('out')/n) for n in ('LilyCN.dll','zh-CN.json')})
for p in Path('faces').iterdir():
    if p.suffix in ('.ttf','.txt'):meta['sha256'][p.name]=digest(p)
(out/'results.json').write_text(json.dumps(meta,indent=2),encoding='utf-8')
print(meta['total_assertions'],meta['tmp'],meta['sha256'])

