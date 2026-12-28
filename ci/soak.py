#!/usr/bin/env python3
"""The soak's verdict, from what ci/soak.sh left in its output directory.

  soak.py <soak dir> <thresholds.json>

Checks (each passes or fails, no baseline needed):
  server_bad          every counter the collector marks bad is zero from the start of steady to the end of the drain
                      (the warm-up is excluded, and the peak is reported, not judged: it runs past nominal on purpose)
  client_errors       the load generator saw no errors at the nominal rate
  throughput_floor    at least min_completed_fraction of the requests offered at the nominal rate completed
  throttling          the generator never fell behind its own schedule at the nominal rate (a throttled run measures
                      less than it claims, so it is invalid rather than passed)
  implicit_timeouts   implicit asynchronous timeouts at most max_implicit_timeout_fraction of completed requests
  queues_drain        every queue depth, backlog and pending gauge ends the drain no higher than it stood at the start
                      of steady, plus drain_slack
  idle_in_transaction no session idle in a transaction for more than 60 seconds at the end of the drain
  connections         Postgres sessions stay under max_connection_fraction of max_connections

Families, each judged by its own module and switched by its own setting; every one defaults to report, which prints the
reason and never fails the run, and under enforce a check that could not be judged fails:
  SOAK_LEAK_GATE         ci/soak_leak.py         live bytes after forced collections, threads, timers, handles, RESP clients
  SOAK_LATENCY_GATE      ci/soak_latency.py      response times measured by the load generator: percentiles, drift, recovery
  SOAK_DROPS_GATE        ci/soak_drops.py        every request from the generator to the archive
  SOAK_CONNECTIONS_GATE  ci/soak_connections.py  database sessions by application name and the pool's own gauges
Limits and the calibration they rest on are in ci/soak-thresholds.json; a family with no calibration for this shape is
reported with the reason "not calibrated under the pinned runner".

Reported, not judged: achieved rates, the peak's figures (the peak runs past nominal on purpose), heap and working set slope,
generation 2 collections.

Writes summary.json and summary.md beside the inputs. Exits 1 on a failed check only in a family set to enforce
(SOAK_GATE for the checks above, the four settings for the families).
"""

import csv
import json
import os
import sys

import soak_check
import soak_connections
import soak_drops
import soak_latency
import soak_leak
from soak_stats import percentile, theil_sen

FAMILIES = (("leak", "SOAK_LEAK_GATE", soak_leak), ("latency", "SOAK_LATENCY_GATE", soak_latency),
            ("drops", "SOAK_DROPS_GATE", soak_drops), ("connections", "SOAK_CONNECTIONS_GATE", soak_connections))
CONFIRMED_RUNS_REQUIRED = {"latency": 5}
DEFAULT_CONFIRMED_RUNS = 3
JUDGED_OUTCOMES = ("ok", "duplicate")

CLIENT_LABELS = {"Dispatched": "dispatched", "Succeeded": "succeeded", "Errors": "errors",
                 "Implicit timeouts": "implicit_timeouts"}


def read_load_log(path):
    figures = {}
    if os.path.exists(path):
        with open(path) as handle:
            for line in handle:
                label, _, rest = line.partition(":")
                words = rest.split()
                if words and label.strip() in CLIENT_LABELS:
                    figures[CLIENT_LABELS[label.strip()]] = int(words[0])
    return figures


def judged_outcome(record):
    return (record.get("Outcome") or "ok") in JUDGED_OUTCOMES


def read_records(path):
    with open(path, newline="") as handle:
        return list(csv.DictReader(handle))


def knee_step(step_dir, rate):
    figures = {"Dispatched": 0, "Succeeded": 0, "Errors": 0}
    with open(os.path.join(step_dir, "load.log")) as handle:
        for line in handle:
            label, _, rest = line.partition(":")
            if label.strip() in figures and rest.split():
                figures[label.strip()] = int(rest.split()[0])
    throttled = sum(int(float(r.get("ThrottledTicks") or 0)) for r in read_records(os.path.join(step_dir, "WriteLinesTpsSnapshot.txt")))
    times = sorted(float(r["ResponseMs"]) for r in read_records(os.path.join(step_dir, "ResponseTimeSample.csv"))
                   if judged_outcome(r))
    p95 = times[int(0.95 * (len(times) - 1))] if times else float("inf")
    return {"rate": rate, "offered": figures["Dispatched"], "succeeded": figures["Succeeded"],
            "errors": figures["Errors"], "throttled": throttled, "p95": p95}


def knee_lines(steps):
    floor_p95 = steps[0]["p95"] if steps else 0
    lines = ["| Rate | Completed | Errors | Throttled ticks | p95 ms | p95 against the first step | Keeps up |",
             "| --- | --- | --- | --- | --- | --- | --- |"]
    knee = None
    for step in steps:
        keeps_up = (step["offered"] and step["succeeded"] >= 0.995 * step["offered"] and step["errors"] == 0
                    and step["throttled"] == 0)
        step["keeps_up"] = keeps_up
        if keeps_up:
            knee = step["rate"]
        lines.append(f"| {step['rate']} | {step['succeeded']} of {step['offered']} | {step['errors']} | "
                     f"{step['throttled']} | {step['p95']:.1f} | {(step['p95'] / floor_p95 if floor_p95 else 0):.1f}x | {'yes' if keeps_up else 'NO'} |")
    lines.append("")
    lines.append(f"Knee: {knee} requests a second; recommended SOAK_RATE {knee // 2 if knee else 'none'} (half the knee)."
                 if knee else "No step kept up: the lowest rate is already past the knee.")
    return lines


def knee_main(soak_dir):
    steps = []
    for name in sorted(os.listdir(soak_dir)):
        if name.startswith("knee-"):
            steps.append(knee_step(os.path.join(soak_dir, name), int(name.split("-", 1)[1])))
    steps.sort(key=lambda s: s["rate"])
    lines = knee_lines(steps)
    print("\n".join(lines))
    if steps and not steps[-1]["keeps_up"]:
        sys.exit(1)


def read_series(path):
    rows = []
    with open(path) as handle:
        for line in handle:
            parts = line.rstrip("\n").split("\t")
            if len(parts) != 8:
                continue
            bucket, source, instance, subject, metric, kind, value, n = parts
            try:
                rows.append({"bucket": bucket, "source": source, "instance": instance, "subject": subject, "metric": metric, "kind": kind,
                             "value": float(value)})
            except ValueError:
                continue
    return rows


def minute(timestamp):
    return timestamp[:16]


def in_window(bucket, start, end):
    return start <= bucket <= end


def windows(run):
    return {"steady_from": minute(run["steady_started"]), "steady_to": minute(run["steady_ended"]),
            "peak_to": minute(run["peak_ended"]), "drained": minute(run["drained"])}


def client(soak_dir, phase):
    summary = {"dispatched": 0, "succeeded": 0, "errors": 0, "implicit_timeouts": 0, "throttled_ticks": 0,
               "response_ms": []}
    summary.update(read_load_log(os.path.join(soak_dir, phase, "load.log")))
    snapshot = os.path.join(soak_dir, phase, "WriteLinesTpsSnapshot.txt")
    if os.path.exists(snapshot):
        for record in read_records(snapshot):
            summary["throttled_ticks"] += int(float(record.get("ThrottledTicks") or 0))
    sample = os.path.join(soak_dir, phase, "ResponseTimeSample.csv")
    if os.path.exists(sample):
        summary["response_ms"] = [float(r["ResponseMs"]) for r in read_records(sample) if judged_outcome(r)]
    return summary


def make_check(name, passed, detail):
    return {"check": name, "passed": bool(passed), "detail": detail}


def server_bad_check(rows, limits, window):
    ignored = set(limits.get("ignore_bad", []))
    ignored_subjects = set(limits.get("ignore_bad_subjects", {}))
    bad = {}
    for row in rows:
        if row["kind"] == "bad" and row["metric"] not in ignored and row["subject"] not in ignored_subjects \
                and row["value"] > 0 \
                and (in_window(row["bucket"], window["steady_from"], window["steady_to"])
                     or row["bucket"] > window["peak_to"]):
            key = f"{row['source']} {row['subject']} {row['metric']}".replace("  ", " ")
            bad[key] = bad.get(key, 0) + row["value"]
    return make_check("server_bad", not bad,
                      "none" if not bad else "; ".join(f"{k} = {v:g}" for k, v in sorted(bad.items())[:20]))


def queues_check(rows, limits, window):
    queues = {}
    pools = set(limits.get("queue_ignore_subjects", []))
    for row in rows:
        if row["kind"] == "level" and row["metric"] in limits["queue_metrics"] and row["subject"] not in pools:
            key = (row["source"], row["subject"], row["metric"])
            queues.setdefault(key, []).append((row["bucket"], row["value"]))
    grown = []
    for (source, subject, metric), series in queues.items():
        series.sort()
        opening = [v for b, v in series if b >= window["steady_from"]]
        closing = [v for b, v in series if b >= window["drained"]]
        if opening and closing and closing[-1] > opening[0] + limits["drain_slack"]:
            grown.append(f"{source} {subject} {metric}: {opening[0]:g} -> {closing[-1]:g}".replace("  ", " "))
    return make_check("queues_drain", not grown, "all back to their opening depth" if not grown else "; ".join(grown[:20]))


def hard_checks(rows, limits, run, steady, window):
    checks = [server_bad_check(rows, limits, window)]
    checks.append(make_check("client_errors", steady["errors"] == 0,
                             f"{steady['errors']} errors of {steady['dispatched']} dispatched"))
    offered = run["rate"] * run["steady_seconds"]
    completed_fraction = steady["succeeded"] / offered if offered else 0
    checks.append(make_check("throughput_floor", completed_fraction >= limits["min_completed_fraction"],
                             f"{steady['succeeded']} of {offered} offered completed ({completed_fraction:.2%}, floor "
                             f"{limits['min_completed_fraction']:.1%})"))
    checks.append(make_check("throttling", steady["throttled_ticks"] == 0, f"{steady['throttled_ticks']} throttled ticks"))
    timeout_fraction = steady["implicit_timeouts"] / steady["succeeded"] if steady["succeeded"] else 0
    checks.append(make_check("implicit_timeouts", timeout_fraction <= limits["max_implicit_timeout_fraction"],
                             f"{steady['implicit_timeouts']} ({timeout_fraction:.3%}, "
                             f"limit {limits['max_implicit_timeout_fraction']:.2%})"))
    checks.append(queues_check(rows, limits, window))
    checks.append(make_check("idle_in_transaction", run["idle_in_transaction_over_60s"] == 0,
                             f"{run['idle_in_transaction_over_60s']} sessions idle in a transaction for over 60 seconds"))
    busiest = max(run["sessions_at_steady_end"], run["sessions_at_peak_end"])
    ceiling = limits["max_connection_fraction"] * run["max_connections"]
    checks.append(make_check("connections", busiest < ceiling,
                             f"{busiest} sessions at most, ceiling {ceiling:.0f} of {run['max_connections']}"))
    return checks


def reported_figures(rows, run, steady, peak, window):
    reported = {
        "nominal_rate": run["rate"],
        "steady_achieved_per_second": round(steady["succeeded"] / run["steady_seconds"], 1) if run["steady_seconds"] else None,
        "peak_achieved_per_second": round(peak["succeeded"] / run["peak_seconds"], 1) if run["peak_seconds"] else None,
        "peak_errors": peak["errors"],
        "steady_p50_ms": percentile(steady["response_ms"], 0.50),
        "steady_p95_ms": percentile(steady["response_ms"], 0.95),
        "steady_p99_ms": percentile(steady["response_ms"], 0.99),
        "peak_p95_ms": percentile(peak["response_ms"], 0.95),
    }
    for metric in ("heap_bytes", "working_set_bytes"):
        series = sorted((r["bucket"], r["value"]) for r in rows
                        if r["metric"] == metric and in_window(r["bucket"], window["steady_from"], window["steady_to"]))
        slope = theil_sen([(i, v) for i, (_, v) in enumerate(series)])
        reported[f"{metric}_slope_per_minute_mb"] = round(slope / 1e6, 2) if slope is not None else None
    gen2 = [r["value"] for r in rows
            if r["metric"] == "gen2_per_min" and in_window(r["bucket"], window["steady_from"], window["steady_to"])]
    reported["gen2_collections_in_steady"] = round(sum(gen2), 1) if gen2 else None
    return reported


REPORTED_WHY = {
    "nominal_rate": "the configured rate",
    "steady_achieved_per_second": "throughput_floor judges completion",
    "peak_achieved_per_second": "the peak runs past nominal on purpose",
    "peak_errors": "the drops family judges breakage at the peak",
    "steady_p50_ms": "judged by the latency family",
    "steady_p95_ms": "judged by the latency family",
    "steady_p99_ms": "judged by the latency family",
    "peak_p95_ms": "past the knee by design; never the nominal's figure",
    "heap_bytes_slope_per_minute_mb": "collector heuristic; the leak family judges memory after forced collections",
    "working_set_bytes_slope_per_minute_mb": "timing dependent; the leak family keeps a gross tripwire",
    "gen2_collections_in_steady": "collector heuristic",
}


def family_mode(environment, variable):
    return "enforce" if environment.get(variable, "report") == "enforce" else "report"


def family_reason_text(name, mode, thresholds):
    if mode == "enforce":
        return "enforced"
    required = CONFIRMED_RUNS_REQUIRED.get(name, DEFAULT_CONFIRMED_RUNS)
    return soak_check.mode_reason(thresholds.get(name), thresholds.get("calibration"), required)


def probe_times(memory):
    return [soak_check.parse_utc(r["utc"]) for r in (memory or []) if r.get("utc") and not r.get("error")]


def judge_families(soak_dir, thresholds, run, rows, window, steady, environment):
    calibration = thresholds.get("calibration")
    memory = soak_leak.read(soak_dir, rows, steady["succeeded"])
    data = {"leak": memory, "latency": soak_latency.read(soak_dir, probe_times(memory["memory"])),
            "drops": soak_drops.read(soak_dir), "connections": soak_connections.read(soak_dir, steady["succeeded"])}
    statistics = {"leak": soak_leak.statistics_for(data["leak"], run, window),
                  "latency": soak_latency.statistics_for(data["latency"], run),
                  "drops": soak_drops.statistics_for(data["drops"], run),
                  "connections": soak_connections.statistics_for(data["connections"], run)}
    families = {}
    for name, variable, module in FAMILIES:
        mode = family_mode(environment, variable)
        checks = module.judge(statistics[name], thresholds, run, calibration)
        families[name] = {"mode": mode, "reason": family_reason_text(name, mode, thresholds), "checks": checks,
                          "statistics": statistics[name], "module": module}
    return families


def reported_rows(reported, families):
    rows = [(k, "" if v is None else v, REPORTED_WHY.get(k, "")) for k, v in reported.items()]
    for family in families.values():
        rows += family["module"].reported(family["statistics"])
    return rows


def render(run, mode, checks, reported, families=None, rows=None):
    families = families or {}
    gates = [f"soak {mode}"] + [f"{n} {f['mode']}" + ("" if f["mode"] == "enforce" else f" ({f['reason']})")
                                 for n, f in families.items()]
    lines = [f"Soak at {run['rate']} requests a second for {run['steady_seconds'] // 60} steady minutes, "
             f"peak at three times that, drain {run['drain_seconds'] // 60} minutes; gate mode {mode}.", ""]
    if families:
        lines += ["Gates: " + "; ".join(gates) + ".", ""]
    lines += ["| Check | Result | Detail |", "| --- | --- | --- |"]
    lines += [f"| {c['check']} | {'passed' if c['passed'] else 'FAILED'} | {c['detail']} |" for c in checks]
    for name, family in families.items():
        lines += ["", f"{name.capitalize()} family, gate {family['mode']}"
                  + ("" if family["mode"] == "enforce" else f", {family['reason']}"), ""]
        lines += family["module"].render(family["checks"])
        if name == "leak":
            lines += soak_leak.detail_lines(family["checks"], family["statistics"])
    if rows is None:
        lines += ["", "| Reported (not judged yet) | Value |", "| --- | --- |"]
        lines += [f"| {k} | {'' if v is None else v} |" for k, v in reported.items()]
    else:
        lines += ["", "| Reported (not judged) | Value | Why |", "| --- | --- | --- |"]
        lines += [f"| {k} | {v} | {why} |" for k, v, why in rows]
    if reported["gen2_collections_in_steady"] in (None, 0) and not families:
        lines += ["", "No generation 2 collection happened in the steady window, so memory growth was not tested."]
    return lines


def serialisable(statistics):
    if isinstance(statistics, dict):
        return {k: serialisable(v) for k, v in statistics.items() if not k.startswith("_")}
    if isinstance(statistics, (list, tuple)):
        return [serialisable(v) for v in statistics]
    if isinstance(statistics, (set, frozenset)):
        return sorted(statistics)
    return statistics


def family_summary(families):
    return {n: {"mode": f["mode"], "reason": f["reason"], "passed": soak_check.family_passed(f["checks"]),
                "checks": f["checks"], "statistics": serialisable(f["statistics"])} for n, f in families.items()}


def verdict(passed, enforce, families):
    failed = [] if passed or not enforce else ["the soak checks"]
    failed += [n for n, f in families.items() if f["mode"] == "enforce" and not soak_check.family_passed(f["checks"])]
    return failed


def main(argv, environment):
    if len(argv) > 1 and argv[1] == "knee":
        knee_main(argv[2])
        return 0
    soak_dir, thresholds_file = argv[1:3]
    with open(thresholds_file) as handle:
        limits = json.load(handle)
    with open(os.path.join(soak_dir, "run.json")) as handle:
        run = json.load(handle)
    enforce = environment.get("SOAK_GATE", "report") == "enforce"
    rows = read_series(os.path.join(soak_dir, "series.tsv"))
    window = windows(run)
    steady, peak = client(soak_dir, "steady"), client(soak_dir, "peak")
    checks = hard_checks(rows, limits, run, steady, window)
    reported = reported_figures(rows, run, steady, peak, window)
    families = judge_families(soak_dir, limits, run, rows, window, steady, environment)
    passed = all(c["passed"] for c in checks)
    mode = "enforce" if enforce else "report"
    summary = {"passed": passed, "mode": mode, "run": run, "checks": checks, "reported": reported,
               "families": family_summary(families)}
    with open(os.path.join(soak_dir, "summary.json"), "w") as handle:
        json.dump(summary, handle, indent=1)
    lines = render(run, mode, checks, reported, families, reported_rows(reported, families))
    with open(os.path.join(soak_dir, "summary.md"), "w") as handle:
        handle.write("\n".join(lines) + "\n")
    print("\n".join(lines))
    failed = verdict(passed, enforce, families)
    if failed:
        sys.exit(f"The soak failed ({', '.join(failed)}); see the tables above.")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv, os.environ))
