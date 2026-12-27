#!/usr/bin/env python3
"""Turns what ci/soak.sh collects into the files the soak's judges read. Standard library only.

  soak_record.py header memory|connections|extra
  soak_record.py probe <label> <http status> <body file>      one memory.tsv row from the SoakProbe Collect response
  soak_record.py sessions <phase> [label]                     stdin: the psql rows ci/soak.sh samples; stdout: connections.tsv rows
  soak_record.py ledger <raw file> <soak dir>                 ci/soak-extra.sql output to extra.tsv, ledger.json, archived_ids.txt

A probe that failed (no answer, a status other than 200, a body that is not the expected JSON) still writes its label, with a
non-empty error, so the judge sees a gap and says so instead of a missing row.
"""

import json
import os
import sys

MEMORY_COLUMNS = ("label", "utc", "machine", "pid", "process_started_utc", "live_bytes", "gen2_bytes", "loh_bytes",
                  "poh_bytes", "fragmented_bytes", "committed_bytes", "working_set_bytes", "private_bytes",
                  "thread_count", "timer_count", "open_handles", "finalization_pending", "pinned_objects",
                  "gen2_collections", "error")
CONNECTION_COLUMNS = ("label", "phase", "utc", "application_name", "state", "sessions", "oldest_state_age_s",
                      "oldest_xact_age_s", "lock_waiters")
EXTRA_COLUMNS = ("bucket", "metric", "value")

PROBE_FIELDS = (("utc", "utc"), ("machine", "machine"), ("pid", "pid"), ("process_started_utc", "processStartedUtc"),
                ("live_bytes", "liveBytes"), ("gen2_bytes", "gen2Bytes"), ("loh_bytes", "lohBytes"),
                ("poh_bytes", "pohBytes"), ("fragmented_bytes", "fragmentedBytes"), ("committed_bytes", "committedBytes"),
                ("working_set_bytes", "workingSetBytes"), ("private_bytes", "privateBytes"),
                ("thread_count", "threadCount"), ("timer_count", "timerCount"), ("open_handles", "openHandles"),
                ("finalization_pending", "finalizationPending"), ("pinned_objects", "pinnedObjects"),
                ("gen2_collections", "gen2Collections"))
HEADERS = {"memory": MEMORY_COLUMNS, "connections": CONNECTION_COLUMNS, "extra": EXTRA_COLUMNS}
SESSION_COLUMNS = 7
LEDGER_FIGURES = ("counted", "processed", "archived", "archive_wal_pending_end")


def clean(value):
    return str(value).replace("\t", " ").replace("\r", " ").replace("\n", " ")


def header(kind):
    return "\t".join(HEADERS[kind])


def probe_error_row(label, error):
    fields = {"label": label, "error": clean(error)}
    return "\t".join(fields.get(column, "") for column in MEMORY_COLUMNS)


def probe_row(label, status, body):
    if status != "200":
        return probe_error_row(label, f"http status {status}" if status.isdigit() and status != "000" else "no answer"
                               if status in ("", "000", "no answer") else status)
    try:
        payload = json.loads(body)
    except ValueError:
        return probe_error_row(label, "the response was not JSON")
    if not isinstance(payload, dict):
        return probe_error_row(label, "the response was not a JSON object")
    lowered = {k.lower(): v for k, v in payload.items()}
    values = {"label": label, "error": ""}
    for column, key in PROBE_FIELDS:
        if key.lower() not in lowered or lowered[key.lower()] is None:
            return probe_error_row(label, f"the response has no {key}")
        values[column] = clean(lowered[key.lower()])
    return "\t".join(values[column] for column in MEMORY_COLUMNS)


def session_rows(text, phase, label=""):
    rows = []
    for line in text.splitlines():
        parts = line.rstrip("\n").split("\t")
        if len(parts) != SESSION_COLUMNS or not parts[0][:1].isdigit():
            continue
        rows.append("\t".join([label, phase] + [clean(p) for p in parts]))
    return rows


def parse_extra(text):
    pool, seen, figures, queues, ids = [], {}, {}, {}, []
    for line in text.splitlines():
        parts = line.rstrip("\n").split("\t")
        kind = parts[0] if parts else ""
        if kind == "pool" and len(parts) >= 4:
            pool.append((parts[1], parts[2], parts[3]))
        elif kind == "seen" and len(parts) >= 3:
            seen[parts[1]] = seen.get(parts[1], 0) + int(float(parts[2]))
        elif kind == "figure" and len(parts) >= 3:
            figures[parts[1]] = int(float(parts[2]))
        elif kind == "queue" and len(parts) >= 3:
            queues[parts[1]] = queues.get(parts[1], 0) + int(float(parts[2]))
        elif kind == "id" and len(parts) >= 2 and parts[1]:
            ids.append(parts[1])
    return pool, seen, figures, queues, ids


def build_ledger(seen, figures, queues):
    missing = [name for name in LEDGER_FIGURES if name not in figures]
    if missing:
        raise ValueError(f"the ledger query returned no {', '.join(missing)}")
    return {"seen_by_status": seen, "counted": figures["counted"], "processed": figures["processed"],
            "archived": figures["archived"], "queue_dropped": queues,
            "archive_wal_pending_end": figures["archive_wal_pending_end"]}


def write_ledger(raw_path, soak_dir):
    with open(raw_path) as handle:
        pool, seen, figures, queues, ids = parse_extra(handle.read())
    with open(os.path.join(soak_dir, "extra.tsv"), "w") as handle:
        handle.write(header("extra") + "\n")
        for bucket, metric, value in pool:
            handle.write(f"{bucket}\t{metric}\t{value}\n")
    with open(os.path.join(soak_dir, "archived_ids.txt"), "w") as handle:
        for txn in ids:
            handle.write(txn + "\n")
    ledger = build_ledger(seen, figures, queues)
    with open(os.path.join(soak_dir, "ledger.json"), "w") as handle:
        json.dump(ledger, handle, indent=1)
    return ledger


def main(argv):
    command = argv[1]
    if command == "header":
        print(header(argv[2]))
    elif command == "probe":
        with open(argv[4], errors="replace") as handle:
            body = handle.read()
        print(probe_row(argv[2], argv[3], body))
    elif command == "sessions":
        rows = session_rows(sys.stdin.read(), argv[2], argv[3] if len(argv) > 3 else "")
        if rows:
            print("\n".join(rows))
    elif command == "ledger":
        write_ledger(argv[2], argv[3])
    else:
        sys.exit(f"unknown command {command}")


if __name__ == "__main__":
    main(sys.argv)
