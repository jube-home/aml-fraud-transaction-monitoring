#!/usr/bin/env python3
"""The soak's memory-leak judge: live managed bytes after forced full collections, plus the process's other counts.

Input, read by read(): <soak dir>/memory.tsv, one row per probe of POST /api/SoakProbe/Collect, with a header row and the
tab separated columns
  label utc machine pid process_started_utc live_bytes gen2_bytes loh_bytes poh_bytes fragmented_bytes committed_bytes
  working_set_bytes private_bytes thread_count timer_count open_handles finalization_pending pinned_objects
  gen2_collections error
labels Z (before warm-up), A (after warm-up), S01..Snn (each steady minute), B (after steady), R (after recovery), C (after
the drain); a probe that failed has its label and a non-empty error. The RESP client count and the working set come from
series.tsv.

Checks (per machine, limits from ci/soak-thresholds.json, `leak` section):
  process_identity      pid and process start identical on every probe
  leak_live_quiesced    live(B) - live(A) per completed steady request
  leak_live_drained     live(C) - live(A) after peak, recovery and drain
  leak_live_slope       over S06 on: Theil-Sen bytes per request, Mann-Kendall z and median shift, all three above limits
  leak_gen2_loh         the same three on gen2 + large object heap bytes
  leak_threads, leak_timers, leak_handles   C - A
  leak_resp_clients     most RESP clients at any minute against the opening steady minute
  leak_working_set_tripwire   working set slope over the last ten steady minutes and its z, a gross native-memory tripwire
Reported, not judged: live(R) - live(B), fragmentation, committed and private bytes.
"""

import csv
import os

import soak_check
from soak_stats import mann_kendall_z, median, theil_sen

FAMILY = "leak"
MIN_ANSWERED_FRACTION = 0.8
SLOPE_FROM = 6
INTEGER_FIELDS = ("pid",)
TEXT_FIELDS = ("label", "utc", "machine", "process_started_utc", "error")

STATISTICS = (
    ("quiesced_bytes_per_request", 64, "portable"), ("drained_growth_bytes", 16e6, "portable"),
    ("slope_bytes_per_request", 64, "portable"), ("slope_median_shift_bytes", 4e6, "portable"),
    ("thread_growth", 10, "portable"), ("timer_growth", 10, "portable"), ("handle_growth", 20, "portable"),
    ("resp_client_growth", 2, "portable"), ("working_set_slope_bytes_per_minute", 5e6, "hardware"),
)


def number(text):
    try:
        return float(text)
    except ValueError:
        return None


def read_memory(path):
    rows = []
    with open(path, newline="") as handle:
        for record in csv.DictReader(handle, delimiter="\t"):
            row = {k: (v or "") if k in TEXT_FIELDS else number(v or "") for k, v in record.items() if k}
            if row.get("label"):
                rows.append(row)
    return rows


def read(soak_dir, series_rows, completed):
    path = os.path.join(soak_dir, "memory.tsv")
    return {"memory": read_memory(path) if os.path.exists(path) else None, "series": series_rows,
            "completed": completed}


def by_machine(rows):
    machines = {}
    for row in rows:
        machines.setdefault(row["machine"] or "process", []).append(row)
    return machines


def answered(rows):
    return [r for r in rows if not r["error"] and r.get("live_bytes") is not None]


def steady_label(label):
    return len(label) == 3 and label[0] == "S" and label[1:].isdigit()


def restart_at(rows):
    first = None
    for row in rows:
        identity = (row.get("pid"), row.get("process_started_utc"))
        if first is None:
            first = identity
        elif identity != first:
            return row["label"]
    return None


def value_at(by_label, label, field):
    row = by_label.get(label)
    return None if row is None else row.get(field)


def difference(by_label, field, later, earlier):
    a, b = value_at(by_label, later, field), value_at(by_label, earlier, field)
    return None if a is None or b is None else a - b


def trend(points, requests_per_probe):
    values = [v for _, v in points]
    slope = theil_sen(points)
    return {"slope_bytes_per_request": None if slope is None else slope / requests_per_probe,
            "slope_bytes_per_minute": slope, "z": mann_kendall_z(values),
            "median_shift_bytes": None if len(values) < 10 else median(values[-5:]) - median(values[:5])}


def field_points(rows, field):
    points = []
    for row in rows:
        if steady_label(row["label"]) and int(row["label"][1:]) >= SLOPE_FROM and row.get(field) is not None:
            points.append((int(row["label"][1:]), row[field]))
    return points


def process_statistics(rows, run, completed):
    good = answered(rows)
    by_label = {r["label"]: r for r in good}
    steady_minutes = max(1, run["steady_seconds"] // 60)
    per_probe = completed / steady_minutes if completed else None
    stats = {"probes": len(rows), "answered": len(good),
             "steady_answered": sum(1 for r in good if steady_label(r["label"])), "steady_expected": steady_minutes,
             "restart_at": restart_at(rows), "pid": rows[0].get("pid") if rows else None,
             "labels": {r["label"]: r["live_bytes"] for r in good}}
    quiesced = difference(by_label, "live_bytes", "B", "A")
    stats["quiesced_growth_bytes"] = quiesced
    stats["quiesced_bytes_per_request"] = None if quiesced is None or not completed else quiesced / completed
    stats["drained_growth_bytes"] = difference(by_label, "live_bytes", "C", "A")
    stats["recovered_growth_bytes"] = difference(by_label, "live_bytes", "R", "B")
    stats["slope"] = trend(field_points(good, "live_bytes"), per_probe) if per_probe else None
    both = [{"label": r["label"], "_sum": (r.get("gen2_bytes") or 0) + (r.get("loh_bytes") or 0)} for r in good]
    stats["gen2_loh_slope"] = trend(field_points(both, "_sum"), per_probe) if per_probe else None
    for name, field in (("thread_growth", "thread_count"), ("timer_growth", "timer_count"),
                        ("handle_growth", "open_handles")):
        stats[name] = difference(by_label, field, "C", "A")
    stats["fragmented_growth_bytes"] = difference(by_label, "fragmented_bytes", "C", "A")
    return stats


def series_levels(rows, metric, source):
    levels = {}
    for r in rows:
        if r["metric"] == metric and r["source"] == source:
            levels.setdefault(r["bucket"], []).append(r["value"])
    return [(b, sum(v)) for b, v in sorted(levels.items())]


def resp_statistics(series, window):
    levels = series_levels(series, "connected_clients", "RespMetric")
    opening = [v for b, v in levels if b >= window["steady_from"]]
    return {"opening": opening[0] if opening else None, "maximum": max((v for _, v in levels), default=None)}


def working_set_statistics(series, window):
    levels = [(b, v) for b, v in series_levels(series, "working_set_bytes", "DotNetRuntimeMetric")
              if window["steady_from"] <= b <= window["steady_to"]][-10:]
    if len(levels) < 8:
        return None
    points = [(i, v) for i, (_, v) in enumerate(levels)]
    return {"slope_bytes_per_minute": theil_sen(points), "z": mann_kendall_z([v for _, v in levels])}


def statistics_for(data, run, window):
    if data["memory"] is None:
        return {"missing": "no memory.tsv: the soak probe was not called"}
    if not data["memory"]:
        return {"missing": "memory.tsv has no rows"}
    return {"missing": None, "processes": {m: process_statistics(rows, run, data["completed"])
                                           for m, rows in by_machine(data["memory"]).items()},
            "resp": resp_statistics(data["series"], window), "working_set": working_set_statistics(data["series"], window)}


def megabytes(value):
    return f"{value / 1e6:+.2f} MB"


def not_enough(stats):
    if stats["restart_at"]:
        return f"the process restarted at {stats['restart_at']}"
    if stats["steady_answered"] < MIN_ANSWERED_FRACTION * stats["steady_expected"]:
        return f"{stats['steady_answered']} of {stats['steady_expected']} steady probes answered"
    for label in ("A", "B", "C"):
        if label not in stats["labels"]:
            return f"the probe at {label} did not answer"
    return None


def single(name, subject, stats, measured, detail, limit, failed, series=None):
    if measured is None:
        return soak_check.unjudged(FAMILY, name, "not measured", subject)
    if limit is None:
        return soak_check.unjudged(FAMILY, name, f"no limit calibrated; {detail}", subject)
    return soak_check.make(FAMILY, name, not failed, f"{detail} (limit {limit:g})", subject, series, stats["labels"], limit)


def trend_check(name, subject, stats, t, limits, label):
    if t is None or t["z"] is None:
        return soak_check.unjudged(FAMILY, name, "too few steady probes for a slope", subject)
    detail = (f"{label}: {t['slope_bytes_per_request']:+.0f} bytes per completed request, "
              f"{megabytes(t['slope_bytes_per_minute'])} a minute, Mann-Kendall z {t['z']:.2f}, median shift "
              f"{megabytes(t['median_shift_bytes'] or 0)}")
    keys = ("max_slope_bytes_per_request", "mk_z", "max_median_shift_bytes")
    if soak_check.missing_limits(limits, *keys):
        return soak_check.unjudged(FAMILY, name, f"no limit calibrated; {detail}", subject)
    failed = (t["slope_bytes_per_request"] > limits[keys[0]] and t["z"] > limits[keys[1]]
              and (t["median_shift_bytes"] or 0) > limits[keys[2]])
    return soak_check.make(FAMILY, name, not failed,
                           f"{detail} (limits {limits[keys[0]]:g} bytes, z {limits[keys[1]]:g}, {limits[keys[2]]:g} bytes)",
                           subject, None, stats["labels"], limits[keys[0]])


def process_checks(subject, stats, limits):
    identity = soak_check.make(FAMILY, "process_identity", stats["restart_at"] is None,
                               "one process throughout" if stats["restart_at"] is None
                               else f"the process restarted at {stats['restart_at']}", subject)
    reason = not_enough(stats)
    if reason:
        names = ("leak_live_quiesced", "leak_live_drained", "leak_live_slope", "leak_gen2_loh", "leak_threads",
                 "leak_timers", "leak_handles")
        return [identity] + [soak_check.unjudged(FAMILY, n, reason, subject) for n in names]
    q, d = stats["quiesced_bytes_per_request"], stats["drained_growth_bytes"]
    checks = [identity,
              single("leak_live_quiesced", subject, stats, q,
                     f"live bytes after a forced collection {megabytes(stats['quiesced_growth_bytes'] or 0)} from A to B, "
                     f"{q or 0:.0f} bytes a request", limits.get("max_bytes_per_request_quiesced"),
                     q is not None and limits.get("max_bytes_per_request_quiesced") is not None
                     and q > limits["max_bytes_per_request_quiesced"]),
              single("leak_live_drained", subject, stats, d, f"A to C {megabytes(d or 0)}",
                     limits.get("max_drained_growth_bytes"),
                     d is not None and limits.get("max_drained_growth_bytes") is not None
                     and d > limits["max_drained_growth_bytes"]),
              trend_check("leak_live_slope", subject, stats, stats["slope"], limits, "live bytes over S06 on"),
              trend_check("leak_gen2_loh", subject, stats, stats["gen2_loh_slope"], limits, "generation 2 + large objects")]
    for name, key, limit_key in (("leak_threads", "thread_growth", "max_thread_growth"),
                                 ("leak_timers", "timer_growth", "max_timer_growth"),
                                 ("leak_handles", "handle_growth", "max_handle_growth")):
        g = stats[key]
        checks.append(single(name, subject, stats, g, f"{g if g is None else f'{g:+.0f}'} from A to C", limits.get(limit_key),
                             g is not None and limits.get(limit_key) is not None and g > limits[limit_key]))
    return checks


def resp_check(resp, limits):
    if resp["opening"] is None:
        return soak_check.unjudged(FAMILY, "leak_resp_clients", "no RespMetric connected_clients in steady")
    growth = resp["maximum"] - resp["opening"]
    limit = limits.get("max_resp_client_growth")
    detail = f"{resp['opening']:g} at the start of steady, at most {resp['maximum']:g} ({growth:+g})"
    return single("leak_resp_clients", None, {"labels": None}, growth, detail, limit,
                  limit is not None and growth > limit)


def working_set_check(working_set, limits):
    if working_set is None:
        return soak_check.unjudged(FAMILY, "leak_working_set_tripwire", "fewer than 8 steady minutes of working set")
    detail = f"working set {megabytes(working_set['slope_bytes_per_minute'])} a minute, z {working_set['z']:.2f}"
    keys = ("max_working_set_slope_bytes_per_minute", "mk_z")
    if soak_check.missing_limits(limits, *keys):
        return soak_check.unjudged(FAMILY, "leak_working_set_tripwire", f"no limit calibrated; {detail}")
    failed = working_set["slope_bytes_per_minute"] > limits[keys[0]] and working_set["z"] > limits[keys[1]]
    return soak_check.make(FAMILY, "leak_working_set_tripwire", not failed,
                           f"{detail} (limits {limits[keys[0]]:g}, z {limits[keys[1]]:g})", limit=limits[keys[0]])


def judge(stats, thresholds, run, calibration):
    if stats["missing"]:
        return soak_check.inputs_missing(FAMILY, stats["missing"])
    section = thresholds.get(FAMILY) or {}
    limits = section.get("limits") or {}
    checks = []
    for subject, process in stats["processes"].items():
        checks += process_checks(subject, process, limits)
    checks += [resp_check(stats["resp"], limits), working_set_check(stats["working_set"], limits)]
    return soak_check.apply_reason(checks, soak_check.family_reason(section, run, calibration))


def reported(stats):
    rows = []
    for subject, p in stats.get("processes", {}).items():
        if p["recovered_growth_bytes"] is not None:
            rows.append((f"{subject} live bytes R against B", megabytes(p["recovered_growth_bytes"]),
                         "after the peak and recovery; judged only at C after the drain"))
        if p["fragmented_growth_bytes"] is not None:
            rows.append((f"{subject} fragmented bytes A to C", megabytes(p["fragmented_growth_bytes"]),
                         "collector heuristic"))
    return rows


def detail_lines(checks, stats):
    lines = []
    failing = [c for c in checks if c["judged"] and not c["passed"] and c["samples"]]
    for c in failing[:1]:
        series = " ".join(f"{label} {value / 1e6:.1f}" for label, value in c["samples"].items())
        lines += ["", f"Leak detail: {c['subject']}, live bytes (MB after a forced full collection)", f"  {series}"]
    return lines


def render(checks):
    return soak_check.render(checks)
