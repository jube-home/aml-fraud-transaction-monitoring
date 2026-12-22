#!/usr/bin/env python3
import collections
import glob
import json
import statistics
import sys


def quantile(values, q):
    if not values:
        return 0
    ordered = sorted(values)
    index = min(len(ordered) - 1, int(round(q * (len(ordered) - 1))))
    return ordered[index]


def summarise(path):
    data = json.load(open(path, encoding="utf-8"))
    runs = data["runs"]
    out = []
    out.append("Mode %s, model %s, corpus %s, %d runs, %s" % (data["mode"], data["model"], data["ragBuild"], len(runs), data["runDate"]))
    metrics = [
        ("tool calls", [len(r["toolCalls"]) for r in runs]),
        ("documentation searches", [r["ragSearches"] for r in runs]),
        ("delegations", [r["delegations"] for r in runs]),
        ("model calls", [r["modelCalls"] for r in runs]),
        ("input tokens", [r["inputTokens"] for r in runs]),
        ("duration ms", [r["durationMs"] for r in runs]),
    ]
    out.append("")
    out.append("| Measure | min | median | p90 | max |")
    out.append("|---------|-----|--------|-----|-----|")
    for name, values in metrics:
        out.append("| %s | %s | %s | %s | %s |" % (name, min(values), statistics.median(values), quantile(values, 0.9), max(values)))
    for field, title in (("stopReason", "Stop reason"), ("healthLevel", "Health level"), ("peakHealthEffort", "Peak effort"), ("planWritten", "Plan written")):
        counts = collections.Counter(str(r[field]) for r in runs)
        out.append("")
        out.append("%s: %s" % (title, ", ".join("%s %d" % (k, v) for k, v in sorted(counts.items()))))
    flagged = [r for r in runs if r["peakHealthEffort"] in ("Heavy", "Extreme") or r["peakHealthLevel"] == "OffTrack"]
    out.append("")
    out.append("Passed %d of %d against their expectations." % (sum(1 for r in runs if r["passed"]), len(runs)))
    out.append("Heavy, Extreme or off track turns: %d" % len(flagged))
    for r in flagged:
        out.append("- %s %s: %s, %s, %d tool calls, %d delegations" % (r["askId"], r["capabilityId"], r["peakHealthLevel"], r["peakHealthEffort"], len(r["toolCalls"]), r["delegations"]))
    return "\n".join(out)


if __name__ == "__main__":
    paths = sys.argv[1:] or sorted(glob.glob("golden-results-*.json"))
    for p in paths:
        print(summarise(p))
        print()
