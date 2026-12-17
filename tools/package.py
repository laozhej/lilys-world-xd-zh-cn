"""Build the two offline, private-use delivery bundles from named inputs only."""
from pathlib import Path
import sys, hashlib, zipfile, json, shutil, os
base=Path(__file__).resolve().parents[1]
os.chdir(base)
dest=base/'release'
dest.mkdir(exist_ok=True)
run=dest/'LilyCN-1.1.0'
payload=run/'payload'
payload.mkdir(parents=True,exist_ok=True)
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def copy(f,root):
    root.mkdir(exist_ok=True,parents=True)
    shutil.copyfile(f,root/Path(f).name)
def bom(src,dst):
    Path(dst).write_text(Path(src).read_text(encoding='utf-8-sig'),encoding='utf-8-sig',newline='\r\n')
def pack(folder,files):
    z=dest/(folder.name+'.zip')
    with zipfile.ZipFile(z,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=9) as archive:
        for p in sorted(files):
            assert p.is_file()
            archive.write(p,p.relative_to(folder.parent).as_posix())
    with zipfile.ZipFile(z) as archive:
        assert not archive.testzip()
        print(z.name,z.stat().st_size,len(archive.namelist()),digest(z))
    return z
archive=Path('.private/deps/BepInEx_win_x64_5.4.23.6.zip')
assert digest(archive)=='6c57a714a892efb4e9e1fef63d608a3391f30ec984031c465404e4ee381a0755'
copy(archive,payload)
hashes={}
for name in ['LilyCN.dll','zh-CN.json','LilyCN-Pixel.ttf','LilyCN-Ink.ttf','LilyCN-Pop.ttf','Font-Licenses.txt']:
    p=Path('faces' if name.endswith(('.ttf','.txt')) else 'out')/name
    hashes[name]=digest(p);copy(p,payload)
(payload/'hashes.json').write_text(json.dumps(hashes,indent=2),encoding='ascii')
bom('tools/LilyCN.ps1',run/'LilyCN.ps1')
for action in ['Install','Verify','Uninstall']:
    cmd='@echo off\nsetlocal\n"%SystemRoot%\\System32\\WindowsPowerShell\\v1.0\\powershell.exe" -NoLogo -NoProfile -File "%~dp0LilyCN.ps1" '+action+' %*\nset "status=%ERRORLEVEL%"\npause\nexit /b %status%\n'
    (run/(action+'.cmd')).write_text(cmd,encoding='ascii',newline='\r\n')
for file in ['docs/BepInEx-LICENSE.txt','docs/NotoSansSC-OFL.txt']:copy(file,run/'licenses')
if '--stage' in sys.argv:sys.exit(0)
for file in ['README.md','docs/TESTS.md','docs/DEPENDENCIES.md']:copy(file,run)
copy('out/coverage.json',run)
tested=json.loads(Path('evidence/results.json').read_text(encoding='utf-8'))
if hashes!=tested['sha256']:raise RuntimeError('Tested files do not match the payload')
rel=[p for p in run.rglob('*') if p.is_file()]
assert len(rel)==18 and not any('Probe' in p.name for p in rel)
one=pack(run,rel)
sources=dest/'LilyCN-1.1.0-source'
inputs=['README.md','out/coverage.json','out/coverage.csv']
for pattern in ['src/*.cs','qa/*.cs','qa/*.py','qa/*.ps1','tools/*.ps1','tools/*.py','tools/*.html','data/*.csv','docs/*.md','docs/*.txt','faces/*.ttf','faces/*.txt','faces/*.json','evidence/*.log','evidence/*.json','evidence/*.png','evidence/*.html']:
    inputs.extend(str(p) for p in Path('.').glob(pattern))
included=[]
for f in inputs:
    p=sources/f
    p.parent.mkdir(exist_ok=True,parents=True)
    if p.suffix=='.ps1':bom(f,p)
    else:shutil.copyfile(f,p)
    included.append(p)
two=pack(sources,included)
(dest/'SHA256SUMS.txt').write_text(''.join(digest(p)+'  '+p.name+'\n' for p in sorted(dest.glob('LilyCN-*.zip'))),encoding='ascii')

