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

Reported, not judged (phase 2 compares them against master at the same moment): latency percentiles at the nominal
rate, achieved rates, heap and working set slope over steady, generation 2 collections.

Writes summary.json and summary.md beside the inputs. Exits 1 on a failed check only when SOAK_GATE=enforce.
"""

import csv
import json
import os
import statistics
import sys


def knee_main(soak_dir):
    """Judge the knee steps so far; exit 1 (stop stepping) once the latest step no longer keeps up."""
    steps = []
    for name in sorted(os.listdir(soak_dir)):
        if not name.startswith("knee-"):
            continue
        rate = int(name.split("-", 1)[1])
        step_dir = os.path.join(soak_dir, name)
        figures = {"Dispatched": 0, "Succeeded": 0, "Errors": 0}
        for line in open(os.path.join(step_dir, "load.log")):
            label, _, rest = line.partition(":")
            if label.strip() in figures and rest.split():
                figures[label.strip()] = int(rest.split()[0])
        throttled = sum(int(float(r.get("ThrottledTicks") or 0))
                        for r in csv.DictReader(open(os.path.join(step_dir, "WriteLinesTpsSnapshot.txt"))))
        times = sorted(float(r["ResponseMs"]) for r in csv.DictReader(open(os.path.join(step_dir, "ResponseTimeSample.csv"))))
        p95 = times[int(0.95 * (len(times) - 1))] if times else float("inf")
        steps.append({"rate": rate, "offered": figures["Dispatched"], "succeeded": figures["Succeeded"],
                      "errors": figures["Errors"], "throttled": throttled, "p95": p95})
    steps.sort(key=lambda s: s["rate"])
    floor_p95 = steps[0]["p95"] if steps else 0
    lines = ["| Rate | Completed | Errors | Throttled ticks | p95 ms | Keeps up |", "| --- | --- | --- | --- | --- | --- |"]
    knee = None
    for step in steps:
        keeps_up = (step["offered"] and step["succeeded"] >= 0.995 * step["offered"] and step["errors"] == 0
                    and step["throttled"] == 0 and step["p95"] <= 3 * floor_p95)
        step["keeps_up"] = keeps_up
        if keeps_up:
            knee = step["rate"]
        lines.append(f"| {step['rate']} | {step['succeeded']} of {step['offered']} | {step['errors']} | "
                     f"{step['throttled']} | {step['p95']:.1f} | {'yes' if keeps_up else 'NO'} |")
    lines.append("")
    lines.append(f"Knee: {knee} requests a second; recommended SOAK_RATE {knee // 2 if knee else 'none'} (half the knee)."
                 if knee else "No step kept up: the lowest rate is already past the knee.")
    print("\n".join(lines))
    if steps and not steps[-1]["keeps_up"]:
        sys.exit(1)

if len(sys.argv) > 1 and sys.argv[1] == "knee":
    knee_main(sys.argv[2])
    sys.exit(0)

soak_dir, thresholds_file = sys.argv[1:3]
with open(thresholds_file) as handle:
    limits = json.load(handle)
with open(os.path.join(soak_dir, "run.json")) as handle:
    run = json.load(handle)
enforce = os.environ.get("SOAK_GATE", "report") == "enforce"

rows = []
with open(os.path.join(soak_dir, "series.tsv")) as handle:
    for line in handle:
        parts = line.rstrip("\n").split("\t")
        if len(parts) != 8:
            continue
        bucket, source, instance, subject, metric, kind, value, n = parts
        try:
            rows.append({"bucket": bucket, "source": source, "subject": subject, "metric": metric, "kind": kind,
                         "value": float(value)})
        except ValueError:
            continue


def minute(timestamp):
    return timestamp[:16]


steady_from, steady_to = minute(run["steady_started"]), minute(run["steady_ended"])
peak_to, drained = minute(run["peak_ended"]), minute(run["drained"])


def in_window(bucket, start, end):
    return start <= bucket <= end


def client(phase):
    summary = {"dispatched": 0, "succeeded": 0, "errors": 0, "implicit_timeouts": 0, "throttled_ticks": 0,
               "response_ms": []}
    log = os.path.join(soak_dir, phase, "load.log")
    if os.path.exists(log):
        for line in open(log):
            label, _, rest = line.partition(":")
            words = rest.split()
            if not words:
                continue
            key = {"Dispatched": "dispatched", "Succeeded": "succeeded", "Errors": "errors",
                   "Implicit timeouts": "implicit_timeouts"}.get(label.strip())
            if key:
                summary[key] = int(words[0])
    snapshot = os.path.join(soak_dir, phase, "WriteLinesTpsSnapshot.txt")
    if os.path.exists(snapshot):
        for record in csv.DictReader(open(snapshot)):
            summary["throttled_ticks"] += int(float(record.get("ThrottledTicks") or 0))
    sample = os.path.join(soak_dir, phase, "ResponseTimeSample.csv")
    if os.path.exists(sample):
        summary["response_ms"] = [float(r["ResponseMs"]) for r in csv.DictReader(open(sample))]
    return summary


def percentile(values, fraction):
    if not values:
        return None
    ordered = sorted(values)
    return ordered[min(len(ordered) - 1, int(round(fraction * (len(ordered) - 1))))]


def theil_sen(points):
    slopes = [(y2 - y1) / (x2 - x1) for i, (x1, y1) in enumerate(points) for x2, y2 in points[i + 1:] if x2 != x1]
    return statistics.median(slopes) if slopes else None


steady, peak = client("steady"), client("peak")
checks = []


def check(name, passed, detail):
    checks.append({"check": name, "passed": bool(passed), "detail": detail})


ignored = set(limits.get("ignore_bad", []))
ignored_subjects = set(limits.get("ignore_bad_subjects", {}))
bad = {}
for row in rows:
    if row["kind"] == "bad" and row["metric"] not in ignored and row["subject"] not in ignored_subjects \
            and row["value"] > 0 \
            and (in_window(row["bucket"], steady_from, steady_to) or row["bucket"] > peak_to):
        key = f"{row['source']} {row['subject']} {row['metric']}".replace("  ", " ")
        bad[key] = bad.get(key, 0) + row["value"]
check("server_bad", not bad, "none" if not bad else "; ".join(f"{k} = {v:g}" for k, v in sorted(bad.items())[:20]))

check("client_errors", steady["errors"] == 0, f"{steady['errors']} errors of {steady['dispatched']} dispatched")

offered = run["rate"] * run["steady_seconds"]
completed_fraction = steady["succeeded"] / offered if offered else 0
check("throughput_floor", completed_fraction >= limits["min_completed_fraction"],
      f"{steady['succeeded']} of {offered} offered completed ({completed_fraction:.2%}, floor "
      f"{limits['min_completed_fraction']:.1%})")

check("throttling", steady["throttled_ticks"] == 0, f"{steady['throttled_ticks']} throttled ticks")

timeout_fraction = steady["implicit_timeouts"] / steady["succeeded"] if steady["succeeded"] else 0
check("implicit_timeouts", timeout_fraction <= limits["max_implicit_timeout_fraction"],
      f"{steady['implicit_timeouts']} ({timeout_fraction:.3%}, limit {limits['max_implicit_timeout_fraction']:.2%})")

queues = {}
for row in rows:
    if row["kind"] == "level" and row["metric"] in limits["queue_metrics"]:
        key = (row["source"], row["subject"], row["metric"])
        queues.setdefault(key, []).append((row["bucket"], row["value"]))
grown = []
for (source, subject, metric), series in queues.items():
    series.sort()
    opening = [v for b, v in series if b >= steady_from]
    closing = [v for b, v in series if b >= drained]
    if opening and closing and closing[-1] > opening[0] + limits["drain_slack"]:
        grown.append(f"{source} {subject} {metric}: {opening[0]:g} -> {closing[-1]:g}".replace("  ", " "))
check("queues_drain", not grown, "all back to their opening depth" if not grown else "; ".join(grown[:20]))

check("idle_in_transaction", run["idle_in_transaction_over_60s"] == 0,
      f"{run['idle_in_transaction_over_60s']} sessions idle in a transaction for over 60 seconds")

busiest = max(run["sessions_at_steady_end"], run["sessions_at_peak_end"])
ceiling = limits["max_connection_fraction"] * run["max_connections"]
check("connections", busiest < ceiling, f"{busiest} sessions at most, ceiling {ceiling:.0f} of {run['max_connections']}")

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
                    if r["metric"] == metric and in_window(r["bucket"], steady_from, steady_to))
    slope = theil_sen([(i, v) for i, (_, v) in enumerate(series)])
    reported[f"{metric}_slope_per_minute_mb"] = round(slope / 1e6, 2) if slope is not None else None
gen2 = [r["value"] for r in rows if r["metric"] == "gen2_per_min" and in_window(r["bucket"], steady_from, steady_to)]
reported["gen2_collections_in_steady"] = round(sum(gen2), 1) if gen2 else None

passed = all(c["passed"] for c in checks)
summary = {"passed": passed, "mode": "enforce" if enforce else "report", "run": run, "checks": checks,
           "reported": reported}
with open(os.path.join(soak_dir, "summary.json"), "w") as handle:
    json.dump(summary, handle, indent=1)

lines = [f"Soak at {run['rate']} requests a second for {run['steady_seconds'] // 60} steady minutes, "
         f"peak at three times that, drain {run['drain_seconds'] // 60} minutes; gate mode {summary['mode']}.", "",
         "| Check | Result | Detail |", "| --- | --- | --- |"]
lines += [f"| {c['check']} | {'passed' if c['passed'] else 'FAILED'} | {c['detail']} |" for c in checks]
lines += ["", "| Reported (not judged yet) | Value |", "| --- | --- |"]
lines += [f"| {k} | {'' if v is None else v} |" for k, v in reported.items()]
if reported["gen2_collections_in_steady"] in (None, 0):
    lines += ["", "No generation 2 collection happened in the steady window, so memory growth was not tested."]
with open(os.path.join(soak_dir, "summary.md"), "w") as handle:
    handle.write("\n".join(lines) + "\n")
print("\n".join(lines))

if not passed and enforce:
    sys.exit("The soak failed; see the table above.")
