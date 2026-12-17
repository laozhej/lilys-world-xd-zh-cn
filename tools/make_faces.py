"""Create OFL display subsets. Originals are acquired separately; no proprietary assets used."""
import hashlib,json,zipfile,shutil,os
from pathlib import Path
from fontTools.ttLib import TTFont
from fontTools import subset
os.chdir(Path(__file__).resolve().parents[1])
src=Path('.private/type')
dest=Path('faces')
dest.mkdir(exist_ok=True)
upstreams=[
    ('Pixel','fusion-pixel-12px-proportional-zh_hans.ttf','7e93fedda2c55bb37badb2262aaf43b08e3cb5976a0e3de2d90986ce59fe902e','Fusion Pixel Font 12px Proportional zh_hans 2026.11.10'),
    ('Ink','LXGWWenKai-Medium.ttf','f4b8a34d1f838fe411540cb7c97b1c384ac9738a876c4104500bc42508b2312a','LXGW WenKai Medium 1.530'),
    ('Pop','ZCOOLKuaiLe-Regular.ttf','812a6fc1fe54b6d73a419245c32dfeba8aa33104d5be90d1cf6af082007cb71d','ZCOOL KuaiLe Regular')
]
def sha(file):return hashlib.sha256(file.read_bytes()).hexdigest()
assert sha(src/'pixel.zip')=='aa6b4da3f80d95af45f41d74b37db0fa3a832d7f428adeb7234b4758d50bbae9'
notices=['LilyCN 1.1.0 — font notices / 字体说明\n\nThe three renamed typeface subsets are modified versions for this patch. The text below retains each upstream license and copyright notice. Subsets are distributed under the SIL Open Font License, Version 1.1. No game font is included.\n']
with zipfile.ZipFile(src/'pixel.zip') as z:
    (src/upstreams[0][1]).write_bytes(z.read(upstreams[0][1]))
    for name in ['OFL.txt','LICENSES/ark-pixel/OFL.txt','LICENSES/cubic-11/OFL.txt','LICENSES/galmuri/LICENSE.txt']:
        notices.append('LilyCN Pixel / '+name+'\n\n'+z.read(name).decode('utf-8-sig'))
for k,name in [('Ink','LXGWWenKai-OFL.txt'),('Pop','ZCOOLKuaiLe-OFL.txt')]:
    notices.append('LilyCN '+k+' / '+name+'\n\n'+(src/name).read_text(encoding='utf-8-sig'))
(dest/'Font-Licenses.txt').write_text('\n\n'.join(notices).replace('\r\n','\n'),encoding='utf-8-sig',newline='\n')
data=json.loads(Path('out/zh-CN.json').read_text(encoding='utf-8'))
glyphs=set(data['glyphs'])
extras='操作系统本次时长本地时间状态在线有人监视你用户传输命令错误浏览图像聊天记录正在复制连接文件已丢失中止服务器验证加密密钥设备准备读取文档照片连接成功获得访问权限邮件传输数据握手下载于写道年月日得分，。？！：；、—…《》【】（）·～'
desired=set(ord(x) for x in ''.join(glyphs)+extras)|set(range(32,127))
report={}
for kind,name,checksum,credit in upstreams:
    assert sha(src/name)==checksum,name
    tt=TTFont(src/name,recalcTimestamp=False)
    opts=subset.Options()
    opts.name_IDs=['*']
    opts.name_languages=['*']
    opts.layout_features=[]
    opts.hinting=False
    opts.notdef_outline=True
    opts.recalc_timestamp=False
    subsetter=subset.Subsetter(options=opts)
    subsetter.populate(unicodes=desired)
    subsetter.subset(tt)
    family='LilyCN '+kind
    # Replace family/style/unique/PS records, including localized family aliases.
    replacements={1:family,2:'Regular',3:family+' 1.100',4:family+' Regular',5:'Version 1.100',6:'LilyCN'+kind+'-Regular',16:family,17:'Regular'}
    names=tt['name']
    names.names=[x for x in names.names if x.nameID not in replacements and x.nameID not in [7,10,18,20,21,22,25]]
    replacements[10]='Modified subset for LilyCN, based on '+credit+'. Original design by upstream contributors.'
    for i,val in replacements.items():names.setName(val,i,3,1,0x409)
    out=dest/f'LilyCN-{kind}.ttf'
    tt.save(out)
    new=TTFont(out)
    assert new['name'].getDebugName(1)==family
    missing=''.join(sorted(c for c in glyphs if ord(c) not in new.getBestCmap()))
    report[kind]=dict(credit=credit,upstream_sha256=checksum,subset_sha256=sha(out),characters=len(new.getBestCmap()),fallback=missing)
    print(kind, len(new.getBestCmap()),out.stat().st_size,missing)
(dest/'subsets.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')

