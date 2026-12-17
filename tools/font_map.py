"""Index original TMP face + I2 secondary by hierarchy for art direction, no asset writes."""
from pathlib import Path
import sys,os,csv,collections
import UnityPy
from UnityPy.helpers.TypeTreeGenerator import TypeTreeGenerator
rea=Path(os.environ.get("LILY_REA","D:/Documents/Some game REAs/lily-world-XD-rea"))
root=Path(os.environ.get("LILY_GAME","F:/Steam/steamapps/common/lily's world XD"))/"lily's world XD_Data"
sys.path.insert(0,str(rea/'scripts'))
from unity_tt import nodes_from_json,parse_object
g=TypeTreeGenerator('2022.3.62f2')
g.load_local_dll_folder(str(root/'Managed'))
node=nodes_from_json(g.get_nodes_as_json('Unity.TextMeshPro.dll','TMPro.TextMeshProUGUI'))
def records(path):
    with open(path,encoding='utf-8-sig',newline='') as f:return list(csv.DictReader(f))
scene_rows=collections.defaultdict(list)
for r in records('.private/scan.csv'):scene_rows[r['scene']].append(r)
lookup={}
all_rows=[]
for scene,instances in scene_rows.items():
    env=UnityPy.load(str(root/scene))
    for r in instances:
        v,pos=parse_object(env.file.objects[int(r['pid'])].get_raw_data(),node)
        f=v['m_fontAsset']
        db=scene if f['m_FileID']==0 else env.file.externals[f['m_FileID']-1].path
        n=f['m_PathID']
        if db not in lookup:lookup[db]=UnityPy.load(str(root/db)).file
        asset=lookup[db].objects[n].parse_monobehaviour_head().m_Name if n else ''
        all_rows.append([r['scene']+':'+r['pid'],r['path'],asset,r['secondary'],r['enabled'],round(v['m_fontSize'],2),v['m_fontStyle'],r['en']])
with open('.private/font-map.csv','w',encoding='utf-8-sig',newline='') as fp:
    w=csv.writer(fp);w.writerow(['key','path','font','secondary','enabled','size','style','en']);w.writerows(all_rows)
print(len(all_rows))
for name,n in collections.Counter((r[3] if r[3] and r[4]=='1' else r[2]) for r in all_rows).most_common():
    examples=[r for r in all_rows if (r[3] if r[3] and r[4]=='1' else r[2])==name and r[7].strip()]
    print(n,name,' / '.join(t[7][:25].replace('\n',' ') for t in examples[:3]))

