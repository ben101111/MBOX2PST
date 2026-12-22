"""Independent acceptance check for the synthetic reference profile only.

All expected message values originate in New-Reference.ps1, before MIME generation.
Source parsing uses the Python standard library. The PST side uses only libpff.
"""
import argparse
from collections import Counter
import datetime
import email
import email.policy
import email.utils
import hashlib
import json
from pathlib import Path
import sys

import pypff


def digest(stream):
    return hashlib.file_digest(stream, "sha256").hexdigest().upper()


def canonical(body):
    """Allow transfer line endings, terminal MIME/PST line breaks and NUL padding only."""
    if body is None:
        return ""
    if isinstance(body, bytes):
        body = body.decode("utf-8")
    return body.rstrip("\x00").replace("\r\n", "\n").rstrip("\n")


def utc(dt):
    if not dt:
        return None
    if isinstance(dt, str):
        dt = email.utils.parsedate_to_datetime(dt)
    if dt.tzinfo:
        dt = dt.astimezone(datetime.UTC).replace(tzinfo=None)
    return dt.isoformat() + "Z"


def source_messages(root):
    folders, messages = [], []
    for path in sorted((root / "Mail").rglob("*")):
        name = path.relative_to(root / "Mail").as_posix().replace(".sbd/", "/")
        if path.is_dir():
            if not name.endswith(".sbd"):
                folders.append(name)
            continue
        folders.append(name)
        # Controlled fixtures use a fixed separator with no ambiguous From lines.
        chunks = path.read_bytes().split(b"\r\nFrom - ")
        for chunk in chunks:
            if not chunk:
                continue
            data = chunk.split(b"\r\n", 1)[1]
            message = email.message_from_bytes(data, policy=email.policy.default)
            if any(part.defects for part in message.walk()):
                raise ValueError(f"Unexpected MIME defect in {name}")
            result = {
                "folder": name,
                "subject": str(message["Subject"]),
                "id": message.get("Message-ID"),
                "sender": message["From"].addresses[0].addr_spec,
                "sender_name": message["From"].addresses[0].display_name,
                "sent": utc(message["Date"]),
                "received": utc(message["Received"].rsplit(";", 1)[1].strip()),
                "read": bool(int(message["X-Mozilla-Status"], 16) & 1),
                "body": "",
                "html": "",
                "attachments": [],
            }
            for field in ("to", "cc", "bcc"):
                result[field] = [addr.addr_spec for addr in message[field].addresses]
            for part in message.walk():
                if part.is_multipart():
                    continue
                if part.get_filename():
                    binary = part.get_payload(decode=True)
                    result["attachments"].append({
                        "name": part.get_filename(),
                        "cid": part.get("Content-ID", "").strip("<>"),
                        "size": len(binary),
                        "sha256": hashlib.sha256(binary).hexdigest().upper(),
                    })
                else:
                    key = {"text/plain": "body", "text/html": "html"}[part.get_content_type()]
                    result[key] = canonical(part.get_content())
            messages.append(result)
    return folders, messages


def properties(record, *tags):
    values = {}
    for entry in record.entries:
        if entry.entry_type in tags:
            if entry.value_type == 0x03:
                values[entry.entry_type] = entry.data_as_integer
            elif entry.value_type in (0x1e, 0x1f):
                values[entry.entry_type] = entry.data_as_string
            else:
                raise ValueError(f"Unexpected property type {entry.value_type} for {entry.entry_type:#x}")
    return values


def read_attachment(att):
    fields = properties(att.record_sets[0], 0x3712)
    hash_ = hashlib.sha256()
    remaining = att.size
    while remaining:
        block = att.read_buffer(min(remaining, 1 << 20))
        if not block or len(block) > remaining:
            raise OSError("Truncated or oversized attachment")
        hash_.update(block)
        remaining -= len(block)
    return {
        "name": att.long_filename,
        "size": att.size,
        "sha256": hash_.hexdigest().upper(),
        "cid": (fields.get(0x3712) or "").strip("<>"),
    }


def pst_message(message, folder):
    fields = properties(message.record_sets[0], 0x001a, 0x0c1f, 0x0e07, 0x1035, 0x8000)
    flags = fields.get(0x0e07)
    headers = email.message_from_string(message.transport_headers or "", policy=email.policy.default)
    result = {
        "reference": fields.get(0x8000),
        "folder": folder,
        "subject": message.subject,
        "id": fields.get(0x1035),
        "sender": fields.get(0x0c1f),
        "sender_name": message.sender_name,
        "sent": utc(message.client_submit_time),
        "received": utc(message.delivery_time),
        "read": flags is not None and bool(flags & 1),
        "unsent": flags is None or bool(flags & 0x08),
        "class": fields.get(0x001a),
        "body": canonical(message.plain_text_body),
        "html": canonical(message.html_body),
        "attachments": [read_attachment(a) for a in message.attachments],
        "to": [], "cc": [], "bcc": [],
        "header_subject": str(headers.get("Subject", "")),
        "header_date": utc(headers.get("Date")),
        "header_id": headers.get("Message-ID"),
    }
    if message.recipients:
        for record in message.recipients.record_sets:
            row = properties(record, 0x0c15, 0x3003)
            key = {1: "to", 2: "cc", 3: "bcc"}[row[0x0c15]]
            result[key].append(row[0x3003])
    return result


def read_pst(path, prefix):
    with path.open("rb") as stream:
        signature = stream.read(12)
    if signature[:4] != b"!BDN" or int.from_bytes(signature[10:12], "little") != 23:
        raise ValueError("Expected Unicode PST version 23")

    folders, messages = [], []
    ids = set()

    def visit(folder, parent):
        name = "/".join(filter(None, (parent, folder.name)))
        if folder.identifier in ids or name.count("/") > 256:
            raise ValueError("Cycle, duplicate identifier or excessive depth")
        ids.add(folder.identifier)
        if name.startswith(prefix) and len(name) > len(prefix):
            logical = name[len(prefix):]
            folders.append(logical)
        elif prefix.startswith(name + "/"):
            logical = name
        else:
            raise ValueError(f"Unexpected folder outside prefix: {name}")
        for msg in folder.sub_messages:
            if msg.identifier in ids:
                raise ValueError("Duplicate message identifier")
            ids.add(msg.identifier)
            messages.append(pst_message(msg, logical))
        for sub in folder.sub_folders:
            visit(sub, name)

    handle = pypff.open(str(path.resolve()))
    try:
        # PST Builder uses these three empty internal folders. Reject unexpected
        # messages also outside the visible tree to catch misrouted duplicates.
        if handle.root_folder.number_of_sub_messages:
            raise ValueError("Unexpected root messages")
        top_count = 0
        for top in handle.root_folder.sub_folders:
            if top.number_of_sub_messages:
                raise ValueError("Unexpected messages at top level")
            if top.name in ("Search Root", "Finder") and not top.number_of_sub_folders:
                continue
            if top.name != "Top of Personal Folders":
                raise ValueError(f"Unexpected root {top.name}")
            top_count += 1
            for folder in top.sub_folders:
                if (folder.name == "Deleted Items" and not folder.number_of_sub_messages
                        and not folder.number_of_sub_folders):
                    continue
                visit(folder, "")
        if top_count != 1:
            raise ValueError("Unexpected IPM subtree count")
    finally:
        handle.close()
    return folders, messages


def compare(folders, messages, expected, from_pst):
    errors = []
    if Counter(folders) != Counter(expected["folders"]):
        errors.append({"field": "folders", "actual": folders, "expected": expected["folders"]})
    subjects = Counter(item["subject"] for item in messages)
    if subjects != Counter(item["subject"] for item in expected["messages"]):
        errors.append({"field": "subject or multiplicity", "actual": subjects})
    by_subject = {item["subject"]: item for item in messages}
    for ref in expected["messages"]:
        if ref["subject"] not in by_subject:
            continue
        exp = dict(ref, sender_name="Alex Weiß")
        if from_pst:
            exp.update(unsent=False, header_subject=ref["subject"],
                       header_date=ref["sent"], header_id=ref["id"])
            exp["class"] = "IPM.Note"
        actual = by_subject[ref["subject"]]
        for field in exp:
            if actual[field] != exp[field]:
                errors.append({"item": exp["subject"], "field": field,
                               "actual": actual[field], "expected": exp[field]})
    return {
        "folders": len(folders),
        "messages": len(messages),
        "attachments": sum(len(m["attachments"]) for m in messages),
        "differences": errors,
    }


def compare_job(path, messages, checksum):
    """Cross-check a single-file reference run against its reports and ledger."""
    english = path.with_name("Integrity.json").is_file()
    manifest_path = path.with_name("Integrity.json" if english else "Integritaet.json")
    manifest = json.loads(manifest_path.read_text(encoding="utf-8-sig"))
    report = json.loads(path.with_name("Report.json" if english else "Bericht.json").read_text(encoding="utf-8-sig"))
    ledger_path = path.with_name("Messages.jsonl" if english else "Nachrichten.jsonl")
    rows = [json.loads(v) for v in ledger_path.read_text(encoding="utf-8-sig").splitlines()]
    errors = []
    with ledger_path.open("rb") as stream:
        if digest(stream) != manifest["LedgerSha256"]:
            errors.append("Ledger digest")
    if report["Manifest"] != manifest:
        errors.append("Manifest copy")
    file_list = [{"Name": path.name, "Count": len(messages), "Bytes": path.stat().st_size,
                  "Sha256": checksum}]
    if report["Result"]["Files"] != file_list or manifest["Files"] != file_list:
        errors.append("Files")
    for metric, n in {"Attachments": 3, "Converted": 14, "Total": 14, "Excluded": 0, "Failed": 0}.items():
        if manifest[metric] != n or report["Result"].get(metric, n) != n:
            errors.append(metric)
    if len(rows) != len(messages) or len({v["Id"] for v in rows}) != len(rows):
        errors.append("Ledger count")
    if Counter((v["Folder"], v["Id"], v["File"]) for v in rows) != Counter(
            (m["folder"], m["reference"], path.name) for m in messages):
        errors.append("Message references")
    statuses = ("Converted", "Difference") if english else ("Übernommen", "Abweichung")
    for row in rows:
        if row["Result"] not in statuses:
            errors.append("Message status")
    return {"entries": len(rows), "differences": errors}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("pst", nargs="?", type=Path)
    parser.add_argument("--prefix", default="", help="Optional wrapper folder, e.g. Profil")
    parser.add_argument("--samples", type=Path, default=Path(__file__).resolve().parents[2] / "samples")
    parser.add_argument("--report", type=Path)
    parser.add_argument("--job", action="store_true", help="Also compare manifest, report and message ledger")
    args = parser.parse_args()
    if args.job and not args.pst:
        parser.error("--job requires the generated PST path")
    expected = json.loads((args.samples / "Soll.json").read_text("utf-8"))
    report = {
        "libpff": pypff.get_version(),
        "python": sys.version.split()[0],
        "source": compare(*source_messages(args.samples / "Profil"), expected, False),
    }
    if args.pst:
        prefix = args.prefix.strip("/")
        if prefix:
            prefix += "/"
        with args.pst.open("rb") as stream:
            report["sha256"] = digest(stream)
        for key in ("first_read", "reopen"):
            folders, messages = read_pst(args.pst, prefix)
            report[key] = compare(folders, messages, expected, True)
        if args.job:
            report["job"] = compare_job(args.pst, messages, report["sha256"])
        with args.pst.open("rb") as stream:
            if digest(stream) != report["sha256"]:
                raise ValueError("PST changed during verification")
    report["passed"] = all(not v["differences"] for v in report.values() if isinstance(v, dict))
    text = json.dumps(report, indent=2)
    print(text)
    if args.report:
        args.report.write_text(text + "\n", encoding="utf-8")
    return 0 if report["passed"] else 1


if __name__ == "__main__":
    sys.exit(main())
