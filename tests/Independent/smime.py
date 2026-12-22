"""Read the two independently generated S/MIME fixtures from the result PST."""
from email import message_from_bytes
from pathlib import Path
import sys
import pypff

root, output = map(Path, sys.argv[1:])
subjects = ["signed-data", "enveloped-data"]
found = []


def visit(folder):
    for message in folder.sub_messages:
        kind = message.subject
        if kind not in subjects or message.number_of_attachments != 2:
            raise ValueError(f"Unerwartete Nachricht oder Anlagenzahl {kind}")
        attachments = {att.long_filename: att.read_buffer(att.size)
                       for att in message.attachments}
        original = (root / (kind + ".eml")).read_bytes()
        if attachments["Original.eml"] != original:
            raise ValueError(f"Original-MIME abweichend: {kind}")
        data = attachments["smime.p7m"]
        if message_from_bytes(original).get_payload(decode=True) != data:
            raise ValueError(f"Abweichender CMS-Inhalt: {kind}")
        (root / (kind + ".p7m")).write_bytes(data)
        found.append(kind)
    for child in folder.sub_folders:
        visit(child)


files = list(output.glob("*.pst"))
if len(files) != 1:
    raise ValueError(files)
store = pypff.open(str(files[0].resolve()))
try:
    visit(store.root_folder)
finally:
    store.close()
if sorted(found) != sorted(subjects):
    raise ValueError(found)
print("PASS libpff", pypff.get_version(), "2 Original.eml and 2 smime.p7m byte comparisons")
