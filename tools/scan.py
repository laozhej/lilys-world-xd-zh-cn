"""Read Unity MonoBehaviours only via the handoff custom reader, never write assets."""
import csv,json,sys,os,re
from pathlib import Path
import UnityPy
from UnityPy.helpers.TypeTreeGenerator import TypeTreeGenerator
from collections import Counter,defaultdict
Path('.private').mkdir(exist_ok=True)
rea=Path(os.environ.get("LILY_REA","D:/Documents/Some game REAs/lily-world-XD-rea"))
root=Path(os.environ.get("LILY_GAME","F:/Steam/steamapps/common/lily's world XD"))/"lily's world XD_Data"
sys.path.insert(0,str(rea/"scripts"))
from unity_tt import nodes_from_json,parse_object
g=TypeTreeGenerator("2022.3.62f2")
g.load_local_dll_folder(str(root/"Managed"))
cache={}
def fields(v,at=""):
    if isinstance(v,list):
        for i,w in enumerate(v):yield from fields(w,at+"["+str(i)+"]")
    elif isinstance(v,dict):
        for k,w in v.items():
            if k.startswith("m_") or k in {"mTerm","mTermSecondary","mLocalizeTargetName","name"}:continue
            yield from fields(w,at+"."+k)
    elif isinstance(v,str) and len(v.strip())>1:yield at,v
types=Counter()
fail=Counter()
tmp,extra,sub=[],[],[]
for fn in ["level0","level1","level2","level3","level4","level5","sharedassets2.assets"]:
    env=UnityPy.load(str(root/fn))
    loc={};texts=[];names={};parents={};go_tr={}
    for o in env.objects:
        if o.type.name=="GameObject":
            raw=o.get_raw_data()
            # Unity 2022 GameObject, component references then layer and name
            off=8+int.from_bytes(raw[:4],'little')*12
            size=int.from_bytes(raw[off:off+4],'little')
            names[o.path_id]=raw[off+4:off+4+size].decode('utf-8','replace')
            continue
        if o.type.name in ('Transform','RectTransform'):
            raw=o.get_raw_data()
            go=int.from_bytes(raw[4:12],'little')
            off=52
            po=off+4+12*int.from_bytes(raw[off:off+4],'little')
            parents[o.path_id]=(go,int.from_bytes(raw[po+4:po+12],'little'))
            go_tr[go]=o.path_id
            continue
        if o.type.name!="MonoBehaviour": continue
        try:s=o.parse_monobehaviour_head().m_Script.deref_parse_as_object()
        except Exception:fail["head"]+=1;continue
        cn=s.m_ClassName
        if cn not in ("Localize","TextMeshProUGUI","TextMeshPro","TMP_InputField") and (s.m_AssemblyName!="Assembly-CSharp" or s.m_Namespace not in ("","Yarn.Unity.Example")):continue
        name=(s.m_Namespace+"." if s.m_Namespace else "")+cn
        types[name]+=1
        if name not in cache:
            try:cache[name]=nodes_from_json(g.get_nodes_as_json(s.m_AssemblyName,name))
            except Exception:cache[name]=None
        if cache[name] is None:fail[name]+=1;continue
        try:v,pos=parse_object(o.get_raw_data(),cache[name])
        except Exception:fail[name]+=1;continue
        go=v["m_GameObject"]["m_PathID"]
        if cn=="Localize":loc[go]=[o.path_id,v['mTerm'],v['mTermSecondary'],v['m_Enabled']]
        elif cn in ('TextMeshProUGUI','TextMeshPro'):texts.append((o.path_id,go,cn,v['m_text']))
        elif cn in ('VideoSubtitles','PhoneDialer'):
            sub.append((fn,o.path_id,go,cn))
        elif cn=="TMP_InputField":pass
        else:
            for field,t in fields(v):
                if not (re.search('[a-zA-Z]',t) and len(t)<6000):continue
                if re.fullmatch('[0-9a-fA-F]{20,}',t): continue
                extra.append((fn,o.path_id,cn,field,t))
    def hierarchy(go):
        out=[]
        for i in range(60):
            if not go:break
            out.append(names.get(go,"?"))
            p=parents.get(go_tr.get(go),(None,None))[1]
            go=parents.get(p,(0,))[0]
        return "/".join(reversed(out))
    for pid,go,cn,t in texts:
        tmp.append([fn,pid,go,cn,hierarchy(go),t,*loc.get(go,["","","",""])])
    print(fn,len(texts),len(loc),len(extra),flush=True)
def write(f,h,rows):
    with open('.private/'+f+'.csv','w',encoding='utf-8-sig',newline='') as fp:
        w=csv.writer(fp); w.writerow(h.split());w.writerows(rows)
write("scan","scene pid go type path en loc term secondary enabled",tmp)
write("fields","scene pid type field en",extra)
print("failed",fail.most_common(25))
print("rows",len(tmp),"extra",len(extra))
print("fields",Counter((r[2],re.sub(r'\[\d+\]','',r[3])) for r in extra).most_common(22))

