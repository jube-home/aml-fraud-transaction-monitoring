#!/usr/bin/env python3
"""The soak's drops judge: a ledger of every request from the load generator to the archive.

Input, read by read():
  <soak dir>/<phase>/ResponseTimeSample.csv   one row per request, columns Timestamp,TxnId,...,Outcome,... for phase in
                                              warmup, steady, peak, recovery; Outcome is ok, duplicate, http_<status>,
                                              timeout, refused, reset or other
  <soak dir>/<phase>/load.log                 the generator's summary; Dispatched is the requests it sent
  <soak dir>/ledger.json                      {"seen_by_status": {"200": n, "403": n}, "counted": n, "processed": n,
                                               "archived": n, "queue_dropped": {"<counter>": n}, "archive_wal_pending_end": n}
  <soak dir>/archived_ids.txt                 one TxnId (the generator's, phase offset included) per archived request
  run.json                                    rate, warmup/steady/peak/recovery_seconds, peak_rate (default 3 x rate),
                                              key_probes {"accepted": n, "refused": n}

Checks (limits from ci/soak-thresholds.json, `drops` section):
  drops_client     any outcome but ok in steady or recovery
  drops_peak       any http_5xx, refused or reset at the peak (time-outs at the peak are reported)
  drops_sent       dispatched at least min_sent_fraction of offered in each nominal phase
  drops_reconcile  sent, seen by the server, processed and archived agree to reconcile_tolerance; with any time-out, reset,
                   refusal or other loss on the client side the ledger is inequalities
  drops_missing    a request the client saw answered ok that is not in the archive
  drops_queues     a queue drop counter above zero, or the archive write-ahead backlog not empty at the end
"""

import csv
import json
import os

import soak_check

FAMILY = "drops"
PHASES = ("warmup", "steady", "peak", "recovery")
NOMINAL = ("warmup", "steady", "recovery")
LOSS_OUTCOMES = ("timeout", "refused", "reset", "other")
LISTED = 5
MISSING_LISTED = 20

STATISTICS = (("reconcile_tolerance", 0, "portable"), ("min_sent_fraction", 0, "portable"))


def read_phase(path):
    counts, first, ok_ids = {}, {}, set()
    with open(path, newline="") as handle:
        for record in csv.DictReader(handle):
            outcome = record.get("Outcome") or "ok"
            counts[outcome] = counts.get(outcome, 0) + 1
            if outcome == "ok":
                ok_ids.add(record["TxnId"])
            else:
                first.setdefault(outcome, [])
                if len(first[outcome]) < LISTED:
                    first[outcome].append(record["TxnId"])
    return {"counts": counts, "first": first, "ok_ids": ok_ids}


def read_dispatched(path):
    if os.path.exists(path):
        with open(path) as handle:
            for line in handle:
                label, _, rest = line.partition(":")
                if label.strip() == "Dispatched" and rest.split():
                    return int(rest.split()[0])
    return None


def read_json(path):
    if not os.path.exists(path):
        return None
    with open(path) as handle:
        return json.load(handle)


def read_ids(path):
    if not os.path.exists(path):
        return None
    with open(path) as handle:
        return {line.strip() for line in handle if line.strip()}


def read(soak_dir):
    phases = {}
    for phase in PHASES:
        path = os.path.join(soak_dir, phase, "ResponseTimeSample.csv")
        if os.path.exists(path):
            phases[phase] = {**read_phase(path), "dispatched": read_dispatched(os.path.join(soak_dir, phase, "load.log"))}
    return {"phases": phases, "ledger": read_json(os.path.join(soak_dir, "ledger.json")),
            "archived_ids": read_ids(os.path.join(soak_dir, "archived_ids.txt"))}


def is_5xx(outcome):
    return outcome.startswith("http_") and outcome[5:].isdigit() and int(outcome[5:]) >= 500


def total(counts, outcomes=None):
    return sum(v for k, v in counts.items() if outcomes is None or k in outcomes)


def merged(phases):
    counts = {}
    for p in phases.values():
        for k, v in p["counts"].items():
            counts[k] = counts.get(k, 0) + v
    return counts


def offered(run, phase):
    rate = run["rate"] if phase != "peak" else run.get("peak_rate", 3 * run["rate"])
    return rate * run.get(f"{phase}_seconds", 0)


def seen_2xx(seen):
    return sum(v for k, v in seen.items() if k.startswith("2"))


def statistics_for(data, run):
    if not data["phases"]:
        return {"missing": "no ResponseTimeSample.csv in any phase"}
    phases = data["phases"]
    probes = run.get("key_probes") or {"accepted": 0, "refused": 0}
    ledger = data["ledger"]
    ok_ids = set().union(*(p["ok_ids"] for p in phases.values()))
    missing = None if data["archived_ids"] is None else sorted(ok_ids - data["archived_ids"], key=lambda i: (len(i), i))
    return {"missing": None, "by_phase": {ph: p["counts"] for ph, p in phases.items()},
            "first": {ph: p["first"] for ph, p in phases.items()},
            "dispatched": {ph: p["dispatched"] for ph, p in phases.items()},
            "offered": {ph: offered(run, ph) for ph in phases}, "all": merged(phases), "key_probes": probes,
            "ledger": ledger, "ok_missing_from_archive": missing}


def first_five(stats, phases, outcomes):
    found = []
    for ph in phases:
        for outcome, ids in stats["first"].get(ph, {}).items():
            if outcomes is None or outcome in outcomes:
                found += [f"{ph} {outcome} {i}" for i in ids]
    return found[:LISTED]


def counts_text(counts):
    return ", ".join(f"{k} {v}" for k, v in sorted(counts.items())) or "none"


def client_check(stats):
    counts = {}
    for ph in ("steady", "recovery"):
        for k, v in stats["by_phase"].get(ph, {}).items():
            if k != "ok":
                counts[k] = counts.get(k, 0) + v
    names = first_five(stats, ("steady", "recovery"), None)
    detail = f"{total(counts)} requests not ok in steady and recovery ({counts_text(counts)})" + (
        f"; first: {', '.join(names)}" if names else "")
    return soak_check.make(FAMILY, "drops_client", not counts, detail, limit=0)


def peak_check(stats):
    peak = stats["by_phase"].get("peak")
    if peak is None:
        return soak_check.unjudged(FAMILY, "drops_peak", "no peak samples")
    broken = {k: v for k, v in peak.items() if is_5xx(k) or k in ("refused", "reset")}
    reported = {k: v for k, v in peak.items() if k == "timeout"}
    detail = f"{total(broken)} broken requests at the peak ({counts_text(broken)}); time-outs reported: {reported.get('timeout', 0)}"
    return soak_check.make(FAMILY, "drops_peak", not broken, detail, limit=0)


def sent_check(stats, limits):
    fraction = limits.get("min_sent_fraction")
    parts, failed = [], []
    for ph in NOMINAL:
        sent, plan = stats["dispatched"].get(ph), stats["offered"].get(ph)
        if sent is None or not plan:
            continue
        parts.append(f"{ph} {sent} of {plan} ({sent / plan:.2%})")
        if fraction is not None and sent < fraction * plan:
            failed.append(ph)
    if not parts:
        return soak_check.unjudged(FAMILY, "drops_sent", "no load.log with Dispatched")
    if fraction is None:
        return soak_check.unjudged(FAMILY, "drops_sent", f"no limit calibrated; {'; '.join(parts)}")
    return soak_check.make(FAMILY, "drops_sent", not failed, "; ".join(parts) + f" (floor {fraction:.1%})", limit=fraction)


def figures(stats):
    counts = stats["all"]
    probes = stats["key_probes"]
    ledger = stats["ledger"]
    answered = total(counts) - total(counts, LOSS_OUTCOMES)
    return {"sent": sum(v for v in stats["dispatched"].values() if v is not None) + probes["accepted"] + probes["refused"],
            "answered": answered + probes["accepted"] + probes["refused"],
            "ok": counts.get("ok", 0) + probes["accepted"], "seen": sum(ledger["seen_by_status"].values()),
            "seen_2xx": seen_2xx(ledger["seen_by_status"]), "processed": ledger["processed"],
            "archived": ledger["archived"], "lossy": total(counts, LOSS_OUTCOMES) > 0}


def exact_lines(f):
    return [("sent", f["sent"], "seen by the server", f["seen"]), ("answered ok", f["ok"], "seen as 2xx", f["seen_2xx"]),
            ("seen as 2xx", f["seen_2xx"], "processed", f["processed"]), ("processed", f["processed"], "archived", f["archived"])]


def inequality_lines(f):
    return [("answered", f["answered"], "<=", "seen by the server", f["seen"]),
            ("seen by the server", f["seen"], "<=", "sent", f["sent"]),
            ("answered ok", f["ok"], "<=", "processed", f["processed"]),
            ("processed", f["processed"], "<=", "seen as 2xx", f["seen_2xx"]),
            ("answered ok", f["ok"], "<=", "archived", f["archived"]),
            ("archived", f["archived"], "<=", "processed", f["processed"])]


def reconcile_check(stats, limits):
    name = "drops_reconcile"
    if stats["ledger"] is None:
        return soak_check.unjudged(FAMILY, name, "no ledger.json")
    f = figures(stats)
    tolerance = limits.get("reconcile_tolerance")
    broken = []
    if f["lossy"]:
        for left_name, left, _, right_name, right in inequality_lines(f):
            if left - right > (tolerance or 0):
                broken.append(f"{left_name} {left} is above {right_name} {right}")
        mode = "inequalities, the client saw lost requests"
    else:
        for left_name, left, right_name, right in exact_lines(f):
            if abs(left - right) > (tolerance or 0):
                broken.append(f"{left_name} {left} against {right_name} {right} (difference {left - right:+d})")
        mode = "exact"
    detail = (f"sent {f['sent']}, answered ok {f['ok']}, seen {f['seen']} ({f['seen_2xx']} as 2xx), processed "
              f"{f['processed']}, archived {f['archived']} ({mode})" + (f"; {'; '.join(broken)}" if broken else ""))
    if tolerance is None:
        return soak_check.unjudged(FAMILY, name, f"no limit calibrated; {detail}")
    return soak_check.make(FAMILY, name, not broken, detail + f" (tolerance {tolerance:g})", limit=tolerance)


def missing_check(stats):
    missing = stats["ok_missing_from_archive"]
    if missing is None:
        return soak_check.unjudged(FAMILY, "drops_missing", "no archived_ids.txt")
    detail = f"{len(missing)} requests answered ok are not in the archive" + (
        f"; first: {', '.join(missing[:MISSING_LISTED])}" if missing else "")
    return soak_check.make(FAMILY, "drops_missing", not missing, detail, limit=0)


def queues_check(stats):
    ledger = stats["ledger"]
    if ledger is None:
        return soak_check.unjudged(FAMILY, "drops_queues", "no ledger.json")
    dropped = {k: v for k, v in (ledger.get("queue_dropped") or {}).items() if v}
    backlog = ledger.get("archive_wal_pending_end", 0)
    detail = f"queue drops: {counts_text(dropped)}; archive write-ahead backlog at the end {backlog}"
    return soak_check.make(FAMILY, "drops_queues", not dropped and not backlog, detail, limit=0)


def judge(stats, thresholds, run, calibration):
    if stats["missing"]:
        return soak_check.inputs_missing(FAMILY, stats["missing"])
    section = thresholds.get(FAMILY) or {}
    limits = section.get("limits") or {}
    checks = [client_check(stats), peak_check(stats), sent_check(stats, limits), reconcile_check(stats, limits),
              missing_check(stats), queues_check(stats)]
    return soak_check.apply_reason(checks, soak_check.family_reason(section, run, calibration))


def reported(stats):
    if stats.get("missing"):
        return []
    peak = stats["by_phase"].get("peak", {})
    return [("peak outcomes", counts_text(peak), "the peak is judged for breakage only; time-outs are reported")]


def render(checks):
    return soak_check.render(checks)
