"""Independent read-back of all proof outputs, including the second writer."""
import argparse
import hashlib
import json
from pathlib import Path
import runpy
import sys
import pypff

tools = runpy.run_path(str(Path(__file__).with_name("verify.py")))
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--folder", type=Path, default=Path(".work/poc"))
parser.add_argument("--large", type=Path, default=Path(".work/independent/data/Gross-Soll.json"))
parser.add_argument("--report", type=Path)
args = parser.parse_args()
samples = Path(__file__).resolve().parents[2] / "samples"
expected = json.loads((samples / "Soll.json").read_text("utf-8"))
expected_bad = {"folders": ["Defekt"], "messages": [
    dict(row, folder="Defekt") for row in expected["messages"][:2]
]}
large = json.loads(args.large.read_text("utf-8"))
result = {"libpff": pypff.get_version(), "python": sys.version.split()[0]}
failed = False
for name in ("Mail.pst", "Fehler.pst", "Gross.pst", "Alternative.pst"):
    path = (args.folder / name).resolve()
    with path.open("rb") as stream:
        result[name] = {"sha256": tools["digest"](stream)}
    for iteration in ("initial", "reopen"):
        try:
            if name == "Alternative.pst":
                # Only test for readability, since the competing writer can
                # generate different system folders.
                handle = pypff.open(str(path))
                try:
                    result[name][iteration] = {"root": handle.root_folder.name}
                finally:
                    handle.close()
                continue
            folders, messages = tools["read_pst"](path, "")
            if name == "Gross.pst":
                errors = []
                if folders != ["Archiv"] or len(messages) != 1:
                    errors.append("Unexpected count")
                else:
                    for key, value in {
                        "attachments": [large], "body": "Grossmail", "subject": "Grossmail",
                        "sent": "2022-03-05T13:17:26Z", "received": "2022-03-05T13:18:09Z",
                    }.items():
                        if messages[0][key] != value:
                            errors.append(key)
                check = {"differences": errors, "attachments": messages[0]["attachments"] if messages else []}
            else:
                check = tools["compare"](folders, messages, expected if name == "Mail.pst" else expected_bad, True)
            result[name][iteration] = check
            failed |= bool(check["differences"])
        except (OSError, ValueError) as error:
            result[name][iteration] = {"read_error": str(error).split("libpff_file_open_wide")[0].strip()}
            failed = True
    with path.open("rb") as stream:
        if result[name]["sha256"] != tools["digest"](stream):
            raise ValueError(f"{name} changed during test")
result["all_readers_passed"] = not failed
text = json.dumps(result, indent=2)
print(text)
if args.report:
    args.report.write_text(text + "\n", encoding="utf-8")
sys.exit(int(failed))
