#!/usr/bin/env python3
"""Shard planning and test result handling for the CI test shards.

  plan     <classes.txt> <timings.json> <suite> <shards> <base filter> <out dir>
      Split every test class into <shards> buckets of roughly equal measured duration (longest first, each into the
      lightest bucket) and write <out dir>/<suite>-<n>.filter for n = 1..shards. Each filter is the suite's own
      category filter ANDed with the bucket's classes, so a class outside the suite's categories runs nothing, and
      every class lands in exactly one bucket, so the union of the shards is the whole suite. classes.txt comes from
      ci/TestClasses.cs, which reads the compiled test assembly by reflection: "dotnet test --list-tests" aborts with an
      arithmetic overflow part way through a suite this size and silently returns a third of the classes. A class with no
      measured duration is weighted as the median, so a new class still spreads evenly.

  timings  <timings.json> <suite> <trx>...
      Fold the per-class durations of the given result files into timings.json, one entry per class, newest wins.

  failed   <trx> <failed.txt>
      Write the class.method of every failed result, one per line, and print the count.

  recovered <first.trx> <retry.trx> <recovered.txt>
      Write the class.method of every test that failed in the first run and passed in the retry, one per line, and
      print the count. These are the flaky tests: the retry turns the run green, and this is what keeps them seen.
"""

import json
import os
import statistics
import sys
import xml.etree.ElementTree as ET

NS = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}


def plan(classes_file, timings_file, suite, shards, base_filter, out_dir):
    shards = int(shards)
    with open(classes_file) as handle:
        names = [line.strip() for line in handle if line.strip()]
    timings = {}
    if os.path.exists(timings_file):
        with open(timings_file) as handle:
            timings = json.load(handle).get(suite, {})
    measured = [timings[n] for n in names if n in timings]
    default = statistics.median(measured) if measured else 1.0

    buckets = [[0.0, []] for _ in range(shards)]
    for name in sorted(names, key=lambda n: (-timings.get(n, default), n)):
        lightest = min(buckets, key=lambda b: b[0])
        lightest[0] += timings.get(name, default)
        lightest[1].append(name)

    os.makedirs(out_dir, exist_ok=True)
    for index, (weight, members) in enumerate(buckets, start=1):
        clause = "|".join(f"FullyQualifiedName~{m}." for m in sorted(members))
        with open(os.path.join(out_dir, f"{suite}-{index}.filter"), "w") as handle:
            handle.write(f"({base_filter})&({clause})")
        print(f"{suite} shard {index}: {len(members)} classes, {weight / 60:.1f} measured minutes")
    print(f"{len(measured)} of {len(names)} classes measured; unmeasured weighted at {default:.1f}s.")


def results(trx):
    root = ET.parse(trx).getroot()
    method_by_id = {}
    for unit_test in root.findall(".//t:TestDefinitions/t:UnitTest", NS):
        method = unit_test.find("t:TestMethod", NS)
        if method is not None and method.get("className") and method.get("name"):
            method_by_id[unit_test.get("id")] = (method.get("className"), method.get("name"))
    for result in root.findall(".//t:UnitTestResult", NS):
        identity = method_by_id.get(result.get("testId"))
        if identity:
            yield identity, result.get("outcome"), result.get("duration") or "00:00:00"


def seconds(duration):
    hours, minutes, rest = duration.split(":")
    return int(hours) * 3600 + int(minutes) * 60 + float(rest)


def timings(timings_file, suite, *trx_files):
    data = {}
    if os.path.exists(timings_file):
        with open(timings_file) as handle:
            data = json.load(handle)
    fresh = {}
    for trx in trx_files:
        if not os.path.exists(trx):
            continue
        for (cls, _), _, duration in results(trx):
            fresh[cls] = fresh.get(cls, 0.0) + seconds(duration)
    data.setdefault(suite, {}).update({k: round(v, 2) for k, v in fresh.items()})
    with open(timings_file, "w") as handle:
        json.dump(data, handle, indent=1, sort_keys=True)
    print(f"{suite}: {len(fresh)} classes timed.")


def failed(trx, out):
    names = sorted({f"{cls}.{method}" for (cls, method), outcome, _ in results(trx) if outcome == "Failed"})
    with open(out, "w") as handle:
        handle.write("\n".join(names) + ("\n" if names else ""))
    print(len(names))


def recovered(first_trx, retry_trx, out):
    first = {f"{cls}.{method}" for (cls, method), outcome, _ in results(first_trx) if outcome == "Failed"}
    again = {f"{cls}.{method}" for (cls, method), outcome, _ in results(retry_trx) if outcome == "Failed"}
    names = sorted(first - again)
    with open(out, "w") as handle:
        handle.write("\n".join(names) + ("\n" if names else ""))
    print(len(names))


if __name__ == "__main__":
    commands = {"plan": plan, "timings": timings, "failed": failed, "recovered": recovered}
    if len(sys.argv) < 2 or sys.argv[1] not in commands:
        sys.exit(__doc__)
    commands[sys.argv[1]](*sys.argv[2:])
