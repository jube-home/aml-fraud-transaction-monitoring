#!/usr/bin/env python3
"""The soak's statistics: stats.json, from what ci/soak.sh and ci/soak.py left in the soak directory.

  soak_report.py <soak dir>

Reads <phase>/ResponseTimeSample.csv and load.log for warmup, steady, peak and recovery, memory.tsv, connections.tsv,
extra.tsv, ledger.json, run.json and summary.json, and writes <soak dir>/stats.json for a page to draw from. Every input is
optional: what is missing is left out and listed under "omitted". Every series is plain arrays of numbers, times are seconds
from the start of the run (origin_utc, the first request; a probe before it has a negative time) and the units are named under "units". The same inputs
give byte-identical output: keys are sorted, numbers are rounded to fixed places and nothing in the file holds the time the
report was made. Exits 0 when it wrote the file and 1 when the directory is unreadable. Standard library only.
"""

import bisect
import json
import os
import sys
from datetime import datetime, timezone

import soak_connections
import soak_drops
import soak_latency
import soak_leak
from soak_stats import percentile

SCHEMA = "jube-soak-stats"
VERSION = 1
PHASES = ("warmup", "steady", "peak", "recovery")
JUDGED = ("ok", "duplicate")
BUCKET_SECONDS = 10
PERCENTILES = (("p50", 0.50), ("p90", 0.90), ("p95", 0.95), ("p99", 0.99), ("p999", 0.999))
EDGE_START_MS = 0.1
EDGE_STEPS_PER_OCTAVE = 3
EDGE_COUNT = 61
EDGES_MS = [round(EDGE_START_MS * 2 ** (k / EDGE_STEPS_PER_OCTAVE), 4) for k in range(EDGE_COUNT)]
MEMORY_FIELDS = ("live_bytes", "working_set_bytes", "gen2_bytes", "loh_bytes", "committed_bytes", "private_bytes",
                 "thread_count", "timer_count", "open_handles")
SHAPE_KEYS = ("rate", "peak_rate", "warmup_seconds", "steady_seconds", "peak_seconds", "recovery_seconds", "drain_seconds",
              "nproc", "cpus", "memory_gb", "commit", "tree_state", "runner", "pin", "heap_limit", "http_timeout_ms",
              "pool_max", "max_connections", "planted_leak_bytes", "planted_connections", "gates")
UNITS = {"time": "seconds from the start of the run", "latency": "milliseconds", "throughput": "completed requests a second",
         "memory": "bytes", "sessions": "database sessions", "latency_series_bucket": "seconds",
         "histogram": "requests per bin; bin i spans latency_histogram.edges_ms[i] up to but not including edges_ms[i + 1]"}


def figure(value, places=3):
    return None if value is None else round(float(value), places)


def parse_time(text):
    return soak_latency.soak_check.parse_utc(text)


def utc_text(seconds):
    return datetime.fromtimestamp(seconds, timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")


def read_json(path):
    if not os.path.exists(path):
        return None
    try:
        with open(path) as handle:
            return json.load(handle)
    except (ValueError, OSError):
        return None


def read_inputs(soak_dir):
    samples, dispatched, omitted = {}, {}, []
    for phase in PHASES:
        path = os.path.join(soak_dir, phase, "ResponseTimeSample.csv")
        if os.path.exists(path):
            samples[phase] = soak_latency.read_sample_file(path)
            dispatched[phase] = soak_drops.read_dispatched(os.path.join(soak_dir, phase, "load.log"))
        else:
            omitted.append({"item": f"phase {phase}", "reason": f"{phase}/ResponseTimeSample.csv is missing"})
    memory_path = os.path.join(soak_dir, "memory.tsv")
    memory = soak_leak.read_memory(memory_path) if os.path.exists(memory_path) else None
    connections_path = os.path.join(soak_dir, "connections.tsv")
    connections = soak_connections.read_connections(connections_path) if os.path.exists(connections_path) else None
    if memory is None:
        omitted.append({"item": "memory", "reason": "memory.tsv is missing"})
    if connections is None:
        omitted.append({"item": "database sessions", "reason": "connections.tsv is missing"})
    extra = soak_connections.read_extra(os.path.join(soak_dir, "extra.tsv"))
    ledger = read_json(os.path.join(soak_dir, "ledger.json"))
    if ledger is None:
        omitted.append({"item": "reconciliation", "reason": "ledger.json is missing"})
    summary = read_json(os.path.join(soak_dir, "summary.json"))
    if summary is None:
        omitted.append({"item": "judges", "reason": "summary.json is missing"})
    run = read_json(os.path.join(soak_dir, "run.json")) or (summary or {}).get("run")
    if run is None:
        run = {}
        omitted.append({"item": "run shape", "reason": "run.json is missing"})
    return {"samples": samples, "dispatched": dispatched, "memory": memory, "connections": connections, "extra": extra,
            "ledger": ledger, "summary": summary, "run": run, "omitted": omitted}


def earliest(inputs):
    times = [min(r["t"] for r in rows) for rows in inputs["samples"].values() if rows]
    if times:
        return min(times)
    for row in inputs["memory"] or []:
        if row.get("utc") and not row.get("error"):
            times.append(parse_time(row["utc"]))
    times += [r["t"] for r in (inputs["connections"] or [])]
    return min(times) if times else None


def latency_figures(values):
    figures = {"count": len(values), "min": figure(min(values)) if values else None, "max": figure(max(values)) if values else None}
    for name, fraction in PERCENTILES:
        figures[name] = figure(percentile(values, fraction))
    return figures


def histogram(values):
    counts = [0] * (len(EDGES_MS) - 1)
    under = over = 0
    for value in values:
        if value < EDGES_MS[0]:
            under += 1
        elif value >= EDGES_MS[-1]:
            over += 1
        else:
            counts[bisect.bisect_right(EDGES_MS, value) - 1] += 1
    return {"counts": counts, "below_first_edge": under, "at_or_above_last_edge": over}


def latency_series(rows, origin):
    buckets = {}
    for row in rows:
        if row["outcome"] in JUDGED:
            buckets.setdefault(int((row["t"] - origin) // BUCKET_SECONDS), []).append(row["ms"])
    ordered = sorted(buckets.items())
    series = {"bucket_seconds": BUCKET_SECONDS, "t": [b * BUCKET_SECONDS for b, _ in ordered], "count": [len(v) for _, v in ordered]}
    for name, fraction in (("p50", 0.5), ("p95", 0.95), ("p99", 0.99)):
        series[f"{name}_ms"] = [figure(percentile(v, fraction)) for _, v in ordered]
    return series


def throughput_series(rows, origin):
    seconds = {}
    for row in rows:
        if row["outcome"] in JUDGED:
            second = int(row["t"] - origin)
            seconds[second] = seconds.get(second, 0) + 1
    if not seconds:
        return {"bucket_seconds": 1, "t0": 0, "completed": []}
    first, last = min(seconds), max(seconds)
    return {"bucket_seconds": 1, "t0": first, "completed": [seconds.get(s, 0) for s in range(first, last + 1)]}


def phase_seconds(run, phase, rows):
    configured = run.get(f"{phase}_seconds")
    if configured:
        return configured
    return figure(max(r["t"] for r in rows) - min(r["t"] for r in rows), 1) if rows else None


def phase_rate(run, phase):
    if phase == "peak":
        return run.get("peak_rate", 3 * run["rate"] if run.get("rate") else None)
    return run.get("rate")


def phase_figures(phase, rows, dispatched, run, origin):
    outcomes = {}
    for row in rows:
        outcomes[row["outcome"]] = outcomes.get(row["outcome"], 0) + 1
    judged = [r["ms"] for r in rows if r["outcome"] in JUDGED]
    seconds = phase_seconds(run, phase, rows)
    return {"seconds": seconds, "nominal_rate": phase_rate(run, phase), "dispatched": dispatched, "rows": len(rows),
            "completed": len(judged), "achieved_per_second": figure(len(judged) / seconds, 2) if seconds else None,
            "outcomes": dict(sorted(outcomes.items())), "latency_ms": latency_figures(judged),
            "latency_histogram_counts": histogram(judged), "latency_series": latency_series(rows, origin),
            "throughput_series": throughput_series(rows, origin)}


def phase_bounds(samples, run, origin):
    bounds = {}
    for phase in PHASES:
        rows = samples.get(phase)
        if rows:
            bounds[phase] = {"start_s": figure(min(r["t"] for r in rows) - origin, 1), "end_s": figure(max(r["t"] for r in rows) - origin, 1)}
    if run.get("drained") and bounds:
        bounds["drain"] = {"start_s": max(b["end_s"] for b in bounds.values()), "end_s": figure(parse_time(run["drained"]) - origin, 1)}
    return bounds


def memory_figures(memory, origin):
    processes, errors = {}, []
    for row in memory or []:
        if row.get("error") or row.get("live_bytes") is None or not row.get("utc"):
            errors.append({"label": row.get("label"), "error": row.get("error") or "no figures"})
            continue
        key = (row.get("machine") or "process", row.get("pid"), row.get("process_started_utc"))
        processes.setdefault(key, []).append(row)
    listed = []
    for key, rows in sorted(processes.items(), key=lambda kv: (kv[0][0], str(kv[0][2]), kv[0][1] or 0)):
        rows = sorted(rows, key=lambda r: parse_time(r["utc"]))
        entry = {"machine": key[0], "pid": key[1], "started_utc": key[2], "labels": [r["label"] for r in rows],
                 "t": [figure(parse_time(r["utc"]) - origin, 1) for r in rows]}
        for name in MEMORY_FIELDS:
            entry[name] = [figure(r.get(name), 0) for r in rows]
        listed.append(entry)
    return {"processes": listed, "probe_errors": errors}


def session_figures(rows, extra, origin):
    cells, checkpoints = {}, {}
    for row in rows or []:
        if row["label"]:
            slot = checkpoints.setdefault(row["label"], {})
            slot[row["app"]] = slot.get(row["app"], 0) + (row["sessions"] or 0)
            continue
        t = figure(row["t"] - origin, 1)
        slot = cells.setdefault(row["app"], {}).setdefault(row["state"], {})
        slot[t] = slot.get(t, 0) + (row["sessions"] or 0)
    times = sorted({t for states in cells.values() for points in states.values() for t in points})
    by_state, by_application = {}, {}
    for app, states in sorted(cells.items()):
        by_application[app] = {state: [points.get(t, 0) for t in times] for state, points in sorted(states.items())}
        for state, points in states.items():
            slot = by_state.setdefault(state, [0] * len(times))
            for i, t in enumerate(times):
                slot[i] += points.get(t, 0)
    gauges = {}
    for row in extra:
        gauges.setdefault(row["metric"], []).append([row["bucket"], row["value"]])
    return {"sample_seconds": BUCKET_SECONDS, "t": times, "by_state": dict(sorted(by_state.items())),
            "by_application_and_state": by_application,
            "total": [sum(by_state[s][i] for s in by_state) for i in range(len(times))],
            "checkpoints": {k: dict(sorted(v.items())) for k, v in sorted(checkpoints.items())},
            "pool_gauges": {k: sorted(v) for k, v in sorted(gauges.items())}}


def reconciliation(ledger, phases):
    if not ledger:
        return None
    sent = sum(p["dispatched"] if p["dispatched"] is not None else p["rows"] for p in phases.values())
    seen = ledger.get("seen_by_status") or {}
    return {"sent": sent, "completed_ok": sum(p["outcomes"].get("ok", 0) for p in phases.values()),
            "accepted": sum(v for k, v in seen.items() if str(k).startswith("2")), "seen_by_status": dict(sorted(seen.items())),
            "processed": ledger.get("processed"), "archived": ledger.get("archived"),
            "queue_dropped": dict(sorted((ledger.get("queue_dropped") or {}).items())),
            "archive_wal_pending_end": ledger.get("archive_wal_pending_end")}


def judges(summary):
    if not summary:
        return None
    families = {name: {"mode": f.get("mode"), "reason": f.get("reason"), "passed": f.get("passed"), "checks": f.get("checks"),
                       "statistics": f.get("statistics")} for name, f in sorted((summary.get("families") or {}).items())}
    return {"passed": summary.get("passed"), "mode": summary.get("mode"), "checks": summary.get("checks"),
            "reported": summary.get("reported"), "families": families}


def runner_shape(run):
    if run.get("nproc") and run.get("memory_gb"):
        return f"{run['nproc']} vCPU, {run['memory_gb']} GB"
    return None


def run_shape(run):
    shape = {k: run[k] for k in SHAPE_KEYS if k in run}
    shape["runner_shape"] = runner_shape(run)
    return shape


def build_stats(inputs):
    run = inputs["run"]
    origin = earliest(inputs)
    base = 0.0 if origin is None else origin
    phases = {p: phase_figures(p, rows, inputs["dispatched"].get(p), run, base) for p, rows in inputs["samples"].items()}
    return {"schema": SCHEMA, "version": VERSION, "origin_utc": None if origin is None else utc_text(origin), "units": UNITS,
            "run": run_shape(run), "phase_bounds": phase_bounds(inputs["samples"], run, base),
            "latency_histogram": {"edges_ms": EDGES_MS, "bins": len(EDGES_MS) - 1},
            "phases": phases,
            "memory": memory_figures(inputs["memory"], base) if inputs["memory"] is not None and origin is not None else None,
            "database_sessions": session_figures(inputs["connections"], inputs["extra"], base)
            if inputs["connections"] is not None and origin is not None else None,
            "reconciliation": reconciliation(inputs["ledger"], phases) if phases else None,
            "judges": judges(inputs["summary"]),
            "omitted": sorted(inputs["omitted"], key=lambda o: (o["item"], o["reason"]))}


def write_report(soak_dir):
    stats = build_stats(read_inputs(soak_dir))
    with open(os.path.join(soak_dir, "stats.json"), "w", encoding="utf-8") as handle:
        json.dump(stats, handle, indent=1, sort_keys=True)
        handle.write("\n")
    return stats


def main(argv):
    if len(argv) != 2 or not os.path.isdir(argv[1]):
        print("usage: soak_report.py <soak dir>", file=sys.stderr)
        return 1
    stats = write_report(argv[1])
    print("soak stats written to stats.json" + (f"; omitted: {', '.join(o['item'] for o in stats['omitted'])}" if stats["omitted"] else ""))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
