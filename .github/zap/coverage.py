#!/usr/bin/env python3
"""What a ZAP pass did, as opposed to what it found, and whether that was everything it was asked to do.

  coverage.py operations <openapi.json>                       method, path template and path expression per operation
  coverage.py check <pass> <plan> <policy> <work dir> <zap dir> <exit>   the coverage of a pass, as JSON
  coverage.py show <coverage.json>                            print it, and exit 1 if the pass fell short

check reads what the scripts inside ZAP wrote to the work directory (requests.tsv, rules.tsv, statistics.tsv),
the operations the pass was given and the policy it was told to use, and records a failure for each of:

  ZAP exited with an error, or wrote no report
  an operation that was never requested, or never attacked by the active scanner
  a rule the policy turns on that did not run to completion in a scan (skipped, timed out, not installed)
  a rule that ran and the policy does not name (a new rule nobody has reviewed)
  requests that went out without the identity the pass scans as, or were refused as signed out
  an operation that answered someone it should refuse (the access pass), unless access-allowed.tsv explains it; for
  the restricted identity anything but 403 is an answer, so a 400, 404, 405, 415 or 422 that came before the
  permission gate fails the pass as surely as a 200
  an operation that answered the scanner's own first, unattacked request with a server error

It also records every server error the attack drew, with the first requests that drew it; those are findings, and
gate.py fails on them as rule "5xx" beside ZAP's own alerts.

A pass with a failure here fails whatever its alerts say: a clean report from a scan that did not reach the
application is the result this file exists to prevent.
"""

import collections
import json
import os
import re
import statistics
import sys

METHODS = {"get", "put", "post", "delete", "options", "head", "patch", "trace"}
INITIATORS = {1: "proxy", 2: "active scanner", 3: "spider", 4: "fuzzer", 5: "authentication", 6: "manual request",
              7: "update check", 8: "script", 9: "access control", 10: "AJAX spider", 11: "forced browse",
              12: "token generator", 13: "web socket", 14: "authentication helper", 15: "authentication poll",
              16: "out of band", 17: "client spider", 18: "import", 19: "passive scanner"}
ACTIVE, IMPORT = 2, {6, 18}
# Who is refused, and what else the identity may meet without the operation counting as answered. Anonymous is
# refused with 401 or 403, and an operation that turns the request away before authentication (a route that does not
# match, a body the endpoint cannot accept) has told an anonymous caller nothing either. Every /api endpoint holds its
# permission gate before it binds anything, so the restricted identity, signed in and holding no permission, must meet
# that gate: 403 and nothing else, unless access-allowed.tsv explains the operation.
REFUSED = {"anonymous": {401, 403}, "restricted": {403}}
UNDETERMINED = {"anonymous": {400, 404, 405, 406, 415, 422}, "restricted": set()}
# Most of the scanner's requests must carry the identity. The remainder is the rules that take credentials off on
# purpose (cookie slack, session fixation, the CSRF checks).
IDENTITY_FLOOR = 0.90
SIGNED_OUT_CEILING = 0.02
CRAWL, CRAWL_FLOOR = {3, 10}, 25


def operations_of(document_path):
    """Method, template and two expressions over the path per operation: one that holds each parameter to its
    declared type, which tells /api/X/{id} from /api/X/{guid}, and a loose one for the attack that puts a payload
    where the id was."""
    with open(document_path) as handle:
        document = json.load(handle)
    typed = {"integer": r"-?\d+", "number": r"-?\d+(\.\d+)?", "boolean": "(?i:true|false)",
             "uuid": "[0-9a-fA-F]{8}(-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}"}
    rows = []
    for path, item in document.get("paths", {}).items():
        loose = re.sub(r"\\\{[^}]+\\\}", "[^/]+", re.escape(path.rstrip("/"))) + "/?"
        for method, operation in item.items():
            if method.lower() not in METHODS:
                continue
            schemas = {p.get("name"): p.get("schema", {}) for p in item.get("parameters", []) + operation.get("parameters", [])
                       if p.get("in") == "path"}

            def strict(match):
                schema = schemas.get(match.group(1), {})
                return typed.get(schema.get("format")) or typed.get(schema.get("type")) or "[^/]+"

            exact = re.sub(r"\\\{(\w+)\\\}", strict, re.escape(path.rstrip("/"))) + "/?"
            rows.append((path.count("{"), method.upper(), path, exact, loose))
    return [row[1:] for row in sorted(rows)]


def table(path, width):
    if not os.path.exists(path):
        return None
    with open(path, encoding="utf-8", errors="replace") as handle:
        return [fields for fields in (line.rstrip("\n").split("\t") for line in handle) if len(fields) >= width]


def policy_rules(zap_dir, plan_text, policy):
    """The rules each active scan of the plan must run: the named policy's, or the scan's own inline list."""
    rule = re.compile(r"-\s*\{\s*id:\s*(\d+),\s*name:\s*\"([^\"]*)\",\s*strength:\s*(\w+),\s*threshold:\s*\"?(\w+)\"?\s*\}")

    def rules_of(text):
        return {int(i): (name, strength, threshold) for i, name, strength, threshold in rule.findall(text)}

    with open(os.path.join(zap_dir, "policy.yaml")) as handle:
        named = {}
        for block in re.split(r"\n  - type: activeScan-policy\n", "\n" + handle.read())[1:]:
            named[re.search(r"name:\s*(\S+)", block).group(1)] = rules_of(block)
    scans = []
    for block in re.split(r"\n  - type: ", plan_text)[1:]:
        if not block.startswith("activeScan\n"):
            continue
        if "policyDefinition:" in block:
            scans.append(("its own", rules_of(block)))
        else:
            name = re.search(r"policy:\s*\"?([^\"\s]+)", block).group(1).replace("${ZAP_POLICY}", policy)
            scans.append((name, named[name]))
    return scans


def check(pass_name, plan, policy, work, zap_dir, zap_exit):
    failures = []
    coverage = {"pass": pass_name, "plan": plan, "zapExit": int(zap_exit), "failures": failures}

    if int(zap_exit) != 0:
        failures.append(f"ZAP exited {zap_exit}: the plan did not run cleanly (see zap-{pass_name}.log)")
    if not os.path.exists(os.path.join(work, "report.json")):
        failures.append("ZAP wrote no report")

    requests = table(os.path.join(work, "requests.tsv"), 6)
    rules = table(os.path.join(work, "rules.tsv"), 10)
    stats = table(os.path.join(work, "statistics.tsv"), 3)
    if requests is None or rules is None or stats is None:
        failures.append("ZAP did not write its evidence (requests.tsv, rules.tsv, statistics.tsv): the plan "
                        "stopped before its end")
        return coverage
    requests = [(int(i), method, int(status), identity, operation, int(count))
                for i, method, status, identity, operation, count in (row[:6] for row in requests)]

    # Requests: who sent them, as whom, and what came back.
    by_initiator, by_identity, by_status = collections.Counter(), collections.Counter(), collections.Counter()
    for initiator, method, status, identity, operation, count in requests:
        by_initiator[INITIATORS.get(initiator, f"initiator {initiator}")] += count
        by_identity[identity] += count
        by_status[f"{status // 100}xx"] += count
    coverage["requests"] = {"total": sum(by_initiator.values()), "byInitiator": dict(by_initiator.most_common()),
                            "byIdentity": dict(by_identity.most_common()), "byStatus": dict(sorted(by_status.items()))}

    attack_total = sum(c for i, _, _, _, _, c in requests if i == ACTIVE)
    expected_identity = {"api": "key", "invoke": "key", "session": "session", "ui": "session", "access": "key"}[plan]
    with_identity = sum(c for i, _, _, identity, _, c in requests if i == ACTIVE and identity == expected_identity)
    # A 401 from a sign-in operation is its answer to the credentials in the attacked body, not a lost identity, and
    # neither is a 401 to a request the rule sent without the identity or with a session cookie it had altered
    # (count-requests.js: "none" and "tampered"). What is left is the identity itself being refused.
    # The session plan attacks the sign-out operation with the session itself, so that session is refused until ZAP
    # signs in again: there the ceiling says nothing, and the floor above and the identity after the pass do.
    signs_itself_out = any(operation == "/api/Authentication/Logout" for _, _, _, _, operation, _ in requests)
    signed_out = 0 if signs_itself_out else sum(
        c for i, _, status, identity, operation, c in requests
        if i == ACTIVE and status == 401 and identity == expected_identity
        and not operation.startswith("/api/Authentication/"))
    coverage["identity"] = {"expected": expected_identity, "attackRequests": attack_total,
                            "withIdentity": with_identity, "answered401": signed_out}
    if attack_total == 0:
        failures.append("the active scanner sent no requests")
    else:
        if with_identity / attack_total < IDENTITY_FLOOR:
            failures.append(f"only {with_identity} of {attack_total} attack requests carried the scan identity "
                            f"({expected_identity}); the floor is {IDENTITY_FLOOR:.0%}")
        if plan != "access" and signed_out / attack_total > SIGNED_OUT_CEILING:
            failures.append(f"{signed_out} of {attack_total} attack requests were answered 401: the scan lost its "
                            f"identity part way (the ceiling is {SIGNED_OUT_CEILING:.0%})")

    # scan.sh asks /api/Me with the scan identity's key once ZAP has gone: an identity the attack locked, deleted or
    # stripped of its role shows here even if it happened in the last minute.
    alive = (open(os.path.join(work, "identity-after.txt")).read().strip()
             if os.path.exists(os.path.join(work, "identity-after.txt")) else "not asked")
    coverage["identity"]["afterThePass"] = alive
    if alive != "200":
        failures.append(f"the scan identity no longer works after the pass: /api/Me answered {alive}")

    # scan.sh asks whether the platform is held once ZAP has gone, and releases it: a held platform answers 503 to
    # everything, so what the pass sent after the hold tested nothing.
    held = (open(os.path.join(work, "hold-after.txt")).read().strip()
            if os.path.exists(os.path.join(work, "hold-after.txt")) else "not asked")
    coverage["platformHeldAfterThePass"] = held
    if held != "false":
        failures.append(f"the pass left the platform held ({held}): requests after the hold were turned away with 503")

    # Server errors: an unhandled exception is a finding wherever it came from. gate.py fails on each operation that
    # answered one, as rule "5xx", unless accepted.json explains it.
    samples = collections.defaultdict(list)
    for method, operation, status, url, body, response in (row[:6] for row in table(os.path.join(work, "errors.tsv"), 6) or []):
        samples[(method, operation, int(status))].append({"uri": url, "requestBody": body, "responseBody": response})
    errors = collections.Counter()
    for initiator, method, status, identity, operation, count in requests:
        if status >= 500:
            errors[(method, operation, status)] += count
    coverage["serverErrors"] = [{"method": method, "operation": operation, "status": status, "count": count,
                                 "samples": samples.get((method, operation, status), [])}
                                for (method, operation, status), count in errors.most_common()]

    # Operations: each one requested as itself, then attacked.
    offered = table(os.path.join(work, "operations.tsv"), 3)
    if offered is not None:
        imported, attacked, first_status = collections.Counter(), collections.Counter(), {}
        for initiator, method, status, identity, operation, count in requests:
            key = (method, operation)
            if initiator in IMPORT:
                imported[key] += count
                first_status.setdefault(key, {}).setdefault(identity, collections.Counter())[status] += count
            elif initiator == ACTIVE:
                attacked[key] += count
        keys = [(row[0], row[1]) for row in offered]
        not_imported = [k for k in keys if not imported[k]]
        not_attacked = [k for k in keys if not attacked[k]]
        attack_counts = [attacked[k] for k in keys]
        first = collections.Counter()
        server_errors = []
        for key in keys:
            for identity, statuses in first_status.get(key, {}).items():
                if plan != "access" and identity != expected_identity:
                    continue
                for status, count in statuses.items():
                    first[f"{status // 100}xx"] += count
                    if status >= 500:
                        server_errors.append({"method": key[0], "operation": key[1], "status": status})
        coverage["operations"] = {
            "offered": len(keys), "requested": len(keys) - len(not_imported), "attacked": len(keys) - len(not_attacked),
            "notRequested": [" ".join(k) for k in not_imported], "notAttacked": [" ".join(k) for k in not_attacked],
            "attackRequests": {"fewest": min(attack_counts, default=0),
                               "median": int(statistics.median(attack_counts)) if attack_counts else 0,
                               "most": max(attack_counts, default=0)},
            "firstRequestStatus": dict(sorted(first.items())),
            "serverErrors": server_errors,
            "outsideTheDocument": sum(c for i, m, _, _, o, c in requests if i == ACTIVE and o == "(no operation)"),
        }
        if plan == "ui":
            # The crawl is not held to the whole document, but it is held to getting in: the operations the
            # application itself called while the spiders drove it. A crawl that only ever saw the sign-in page
            # calls two and finds plenty of URLs, all of them scripts.
            crawled = {(m, o) for i, m, _, _, o, c in requests if i in CRAWL and o != "(no operation)"}
            coverage["operations"].update(requested=len(crawled), notRequested=[], notAttacked=[], serverErrors=[])
            if len(crawled) < CRAWL_FLOOR:
                failures.append(f"the spiders drove the application into calling only {len(crawled)} operations of "
                                f"the API; the floor is {CRAWL_FLOOR}: the crawl did not get past the sign-in page")
        else:
            if not_imported:
                failures.append(f"{len(not_imported)} of {len(keys)} operations were never requested")
            if not_attacked:
                failures.append(f"{len(not_attacked)} of {len(keys)} operations were never attacked")
            if server_errors:
                failures.append(f"{len(server_errors)} operations answered an ordinary request with a server error")
        if plan == "access":
            coverage["access"] = access(keys, first_status, zap_dir, failures)

    # Rules: every one the policy turns on, completed, in every scan.
    expected_scans = policy_rules(zap_dir, open(os.path.join(zap_dir, "plans", plan + ".yaml")).read(), policy)
    ran = collections.defaultdict(dict)
    for scan, rule_id, name, strength, threshold, state, reason, sent, alerts, elapsed in (r[:10] for r in rules):
        ran[int(scan)][int(rule_id)] = {"id": int(rule_id), "name": name, "strength": strength.lower(),
                                        "threshold": threshold.lower(), "state": state, "reason": reason,
                                        "requests": int(sent), "alerts": int(alerts), "seconds": int(elapsed) // 1000}
    coverage["scans"] = []
    if len(ran) != len(expected_scans):
        failures.append(f"the plan has {len(expected_scans)} active scans and {len(ran)} ran")
    for (scan, done), (policy_name, expected) in zip(sorted(ran.items()), expected_scans):
        on = {i: rule for i, rule in expected.items() if rule[2] != "off"}
        missing = [f"{i} {on[i][0]}" for i in on if i not in done]
        incomplete = [f"{r['id']} {r['name']} ({r['state']}{': ' + r['reason'] if r['reason'] else ''})"
                      for i, r in done.items() if i in on and r["state"] != "completed"]
        unreviewed = [f"{r['id']} {r['name']}" for i, r in done.items() if i not in expected]
        weaker = [f"{r['id']} {r['name']} ran at {r['strength']}/{r['threshold']}, the policy says "
                  f"{on[i][1]}/{on[i][2]}" for i, r in done.items()
                  if i in on and (r["strength"], r["threshold"]) != (on[i][1], on[i][2])]
        coverage["scans"].append({
            "scan": scan, "policy": policy_name, "rulesOn": len(on), "rulesOff": len(expected) - len(on),
            "completed": sum(1 for i, r in done.items() if i in on and r["state"] == "completed"),
            "requests": sum(r["requests"] for r in done.values()),
            "seconds": sum(r["seconds"] for r in done.values()),
            "strengths": dict(collections.Counter(f"{rule[1]}/{rule[2]}" for rule in on.values()).most_common()),
            "missing": missing, "incomplete": incomplete, "unreviewed": unreviewed, "weaker": weaker,
            "rules": sorted(done.values(), key=lambda r: -r["seconds"]),
        })
        for label, items in (("did not run", missing), ("did not complete", incomplete),
                             ("ran but policy.yaml does not name", unreviewed), ("ran weaker than the policy", weaker)):
            if items:
                failures.append(f"scan {scan}: {len(items)} rule(s) {label}: " + "; ".join(items[:8])
                                + (f" and {len(items) - 8} more" if len(items) > 8 else ""))

    wanted = ("automation.spider.urls.added", "spiderAjax.urls.added", "stats.auth.success", "stats.auth.failure",
              "stats.auth.state.loggedin", "stats.auth.state.loggedout", "openapi.urls.added")
    kept = collections.Counter()
    for site, key, value in (row[:3] for row in stats):
        for name in wanted:
            if key.endswith(name) and value.lstrip("-").isdigit():
                kept[name] += int(value)
    coverage["statistics"] = dict(kept)
    return coverage


def access(keys, first_status, zap_dir, failures):
    """Who each operation answered. Anonymous is the import without credentials, restricted the one with."""
    allowed = {}
    for who, method, template, reason in table(os.path.join(zap_dir, "access-allowed.tsv"), 4) or []:
        if not who.startswith("#"):
            allowed[(who, method.upper(), template)] = reason
    used, result = set(), {}
    for who, identity in (("anonymous", "none"), ("restricted", "key")):
        refused = undetermined = 0
        explained, open_ = [], []
        unasked = []
        for method, template in keys:
            statuses = first_status.get((method, template), {}).get(identity)
            if not statuses:
                unasked.append(f"{method} {template}")
                continue
            answered = sorted(s for s in statuses if s not in REFUSED[who] and s not in UNDETERMINED[who])
            if answered:
                entry = {"method": method, "operation": template, "status": answered[0]}
                if (who, method, template) in allowed:
                    used.add((who, method, template))
                    explained.append(dict(entry, reason=allowed[(who, method, template)]))
                else:
                    open_.append(entry)
            elif any(s in REFUSED[who] for s in statuses):
                refused += 1
            else:
                undetermined += 1
        result[who] = {"refused": refused, "undetermined": undetermined, "explained": explained, "open": open_,
                       "notAsked": len(unasked)}
        if unasked:
            failures.append(f"{len(unasked)} operations were never asked for as {who}")
        if open_:
            failures.append(f"{len(open_)} operations answered the {who} identity and access-allowed.tsv does not "
                            f"explain them: " + "; ".join(f"{e['method']} {e['operation']} ({e['status']})"
                                                           for e in open_[:6])
                            + (f" and {len(open_) - 6} more" if len(open_) > 6 else ""))
    stale = sorted(set(allowed) - used)
    result["stale"] = [" ".join(entry) for entry in stale]
    if stale:
        failures.append(f"{len(stale)} access-allowed.tsv entries no longer match an operation that answers: "
                        + "; ".join(" ".join(entry) for entry in stale[:6]))
    return result


def show(path):
    with open(path) as handle:
        coverage = json.load(handle)
    print(f"ZAP pass {coverage['pass']} coverage")
    requests = coverage.get("requests")
    if requests:
        print(f"  requests: {requests['total']} "
              + ", ".join(f"{name} {count}" for name, count in requests["byInitiator"].items()))
        print("  by identity: " + ", ".join(f"{k} {v}" for k, v in requests["byIdentity"].items())
              + "; by status: " + ", ".join(f"{k} {v}" for k, v in requests["byStatus"].items()))
    operations = coverage.get("operations")
    if operations:
        attack = operations["attackRequests"]
        print(f"  operations: {operations['offered']} offered, {operations['requested']} requested, "
              f"{operations['attacked']} attacked; attack requests per operation fewest {attack['fewest']}, "
              f"median {attack['median']}, most {attack['most']}; first request "
              + ", ".join(f"{k} {v}" for k, v in operations["firstRequestStatus"].items()))
    for scan in coverage.get("scans", []):
        print(f"  scan {scan['scan']} ({scan['policy']} policy): {scan['completed']} of {scan['rulesOn']} rules completed, "
              f"{scan['requests']} requests, {scan['seconds'] // 60} rule minutes; slowest "
              + ", ".join(f"{r['id']} {r['seconds']}s" for r in scan["rules"][:5]))
    for who, result in coverage.get("access", {}).items():
        if isinstance(result, dict):
            print(f"  access as {who}: {result['refused']} refused, {result['undetermined']} rejected before "
                  f"authentication, {len(result['explained'])} answered and explained, {len(result['open'])} "
                  f"answered and unexplained")
    if coverage.get("statistics"):
        print("  statistics: " + ", ".join(f"{k} {v}" for k, v in sorted(coverage["statistics"].items())))
    for error in coverage.get("serverErrors", [])[:10]:
        print(f"  server error: {error['status']} from {error['method']} {error['operation']}, {error['count']} times")
    if not coverage["failures"]:
        print("  the pass did everything it was asked to")
        return 0
    for failure in coverage["failures"]:
        print(f"::error::ZAP pass {coverage['pass']}: {failure}")
    return 1


if __name__ == "__main__":
    command, arguments = (sys.argv[1], sys.argv[2:]) if len(sys.argv) > 1 else ("", [])
    if command == "operations" and len(arguments) == 1:
        for row in operations_of(arguments[0]):
            print("\t".join(row))
    elif command == "check" and len(arguments) == 6:
        json.dump(check(*arguments), sys.stdout, indent=1)
    elif command == "show" and len(arguments) == 1:
        sys.exit(show(arguments[0]))
    else:
        sys.exit(__doc__)
