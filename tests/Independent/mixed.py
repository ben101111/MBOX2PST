"""Repeat all reference mailboxes and independently check every occurrence."""
from collections import Counter
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

sys.path.insert(0, str(Path(__file__).resolve().parent))
import verify

root = Path(__file__).resolve().parents[2]
cli = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else root / "Release/Portable/MBOX2PST.Cli.exe"
copies = int(sys.argv[2]) if len(sys.argv) > 2 else 1000
if copies < 1:
    raise ValueError(copies)
sample = root / "samples"
expected = json.loads((sample / "Soll.json").read_text(encoding="utf-8"))
reference = {m["subject"]: m for m in expected["messages"]}
(root / ".work").mkdir(exist_ok=True)
work = Path(tempfile.mkdtemp(dir=root / ".work", prefix="mixed-"))
profile = work / "Profil"
shutil.copytree(sample / "Profil", profile)
for path in (profile / "Mail").rglob("*"):
    if path.is_file():
        data = path.read_bytes()
        with path.open("wb") as stream:
            for i in range(copies):
                stream.write(data)


def snapshot():
    return {f: hashlib.sha256(f.read_bytes()).digest()
            for f in profile.rglob("*") if f.is_file()}


source = snapshot()
run = subprocess.run([cli, "convert", profile, "--output", work, "--json", "--quiet"],
                     stdout=subprocess.PIPE, check=True)
result = json.loads(run.stdout)
if source != snapshot() or result["Converted"] != copies * 14:
    raise ValueError("Source or count mismatch")
entries = Counter()
seen = set()
folders = set()
paths = sorted(Path(result["Directory"]).glob("*.pst"))
for path in paths:
    part_folders, messages = verify.read_pst(path, "")
    folders.update(part_folders)
    for m in messages:
        key = m["subject"]
        if not m["reference"] or m["reference"] in seen:
            raise ValueError("Missing or repeated reference")
        seen.add(m["reference"])
        single = {"folders": [], "messages": [reference[key]]}
        comparison = verify.compare([], [m], single, True)
        if comparison["differences"]:
            raise ValueError(comparison)
        entries[key] += 1
if folders != set(expected["folders"]) or entries != Counter({k: copies for k in reference}):
    raise ValueError("Folder or message totals")
print(json.dumps(dict(libpff=verify.pypff.get_version(), files=len(paths), folders=len(folders),
                      checked=len(seen), checked_attachments=3 * copies,
                      occurrences_per_message=copies, differences=0, source_unchanged=True)))
