#!/usr/bin/env python3
"""The soak's response-time judge: what the load generator measured from outside, per endpoint.

Input, read by read(): <soak dir>/<phase>/ResponseTimeSample.csv for phase in warmup, steady, peak, recovery, with the
columns Timestamp,TxnId,AccountId,ResponseMs,ImplicitAsyncTimedOut,Outcome,StatusCode,ScheduleLagMs,Endpoint,Phase and
<soak dir>/<phase>/WriteLinesTpsSnapshot.txt (ThrottledTicks). A file without the Outcome column counts every row as ok.
Latency is judged only on rows whose Outcome is ok or duplicate. Probe times (epoch seconds) come from the leak family's
checkpoints and mark the two seconds either side of each forced collection.

Checks (per endpoint; limits from ci/soak-thresholds.json, `latency` section):
  generator_healthy        no throttled tick and schedule lag p99 within lag_p99_ms in steady and recovery; when it fails
                           every other check here is not judged
  latency_steady_p50/p95/p99, latency_slow_fraction
  latency_degradation      per-minute p95 and p99 over steady minutes 3 on: Theil-Sen slope (percent of the median a minute),
                           Mann-Kendall z and last-5 against first-5 median, all three above their limits
  latency_recovery         recovery p95 and p99 against steady p95 and p99
Peak, warm-up, p99.9 and max are reported, never judged.
"""

import csv
import os

import soak_check
from soak_stats import mann_kendall_z, median, percentile, theil_sen

FAMILY = "latency"
PHASES = ("warmup", "steady", "peak", "recovery")
JUDGED_OUTCOMES = ("ok", "duplicate")
PROBE_MARGIN_SECONDS = 2.0
SKIPPED_MINUTES = 2
MIN_SAMPLES = 100

STATISTICS = (
    ("steady_p50_ms", 1.0, "hardware"), ("steady_p95_ms", 1.0, "hardware"), ("steady_p99_ms", 1.0, "hardware"),
    ("slow_fraction", 0.0005, "hardware"), ("lag_p99_ms", 1.0, "hardware"),
    ("degradation_slope_pct_per_min", 0.5, "portable"), ("degradation_shift_pct", 5.0, "portable"),
    ("recovery_p95_ratio", 0.25, "portable"), ("recovery_p99_ratio", 0.25, "portable"),
)


def read_sample_file(path):
    rows = []
    with open(path, newline="") as handle:
        for record in csv.DictReader(handle):
            try:
                rows.append({"t": soak_check.parse_utc(record["Timestamp"]), "ms": float(record["ResponseMs"]),
                             "lag": float(record.get("ScheduleLagMs") or 0),
                             "endpoint": record.get("Endpoint") or "all", "outcome": record.get("Outcome") or "ok"})
            except (KeyError, ValueError):
                continue
    return rows


def read_throttled(path):
    if not os.path.exists(path):
        return 0
    with open(path, newline="") as handle:
        return sum(int(float(r.get("ThrottledTicks") or 0)) for r in csv.DictReader(handle))


def read(soak_dir, probe_times=()):
    samples, throttled, found = {}, {}, False
    for phase in PHASES:
        path = os.path.join(soak_dir, phase, "ResponseTimeSample.csv")
        samples[phase] = read_sample_file(path) if os.path.exists(path) else []
        found = found or os.path.exists(path)
        throttled[phase] = read_throttled(os.path.join(soak_dir, phase, "WriteLinesTpsSnapshot.txt"))
    return {"samples": samples, "throttled": throttled, "probe_times": list(probe_times), "found": found}


def latencies(rows, endpoint):
    return [r["ms"] for r in rows if r["endpoint"] == endpoint and r["outcome"] in JUDGED_OUTCOMES]


def percentiles(values):
    return {"count": len(values), "p50": percentile(values, 0.50), "p95": percentile(values, 0.95),
            "p99": percentile(values, 0.99), "p999": percentile(values, 0.999), "max": max(values) if values else None}


def minute_table(rows, endpoint, origin):
    buckets = {}
    for r in rows:
        if r["endpoint"] == endpoint and r["outcome"] in JUDGED_OUTCOMES:
            buckets.setdefault(int((r["t"] - origin) // 60), []).append(r["ms"])
    counts = [len(v) for v in buckets.values()]
    typical = median(counts) if counts else 0
    return [(m, len(buckets[m]), percentile(buckets[m], 0.95), percentile(buckets[m], 0.99))
            for m in sorted(buckets) if m >= SKIPPED_MINUTES and len(buckets[m]) >= 0.5 * typical]


def trend(values):
    center = median(values)
    slope = theil_sen([(i, v) for i, v in enumerate(values)])
    pct = None if not center or slope is None else 100.0 * slope / center
    first, last = median(values[:5]), median(values[-5:])
    shift = None if not first else 100.0 * (last / first - 1)
    return {"slope_pct_per_min": pct, "z": mann_kendall_z(values), "shift_pct": shift}


def excluding_probes(rows, endpoint, probe_times):
    kept = [r["ms"] for r in rows if r["endpoint"] == endpoint and r["outcome"] in JUDGED_OUTCOMES
            and not any(abs(r["t"] - p) <= PROBE_MARGIN_SECONDS for p in probe_times)]
    return kept


def endpoint_statistics(data, endpoint, origin):
    steady, recovery = data["samples"]["steady"], data["samples"]["recovery"]
    steady_ms = latencies(steady, endpoint)
    table = minute_table(steady, endpoint, origin)
    nominal = steady + recovery
    lags = [r["lag"] for r in nominal if r["endpoint"] == endpoint]
    stats = {"steady": percentiles(steady_ms), "recovery": percentiles(latencies(recovery, endpoint)),
             "warmup": percentiles(latencies(data["samples"]["warmup"], endpoint)),
             "peak": percentiles(latencies(data["samples"]["peak"], endpoint)),
             "lag_p99_ms": percentile(lags, 0.99), "minutes": [list(row) for row in table], "_steady_ms": steady_ms}
    stats["degradation"] = {"p95": trend([row[2] for row in table]) if len(table) >= 8 else None,
                            "p99": trend([row[3] for row in table]) if len(table) >= 8 else None}
    stats["steady_without_probes"] = percentiles(excluding_probes(steady, endpoint, data["probe_times"]))
    return stats


def statistics_for(data, run=None):
    if not data["found"]:
        return {"missing": "no ResponseTimeSample.csv in any phase"}
    steady = data["samples"]["steady"]
    endpoints = sorted({r["endpoint"] for r in steady})
    origin = min((r["t"] for r in steady), default=0)
    return {"missing": None, "throttled_nominal": data["throttled"]["steady"] + data["throttled"]["recovery"],
            "endpoints": {e: endpoint_statistics(data, e, origin) for e in endpoints}}


def effective_limits(limits, endpoint):
    return {**limits, **(limits.get("endpoints") or {}).get(endpoint, {})}


def ratio(numerator, denominator):
    return None if not numerator or not denominator else numerator / denominator


def healthy_check(stats, limits):
    lagging = {e: s["lag_p99_ms"] for e, s in stats["endpoints"].items()}
    detail = f"{stats['throttled_nominal']} throttled ticks; schedule lag p99 " + ", ".join(
        f"{e} {v:.1f} ms" for e, v in lagging.items() if v is not None)
    if limits.get("lag_p99_ms") is None:
        return soak_check.unjudged(FAMILY, "generator_healthy", f"no lag limit calibrated; {detail}")
    late = [e for e, v in lagging.items() if v is not None and v > limits["lag_p99_ms"]]
    passed = stats["throttled_nominal"] == 0 and not late
    return soak_check.make(FAMILY, "generator_healthy", passed,
                           f"{detail} (limit {limits['lag_p99_ms']:g} ms)", limit=limits["lag_p99_ms"])


def percentile_check(endpoint, stats, limits, key):
    name = f"latency_steady_{key}"
    value = stats["steady"][key]
    if value is None:
        return soak_check.unjudged(FAMILY, name, "no response-time samples in steady", endpoint)
    if stats["steady"]["count"] < MIN_SAMPLES:
        return soak_check.unjudged(FAMILY, name, f"{stats['steady']['count']} steady samples", endpoint)
    limit = limits.get(f"{key}_ms")
    detail = f"{key} {value:.2f} ms over {stats['steady']['count']} requests"
    if limit is None:
        return soak_check.unjudged(FAMILY, name, f"no limit calibrated; {detail}", endpoint)
    return soak_check.make(FAMILY, name, value <= limit, f"{detail} (limit {limit:g} ms)", endpoint, limit=limit)


def slow_check(endpoint, stats, limits):
    name = "latency_slow_fraction"
    values = stats["_steady_ms"]
    if len(values) < MIN_SAMPLES:
        return soak_check.unjudged(FAMILY, name, f"{len(values)} steady samples", endpoint)
    if limits.get("slow_ms") is None or limits.get("slow_fraction") is None:
        return soak_check.unjudged(FAMILY, name, "no limit calibrated", endpoint)
    fraction = sum(1 for v in values if v > limits["slow_ms"]) / len(values)
    return soak_check.make(FAMILY, name, fraction <= limits["slow_fraction"],
                           f"{fraction:.3%} of steady requests slower than {limits['slow_ms']:g} ms "
                           f"(limit {limits['slow_fraction']:.3%})", endpoint, limit=limits["slow_fraction"])


def degradation_check(endpoint, stats, limits):
    name = "latency_degradation"
    if stats["degradation"]["p95"] is None:
        return soak_check.unjudged(FAMILY, name, f"{len(stats['minutes'])} usable steady minutes, 8 needed", endpoint)
    needed = ("degradation_slope_pct_per_min", "degradation_z", "degradation_shift_pct")
    parts, tripped = [], []
    for key in ("p95", "p99"):
        t = stats["degradation"][key]
        parts.append(f"{key} slope {t['slope_pct_per_min']:+.2f}% a minute, z {t['z']:.2f}, last 5 against first 5 "
                     f"{t['shift_pct']:+.1f}%")
        if not soak_check.missing_limits(limits, *needed) and t["slope_pct_per_min"] > limits[needed[0]] \
                and t["z"] > limits[needed[1]] and t["shift_pct"] > limits[needed[2]]:
            tripped.append(key)
    detail = "; ".join(parts)
    if soak_check.missing_limits(limits, *needed):
        return soak_check.unjudged(FAMILY, name, f"no limit calibrated; {detail}", endpoint)
    return soak_check.make(FAMILY, name, not tripped, detail + f" (limits {limits[needed[0]]:g}% a minute, z "
                           f"{limits[needed[1]]:g}, {limits[needed[2]]:g}%)", endpoint,
                           series=stats["minutes"], limit=limits[needed[0]])


def recovery_check(endpoint, stats, limits):
    name = "latency_recovery"
    steady, recovery = stats["steady"], stats["recovery"]
    if recovery["count"] < MIN_SAMPLES or steady["count"] < MIN_SAMPLES:
        return soak_check.unjudged(FAMILY, name, f"{recovery['count']} recovery samples", endpoint)
    r95, r99 = ratio(recovery["p95"], steady["p95"]), ratio(recovery["p99"], steady["p99"])
    detail = f"recovery p95 {recovery['p95']:.2f} ms is {r95:.2f} times steady, p99 {recovery['p99']:.2f} ms is {r99:.2f} times"
    if soak_check.missing_limits(limits, "recovery_p95_ratio", "recovery_p99_ratio"):
        return soak_check.unjudged(FAMILY, name, f"no limit calibrated; {detail}", endpoint)
    passed = r95 <= limits["recovery_p95_ratio"] and r99 <= limits["recovery_p99_ratio"]
    return soak_check.make(FAMILY, name, passed, detail + f" (limits {limits['recovery_p95_ratio']:g}, "
                           f"{limits['recovery_p99_ratio']:g})", endpoint, limit=limits["recovery_p95_ratio"])


def endpoint_checks(endpoint, stats, limits):
    return [percentile_check(endpoint, stats, limits, "p50"), percentile_check(endpoint, stats, limits, "p95"),
            percentile_check(endpoint, stats, limits, "p99"), slow_check(endpoint, stats, limits),
            degradation_check(endpoint, stats, limits), recovery_check(endpoint, stats, limits)]


def judge(stats, thresholds, run, calibration):
    if stats["missing"]:
        return soak_check.inputs_missing(FAMILY, stats["missing"])
    section = thresholds.get(FAMILY) or {}
    limits = section.get("limits") or {}
    healthy = healthy_check(stats, limits)
    checks = [healthy]
    for endpoint, endpoint_stats in stats["endpoints"].items():
        if healthy["judged"] and not healthy["passed"]:
            checks += [soak_check.unjudged(FAMILY, c, "the generator fell behind", endpoint) for c in (
                "latency_steady_p50", "latency_steady_p95", "latency_steady_p99", "latency_slow_fraction",
                "latency_degradation", "latency_recovery")]
        else:
            checks += endpoint_checks(endpoint, endpoint_stats, effective_limits(limits, endpoint))
    return soak_check.apply_reason(checks, soak_check.family_reason(section, run, calibration))


def reported(stats):
    rows = []
    for endpoint, s in stats.get("endpoints", {}).items():
        for phase, why in (("warmup", "start-up effects"),
                           ("peak", "past the knee by design; never the nominal's figure")):
            p = s[phase]
            if p["count"]:
                rows.append((f"{endpoint} {phase} p50/p95/p99 ms", f"{p['p50']:.2f}/{p['p95']:.2f}/{p['p99']:.2f}", why))
        steady, bare = s["steady"], s["steady_without_probes"]
        if steady["count"]:
            rows.append((f"{endpoint} steady p99.9 / max ms", f"{steady['p999']:.2f} / {steady['max']:.2f}",
                         "far tail; includes the forced collections of the leak probes"))
            if bare["count"]:
                rows.append((f"{endpoint} steady p99.9 / max ms without the probe seconds",
                             f"{bare['p999']:.2f} / {bare['max']:.2f}", "far tail; reported, not judged"))
        minutes = s["minutes"]
        if minutes and steady["p95"]:
            rows.append((f"{endpoint} first usable steady minute p95 against steady p95",
                         f"{minutes[0][2] / steady['p95']:.2f}", "start-up effects; judged only if calibration shows it is stable"))
    return rows


def render(checks):
    return soak_check.render(checks)
