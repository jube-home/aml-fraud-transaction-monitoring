#!/usr/bin/env python3
"""Reduce CodeQL SARIF files to the results the repository answers for, so that GitHub and a workstation see the same findings.

  codeql-filter.py <sarif file or directory>...

Reads `.github/codeql/codeql-config.yml` and rewrites each SARIF file without
  * the results at a `paths-ignore` pattern or of a rule under `query-filters`, because CodeQL does not apply either to the results of a traced
    C# build;
  * the results a `// codeql[rule-id]` comment on the line above suppresses, which the `AlertSuppression.ql` query marks with a `suppressions`
    entry. Code scanning ignores that field, so they are dropped here and written to `suppressed.json` beside the SARIF files for gate.py to match
    with the register of reasons in `.github/codeql/accepted.json`;
A result with no `suppressions` key at all means AlertSuppression.ql did not run, so no comment was read, and that stops the run with exit 1.
Standard library only.
"""

import glob
import json
import os
import re
import sys

CONFIG = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".github", "codeql", "codeql-config.yml")
SUPPRESSED_FILE = "suppressed.json"


def patterns_of(config):
    return re.findall(r"^\s+-\s+'([^']+)'\s*$", config, re.M)


def rules_of(config):
    return set(re.findall(r"^\s+id:\s*(\S+)", config, re.M))


def expression_of(pattern):
    body = re.escape(pattern).replace(r"\*\*/", "(?:.*/)?").replace(r"/\*\*", "(?:/.*)?").replace(r"\*", "[^/]*")
    return re.compile("^" + body + "$")


def uri_of(result):
    locations = result.get("locations") or []
    if not locations:
        return ""
    return locations[0].get("physicalLocation", {}).get("artifactLocation", {}).get("uri", "")


def line_of(result):
    locations = result.get("locations") or []
    if not locations:
        return 0
    return locations[0].get("physicalLocation", {}).get("region", {}).get("startLine", 0)


def files_of(arguments):
    files = []
    for argument in arguments:
        if os.path.isdir(argument):
            files.extend(sorted(glob.glob(os.path.join(argument, "*.sarif"))))
        else:
            files.extend(sorted(glob.glob(argument)))
    return files


def filter_file(path, ignore, excluded, suppressed):
    with open(path, encoding="utf-8") as handle:
        sarif = json.load(handle)
    counts = {"configuration": 0, "suppressed": 0, "kept": 0}
    for run in sarif.get("runs", []):
        kept = []
        for result in run.get("results") or []:
            if "suppressions" not in result:
                print(f"codeql-filter: {path} holds a result with no suppressions key, so AlertSuppression.ql did not run "
                      f"and no // codeql[rule] comment was read: {result.get('ruleId')} in {uri_of(result)}", file=sys.stderr)
                raise SystemExit(1)
            rule, uri = result.get("ruleId"), uri_of(result)
            if rule in excluded or any(p.match(uri) for p in ignore):
                counts["configuration"] += 1
            elif result["suppressions"]:
                counts["suppressed"] += 1
                suppressed.append({"rule": rule, "path": uri, "line": line_of(result)})
            else:
                counts["kept"] += 1
                kept.append(result)
        run["results"] = kept
    with open(path, "w", encoding="utf-8") as handle:
        json.dump(sarif, handle)
    print(f"{path}: {counts['kept']} kept, {counts['suppressed']} suppressed by a comment, {counts['configuration']} excluded by the "
          f"configuration")


def main(arguments):
    files = files_of(arguments)
    if not files:
        print("codeql-filter: no SARIF file found", file=sys.stderr)
        return 1
    with open(CONFIG, encoding="utf-8") as handle:
        config = handle.read()
    ignore = [expression_of(p) for p in patterns_of(config)]
    excluded = rules_of(config)
    suppressed = []
    for path in files:
        filter_file(path, ignore, excluded, suppressed)
    directory = os.path.dirname(files[0]) or "."
    with open(os.path.join(directory, SUPPRESSED_FILE), "w", encoding="utf-8") as handle:
        json.dump(suppressed, handle, indent=1)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
