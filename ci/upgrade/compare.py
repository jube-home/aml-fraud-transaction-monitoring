import json
import re
import os
import sys

VOLATILE = {"createddate", "entityanalysismodelinstanceentryguid", "invoketaskperformance", "responsetimepipeline",
            "at", "id", "elapsedmicroseconds", "durationmicroseconds",
            "suspendbypassdate"}


def lower(value):
    if isinstance(value, dict):
        return {k.lower(): lower(v) for k, v in value.items() if k.lower() not in VOLATILE}
    if isinstance(value, list):
        return [lower(v) for v in value]
    return value


def walk(control, other, path, findings, added):
    if isinstance(control, dict) and isinstance(other, dict):
        for key, value in control.items():
            if key not in other:
                findings.append(f"{path}.{key}: missing on version 2 (control {json.dumps(value)[:80]})")
            else:
                walk(value, other[key], f"{path}.{key}", findings, added)
        for key in other:
            if key not in control:
                added.add(f"{path}.{key}")
        return
    if isinstance(control, list) and isinstance(other, list) and len(control) == len(other) \
            and all(isinstance(c, dict) for c in control + other):
        for index, (left, right) in enumerate(zip(control, other)):
            walk(left, right, f"{path}[{index}]", findings, added)
        return
    if isinstance(control, (int, float)) and isinstance(other, (int, float)) and not isinstance(control, bool):
        if abs(control - other) > 1e-9:
            findings.append(f"{path}: control {control} version 2 {other}")
        return
    if control != other:
        findings.append(f"{path}: control {json.dumps(control)[:120]} version 2 {json.dumps(other)[:120]}")


def responses(root, label):
    folder = os.path.join(root, label)
    return {name: json.load(open(os.path.join(folder, name))) for name in sorted(os.listdir(folder))}


def by(rows, key):
    out = {}
    for row in rows:
        out.setdefault(row[key], []).append(row)
    return out


def main():
    root, control_label, other_label, control_state, other_state = sys.argv[1:6]
    findings, added = [], set()
    control, other = responses(root, control_label), responses(root, other_label)
    for name, response in control.items():
        if name not in other:
            findings.append(f"response {name}: missing")
            continue
        if response["status"] != other[name]["status"]:
            findings.append(f"response {name}: status {response['status']} against {other[name]['status']}")
        walk(lower(response["body"]), lower(other[name]["body"]), f"response {name} ({response['payload']})", findings, added)
    a, b = json.load(open(control_state)), json.load(open(other_state))
    archive_a, archive_b = by(a["archive"], "entry"), by(b["archive"], "entry")
    for entry, rows in archive_a.items():
        walk(lower(rows), lower(archive_b.get(entry, [])), f"archive {entry}", findings, added)
    keys_a = {(r["entry"], r["key"], r["value"]) for r in a["archive_keys"]}
    keys_b = {(r["entry"], r["key"], r["value"]) for r in b["archive_keys"]}
    for missing in sorted(keys_a - keys_b, key=str):
        findings.append(f"archive key {missing}: missing on version 2")
    def unordered(rows):
        return sorted(json.dumps(lower(r), sort_keys=True) for r in rows)

    for name in ("cases", "watcher"):
        only_a, only_b = unordered(a[name]), unordered(b[name])
        for row in only_a:
            if row in only_b:
                only_b.remove(row)
            else:
                findings.append(f"{name}: control row {row} missing on version 2")
        for row in only_b:
            findings.append(f"{name}: version 2 row {row} not on control")
    walk(lower(a["case_events"]), lower(b["case_events"]), "case_events", findings, added)
    sinks_a = sorted((s["kind"], s.get("subject") or s.get("path")) for s in a["sinks"])
    sinks_b = sorted((s["kind"], s.get("subject") or s.get("path")) for s in b["sinks"])
    if sinks_a != sinks_b:
        findings.append(f"notifications: control {len(sinks_a)} {sinks_a} version 2 {len(sinks_b)} {sinks_b}")
    print(f"added on version 2 ({len(added)}):")
    for item in sorted({re.sub(r"^archive \S+\[\d+\]", "archive", a.split(")", 1)[-1]) for a in added}):
        print("  ", item)
    print(f"findings ({len(findings)}):")
    for finding in findings:
        print("  ", finding)
    sys.exit(1 if findings else 0)


if __name__ == "__main__":
    main()
