"""Independent folder counts and sampled body checks for Regression bench fixtures."""
import sys
import json
from pathlib import Path
import pypff

folder = Path(sys.argv[1])
expected, length = map(int, sys.argv[2:])
files = sorted(folder.glob("*.pst"))
n = checks = 0


def visit(f):
    global n, checks
    size = f.number_of_sub_messages
    if size:
        for index in sorted({0, size // 2, size - 1}):
            m = f.get_sub_message(index)
            text = m.plain_text_body
            if isinstance(text, bytes):
                text = text.decode("utf8")
            if m.subject != "Nachricht" or text.rstrip("\r\n\x00") != f"{n+index:08d} " + "a"*length:
                raise ValueError(f"{n+index} Inhalt")
            checks += 1
        n += size
    for sub in f.sub_folders:
        visit(sub)


for file in files:
    handle = pypff.open(str(file.resolve()))
    try:
        visit(handle.root_folder)
    finally:
        handle.close()
if n != expected:
    raise ValueError(f"{n} statt {expected}")
print(json.dumps(dict(libpff=pypff.get_version(), files=len(files), sum=n, body_samples=checks, length=length)))
