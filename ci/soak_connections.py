#!/usr/bin/env python3
"""The soak's database-connection judge: sessions seen from outside, by application name, and the pool's own gauges.

Input, read by read():
  <soak dir>/connections.tsv   header row and tab separated columns
                                 label phase utc application_name state sessions oldest_state_age_s oldest_xact_age_s lock_waiters
                               one row per application name and state per sample (pg_stat_activity, every ten seconds, label
                               empty) and the same rows at each checkpoint (label Z, A, S01.., B, R, C); phase is warmup,
                               steady, peak, recovery or drain; rows of application_name jube-soak-sampler are the sampler
                               itself and are never counted
  <soak dir>/extra.tsv         header row and columns bucket metric value, bucket the minute (YYYY-MM-DDTHH:MM, UTC),
                               metric busy_connections or idle_connections (the pool's own gauges)
  run.json                     pool_max, pool_idle_lifetime_s, max_connections, superuser_reserved_connections (default 3),
                               pools [{"application_name": ..., "processes": n, "max_pool_size": n}], drained (local minute)

Checks (per application name; limits from ci/soak-thresholds.json, `connections` section):
  conn_slope               sessions over steady: Theil-Sen per 100,000 completed requests, Mann-Kendall z, last third
                           against first third median, all three above limits
  conn_return              sessions at C against sessions at Z plus connection_return_slack
  conn_held_at_rest        the pool's busy connections in the last two whole minutes of the drain, and any session idle
                           in Postgres for longer than the idle lifetime plus 30 seconds at C
  conn_idle_in_transaction highest transaction age of a session idle in a transaction after the warm-up
  conn_saturation          most sessions in any sample against pool_max, and a lock wait that lasts
  conn_budget              the pools can ask for no more than max_connections minus the superuser reserve
"""

import csv
import os

import soak_check
from soak_stats import mann_kendall_z, median, theil_sen

FAMILY = "connections"
SAMPLER = "jube-soak-sampler"
MIN_STEADY_SAMPLES = 30
MAX_GAP_SECONDS = 60.0
STALE_IDLE_MARGIN_SECONDS = 30.0
SUSTAINED_LOCK_SAMPLES = 3
REQUESTS_UNIT = 100000.0
JUDGED_PHASES = ("steady", "recovery", "drain")

STATISTICS = (
    ("slope_per_100k_requests", 5, "portable"), ("third_shift_sessions", 5, "portable"),
    ("return_slack_sessions", 5, "portable"), ("busy_at_rest", 1, "portable"),
    ("idle_in_transaction_seconds", 5, "portable"), ("saturation_fraction", 0.05, "portable"),
)


def number(text):
    try:
        return float(text)
    except ValueError:
        return 0.0


def read_connections(path):
    rows = []
    with open(path, newline="") as handle:
        for r in csv.DictReader(handle, delimiter="\t"):
            if (r.get("application_name") or "") == SAMPLER:
                continue
            rows.append({"label": r.get("label") or "", "phase": r.get("phase") or "",
                         "t": soak_check.parse_utc(r["utc"]), "app": r.get("application_name") or "", "state": r.get("state") or "",
                         "sessions": number(r.get("sessions") or ""), "state_age": number(r.get("oldest_state_age_s") or ""),
                         "xact_age": number(r.get("oldest_xact_age_s") or ""), "waiters": number(r.get("lock_waiters") or "")})
    return rows


def read_extra(path):
    if not os.path.exists(path):
        return []
    with open(path, newline="") as handle:
        return [{"bucket": r["bucket"], "metric": r["metric"], "value": number(r["value"])}
                for r in csv.DictReader(handle, delimiter="\t")]


def read(soak_dir, completed):
    path = os.path.join(soak_dir, "connections.tsv")
    return {"rows": read_connections(path) if os.path.exists(path) else None,
            "extra": read_extra(os.path.join(soak_dir, "extra.tsv")), "completed": completed}


def per_sample(rows, app, phase=None, labelled=False):
    samples = {}
    for r in rows:
        if r["app"] == app and (phase is None or r["phase"] == phase) and bool(r["label"]) == labelled:
            samples.setdefault(r["t"], []).append(r)
    return [(t, samples[t]) for t in sorted(samples)]


def app_statistics(rows, app, run, completed):
    steady = per_sample(rows, app, "steady")
    times = [t for t, _ in steady]
    sessions = [sum(r["sessions"] for r in group) for _, group in steady]
    gaps = [b - a for a, b in zip(times, times[1:])]
    third = max(1, len(sessions) // 3)
    duration = (times[-1] - times[0]) if len(times) > 1 else 0
    per_second = completed / run["steady_seconds"] if completed and run.get("steady_seconds") else None
    slope = theil_sen([(t - times[0], s) for t, s in zip(times, sessions)]) if len(times) > 1 else None
    snapshot = {}
    for label in ("Z", "C"):
        snapshot[label] = sum(r["sessions"] for r in rows if r["app"] == app and r["label"] == label)
    idle_xact = [r["xact_age"] for r in rows if r["app"] == app and r["phase"] in JUDGED_PHASES
                 and r["state"] == "idle in transaction"]
    idle_at_c = [r["state_age"] for r in rows if r["app"] == app and r["label"] == "C" and r["state"] == "idle"]
    every = per_sample(rows, app)
    waiters = [sum(r["waiters"] for r in group) for _, group in steady]
    return {"steady_samples": len(sessions), "max_gap_seconds": max(gaps) if gaps else None,
            "slope_per_100k_requests": None if slope is None or not per_second else slope / per_second * REQUESTS_UNIT,
            "z": mann_kendall_z(sessions) if len(sessions) >= 3 else None,
            "third_shift": median(sessions[-third:]) - median(sessions[:third]) if sessions else None,
            "sessions_series": sessions[::max(1, len(sessions) // 30)], "duration_seconds": duration,
            "z_sessions": snapshot["Z"], "c_sessions": snapshot["C"], "has_z": any(r["label"] == "Z" for r in rows if r["app"] == app),
            "has_c": any(r["label"] == "C" for r in rows if r["app"] == app),
            "oldest_idle_at_c": max(idle_at_c) if idle_at_c else 0,
            "idle_in_transaction_seconds": max(idle_xact) if idle_xact else 0,
            "max_sessions": max((sum(r["sessions"] for r in group) for _, group in every), default=0),
            "lock_wait_run": longest_run(waiters)}


def longest_run(values):
    best = current = 0
    for v in values:
        current = current + 1 if v > 0 else 0
        best = max(best, current)
    return best


def pool_busy_at_rest(extra, run):
    drained = (run.get("drained") or "")[:16]
    busy = sorted((r["bucket"], r["value"]) for r in extra if r["metric"] == "busy_connections"
                  and (not drained or r["bucket"] < drained))
    last_two = [v for _, v in busy[-2:]]
    return max(last_two) if len(last_two) == 2 else None


def budget(run):
    pools = run.get("pools")
    if not pools or run.get("max_connections") is None:
        return None
    asked = sum(p.get("processes", 1) * p["max_pool_size"] for p in pools)
    return {"asked": asked, "available": run["max_connections"] - run.get("superuser_reserved_connections", 3)}


def statistics_for(data, run):
    if data["rows"] is None:
        return {"missing": "no connections.tsv: the session sampler did not run"}
    apps = sorted({r["app"] for r in data["rows"]})
    if not apps:
        return {"missing": "connections.tsv has no rows"}
    return {"missing": None, "apps": {a: app_statistics(data["rows"], a, run, data["completed"]) for a in apps},
            "pool_busy_at_rest": pool_busy_at_rest(data["extra"], run), "budget": budget(run)}


def gapped(s):
    if s["steady_samples"] < MIN_STEADY_SAMPLES:
        return f"{s['steady_samples']} steady samples, {MIN_STEADY_SAMPLES} needed"
    if s["max_gap_seconds"] is not None and s["max_gap_seconds"] > MAX_GAP_SECONDS:
        return f"a gap of {s['max_gap_seconds']:.0f} seconds in the samples"
    return None


def slope_check(app, s, limits):
    name = "conn_slope"
    reason = gapped(s)
    if reason:
        return soak_check.unjudged(FAMILY, name, reason, app)
    detail = (f"{s['slope_per_100k_requests']:+.2f} sessions per 100,000 requests, Mann-Kendall z {s['z']:.2f}, last third "
              f"against first third {s['third_shift']:+.1f}")
    keys = ("max_slope_per_100k_requests", "mk_z", "max_third_shift_sessions")
    if soak_check.missing_limits(limits, *keys):
        return soak_check.unjudged(FAMILY, name, f"no limit calibrated; {detail}", app)
    failed = s["slope_per_100k_requests"] > limits[keys[0]] and s["z"] > limits[keys[1]] and s["third_shift"] > limits[keys[2]]
    return soak_check.make(FAMILY, name, not failed, detail + f" (limits {limits[keys[0]]:g}, z {limits[keys[1]]:g}, "
                           f"{limits[keys[2]]:g})", app, s["sessions_series"], None, limits[keys[0]])


def return_check(app, s, limits):
    if not (s["has_z"] and s["has_c"]):
        return soak_check.unjudged(FAMILY, "conn_return", "no session snapshot at Z or at C", app)
    detail = f"{s['c_sessions']:g} sessions after the drain against {s['z_sessions']:g} before the load"
    slack = limits.get("connection_return_slack")
    if slack is None:
        return soak_check.unjudged(FAMILY, "conn_return", f"no limit calibrated; {detail}", app)
    return soak_check.make(FAMILY, "conn_return", s["c_sessions"] <= s["z_sessions"] + slack,
                           detail + f" (slack {slack:g})", app, limit=slack)


def held_check(app, s, stats, run, limits):
    busy = stats["pool_busy_at_rest"]
    lifetime = run.get("pool_idle_lifetime_s")
    if busy is None or lifetime is None:
        return soak_check.unjudged(FAMILY, "conn_held_at_rest", "no pool gauges for the end of the drain, or no idle lifetime", app)
    stale = s["oldest_idle_at_c"] > lifetime + STALE_IDLE_MARGIN_SECONDS
    detail = (f"pool busy {busy:g} in the last two whole drain minutes; oldest idle session at C "
              f"{s['oldest_idle_at_c']:.0f} s (idle lifetime {lifetime:g} s)")
    limit = limits.get("max_busy_at_rest")
    if limit is None:
        return soak_check.unjudged(FAMILY, "conn_held_at_rest", f"no limit calibrated; {detail}", app)
    return soak_check.make(FAMILY, "conn_held_at_rest", busy <= limit and not stale, detail + f" (limit {limit:g})", app, limit=limit)


def idle_xact_check(app, s, limits):
    detail = f"highest transaction age idle in a transaction {s['idle_in_transaction_seconds']:.0f} s"
    limit = limits.get("idle_in_transaction_seconds")
    if limit is None:
        return soak_check.unjudged(FAMILY, "conn_idle_in_transaction", f"no limit calibrated; {detail}", app)
    return soak_check.make(FAMILY, "conn_idle_in_transaction", s["idle_in_transaction_seconds"] <= limit,
                           detail + f" (limit {limit:g} s)", app, limit=limit)


def saturation_check(app, s, run, limits):
    reason = gapped(s)
    if reason:
        return soak_check.unjudged(FAMILY, "conn_saturation", reason, app)
    pool = run.get("pool_max")
    if not pool:
        return soak_check.unjudged(FAMILY, "conn_saturation", "no pool_max in run.json", app)
    fraction = s["max_sessions"] / pool
    detail = f"{s['max_sessions']:g} sessions at most of a pool of {pool} ({fraction:.0%}); longest lock wait {s['lock_wait_run']} samples"
    limit = limits.get("max_saturation_fraction")
    if limit is None:
        return soak_check.unjudged(FAMILY, "conn_saturation", f"no limit calibrated; {detail}", app)
    failed = fraction > limit or s["lock_wait_run"] >= SUSTAINED_LOCK_SAMPLES
    return soak_check.make(FAMILY, "conn_saturation", not failed, detail + f" (limit {limit:.0%})", app, limit=limit)


def budget_check(stats, limits):
    b = stats["budget"]
    if b is None:
        return soak_check.unjudged(FAMILY, "conn_budget", "no pools or max_connections in run.json")
    reserve = limits.get("budget_reserve")
    detail = f"pools can ask for {b['asked']} sessions against {b['available']} available"
    if reserve is None:
        return soak_check.unjudged(FAMILY, "conn_budget", f"no limit calibrated; {detail}")
    return soak_check.make(FAMILY, "conn_budget", b["asked"] + reserve <= b["available"],
                           detail + f" (reserve {reserve:g})", limit=reserve)


def judge(stats, thresholds, run, calibration):
    if stats["missing"]:
        return soak_check.inputs_missing(FAMILY, stats["missing"])
    section = thresholds.get(FAMILY) or {}
    limits = section.get("limits") or {}
    checks = []
    for app, s in stats["apps"].items():
        checks += [slope_check(app, s, limits), return_check(app, s, limits), held_check(app, s, stats, run, limits),
                   idle_xact_check(app, s, limits), saturation_check(app, s, run, limits)]
    checks.append(budget_check(stats, limits))
    return soak_check.apply_reason(checks, soak_check.family_reason(section, run, calibration))


def reported(stats):
    rows = []
    for app, s in stats.get("apps", {}).items():
        rows.append((f"{app} sessions at most", f"{s['max_sessions']:g}", "the pool's ceiling is in conn_saturation"))
    return rows


def render(checks):
    return soak_check.render(checks)
