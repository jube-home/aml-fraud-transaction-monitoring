#!/usr/bin/env python3
"""Check the wiring of the pull request gate without running it.

  wiring.py <pull-request.yml> [local]

Reads the jobs of the workflow and fails when the ladder is not the one the header of the workflow describes: a job
that does not wait for the jobs it must wait for, a job the gate does not list, a gate that does not always run, a job
that runs with always() and does not refuse a failed or cancelled need, a need that names no job, or a job that has no
command in ci/local.sh and is not named below as not covered. With local it prints, one per line, the commands of
ci/local.sh that between them cover every job, which is what ci/local.sh ready master must have run on a commit.
"""
import sys

import yaml

MUST_WAIT_FOR = {
    "build": {"changes"},
    "units": {"changes"},
    "journeys": {"build"},
    "images": {"build"},
    "tests": {"build", "units", "journeys", "images", "vue", "helm"},
    "soak": {"tests", "codeql"},
    "zap": {"images", "soak", "journeys"},
}

LOCAL = {
    "build": "build",
    "units": "develop",
    "tests": "tests",
    "soak": "soak",
    "journeys": "journeys",
    "images": "images",
    "zap": "zap",
    "codeql": "codeql",
    "vue": "vue",
    "helm": "helm",
}

NOT_COVERED = {
    "changes": "the path filter, which reads the pull request's own list of changed files",
    "gate": "the evidence and the verdict, which read the results of the other jobs from GitHub",
}


def needs_of(job):
    needs = job.get("needs") or []
    return {needs} if isinstance(needs, str) else set(needs)


def problems_of(jobs):
    problems = []
    for name, job in jobs.items():
        needs = needs_of(job)
        for need in sorted(needs - set(jobs)):
            problems.append(f"{name} needs {need}, which is not a job")
        for need in sorted(MUST_WAIT_FOR.get(name, set()) - needs):
            problems.append(f"{name} does not wait for {need}")
        condition = str(job.get("if") or "")
        if name != "gate" and "always()" in condition and not ("'failure'" in condition and "'cancelled'" in condition):
            problems.append(f"{name} runs with always() and does not refuse a failed or cancelled need")
        if name not in LOCAL and name not in NOT_COVERED:
            problems.append(f"{name} has no command in ci/local.sh and is not named as not covered (ci/wiring.py)")
    for name in sorted(set(MUST_WAIT_FOR) | set(LOCAL) | set(NOT_COVERED)):
        if name not in jobs:
            problems.append(f"{name} is expected by ci/wiring.py and is not a job of the workflow")
    gate = jobs.get("gate", {})
    for name in sorted(set(jobs) - {"gate"} - needs_of(gate)):
        problems.append(f"the gate does not list {name}, so its failure would not fail the gate")
    if str(gate.get("if") or "").strip() != "always()":
        problems.append("the gate does not run with always(), so a failure before it would skip it")
    return problems


def main(arguments):
    jobs = yaml.safe_load(open(arguments[0], encoding="utf-8"))["jobs"]
    problems = problems_of(jobs)
    if len(arguments) > 1 and arguments[1] == "local":
        for name in jobs:
            if name in LOCAL:
                print(LOCAL[name])
        return 1 if problems else 0
    for problem in problems:
        print(f"wiring: {problem}")
    for name, reason in NOT_COVERED.items():
        print(f"wiring: {name} is not covered by a local command: {reason}")
    print(f"wiring: {len(jobs)} jobs, {len(problems)} problem(s)")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
