"""Private read-only supplement to the Mac handoff extractor."""
import argparse
import json
from pathlib import Path
import sys


def extract(handoff, data):
    sys.path.insert(0, str(handoff / "tools"))
    from lilyloc.extract_inventory import load_env, load_generator, read_all, sval
    gen = load_generator(data)
    result = {"phone": [], "notepad": []}
    for scene in ["level2", "level4"]:
        env = load_env(data / scene, gen)
        for pid, cls, obj in read_all(env, gen, {"NotepadTyper", "PhoneDialer"}):
            if cls.endswith("PhoneDialer"):
                for i, row in enumerate(obj["voicemailSubtitles"]):
                    result["phone"].append(dict(scene=scene, id=pid, index=i, en=sval(row["text"]),
                                                start=row["startTime"], end=row["endTime"]))
            else:
                for row in [obj["_message"], *obj["_messages"]]:
                    result["notepad"].append(sval(row["text"]))
    return result


if __name__ == "__main__":
    args = argparse.ArgumentParser()
    args.add_argument("handoff", type=Path)
    args.add_argument("data", type=Path)
    args.add_argument("output", type=Path)
    a = args.parse_args()
    with a.output.open("x", encoding="utf-8") as f:
        json.dump(extract(a.handoff, a.data), f, ensure_ascii=False)
