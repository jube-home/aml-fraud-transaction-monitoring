#!/usr/bin/env python3
"""The ZAP part of the gate's evidence: what every pass tested and what it found, as Markdown.

  insight.py <zap dir> [<run url>]

Reads every report-<pass>.json and coverage-<pass>.json under the directory. ci/evidence.py calls section() for
the run summary; ci/local.sh runs this file for the same page after a local scan. What is gating and what is
explained comes from gate.py, so this page and the gate cannot disagree.

The page leads with one row per pass (did it do its work, what it attacked, what it found), then per pass the
coverage in full and every alert type, worst first: the ones failing the gate with example requests, the explained
ones with their reason and review date, the rest as a table.
"""

import glob
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gate  # noqa: E402

EXAMPLES = 3
ORDER = ["invoke", "application", "administration", "authentication-key", "authentication-session", "ui", "access"]


def cell(text, limit=160):
    text = " ".join(str(text or "").split())
    if len(text) > limit:
        text = text[:limit - 1] + "…"
    return text.replace("|", "\\|").replace("`", "'").replace("<", "&lt;")


def order(name):
    for index, prefix in enumerate(ORDER):
        if name == prefix or name.startswith(prefix + "-"):
            suffix = name[len(prefix) + 1:]
            return index, int(suffix) if suffix.isdigit() else 0
    return len(ORDER), 0


def passes_in(zap_dir):
    found = {}
    for kind in ("report", "coverage"):
        for path in glob.glob(os.path.join(zap_dir, "**", f"{kind}-*.json"), recursive=True):
            name = os.path.basename(path)[len(kind) + 1:-len(".json")]
            found.setdefault(name, {})[kind] = path
    return sorted(found.items(), key=lambda item: order(item[0]))


def example(instance):
    parts = [f"`{cell(instance.get('method'), 8)} {cell(instance.get('uri'), 140)}`"]
    for label, key in (("parameter", "param"), ("attack", "attack"), ("evidence", "evidence")):
        if instance.get(key):
            parts.append(f"{label} `{cell(instance[key], 90)}`")
    return ", ".join(parts)


def coverage_lines(coverage):
    lines = []
    requests = coverage.get("requests")
    if requests:
        lines.append(f"- Requests: {requests['total']:,} ("
                     + ", ".join(f"{name} {count:,}" for name, count in requests["byInitiator"].items()) + "). "
                     + "Sent as: " + ", ".join(f"{'no identity' if k == 'none' else 'API key' if k == 'key' else 'session cookie'} {v:,}"
                                               for k, v in requests["byIdentity"].items()) + ". "
                     + "Answered: " + ", ".join(f"{k} {v:,}" for k, v in requests["byStatus"].items()) + ".")
    identity = coverage.get("identity")
    if identity and identity["attackRequests"]:
        lines.append(f"- Identity: {identity['withIdentity']:,} of {identity['attackRequests']:,} attack requests "
                     f"carried the scan identity; {identity['answered401']:,} were answered 401 outside the sign-in "
                     f"operations; after the pass the identity answered {identity.get('afterThePass', 'not asked')}.")
    operations = coverage.get("operations")
    if operations and coverage.get("plan") == "ui":
        lines.append(f"- Operations: the application called {operations['requested']} operations of the API while the "
                     f"spiders drove it, and {operations['attacked']} of the {operations['offered']} in the document "
                     f"were then attacked as the browser sent them.")
    elif operations:
        attack = operations["attackRequests"]
        lines.append(f"- Operations: {operations['offered']} in the OpenAPI document of this pass, "
                     f"{operations['requested']} requested, {operations['attacked']} attacked "
                     f"(attack requests per operation: fewest {attack['fewest']:,}, median {attack['median']:,}, "
                     f"most {attack['most']:,}). The first, unattacked request was answered "
                     + ", ".join(f"{k} by {v}" for k, v in operations["firstRequestStatus"].items())
                     + f". {operations['outsideTheDocument']:,} attack requests went to paths outside the document "
                       f"(path segment attacks and file probes).")
        for label, key in (("Not requested", "notRequested"), ("Not attacked", "notAttacked")):
            if operations[key]:
                lines.append(f"- **{label}**: " + ", ".join(f"`{cell(o)}`" for o in operations[key][:10])
                             + (f" and {len(operations[key]) - 10} more" if len(operations[key]) > 10 else ""))
        if operations["serverErrors"]:
            errors = operations["serverErrors"]
            lines.append("- **Server errors on an ordinary request**: "
                         + ", ".join(f"`{e['method']} {cell(e['operation'])}` {e['status']}" for e in errors[:10])
                         + (f" and {len(errors) - 10} more" if len(errors) > 10 else ""))
    for scan in coverage.get("scans", []):
        lines.append(f"- Active scan {scan['scan'] + 1}, {scan['policy']} policy: {scan['completed']} of {scan['rulesOn']} rules ran to "
                     f"completion ({scan['rulesOff']} off by policy), {scan['requests']:,} requests; strength/threshold "
                     + ", ".join(f"{k} × {v}" for k, v in scan["strengths"].items())
                     + ". Longest: " + ", ".join(f"{cell(r['name'], 40)} {r['seconds']}s" for r in scan["rules"][:4]) + ".")
    for who in ("anonymous", "restricted"):
        result = coverage.get("access", {}).get(who)
        if result:
            lines.append(f"- Access as {who}: {result['refused']} operations refused, {result['undetermined']} rejected "
                         f"before authentication (400, 404, 405, 415; anonymous only), {len(result['explained'])} answered and "
                         f"explained in `access-allowed.tsv`, **{len(result['open'])} answered and unexplained**.")
            for entry in result["open"][:15]:
                lines.append(f"  - `{entry['method']} {cell(entry['operation'])}` answered {entry['status']}")
            if len(result["open"]) > 15:
                lines.append(f"  - and {len(result['open']) - 15} more")
    statistics = coverage.get("statistics", {})
    spider = [f"{label} {statistics[key]:,}" for label, key in (
        ("URLs found by the spider", "automation.spider.urls.added"),
        ("URLs found by the AJAX spider", "spiderAjax.urls.added"),
        ("sign-ins by ZAP", "stats.auth.success"), ("failed sign-ins", "stats.auth.failure"),
        ("checks that found the session signed out", "stats.auth.state.loggedout")) if key in statistics]
    if spider:
        lines.append("- " + ", ".join(spider) + ".")
    return lines


def section(zap_dir, run_url=""):
    passes = passes_in(zap_dir)
    if not passes:
        return ["## OWASP ZAP", "", "No ZAP reports: the scan did not run in this gate.", ""]

    accepted_path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "accepted.json")
    accepted, expired = gate.load_accepted(accepted_path)
    risk_floor, confidence_floor = gate.floors()

    summary, details = [], []
    for name, files in passes:
        coverage = gate.coverage_of(os.path.join(os.path.dirname(files.get("coverage") or files["report"]),
                                                 f"report-{name}.json"))
        found = (gate.alerts_of(files["report"]) if "report" in files else []) + gate.server_errors(coverage)
        verdicts = [gate.classify(alert, accepted) for alert in found]
        verdicts.sort(key=lambda v: (not v["fails"], -v["risk"], -v["confidence"], v["pluginid"]))
        by_risk = {risk: sum(1 for v in verdicts if v["risk"] == risk) for risk in range(4)}
        failing = [v for v in verdicts if v["fails"]]
        operations = coverage.get("operations")
        scans = coverage.get("scans", [])
        summary.append(
            f"| {name} | {'**FELL SHORT**' if coverage['failures'] else 'complete'} | "
            + (f"{operations['requested']} reached by the crawl" if operations and coverage.get("plan") == "ui"
               else f"{operations['attacked']} of {operations['offered']}" if operations else "none") + " | "
            + f"{coverage.get('requests', {}).get('total', 0):,} | "
            + (" + ".join(f"{s['completed']}/{s['rulesOn']}" for s in scans) or "none") + " | "
            + " | ".join(str(by_risk[r]) for r in (3, 2, 1, 0))
            + f" | {'**' + str(len(failing)) + '**' if failing else '0'} |")

        details += [f"### Pass {name}", ""]
        for failure in coverage["failures"]:
            details.append(f"- **FELL SHORT**: {cell(failure, 600)}")
        details += coverage_lines(coverage)
        if run_url:
            details.append(f"- Full report with every request and response: artifact `zap-report-{name}` "
                           f"([artifacts of this run]({run_url}#artifacts)): `report-{name}.html`, `.md`, `.json`.")
        details.append("")
        if not verdicts:
            details += ["No alerts." if "report" in files else "No report was written.", ""]
            continue
        details += ["| Gate | Risk | Confidence | Rule | Alert | CWE | WASC | Instances |",
                    "| --- | --- | --- | --- | --- | --- | --- | --- |"]
        for v in verdicts:
            state = ("**FAILS**" if v["fails"] else "explained" if v["gating"] else "below the gate")
            details.append(f"| {state} | {gate.RISKS[v['risk']]} | {gate.CONFIDENCES[v['confidence']]} | {v['pluginid']} | "
                           f"{cell(v['name'], 90)} | {v['cwe']} | {v['wasc']} | {v['count']} |")
        details.append("")
        for v in verdicts:
            if not (v["gating"] or v["risk"] >= risk_floor):
                continue
            head = "FAILS" if v["fails"] else "Explained" if v["gating"] else "Below the gate's confidence"
            details.append(f"**{head}: {gate.RISKS[v['risk']]} {v['pluginid']} {cell(v['name'], 90)}** "
                           f"({gate.CONFIDENCES[v['confidence']]} confidence, {len(v['unexplained'])} unexplained and "
                           f"{len(v['explained'])} explained instances)")
            details.append("")
            shown = v["unexplained"] or v["explained"]
            for instance in shown[:EXAMPLES]:
                details.append(f"- {example(instance)}")
            if len(shown) > EXAMPLES:
                details.append(f"- and {len(shown) - EXAMPLES} more")
            for entry in v["entries"]:
                details.append(f"- Explained by `accepted.json` for `{cell(entry['uri'], 120)}`, to be reviewed by "
                               f"{entry['review_by']}: {cell(entry['reason'], 500)}")
            details.append("")

    lines = ["## OWASP ZAP", "",
             f"Each pass is a ZAP Automation Framework plan on a machine and an application stack of its own. A pass "
             f"fails on an alert of {gate.RISKS[risk_floor]} risk and {gate.CONFIDENCES[confidence_floor]} confidence or "
             f"above that `accepted.json` does not explain ({len(accepted)} entr{'y' if len(accepted) == 1 else 'ies'} "
             f"in force, {len(expired)} past review), and on coverage: every operation requested and attacked, every "
             f"rule of the policy run to completion, the scan identity held throughout.", "",
             "| Pass | Coverage | Operations attacked | Requests | Rules completed | High | Medium | Low | Info | Failing |",
             "| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |"]
    return lines + summary + [""] + details


if __name__ == "__main__":
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    print("\n".join(section(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else "")))
