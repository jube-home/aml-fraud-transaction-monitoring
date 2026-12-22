#!/usr/bin/env python3
"""Fail the build on what CodeQL found and accepted.json does not explain.

  gate.py <accepted.json> <directory of .sarif files>

An alert fails when its rule carries a security severity of 7.0 (high) or above, or its level is error. With
CODEQL_FAIL_LEVEL=warning an alert of level warning fails as well; otherwise warnings are listed and counted. An accepted
entry is for a demonstrated false positive only: rule, a regular expression over the file path (path), the reason,
and a review_by date after which it stops matching. A directory with no SARIF file fails, because an analysis that
wrote nothing has not shown that there is nothing to find.
"""
import datetime
import json
import os
import pathlib
import re
import sys

HIGH = 7.0


def rules_of(run):
    components = [run["tool"]["driver"], *run["tool"].get("extensions", [])]
    return {rule["id"]: rule for component in components for rule in component.get("rules", [])}


def alerts(sarif):
    for run in sarif.get("runs", []):
        rules = rules_of(run)
        for result in run.get("results", []):
            rule_id = result.get("ruleId") or result.get("rule", {}).get("id", "")
            rule = rules.get(rule_id, {})
            severity = float(rule.get("properties", {}).get("security-severity", 0))
            level = result.get("level") or rule.get("defaultConfiguration", {}).get("level", "warning")
            location = (result.get("locations") or [{}])[0].get("physicalLocation", {})
            path = location.get("artifactLocation", {}).get("uri", "")
            line = location.get("region", {}).get("startLine", 0)
            yield rule_id, path, line, level, severity, result.get("message", {}).get("text", "")


def explained(entries, rule_id, path, today):
    return any(entry["rule"] == rule_id and re.search(entry["path"], path)
               and datetime.date.fromisoformat(entry["review_by"]) >= today for entry in entries)


def main(accepted_path, directory):
    entries = json.loads(pathlib.Path(accepted_path).read_text(encoding="utf-8"))
    reports = sorted(pathlib.Path(directory).glob("*.sarif"))

    if not reports:
        print(f"::error::no SARIF file in {directory}")
        return 1

    today = datetime.date.today()
    fail_levels = {"error", "warning"} if os.environ.get("CODEQL_FAIL_LEVEL") == "warning" else {"error"}
    unexplained = [alert for report in reports
                   for alert in alerts(json.loads(report.read_text(encoding="utf-8")))
                   if not explained(entries, alert[0], alert[1], today)]
    fails = [alert for alert in unexplained if alert[3] in fail_levels or alert[4] >= HIGH]
    listed = [alert for alert in unexplained if alert not in fails and alert[3] == "warning"]

    for command, group in (("error", fails), ("warning", listed)):
        for rule_id, path, line, level, severity, message in group:
            print(f"::{command} file={path},line={line}::{rule_id} ({level}, severity {severity}): "
                  f"{' '.join(message.split())}")

    print(f"{len(fails)} unexplained alert(s) fail the build and {len(listed)} warning(s) are listed only, "
          f"in {len(reports)} report(s).")
    return 1 if fails else 0


if __name__ == "__main__":
    sys.exit(main(*sys.argv[1:3]))
