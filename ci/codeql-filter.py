#!/usr/bin/env python3
"""Drop from CodeQL SARIF files the results the repository's CodeQL configuration excludes, so that GitHub and a workstation see the same findings.

  codeql-filter.py <sarif file or directory>...

A traced C# build compiles and extracts every project the solution references, vendored Accord included, and CodeQL does not apply `paths-ignore` to the
results of a compiled language. This reads `.github/codeql/codeql-config.yml`, takes the `paths-ignore` patterns and the `query-filters` rule ids from it,
and rewrites each SARIF file without the results at those paths or of those rules. Standard library only.
"""

import glob
import json
import os
import re
import sys

CONFIG = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".github", "codeql", "codeql-config.yml")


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


def files_of(arguments):
    files = []
    for argument in arguments:
        if os.path.isdir(argument):
            files.extend(sorted(glob.glob(os.path.join(argument, "*.sarif"))))
        else:
            files.extend(sorted(glob.glob(argument)))
    return files


def filter_file(path, ignore, excluded):
    with open(path, encoding="utf-8") as handle:
        sarif = json.load(handle)
    dropped = 0
    for run in sarif.get("runs", []):
        results = run.get("results") or []
        kept = [r for r in results if r.get("ruleId") not in excluded and not any(p.match(uri_of(r)) for p in ignore)]
        dropped += len(results) - len(kept)
        run["results"] = kept
        print(f"{path}: {len(kept)} results after the configuration's exclusions, {len(results) - len(kept)} dropped (the upload limit is 25000)")
    with open(path, "w", encoding="utf-8") as handle:
        json.dump(sarif, handle)
    return dropped


def main(arguments):
    files = files_of(arguments)
    if not files:
        print("codeql-filter: no SARIF file found", file=sys.stderr)
        return 1
    with open(CONFIG, encoding="utf-8") as handle:
        config = handle.read()
    ignore = [expression_of(p) for p in patterns_of(config)]
    excluded = rules_of(config)
    for path in files:
        filter_file(path, ignore, excluded)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
