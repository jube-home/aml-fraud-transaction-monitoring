#!/usr/bin/env python3
"""What every soak judge shares: the check record, the calibration and shape guard, time parsing. Pure, standard library only.

A check is {check, family, passed, judged, detail, subject, series, samples, limit}. A check that could not be judged has
judged False and passed False, so it prints NOT JUDGED under report and fails the gate under enforce.
"""

from datetime import datetime, timezone

NOT_CALIBRATED = "not calibrated under the pinned runner"

SHAPE_FIELDS = (
    ("rate", "rate"), ("warmup", "warmup_seconds"), ("steady", "steady_seconds"), ("peak", "peak_seconds"),
    ("recovery", "recovery_seconds"), ("drain", "drain_seconds"), ("heap_limit", "heap_limit"), ("vcpu", "nproc"),
    ("memory_gb", "memory_gb"), ("pool_max", "pool_max"), ("http_timeout_ms", "http_timeout_ms"),
    ("pool_idle_lifetime_s", "pool_idle_lifetime_s"),
)


def make(family, name, passed, detail, subject=None, series=None, samples=None, limit=None):
    return {"check": name, "family": family, "passed": bool(passed), "judged": True, "detail": detail,
            "subject": subject, "series": series, "samples": samples, "limit": limit}


def unjudged(family, name, reason, subject=None, series=None, samples=None):
    return {"check": name, "family": family, "passed": False, "judged": False, "detail": f"not judged: {reason}",
            "subject": subject, "series": series, "samples": samples, "limit": None}


def missing_limits(limits, *keys):
    return [key for key in keys if limits.get(key) is None]


def shape_mismatch(run, calibration):
    for calibrated_key, run_key in SHAPE_FIELDS:
        if calibrated_key not in calibration:
            continue
        if run.get(run_key) != calibration[calibrated_key]:
            return f"calibrated for {calibrated_key} {calibration[calibrated_key]}, this run has {run.get(run_key)}"
    return None


def unpinned(run):
    if run.get("pin") == "unpinned":
        return "this run was not pinned to the runner's processors"
    if run.get("cpus") == "all" and run.get("pin") != "github":
        return "this run was not pinned to the runner's processors"
    return None


def family_reason(section, run, calibration):
    limits = (section or {}).get("limits") or {}
    if not calibration or not limits or all(value is None for value in limits.values()):
        return NOT_CALIBRATED
    return shape_mismatch(run, calibration) or unpinned(run)


def apply_reason(checks, reason):
    if not reason:
        return checks
    return [{**c, "passed": False, "judged": False,
             "detail": f"not judged: {reason}; measured: {c['detail'].removeprefix('not judged: ').removeprefix('no limit calibrated; ')}"} for c in checks]


def inputs_missing(family, reason):
    return [unjudged(family, f"{family}_inputs", reason)]


def mode_reason(section, calibration, required_confirmed):
    limits = (section or {}).get("limits") or {}
    if not calibration or not limits or all(value is None for value in limits.values()):
        return NOT_CALIBRATED
    confirmed = len((section or {}).get("github_confirmed") or [])
    if confirmed < required_confirmed:
        return f"{confirmed} of {required_confirmed} GitHub runs confirmed"
    return "the repository variable says so"


def parse_utc(text):
    moment = datetime.fromisoformat(text.strip().replace("Z", "+00:00"))
    if moment.tzinfo is None:
        moment = moment.replace(tzinfo=timezone.utc)
    return moment.timestamp()


def render(checks):
    lines = ["| Check | Subject | Result | Detail |", "| --- | --- | --- | --- |"]
    for c in checks:
        result = "passed" if c["passed"] else ("FAILED" if c["judged"] else "NOT JUDGED")
        lines.append(f"| {c['check']} | {c['subject'] or ''} | {result} | {c['detail']} |")
    return lines


def family_passed(checks):
    return all(c["passed"] for c in checks)
