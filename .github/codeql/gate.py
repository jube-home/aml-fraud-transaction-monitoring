#!/usr/bin/env python3
"""Fail the build on what CodeQL found and no `// codeql[rule-id]` comment accounts for.

  gate.py <accepted.json> <directory of .sarif files and suppressed.json>

The directory is what ci/codeql-filter.py wrote. It fails on
  * any result left in a SARIF file, whatever its level, because a finding is either fixed, excluded by the configuration for a rule that is wrong
    for this codebase, or suppressed by a comment on the line above it;
  * a result the filter dropped because a comment suppresses it, when accepted.json holds no unexpired entry for its rule and path, because every
    comment needs its reason on record;
  * an accepted.json entry that matches no suppressed result of a language the SARIF files cover, because a reason whose comment is gone describes
    nothing.
accepted.json is the register of reasons and hides nothing: rule, a regular expression over the file path (path), the reason, and a review_by date
after which the entry stops counting. A directory with no SARIF file fails, because an analysis that wrote nothing has not shown that there is
nothing to find.
"""
import datetime
import json
import pathlib
import re
import sys

SUPPRESSED_FILE = "suppressed.json"


def rules_of(run):
    components = [run["tool"]["driver"], *run["tool"].get("extensions", [])]
    return {rule["id"]: rule for component in components for rule in component.get("rules", [])}


def prefixes_of(sarif):
    return {rule_id.split("/")[0] for run in sarif.get("runs", []) for rule_id in rules_of(run)}


def alerts(sarif):
    for run in sarif.get("runs", []):
        rules = rules_of(run)
        for result in run.get("results", []):
            rule_id = result.get("ruleId") or result.get("rule", {}).get("id", "")
            rule = rules.get(rule_id, {})
            level = result.get("level") or rule.get("defaultConfiguration", {}).get("level", "warning")
            location = (result.get("locations") or [{}])[0].get("physicalLocation", {})
            path = location.get("artifactLocation", {}).get("uri", "")
            line = location.get("region", {}).get("startLine", 0)
            yield rule_id, path, line, level, result.get("message", {}).get("text", "")


def matches(entry, rule_id, path):
    return entry["rule"] == rule_id and re.search(entry["path"], path) is not None


def main(accepted_path, directory):
    entries = json.loads(pathlib.Path(accepted_path).read_text(encoding="utf-8"))
    reports = sorted(pathlib.Path(directory).glob("*.sarif"))

    if not reports:
        print(f"::error::no SARIF file in {directory}")
        return 1

    today = datetime.date.today()
    current = [entry for entry in entries if datetime.date.fromisoformat(entry["review_by"]) >= today]
    sarifs = [json.loads(report.read_text(encoding="utf-8")) for report in reports]
    left = [alert for sarif in sarifs for alert in alerts(sarif)]
    covered = {prefix for sarif in sarifs for prefix in prefixes_of(sarif)}

    suppressed_path = pathlib.Path(directory) / SUPPRESSED_FILE
    suppressed = json.loads(suppressed_path.read_text(encoding="utf-8")) if suppressed_path.exists() else []
    unregistered = [item for item in suppressed if not any(matches(entry, item["rule"], item["path"]) for entry in current)]
    stale = [entry for entry in entries
             if entry["rule"].split("/")[0] in covered
             and not any(matches(entry, item["rule"], item["path"]) for item in suppressed)]

    for rule_id, path, line, level, message in left:
        print(f"::error file={path},line={line}::{rule_id} ({level}): {' '.join(message.split())}")
    for item in unregistered:
        print(f"::error file={item['path']},line={item['line']}::{item['rule']} is suppressed by a comment and accepted.json holds no "
              f"unexpired entry for it")
    for entry in stale:
        print(f"::error file=.github/codeql/accepted.json::the entry for {entry['rule']} at {entry['path']} matches no suppressed result")

    print(f"{len(left)} result(s) left, {len(unregistered)} suppression(s) with no register entry and {len(stale)} stale register "
          f"entr{'y' if len(stale) == 1 else 'ies'}, with {len(suppressed)} suppressed by a comment, in {len(reports)} report(s).")
    return 1 if left or unregistered or stale else 0


if __name__ == "__main__":
    sys.exit(main(*sys.argv[1:3]))
