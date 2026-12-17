"""One-time private test copy preparation. Never run against a Steam installation."""
from pathlib import Path
import hashlib
root = Path(__file__).resolve().parents[1] / ".private" / "test" / "game"
assert not root.is_symlink() and not root.is_junction() and root.resolve()==root
data = root / "lily's world XD_Data"
a = b"SonderingEmily"
b = b"LilyCN_Test_02"
assert len(a)==len(b)
for name in ["globalgamemanagers","app.info"]:
    path = data / name
    assert path.resolve()==path and path.stat().st_nlink==1
    raw = path.read_bytes()
    if name.startswith("global"): assert hashlib.sha256(raw).hexdigest().upper()=="2EC866F19F14E485C5B05A1F88C594CE71FE0EB14C5D409972812C850BCD0071"
    assert raw.count(a)==1
    path.write_bytes(raw.replace(a,b))
(root/"steam_appid.txt").write_bytes(b"3195580\n")
print("Private test copy only",root)
