"""Deterministic, offline WPF installer. The only external build inputs are the
.NET SDK, .NET Framework reference assemblies and the checked loader archive."""
import hashlib,json,os,struct,shutil,subprocess,sys,zipfile
from pathlib import Path
root=Path(__file__).resolve().parents[1]
os.chdir(root)
src=Path('installer')
work=Path('out/setup')
work.mkdir(parents=True,exist_ok=True)
version='0.2.1'
name=f'LilyCN-{version}-Setup'
release=Path('release')
release.mkdir(exist_ok=True)
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def icon():
    # Pixel icon in the same palette as the installer's vector header.
    pixels=[
        '................',
        '..kkkkkkkkkkkk..',
        '.kwwwwwwwwwwwwk.',
        '.kwbbbbbbbbbbwk.',
        '.kwbbppbbppbbwk.',
        '.kwbpwppppppbwk.',
        '.kwbppppppppbwk.',
        '.kwbbppppppbbwk.',
        '.kwbbbppppbbbwk.',
        '.kwbbbbppbbbbwk.',
        '.kwwwwwwwwwccwk.',
        '.kllllllllllllk.',
        '..kkkkkkkkkkkk..',
        '.....kwwwwk.....',
        '...kkllllllkk...',
        '...kkkkkkkkkk...']
    palette={'.':'00000000','k':'4e396fff','p':'f15398ff','w':'fffbffff','l':'c3aff1ff','b':'b2deffff','c':'48bcb2ff'}
    def color(c):
        r,g,b,a=bytes.fromhex(palette[c]);return bytes((b,g,r,a))
    images=[];sizes=[16,32,48,64,128,256]
    header=struct.pack('<HHH',0,1,len(sizes))
    offset=6+len(sizes)*16
    for n in sizes:
        scale=n//16
        data=b''.join(b''.join(color(c)*scale for c in row)*scale for row in reversed(pixels))
        mask=b'\0'*(((n+31)//32)*4*n)
        image=struct.pack('<IiiHHIIiiII',40,n,n*2,1,32,0,len(data),0,0,0,0)+data+mask
        header+=struct.pack('<BBBBHHII',n%256,n%256,0,0,1,32,len(image),offset)
        offset+=len(image);images.append(image)
    (work/'pixel.ico').write_bytes(header+b''.join(images))
def add(z,p,n):
    item=zipfile.ZipInfo(n,(2026,12,17,0,0,0))
    item.compress_type=zipfile.ZIP_DEFLATED
    z.writestr(item,p.read_bytes(),compresslevel=9)
def prepare():
    loader=Path('.private/deps/BepInEx_win_x64_5.4.23.6.zip')
    if not loader.exists():loader=release/('LilyCN-'+version)/'payload'/loader.name
    assert sha(loader)=='6c57a714a892efb4e9e1fef63d608a3391f30ec984031c465404e4ee381a0755'
    report=json.loads((Path('evidence')/version/'results.json').read_text(encoding='utf8'))
    assert report['version']==version and report['total_assertions']>=300
    assert len(report['runs'])>=20 and all(report['runs'][mode]['assertions']>=45 for mode in ('proofShip2','proofplain2'))
    tested=report['sha256'];assert len(tested)==6
    with zipfile.ZipFile(work/'bundle.zip','w') as z:
        for n,digest in sorted(tested.items()):
            p=Path('out' if n.endswith(('.dll','.json')) else 'faces')/n
            assert sha(p)==digest,n
            add(z,p,n)
        add(z,loader,'BepInEx.zip')
        for p in [Path('docs/BepInEx-LICENSE.txt'),Path('docs/NotoSansSC-OFL.txt'),src/'使用说明.txt']:
            add(z,p,'docs/'+p.name)
    (work/'Assets.cs').write_text('namespace LilySetup {internal static class Assets { public const string Version="'+version+
        '",PluginHash="'+tested['LilyCN.dll']+'",ArchiveHash="'+sha(work/'bundle.zip')+'"; }}',encoding='ascii')
    icon()
def compiler():
    dotnet=Path(shutil.which('dotnet'))
    sdk=subprocess.check_output([str(dotnet),'--version'],text=True).strip()
    csc=dotnet.parent/'sdk'/sdk/'Roslyn/bincore/csc.dll'
    refs=Path(os.environ['ProgramFiles(x86)'])/'Reference Assemblies/Microsoft/Framework/.NETFramework/v4.7.2'
    libraries=['mscorlib','System','System.Core','System.Xml','System.Runtime.Serialization','System.IO.Compression',
               'WindowsBase','PresentationFramework','PresentationCore','System.Xaml','System.Drawing','System.Windows.Forms']
    assert csc.exists() and all((refs/(n+'.dll')).exists() for n in libraries)
    return [str(dotnet),str(csc),'/nostdlib+','/noconfig','/langversion:latest','/platform:x64',
            '/nologo','/deterministic+','/optimize+','/utf8output','/codepage:65001','/warn:4',
            '/win32manifest:installer/app.manifest']+['/reference:'+str(refs/(n+'.dll')) for n in libraries]
def build():
    prepare()
    exe=work/(name+'.exe')
    sources=sorted(str(p) for p in src.glob('*.cs'))+[str(work/'Assets.cs')]
    args=compiler()+['/target:winexe','/win32icon:out/setup/pixel.ico','/resource:out/setup/bundle.zip,Payload',
            '/resource:installer/Window.xaml,Window.xaml','/out:'+str(exe)]
    subprocess.run(args+sources,check=True)
    print(exe,exe.stat().st_size,sha(exe))
    if '--qa' in sys.argv:
        subprocess.run(compiler()+['/target:exe','/out:out/setup/SetupChecks.exe','qa/installer/SetupChecks.cs'],check=True)
        refs=Path(os.environ['ProgramFiles(x86)'])/'Reference Assemblies/Microsoft/Framework/.NETFramework/v4.7.2'
        subprocess.run(compiler()+['/reference:'+str(refs/(n+'.dll')) for n in ('UIAutomationClient','UIAutomationTypes')]+
                       ['/target:exe','/out:out/setup/LaunchChecks.exe','qa/installer/LaunchChecks.cs'],check=True)
    return exe
if __name__=='__main__':build()
