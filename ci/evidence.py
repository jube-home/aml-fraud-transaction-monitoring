#!/usr/bin/env python3
"""Write the gate's evidence: what ran, what passed, and what ZAP found, as Markdown.

  evidence.py <results dir> <zap dir> [<soak dir>] [<journeys dir>] [<codeql dir>]

Reads the job results from NEEDS (the workflow's toJSON(needs)), every first-run.trx and retry-run.trx under the
results directory, every report-<pass>.json and coverage-<pass>.json under the zap directory (what each pass tested, and every alert type with whether it is gating and whether accepted.json explains it), and the soak's summary.md. The output goes to the run's job summary,
so the badge links to it, and to an artifact kept for 90 days.
"""

import glob
import json
import os
import re
import sys
import xml.etree.ElementTree as ET

NS = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}

results_dir, zap_dir = sys.argv[1:3]
soak_dir = sys.argv[3] if len(sys.argv) > 3 else ""
journeys_dir = sys.argv[4] if len(sys.argv) > 4 else ""
codeql_dir = sys.argv[5] if len(sys.argv) > 5 else ""
needs = json.loads(os.environ.get("NEEDS", "{}"))
server = os.environ.get("GITHUB_SERVER_URL", "")
repository = os.environ.get("GITHUB_REPOSITORY", "")
run_id = os.environ.get("GITHUB_RUN_ID", "")
sha = os.environ.get("GITHUB_SHA", "")[:12]
run_url = f"{server}/{repository}/actions/runs/{run_id}" if run_id else ""


def counters(trx):
    root = ET.parse(trx).getroot()
    node = root.find(".//t:ResultSummary/t:Counters", NS)
    return {k: int(node.get(k, 0)) for k in ("total", "passed", "failed", "notExecuted")} if node is not None else {}


def failed_names(trx):
    root = ET.parse(trx).getroot()
    names = {}
    for unit_test in root.findall(".//t:TestDefinitions/t:UnitTest", NS):
        method = unit_test.find("t:TestMethod", NS)
        if method is not None:
            names[unit_test.get("id")] = f"{method.get('className')}.{method.get('name')}"
    return sorted({names.get(r.get("testId"), "?") for r in root.findall(".//t:UnitTestResult", NS)
                   if r.get("outcome") == "Failed"})


lines = ["# Gate evidence", ""]
if run_url:
    lines += [f"Commit `{sha}`, run [{run_id}]({run_url}).", ""]

lines += ["## Jobs", "", "| Job | Result |", "| --- | --- |"]
for name, job in needs.items():
    result = job.get("result", "")
    mark = {"success": "passed", "skipped": "not needed", "failure": "FAILED", "cancelled": "CANCELLED"}.get(result, result)
    lines.append(f"| {name} | {mark} |")
lines.append("")

suites = {}
for trx in sorted(glob.glob(os.path.join(results_dir, "**", "first-run.trx"), recursive=True)):
    shard_dir = os.path.dirname(trx)
    match = re.match(r"(.+)-(\d+)$", os.path.basename(shard_dir))
    suite = match.group(1) if match else os.path.basename(shard_dir)
    entry = suites.setdefault(suite, {"shards": 0, "total": 0, "passed": 0, "failed_first": 0, "recovered": 0,
                                      "still_failed": [], "flaky": [], "skipped": 0})
    first = counters(trx)
    entry["shards"] += 1
    entry["total"] += first.get("total", 0)
    entry["passed"] += first.get("passed", 0)
    entry["skipped"] += first.get("notExecuted", 0)
    entry["failed_first"] += first.get("failed", 0)
    retry = os.path.join(shard_dir, "retry-run.trx")
    if os.path.exists(retry):
        still = failed_names(retry)
        entry["still_failed"] += still
        entry["flaky"] += sorted(set(failed_names(trx)) - set(still))
        entry["recovered"] += first.get("failed", 0) - len(still)

if suites:
    lines += ["## Tests", "",
              "| Suite | Shards | Tests | Passed first time | Failed then passed on retry | Failed | Skipped |",
              "| --- | --- | --- | --- | --- | --- | --- |"]
    for suite, e in sorted(suites.items()):
        lines.append(f"| {suite} | {e['shards']} | {e['total']} | {e['passed']} | {e['recovered']} | "
                     f"{len(e['still_failed'])} | {e['skipped']} |")
    lines.append("")
    for suite, e in sorted(suites.items()):
        for name in e["still_failed"][:50]:
            lines.append(f"- FAILED {suite}: `{name}`")
        for name in e["flaky"][:50]:
            lines.append(f"- FLAKY {suite}: `{name}` failed, then passed on the retry")
    lines.append("")
else:
    lines += ["## Tests", "", "No test results: the tests did not run in this gate.", ""]

# What ZAP tested and what it found, per pass: .github/zap/insight.py writes it, from the same rules gate.py fails on.
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".github", "zap"))
import insight  # noqa: E402

lines += insight.section(zap_dir, run_url)

soak_summary = os.path.join(soak_dir, "summary.md") if soak_dir else ""
if soak_summary and os.path.exists(soak_summary):
    lines += ["## Soak", "", open(soak_summary).read().strip(), ""]
elif soak_dir:
    lines += ["## Soak", "", "No soak summary: the soak did not run to its verdict in this gate.", ""]

journeys_summary = os.path.join(journeys_dir, "summary.md") if journeys_dir else ""
if journeys_summary and os.path.exists(journeys_summary):
    lines += ["## Journeys", "", open(journeys_summary).read().strip(), ""]
elif journeys_dir:
    lines += ["## Journeys", "", "No journeys summary: the journeys did not run to their end in this gate.", ""]

if codeql_dir:
    reports = sorted(glob.glob(os.path.join(codeql_dir, "**", "*.sarif"), recursive=True))
    if reports:
        left, suppressed = 0, {}
        for report in reports:
            with open(report, encoding="utf-8") as handle:
                left += sum(len(run.get("results") or []) for run in json.load(handle).get("runs", []))
        for register in glob.glob(os.path.join(codeql_dir, "**", "suppressed.json"), recursive=True):
            with open(register, encoding="utf-8") as handle:
                for item in json.load(handle):
                    suppressed[item["rule"]] = suppressed.get(item["rule"], 0) + 1
        lines += ["## CodeQL", "",
                  f"{left} finding(s) left after the filter and {sum(suppressed.values())} suppressed by a registered comment, "
                  f"in {len(reports)} report(s); the SARIF and the suppressed list are the `codeql-*` artifacts of this run.", ""]
        if suppressed:
            lines += ["| Suppressed rule | Comments |", "| --- | --- |"]
            lines += [f"| {rule} | {count} |" for rule, count in sorted(suppressed.items(), key=lambda kv: -kv[1])]
            lines.append("")
    else:
        lines += ["## CodeQL", "", "No CodeQL results: the analysis did not run to its end in this gate.", ""]

print("\n".join(lines))
