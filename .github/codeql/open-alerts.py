#!/usr/bin/env python3
"""Fail the build on every code scanning alert that GitHub holds open.

  open-alerts.py <alerts.json>

The file is the answer of the code scanning alerts API for one branch and one tool, state open, as a JSON array or as
the concatenation of arrays that `gh api --paginate` writes. A dismissed alert is not listed by the API, so a false positive
dismissed in GitHub with its reason stays out. An alert fails when its level is error, or its security severity is high or
critical; with CODEQL_FAIL_LEVEL=warning (the default of the workflow) a warning fails as well, and with CODEQL_FAIL_LEVEL=error
warnings are only listed.
"""
import json
import os
import sys


def load(path):
    text = open(path, encoding="utf-8").read()
    decoder = json.JSONDecoder()
    alerts, index = [], 0
    while index < len(text):
        while index < len(text) and text[index].isspace():
            index += 1
        if index >= len(text):
            break
        value, index = decoder.raw_decode(text, index)
        alerts.extend(value if isinstance(value, list) else [value])
    return alerts


def main(path):
    fail_levels = {"error"} if os.environ.get("CODEQL_FAIL_LEVEL") == "error" else {"error", "warning"}
    failing, listed = [], []
    for alert in load(path):
        rule = alert.get("rule", {})
        level = rule.get("severity", "warning")
        high = rule.get("security_severity_level") in ("high", "critical")
        location = alert.get("most_recent_instance", {}).get("location", {})
        row = (rule.get("id", ""), location.get("path", ""), location.get("start_line", 0), level,
               " ".join(alert.get("most_recent_instance", {}).get("message", {}).get("text", "").split()),
               alert.get("html_url", ""))
        (failing if level in fail_levels or high else listed).append(row)

    for command, group in (("error", failing), ("warning", listed)):
        for rule_id, file, line, level, message, url in group:
            print(f"::{command} file={file},line={line}::{rule_id} ({level}): {message} {url}")

    print(f"{len(failing)} open alert(s) fail the build and {len(listed)} are listed only.")
    return 1 if failing else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1]))
