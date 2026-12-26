"""Synthetic soak runs for the judges' unit tests: one run shape, one calibration, fixture limits, seeded series."""

import csv
import json
import math
import os
import random
from datetime import datetime, timezone

RUN = {"rate": 100, "warmup_seconds": 240, "steady_seconds": 900, "peak_seconds": 180, "recovery_seconds": 120,
       "drain_seconds": 420, "heap_limit": "0x100000000", "nproc": 16, "memory_gb": 64, "pool_max": 100,
       "http_timeout_ms": 500, "pool_idle_lifetime_s": 300, "pin": "derived", "cpus": "0-15",
       "max_connections": 300, "drained": "2026-12-20T22:39:57"}

CALIBRATION = {"rate": 100, "warmup": 240, "steady": 900, "peak": 180, "recovery": 120, "drain": 420,
               "heap_limit": "0x100000000", "vcpu": 16, "memory_gb": 64, "pool_max": 100, "http_timeout_ms": 500,
               "pool_idle_lifetime_s": 300}

WINDOW = {"steady_from": "2026-12-20T22:11", "steady_to": "2026-12-20T22:26", "peak_to": "2026-12-20T22:29",
          "drained": "2026-12-20T22:39"}

LEAK_LIMITS = {"max_bytes_per_request_quiesced": 96, "max_drained_growth_bytes": 16e6, "max_slope_bytes_per_request": 96,
               "mk_z": 3.09, "max_median_shift_bytes": 6e6, "max_thread_growth": 10, "max_timer_growth": 10,
               "max_handle_growth": 20, "max_resp_client_growth": 2, "max_working_set_slope_bytes_per_minute": 15e6}

LATENCY_LIMITS = {"p50_ms": 3.0, "p95_ms": 5.0, "p99_ms": 7.0, "slow_ms": 6.0, "slow_fraction": 0.005,
                  "lag_p99_ms": 20.0, "degradation_slope_pct_per_min": 1.5, "degradation_z": 3.09,
                  "degradation_shift_pct": 15.0, "recovery_p95_ratio": 1.5, "recovery_p99_ratio": 1.5}

DROPS_LIMITS = {"reconcile_tolerance": 0, "min_sent_fraction": 0.995}

CONNECTION_LIMITS = {"max_slope_per_100k_requests": 5.0, "mk_z": 3.09, "max_third_shift_sessions": 5,
                     "connection_return_slack": 5, "max_busy_at_rest": 1, "idle_in_transaction_seconds": 10,
                     "max_saturation_fraction": 0.5, "budget_reserve": 10}


def thresholds(**sections):
    return {name: {"limits": limits, "github_confirmed": [1, 2, 3]} for name, limits in sections.items()}


def rng(seed):
    return random.Random(seed)


def memory_rows(seed=0, base=180e6, noise=0.25e6, per_request=0.0, step=None, spike=None, threads_c=0, restart_at=None,
                answered=None, machine="fedora", peak_step=0.0):
    random_source = rng(seed)
    labels = ["Z", "A"] + [f"S{i:02d}" for i in range(1, 16)] + ["B", "R", "C"]
    requests = {"Z": 0, "A": 0, "B": 90000, "R": 162000, "C": 162000}
    requests.update({f"S{i:02d}": 6000 * i for i in range(1, 16)})
    rows = []
    for label in labels:
        live = base + per_request * requests[label] + random_source.gauss(0, noise)
        if step and (label in ("B", "R", "C") or (label[0] == "S" and int(label[1:]) >= step[0])):
            live += step[1]
        if label in ("R", "C"):
            live += peak_step
        if spike and label == spike[0]:
            live += spike[1]
        pid = 100 if not restart_at or labels.index(label) < labels.index(restart_at) else 200
        row = {"label": label, "utc": "2026-12-20T22:00:00", "machine": machine, "pid": float(pid),
               "process_started_utc": "2026-12-20T21:00:00" if pid == 100 else "2026-12-20T22:20:00",
               "live_bytes": live, "gen2_bytes": live * 0.6, "loh_bytes": live * 0.05, "poh_bytes": 0.0,
               "fragmented_bytes": 1e6, "committed_bytes": live * 2, "working_set_bytes": live * 4, "private_bytes": live * 3,
               "thread_count": 82.0 + (threads_c if label == "C" else 0), "timer_count": 41.0, "open_handles": 312.0,
               "error": ""}
        if answered is not None and label[0] == "S" and int(label[1:]) > answered:
            row = {**row, "error": "timeout", "live_bytes": None}
        rows.append(row)
    return rows


def series_rows(clients=8.0, working_set_slope=0.0, seed=0):
    random_source = rng(seed)
    rows = []
    for minute in range(11, 27):
        bucket = f"2026-12-20T22:{minute:02d}"
        rows.append({"bucket": bucket, "source": "RespMetric", "instance": "fedora", "subject": "", "metric": "connected_clients",
                     "kind": "level", "value": clients})
        rows.append({"bucket": bucket, "source": "DotNetRuntimeMetric", "instance": "fedora", "subject": "",
                     "metric": "working_set_bytes", "kind": "level",
                     "value": 1.2e9 + working_set_slope * (minute - 11) + random_source.gauss(0, 5e6)})
    return rows


PHASE_SECONDS = (("warmup", 240), ("steady", 900), ("peak", 180), ("recovery", 120))
ORIGIN = 1.7e9


def latency_data(seed=0, rate=5, drift_pct=0.0, step=None, recovery_factor=1.0, slow_minute=None, endpoints=("invoke",),
                 lag_ms=0.0, throttled=0, probe_slow=0, tail_factor=1.0, outcomes=None):
    random_source = rng(seed)
    samples, start, probe_times = {}, ORIGIN, []
    for phase, seconds in PHASE_SECONDS:
        rows = []
        for endpoint in endpoints:
            for i in range(int(seconds * rate)):
                t = start + i / rate
                minute = int((t - start) // 60)
                ms = 2.0 * math.exp(random_source.gauss(0, 0.35))
                if ms > 3.0:
                    ms *= tail_factor
                if phase == "steady":
                    ms *= 1 + drift_pct / 100.0 * minute
                    if step and minute >= step:
                        ms *= 1.8
                    if slow_minute is not None and minute == slow_minute:
                        ms *= 3
                if phase == "peak":
                    ms *= 3
                if phase == "recovery":
                    ms *= recovery_factor
                outcome = "ok"
                if outcomes and phase in outcomes and random_source.random() < outcomes[phase][1]:
                    outcome = outcomes[phase][0]
                    ms = 500.0
                rows.append({"t": t, "ms": ms, "lag": lag_ms, "endpoint": endpoint, "outcome": outcome})
        if phase == "steady" and probe_slow:
            for k in range(17):
                p = start + 50 + k * 50
                probe_times.append(p)
                rows += [{"t": p + 0.1 * j, "ms": 500.0, "lag": lag_ms, "endpoint": endpoints[0], "outcome": "ok"}
                         for j in range(probe_slow)]
        samples[phase] = rows
        start += seconds
    return {"samples": samples, "throttled": {p: throttled if p in ("steady", "recovery") else 0 for p, _ in PHASE_SECONDS},
            "probe_times": probe_times, "found": True}


def iso(seconds):
    return datetime.fromtimestamp(seconds, timezone.utc).strftime("%Y-%m-%dT%H:%M:%S")


def write_soak_dir(directory, seed=0, rate=5, memory=True, connections=True, ledger=True, summary=True, recovery=True,
                   outcomes=None):
    data = latency_data(seed=seed, rate=rate, outcomes=outcomes)
    bounds, start = {}, ORIGIN
    for phase, seconds in PHASE_SECONDS:
        bounds[phase] = (start, start + seconds)
        start += seconds
    for phase, rows in data["samples"].items():
        if phase == "recovery" and not recovery:
            continue
        os.makedirs(os.path.join(directory, phase), exist_ok=True)
        with open(os.path.join(directory, phase, "ResponseTimeSample.csv"), "w", newline="") as handle:
            writer = csv.writer(handle)
            writer.writerow(["Timestamp", "TxnId", "AccountId", "ResponseMs", "ImplicitAsyncTimedOut", "Outcome", "StatusCode",
                             "ScheduleLagMs", "Endpoint", "Phase"])
            for i, row in enumerate(rows):
                writer.writerow([iso(row["t"]) + f".{int(row['t'] * 1e7) % 10000000:07d}+00:00", i, 1000 + i, row["ms"], "False",
                                 row["outcome"], 200, row["lag"], row["endpoint"], phase])
        with open(os.path.join(directory, phase, "load.log"), "w") as handle:
            handle.write(f"Dispatched: {len(rows)}\nSucceeded: {len(rows)}\nErrors: 0\nImplicit timeouts: 0\n")
    ended = bounds["recovery"][1]
    run = {**RUN, "rate": rate, "peak_rate": 3 * rate, "nproc": 8, "memory_gb": 32, "started": iso(ORIGIN),
           "steady_started": iso(bounds["steady"][0]), "steady_ended": iso(bounds["steady"][1]),
           "peak_ended": iso(bounds["peak"][1]), "drained": iso(ended + 420), "commit": "abc123", "runner": "sengi"}
    with open(os.path.join(directory, "run.json"), "w") as handle:
        json.dump(run, handle)
    if memory:
        rows = memory_rows()
        times = {"Z": ORIGIN - 10, "A": bounds["warmup"][1] + 10, "B": bounds["steady"][1] + 10, "R": ended + 10, "C": ended + 420}
        times.update({f"S{i:02d}": bounds["steady"][0] + 45 + 60 * (i - 1) for i in range(1, 16)})
        with open(os.path.join(directory, "memory.tsv"), "w") as handle:
            handle.write("label\tutc\tmachine\tpid\tprocess_started_utc\tlive_bytes\tworking_set_bytes\tgen2_bytes\tloh_bytes\t"
                         "committed_bytes\tprivate_bytes\tthread_count\ttimer_count\topen_handles\terror\n")
            for r in rows:
                handle.write("\t".join(str(x) for x in (r["label"], iso(times[r["label"]]) + "Z", r["machine"], r["pid"],
                                                       r["process_started_utc"], r["live_bytes"], r["working_set_bytes"],
                                                       r["gen2_bytes"], r["loh_bytes"], r["committed_bytes"], r["private_bytes"],
                                                       r["thread_count"], r["timer_count"], r["open_handles"], "")) + "\n")
    if connections:
        with open(os.path.join(directory, "connections.tsv"), "w") as handle:
            handle.write("label\tphase\tutc\tapplication_name\tstate\tsessions\toldest_state_age_s\toldest_xact_age_s\tlock_waiters\n")
            for k in range(0, int(ended + 420 - ORIGIN), 10):
                moment = iso(ORIGIN + k) + "Z"
                label = "Z" if k == 0 else ""
                handle.write(f"{label}\twarmup\t{moment}\tjube-app-soak\tidle\t{6 + k % 3}\t1.0\t0.0\t0\n")
                handle.write(f"{label}\twarmup\t{moment}\tjube-app-soak\tactive\t{1 + k % 2}\t0.1\t0.0\t0\n")
            handle.write("\tdrain\t" + iso(ORIGIN) + "Z\tjube-soak-sampler\tactive\t1\t0.0\t0.0\t0\n")
        with open(os.path.join(directory, "extra.tsv"), "w") as handle:
            handle.write("bucket\tmetric\tvalue\n2026-12-20T22:11\tpool_busy\t3\n2026-12-20T22:12\tpool_busy\t4\n")
    if ledger:
        total = sum(len(rows) for rows in data["samples"].values())
        with open(os.path.join(directory, "ledger.json"), "w") as handle:
            json.dump({"seen_by_status": {"200": total}, "counted": total, "processed": total, "archived": total,
                       "queue_dropped": {"x": 0}, "archive_wal_pending_end": 0}, handle)
    if summary:
        with open(os.path.join(directory, "summary.json"), "w") as handle:
            json.dump({"passed": True, "mode": "report", "run": run, "checks": [{"check": "server_bad", "passed": True, "detail": "none"}],
                       "reported": {"nominal_rate": rate},
                       "families": {"latency": {"mode": "report", "reason": "not calibrated", "passed": True,
                                                "checks": [{"check": "latency_p99", "passed": True, "limit": 7.0}],
                                                "statistics": {"limits": {"p99_ms": 7.0}}}}}, handle)
    return directory
