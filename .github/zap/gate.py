#!/usr/bin/env python3
"""Fail the build on what ZAP found and accepted.json does not explain, or on a pass that did not do its work.

  gate.py <accepted.json> <report-<pass>.json>...

Three things fail a pass:

  an alert at or above the risk threshold with an instance accepted.json does not explain. The threshold is
  ZAP_FAIL_RISK (default 2, Medium; 3 is High) at ZAP_FAIL_CONFIDENCE or above (default 2, Medium; an alert ZAP
  itself marked False Positive is 0 and never fails).

  a server error: any operation that answered a request of the scan with a 5xx, counted by coverage.py and treated
  here as an alert of rule "5xx" at Medium risk, to be fixed or explained like any other.

  its coverage: coverage-<pass>.json, written beside the report by coverage.py, is missing or lists a failure (a
  rule that did not run, an operation that was not attacked, a lost session, an operation that answered someone
  it should refuse). A report with no coverage beside it is a pass that cannot show what it tested.

An accepted entry is for a demonstrated false positive only: pluginid, a regular expression over the instance
URI, optionally one over the alert's name (alert) and one over the parameter (param), the reason, and a review_by date after which it stops matching, so an old acceptance comes back for review
instead of hiding a finding for good. ZAP_GATE=report prints what would fail on alerts and passes, for triaging a
first run; coverage failures fail in either mode.

Some rules are also checked against their own evidence, and an instance the evidence refutes counts as explained:
90035 (server side template injection) when its proof holds the result of its sum only inside a longer number
(refuted_template), 43 (source code disclosure by file inclusion) when the answer it quotes is a JSON or MessagePack
document of the API that holds no mark of source (refuted_source), and 90003 and 40014 (a script element in the
answer) when the answer is JSON or MessagePack that a browser is told not to sniff (refuted_markup).

ci/evidence.py imports this file, so the run summary and the gate cannot disagree about what is gating.
"""

import datetime
import json
import os
import re
import sys

RISKS = {0: "Informational", 1: "Low", 2: "Medium", 3: "High"}
CONFIDENCES = {0: "False Positive", 1: "Low", 2: "Medium", 3: "High", 4: "Confirmed"}


def floors():
    return int(os.environ.get("ZAP_FAIL_RISK", "2")), int(os.environ.get("ZAP_FAIL_CONFIDENCE", "2"))


def load_accepted(path):
    """The entries still in force and the ones past their review date."""
    today = datetime.date.today()
    accepted, expired = [], []
    with open(path) as handle:
        for entry in json.load(handle):
            for field in ("pluginid", "uri", "reason", "review_by"):
                if not entry.get(field):
                    sys.exit(f"accepted.json entry {entry} is missing {field}")
            entry = dict(entry, pluginid=str(entry["pluginid"]), pattern=re.compile(entry["uri"]),
                         name=re.compile(entry.get("alert", "")), param=re.compile(entry.get("param", "")))
            (expired if datetime.date.fromisoformat(entry["review_by"]) < today else accepted).append(entry)
    return accepted, expired


def alerts_of(report_path):
    """The alerts of a report; none when the pass wrote no report, which its coverage already fails on."""
    if not os.path.exists(report_path):
        return []
    with open(report_path) as handle:
        document = json.load(handle)
    return [alert for site in document.get("site", []) for alert in site.get("alerts", [])]


REFUTED_TEMPLATE = {
    "uri": "(any, by the evidence of the instance itself)", "review_by": "no date: decided per instance",
    "reason": "REFUTED BY ITS OWN EVIDENCE: rule 90035 sends an arithmetic expression in template syntax and reports "
              "injection when the result of the sum appears in a later answer. In these instances the digits of the "
              "result appear in the proof ZAP quotes only inside a longer number (the fraction of a timestamp, an "
              "identifier), never as a number of their own, so nothing evaluated the expression. An instance whose "
              "result stands alone in the proof is not refuted and fails."}


def refuted_template(instance):
    """True when a 90035 instance's proof holds the result of its sum only as part of a longer run of digits."""
    operands = [int(n) for n in re.findall(r"\d{3,}", instance.get("attack", "") or "")]
    proof = (instance.get("otherinfo", "") or "").partition("content:")[2]
    if len(operands) != 2 or not proof:
        return False
    first, second = operands
    results = {str(first + second), str(first * second), str(abs(first - second))}
    found = [match for result in results for match in re.finditer(re.escape(result), proof)]
    return bool(found) and all(proof[max(match.start() - 1, 0):match.start()].isdigit()
                               or proof[match.end():match.end() + 1].isdigit() for match in found)


REFUTED_SOURCE = {
    "uri": "(any under /api, by the evidence of the instance itself)", "review_by": "no date: decided per instance",
    "reason": "REFUTED BY ITS OWN EVIDENCE: rule 43 sends the name of the resource as a parameter value and reports "
              "that a source file was included when the answer differs from the answer to a random value. The "
              "operations of the API validate and store what they are sent, so the two answers differ by design: a "
              "name that already exists is refused where a new one is created, a script is compiled and the token "
              "it may not use is named. In these instances the answer ZAP quotes is a JSON document the application "
              "composed (or no body at all) and holds no mark of source, configuration or an assembly. An instance "
              "outside /api, with an answer that is not JSON, or with any such mark in it, is not refuted and fails. "
              "The published container holds compiled assemblies only "
              "(Jube.Test.Security.Surface.PenTestSourceDisclosureParity)."}
SOURCE_MARKS = ["using System", "namespace Jube", "public static class", "public class ", "MapGet(", "<configuration",
                "ConnectionStrings", "<web-app", "This program cannot be run in DOS mode", "<?php", "<%@", "#include",
                "import java", "BEGIN RSA", "BEGIN PRIVATE"]


def refuted_source(instance):
    """True when the answer a rule 43 instance quotes is the API's own JSON and holds no mark of source."""
    if not re.match(r"^https?://[^/]+/api/", instance.get("uri", "") or ""):
        return False
    header, body = instance.get("response-header", "") or "", instance.get("response-body", "") or ""
    if not header:
        return False
    if body.strip():
        if re.search(r"(?im)^content-type:\s*application/x-msgpack\b", header):
            pass
        elif not re.search(r"(?im)^content-type:\s*application/(problem\+)?json\b", header):
            return False
        else:
            try:
                json.loads(body)
            except ValueError:
                return False
    return not any(mark.casefold() in body.casefold() for mark in SOURCE_MARKS)


REFUTED_MARKUP = {
    "uri": "(any under /api, by the evidence of the instance itself)", "review_by": "no date: decided per instance",
    "reason": "REFUTED BY ITS OWN EVIDENCE: the rule found a script element in the answer and reads it as markup a "
              "browser would run. The text is a value the scan itself stored (a name, a description), returned as "
              "data. In these instances the answer ZAP quotes is declared application/json or application/x-msgpack "
              "and carries X-Content-Type-Options: nosniff, so no browser parses it as a page, and in JSON the "
              "angle brackets are escaped as well. An instance outside /api, with another content type, or without "
              "nosniff is not refuted and fails "
              "(Jube.Test.Security.Surface.PenTestCacheAndMethodSurface.AnAnswerOfTheApiIsDataABrowserIsToldNotToSniffAsync)."}


def refuted_markup(instance):
    """True when the answer a 90003 or 40014 instance quotes is API data a browser is told not to read as a page."""
    if not re.match(r"^https?://[^/]+/api/", instance.get("uri", "") or ""):
        return False
    header = instance.get("response-header", "") or ""
    return bool(re.search(r"(?im)^content-type:\s*application/((problem\+)?json|x-msgpack)\b", header)
                and re.search(r"(?im)^x-content-type-options:\s*nosniff\s*$", header))


def classify(alert, accepted):
    """An alert with what the gate makes of it: gating or not, and which instances an entry explains."""
    risk_floor, confidence_floor = floors()
    risk, confidence = int(alert.get("riskcode", 0)), int(alert.get("confidence", 0))
    pluginid = str(alert.get("pluginid"))
    instances = alert.get("instances", [])
    explained, unexplained, reasons = [], [], {}
    for instance in instances:
        entry = next((e for e in accepted if e["pluginid"] == pluginid and e["name"].search(alert.get("alert", ""))
                      and e["param"].search(instance.get("param", "") or "")
                      and e["pattern"].search(instance.get("uri", ""))), None)
        if not entry and pluginid == "90035" and refuted_template(instance):
            entry = REFUTED_TEMPLATE
        if not entry and pluginid == "43" and refuted_source(instance):
            entry = REFUTED_SOURCE
        if not entry and pluginid in ("90003", "40014") and refuted_markup(instance):
            entry = REFUTED_MARKUP
        if entry:
            explained.append(instance)
            reasons[entry["uri"]] = entry
        else:
            unexplained.append(instance)
    gating = risk >= risk_floor and confidence >= confidence_floor
    return {"risk": risk, "confidence": confidence, "pluginid": pluginid, "name": alert.get("alert", ""),
            "cwe": alert.get("cweid", ""), "wasc": alert.get("wascid", ""), "instances": instances,
            "count": int(alert.get("count") or len(instances)), "gating": gating, "explained": explained,
            "unexplained": unexplained, "entries": list(reasons.values()),
            "fails": gating and bool(unexplained)}


def server_errors(coverage):
    """The server errors a pass drew, as alerts: one per operation, rule "5xx", Medium risk, High confidence."""
    grouped = {}
    for error in coverage.get("serverErrors", []):
        name = f"Server error {error['status']} from {error['method']} {error['operation']}"
        alert = grouped.setdefault(name, {"pluginid": "5xx", "alert": name, "riskcode": "2", "confidence": "3",
                                          "cweid": "248", "wascid": "", "count": 0, "instances": []})
        alert["count"] += error["count"]
        for sample in error["samples"] or [{"uri": error["operation"]}]:
            alert["instances"].append({"method": error["method"], "uri": sample["uri"], "param": "",
                                       "attack": sample.get("requestBody", ""),
                                       "evidence": sample.get("responseBody", "")})
    return list(grouped.values())


def pass_of(report_path):
    return re.sub(r"^report-(.+)\.json$", r"\1", os.path.basename(report_path))


def coverage_of(report_path):
    """The coverage beside a report, or a stand-in that fails when there is none."""
    path = os.path.join(os.path.dirname(report_path), f"coverage-{pass_of(report_path)}.json")
    if not os.path.exists(path):
        return {"pass": pass_of(report_path), "failures": ["no coverage was recorded for this pass"]}
    with open(path) as handle:
        return json.load(handle)


def main():
    if len(sys.argv) < 3:
        sys.exit(__doc__)
    accepted_file, *reports = sys.argv[1:]
    enforce = os.environ.get("ZAP_GATE", "enforce") != "report"
    risk_floor, confidence_floor = floors()
    accepted, expired = load_accepted(accepted_file)

    failing, short, counts = [], [], {}
    for report in reports:
        for alert in alerts_of(report) + server_errors(coverage_of(report)):
            verdict = classify(alert, accepted)
            counts[verdict["risk"]] = counts.get(verdict["risk"], 0) + 1
            if verdict["fails"]:
                failing.append((pass_of(report), verdict))
        for failure in coverage_of(report)["failures"]:
            short.append((pass_of(report), failure))

    print("Alerts by risk: " + (", ".join(f"{RISKS[r]} {n}" for r, n in sorted(counts.items(), reverse=True)) or "none"))
    for entry in expired:
        print(f"::warning::accepted.json entry for plugin {entry['pluginid']} ({entry['uri']}) passed its review date "
              f"{entry['review_by']} and no longer suppresses anything.")

    for name, failure in short:
        print(f"::error::{name}: coverage: {failure}")
    for name, verdict in sorted(failing, key=lambda f: (-f[1]["risk"], f[1]["pluginid"])):
        print(f"::error::{name}: {RISKS[verdict['risk']]} ({CONFIDENCES[verdict['confidence']]} confidence) "
              f"{verdict['pluginid']} {verdict['name']} on {len(verdict['unexplained'])} instance(s)")
        for instance in verdict["unexplained"][:10]:
            print(f"    {instance.get('method', '')} {instance.get('uri', '')}  param={instance.get('param', '')!r}")
        if len(verdict["unexplained"]) > 10:
            print(f"    ... and {len(verdict['unexplained']) - 10} more")

    if not failing and not short:
        print(f"Every pass did its work, and no alert at {RISKS[risk_floor]} risk and "
              f"{CONFIDENCES[confidence_floor]} confidence or above is unexplained.")
        return
    if short:
        sys.exit(f"{len(short)} coverage failure(s): a pass did not test what it claims to. This fails whatever "
                 "ZAP_GATE says.")
    if enforce:
        sys.exit(f"{len(failing)} unexplained alert(s) at {RISKS[risk_floor]} risk or above: fix them in code, or "
                 "explain a demonstrated false positive in .github/zap/accepted.json.")
    print("ZAP_GATE=report: these alerts would fail the build once the gate is enforced.")


if __name__ == "__main__":
    main()
