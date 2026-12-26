#!/usr/bin/env python3
"""Check the wiring of the pull request gate without running it.

  wiring.py <pull-request.yml> [local]
  wiring.py pins                     one line per command of ci/local.sh: command job label vcpu memory_gb timeout_minutes node legs overhead_minutes
  wiring.py refusal <leg_min> <overhead_min> <timeout_min>   exits 1 and says why when the leg and the overhead pass 85% of the timeout
  wiring.py freetier <leg_min>       prints the free tier warning when the leg passed 100 minutes
  wiring.py cpus <vcpu>              the processors of this machine a job of that many vCPU takes, slowest cores first
  wiring.py count <cpuset>           how many processors a list such as 1,9,3-5 names

Reads the jobs of the workflow and fails when the ladder is not the one the header of the workflow describes: a job
that does not wait for the jobs it must wait for, a job the gate does not list, a gate that does not always run, a job
that runs with always() and does not refuse a failed or cancelled need, a need that names no job, or a job that has no
command in ci/local.sh and is not named below as not covered. With local it prints, one per line, the commands of
ci/local.sh that between them cover every job, which is what ci/local.sh ready master must have run on a commit.
The same run checks the runners, timeouts, pins and settings that the workflows, ci/*.sh and .github/zap/*.sh must agree on.
"""
import glob
import os
import re
import sys

import yaml

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
WORKFLOWS = os.path.join(ROOT, ".github", "workflows")

MEMORY_BY_VCPU = {2: 8, 4: 16, 8: 32}

COMMAND_JOB = {
    "lint": ("pull-request.yml", "lint"),
    "build": ("pull-request.yml", "build"),
    "develop": ("pull-request.yml", "units"),
    "tests": ("pull-request.yml", "tests"),
    "soak": ("pull-request.yml", "soak"),
    "journeys": ("pull-request.yml", "journeys"),
    "images": ("pull-request.yml", "images"),
    "zap": ("pull-request.yml", "zap"),
    "codeql": ("codeql.yml", "codeql"),
    "vue": ("vue.yml", "build-and-test"),
    "helm": ("helm.yml", "lint-and-render"),
}

NOT_COVERED_JOBS = {
    ("pull-request.yml", "changes"): "the path filter",
    ("pull-request.yml", "gate"): "reads the results of the other jobs from GitHub",
    ("trivy.yml", "container-scan"): "the weekly scan builds images no local command builds",
    ("supply-chain.yml", "sbom"): "runs on a tag",
    ("supply-chain.yml", "release-images"): "runs on a tag",
}

COVERED_ALSO = {}

WORKFLOW_FILES = ["pull-request.yml", "codeql.yml", "trivy.yml", "vue.yml", "helm.yml", "supply-chain.yml"]

SETTINGS_PASSED_THROUGH = ["ZAP_THREADS", "ZAP_RULE_MINUTES", "ZAP_SCAN_MINUTES", "SOAK_GATE", "SOAK_RATE"]

OVERHEAD_MINUTES = {"zap": 15, "tests": 8, "journeys": 8, "soak": 6, "images": 5, "build": 5, "codeql": 5, "vue": 4, "develop": 4}

DEFAULT_OVERHEAD_MINUTES = 2

REFUSAL_PERCENT = 85

FREE_TIER_WARNING_MINUTES = 100

UNPINNED_CONTAINER_ALLOWED = ()

RUNS_ON = re.compile(r"^\$\{\{ vars\.(CI_RUNNER_[A-Z]+) \|\| '([^']+)' \}\}$")

MUST_WAIT_FOR = {
    "build": {"changes", "lint"},
    "units": {"changes", "lint"},
    "journeys": {"build"},
    "images": {"build"},
    "tests": {"build", "units", "journeys", "images", "vue", "helm"},
    "soak": {"tests", "codeql"},
    "zap": {"images", "soak", "journeys"},
}

LOCAL = {
    "lint": "lint",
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


def ancestors_of(jobs, name, seen=None):
    seen = set() if seen is None else seen
    for need in needs_of(jobs.get(name, {})):
        if need not in seen and need in jobs:
            seen.add(need)
            ancestors_of(jobs, need, seen)
    return seen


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
        if name != "gate" and "always()" not in condition:
            skippable = sorted(a for a in ancestors_of(jobs, name) if jobs[a].get("if") and "always()" not in str(jobs[a].get("if")))
            if skippable:
                problems.append(f"{name} has no always() and sits below {', '.join(skippable)}, which a path filter can skip, so GitHub would skip {name} too")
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


def load_workflow(name):
    return yaml.safe_load(open(os.path.join(WORKFLOWS, name), encoding="utf-8"))["jobs"]


def size_of(label):
    match = re.match(r"^sengi-[a-z]+-(\d+)-", label) or re.search(r"(\d+)vcpu", label)
    if not match or int(match.group(1)) not in MEMORY_BY_VCPU:
        raise ValueError(f"{label} is not a runner size in ci/wiring.py")
    return int(match.group(1))


def runner_of(job):
    match = RUNS_ON.match(str(job.get("runs-on", "")).strip())
    if not match:
        return None
    variable, default = match.groups()
    label = os.environ.get(variable) or default
    return variable, label, size_of(label)


def node_of(job):
    for step in job.get("steps") or []:
        if str(step.get("uses", "")).startswith("actions/setup-node"):
            return str((step.get("with") or {}).get("node-version", "-"))
    return "-"


def legs_of(command, job, workflow):
    if command == "zap":
        return len(job["strategy"]["matrix"]["pass"])
    if command == "codeql":
        return len(job["strategy"]["matrix"]["include"])
    if command == "tests":
        environment = workflow.get("env") or {}
        return int(environment["UNITS_MACHINES"]) + int(environment["PENTEST_MACHINES"])
    return 1


def overhead_of(command):
    return OVERHEAD_MINUTES.get(command, DEFAULT_OVERHEAD_MINUTES)


def wall_minutes(timeout, legs):
    return timeout * legs


def refusal_of(longest_leg_minutes, overhead, timeout):
    whole = longest_leg_minutes + overhead
    if whole * 100 > timeout * REFUSAL_PERCENT:
        return f"the longest leg took {longest_leg_minutes} minutes and the runner adds {overhead} for checkout, setup and artifact transfer, more than {REFUSAL_PERCENT}% of the workflow's timeout of {timeout}"
    return None


def free_tier_warning(longest_leg_minutes):
    if longest_leg_minutes > FREE_TIER_WARNING_MINUTES:
        return "warning: close to the 2 hour limit that Sengi applies on the free tier"
    return None


def raw_workflow(name):
    return yaml.safe_load(open(os.path.join(WORKFLOWS, name), encoding="utf-8"))


def pins():
    lines = []
    cache = {}
    for command, (file, name) in COMMAND_JOB.items():
        workflow = cache.setdefault(file, raw_workflow(file))
        jobs = workflow["jobs"]
        _, label, vcpu = runner_of(jobs[name])
        lines.append(f"{command} {name} {label} {vcpu} {MEMORY_BY_VCPU[vcpu]} {jobs[name].get('timeout-minutes', 0)} {node_of(jobs[name])} {legs_of(command, jobs[name], workflow)} {overhead_of(command)}")
    return lines


def expand(cpuset):
    result = []
    for part in cpuset.split(","):
        low, _, high = part.partition("-")
        result.extend(range(int(low), int(high or low) + 1))
    return result


def cores_slowest_first():
    online = expand(open("/sys/devices/system/cpu/online").read().strip())
    cores = {}
    for cpu in online:
        base = f"/sys/devices/system/cpu/cpu{cpu}"
        try:
            siblings = open(f"{base}/topology/thread_siblings_list").read().strip()
        except OSError:
            siblings = str(cpu)
        try:
            frequency = int(open(f"{base}/cpufreq/cpuinfo_max_freq").read())
        except OSError:
            frequency = 0
        cores[siblings] = (frequency, min(expand(siblings)), sorted(expand(siblings)))
    ordered = sorted(cores.values(), key=lambda core: (core[0], core[1]))
    return [cpu for core in ordered for cpu in core[2]]


def cpus(vcpu):
    override = os.environ.get("LOCAL_CI_CPU_ORDER")
    order = expand(override) if override else cores_slowest_first()
    return ",".join(str(cpu) for cpu in order[:vcpu])


def guard_problems():
    problems = []
    cache = {name: load_workflow(name) for name in WORKFLOW_FILES}
    variables = set()
    for file, jobs in cache.items():
        for name, job in jobs.items():
            if "uses" in job:
                continue
            try:
                runner = runner_of(job)
            except ValueError as error:
                problems.append(f"{file} {name}: {error}")
                continue
            if runner is None:
                problems.append(f"{file} {name}: runs-on is not ${{{{ vars.CI_RUNNER_X || '<label>' }}}}")
                continue
            variables.add(runner[0])
            if "timeout-minutes" not in job:
                problems.append(f"{file} {name} has no timeout-minutes")
            if (file, name) not in set(COMMAND_JOB.values()) and (file, name) not in NOT_COVERED_JOBS and (file, name) not in COVERED_ALSO:
                problems.append(f"{file} {name} has no local command with a pin and is not named in NOT_COVERED_JOBS (ci/wiring.py)")
    cap = open(os.path.join(ROOT, "ci", "runner-cap.sh"), encoding="utf-8").read()
    for variable in sorted(variables):
        if variable not in cap:
            problems.append(f"{variable} is used by a job and is not in ci/runner-cap.sh")
        for file in ("pull-request.yml",):
            environment = set()
            for step in cache[file]["changes"].get("steps") or []:
                environment |= set((step.get("env") or {}).keys())
            if variable not in environment:
                problems.append(f"{variable} is not in the env of the changes job of {file}")
    for file in WORKFLOW_FILES:
        for name, job in raw_workflow(file)["jobs"].items():
            default = ((job.get("defaults") or {}).get("run") or {}).get("working-directory")
            if not default:
                continue
            for step in job.get("steps") or []:
                command = (step.get("run") or "").lstrip()
                if command.startswith("ci/") and "working-directory" not in step:
                    problems.append(f"{file} {name}: a step runs {command.splitlines()[0]} from {default}, where the script does not exist; give the step working-directory: ${{{{ github.workspace }}}}")
    for file in WORKFLOW_FILES:
        for name, job in raw_workflow(file)["jobs"].items():
            commands = [(step.get("run") or "").strip() for step in job.get("steps") or []]
            if "ci/describe.sh" in commands and "ci/open-checkout.sh" not in commands:
                problems.append(f"{file} {name}: a job that checks out the repository must run ci/open-checkout.sh after ci/describe.sh")
    scripts = sorted(glob.glob(os.path.join(ROOT, "ci", "*.sh")) + glob.glob(os.path.join(ROOT, ".github", "zap", "*.sh")))
    for path in scripts:
        text = open(path, encoding="utf-8").read()
        lines = text.split("\n")
        for number, line in enumerate(lines):
            if line.lstrip().startswith("#") or not re.search(r"docker (container )?(run|create)\b|docker compose\b.*\bup\b|\"\$\{compose\[@\]\}\" up", line):
                continue
            command = line
            index = number
            while command.rstrip().endswith("\\") and index + 1 < len(lines):
                index += 1
                command += lines[index]
            compose = bool(re.search(r"compose\b.*\bup\b|compose\[@\]\}\" up\b", line))
            pinned = bool(re.search(r"CI_CPUSET|\$\{cpus\[@\]", command)) or bool(compose and re.search(r"compose\+=\(-f \"\$CI_COMPOSE_PIN\"\)", text))
            if not pinned and not any(allowed in command for allowed in UNPINNED_CONTAINER_ALLOWED):
                problems.append(f"{os.path.relpath(path, ROOT)}:{number + 1} starts a container without the job's processors (CI_CPUSET or CI_COMPOSE_PIN)")
    local = open(os.path.join(ROOT, "ci", "local.sh"), encoding="utf-8").read()
    for setting in SETTINGS_PASSED_THROUGH:
        if not re.search(rf"\b{setting}=\$\{{{setting}:-\$\(workflow_(env|default) {setting}\)\}}", local):
            problems.append(f"{setting} is set by the workflow and defaulted by a script, and ci/local.sh does not pass it through")
    return problems


def main(arguments):
    if arguments[0] == "pins":
        print("\n".join(pins()))
        return 0
    if arguments[0] == "refusal":
        reason = refusal_of(int(arguments[1]), int(arguments[2]), int(arguments[3]))
        if reason:
            print(reason)
            return 1
        return 0
    if arguments[0] == "freetier":
        warning = free_tier_warning(int(arguments[1]))
        if warning:
            print(warning)
        return 0
    if arguments[0] == "cpus":
        print(cpus(int(arguments[1])))
        return 0
    if arguments[0] == "count":
        print(len(set(expand(arguments[1]))))
        return 0
    jobs = yaml.safe_load(open(arguments[0], encoding="utf-8"))["jobs"]
    problems = problems_of(jobs)
    if len(arguments) == 1:
        problems += guard_problems()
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
