"""Ship the offline Windows executable and a separate maintenance bundle."""
from pathlib import Path
import sys, hashlib, zipfile, json, shutil, os
from setup import build as build_setup,version
base=Path(__file__).resolve().parents[1]
os.chdir(base)
dest=base/'release'
dest.mkdir(exist_ok=True)
run=dest/('LilyCN-'+version)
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
for file in ['docs/BepInEx-LICENSE.txt','docs/NotoSansSC-OFL.txt']:copy(file,run/'licenses')
if '--stage' in sys.argv:sys.exit(0)
for file in ['README.md','docs/TESTS.md','docs/DEPENDENCIES.md']:copy(file,run)
copy('out/coverage.json',run)
tested=json.loads((Path('evidence')/version/'results.json').read_text(encoding='utf-8'))
if hashes!=tested['sha256']:raise RuntimeError('Tested files do not match the payload')
exe=build_setup()
verified=json.loads((Path('evidence')/version/'setup-tests.json').read_text(encoding='utf-8-sig'))
if digest(exe)!=verified['sha256'] or set(verified['checks'])!={'ui','find','ops','launch','full','upgrade','upgrade120','upgrade121','upgrade122','upgrade021','upgrade022','upgrade030','upgrade031','chain','failure'}:
    raise RuntimeError('Build failed to match the tested GUI. Run qa/installer/test.ps1 before packaging.')
copy(exe,run)
copy(exe,dest)
(dest/(exe.name+'.sha256')).write_text(digest(exe)+'  '+exe.name+'\n',encoding='ascii')
bom('installer/使用说明.txt',run/'使用说明.txt')
rel=[run/exe.name,run/'使用说明.txt']
for action in ['Install','Update','UndoUpdate','Verify','Uninstall']:
    # Legacy shortcuts are optional. A path dropped on a .cmd is passed on to
    # the native UI; no file operation executes without the user's button click.
    for where,up in [(run,''),(run/'其他入口','..\\')]:
        where.mkdir(exist_ok=True)
        cmd='@echo off\nsetlocal DisableDelayedExpansion\nstart "" "%~dp0'+up+exe.name+'" --action '+action+' %*\n'
        launcher=where/(action+'.cmd')
        launcher.write_text(cmd,encoding='ascii',newline='\r\n')
        if up:rel.append(launcher)
assert len(rel)==7
one=pack(run,rel)
# Keep the public download checksums separate from the local maintenance archives.
public=[dest/exe.name,one]
mac=dest/'macos'/f'LilyCN-{version}-macOS.zip'
if mac.exists():
    manifest=mac.with_suffix('.sha256').read_text(encoding='ascii').strip()
    if manifest!=digest(mac)+'  '+mac.name:raise RuntimeError('Mac checksum mismatch')
    public.append(mac)
(run/'SHA256SUMS.txt').write_text(''.join(digest(p)+'  '+p.name+'\n' for p in public),encoding='ascii',newline='\n')
sources=dest/('LilyCN-'+version+'-source')
inputs=['README.md','out/coverage.json','out/coverage.csv','data/revisions.json','data/revisions-0.2.1.json','data/revisions-0.2.2.json','data/revisions-0.3.1.json',f'data/revisions-{version}.json']
for report_version in ('1.2.1','1.2.2','0.2.1','0.2.2','0.3.0','0.3.1',version):
    for pattern in ('*.json','*.log'):
        inputs.extend(str(p) for p in (Path('evidence')/report_version).glob(pattern))
for pattern in ['installer/*.cs','installer/*.xaml','installer/*.manifest','installer/*.txt','qa/installer/*.cs','qa/installer/*.ps1']:
    inputs.extend(str(p) for p in Path('.').glob(pattern))
for pattern in ['src/*.cs','qa/*.cs','qa/*.py','qa/*.ps1','qa/pages*.txt','qa/feedback*.txt','qa/clues*.txt','tools/*.mjs','data/layout.json','tools/*.ps1','tools/*.py','tools/*.html','data/*.csv','docs/*.md','docs/*.txt','faces/*.ttf','faces/*.txt','faces/*.json','evidence/*.log','evidence/*.json','evidence/*.png','evidence/*.html']:
    inputs.extend(str(p) for p in Path('.').glob(pattern))
for pattern in ['*.py','*.sh','*.ps1','*.txt','*.md','launcher/*.swift','launcher/Info.plist',
                'artwork/*.swift','src/*.cs','licenses/*.txt','data/*.csv','data/*.json',
                'tests/*.py','tests/*.sh','tests/*.cs','evidence/*.json','evidence/*.jpg']:
    inputs.extend(str(p) for p in Path('macos').glob(pattern))
included=[]
for f in inputs:
    p=sources/f
    p.parent.mkdir(exist_ok=True,parents=True)
    if p.suffix=='.ps1':bom(f,p)
    else:shutil.copyfile(f,p)
    included.append(p)
copy(archive,sources/'deps')
included.append(sources/'deps'/archive.name)
two=pack(sources,included)
(dest/'SHA256SUMS.txt').write_text(''.join(digest(p)+'  '+p.name+'\n' for p in sorted([*dest.glob('LilyCN-*.zip'),*dest.glob('LilyCN-*-Setup.exe')])),encoding='ascii')

