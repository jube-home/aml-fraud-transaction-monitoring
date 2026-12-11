import json
import os
import sys
import urllib.parse

from case_work import sql
from jube_api import JubeApi

HERE = os.path.dirname(os.path.abspath(__file__))
MANIFEST = os.path.join(HERE, "..", "..", "Jube.Tests", "Migrations", "UpgradeStates", "client-manifest.json")
CHILDREN = ["RequestXPath", "InlineFunction", "InlineScript", "GatewayRule", "Sanction", "AbstractionRule",
            "AbstractionCalculation", "TtlCounter", "List", "Dictionary", "Adaptation", "ActivationRule", "Tag",
            "ReprocessingRule"]
ROLES = ["zzclient.admin", "zzclient.analyst", "zzclient.author"]


def allowed(status):
    return 200 <= status < 300


def names(result):
    if isinstance(result, list):
        return sorted(str(r.get("name")) for r in result if isinstance(r, dict))
    return None


def case_view(result):
    if not isinstance(result, dict):
        return None
    lowered = {k.lower(): v for k, v in result.items()}
    return {k: lowered.get(k) for k in ["casekey", "casekeyvalue", "caseworkflowstatusguid", "locked", "diary", "closedstatusid"]}


def notes(result):
    if not isinstance(result, list):
        return None
    return len([r for r in result if isinstance(r, dict) and {k.lower(): v for k, v in r.items()}.get("note") != "Migrated Document"])


def file_view(result):
    if not isinstance(result, list):
        return None
    return sorted(str({k.lower(): v for k, v in r.items()}.get("name")) for r in result if isinstance(r, dict))


def main():
    control_base, upgraded_base, database = sys.argv[1], sys.argv[2], sys.argv[3]
    manifest = json.load(open(MANIFEST))
    client = manifest["models"]["ZzClient Card Payments"]
    model_id = client["model"]["id"]
    findings, passed = [], []

    def check(name, ok, detail=""):
        (passed if ok else findings).append(f"{name}{': ' + detail if detail and not ok else ''}")

    sessions = {}
    for user, entry in manifest["users"].items():
        password = entry.get("password") or entry.get("initial")
        outcome = []
        for base in (control_base, upgraded_base):
            api = JubeApi(base)
            try:
                api.sign_in(user, password)
                outcome.append(True)
                sessions.setdefault(user, []).append(api)
            except RuntimeError:
                outcome.append(False)
        check(f"sign in {user} (control {outcome[0]}, version 2 {outcome[1]})", outcome[0] == outcome[1])

    cases = sql(database, f"""select c."Id", c."CaseKey", c."CaseKeyValue" from "Case" c
                             where c."CaseWorkflowGuid" = '{client["workflow"]["guid"]}' order by c."Id" """)
    paths = [("models", "/api/EntityAnalysisModel", names)]
    paths += [(f"model child {c}", f"/api/EntityAnalysisModel{c}/ByEntityAnalysisModelId/{model_id}", names) for c in CHILDREN]
    for case_id, key, value in cases:
        query = urllib.parse.urlencode({"key": key, "value": value})
        paths += [(f"case {case_id}", f"/api/GetCaseByIdQuery/{case_id}", case_view),
                  (f"case notes {key}={value}", f"/api/CaseNote/ByCaseKeyValue?{query}", notes),
                  (f"case files {key}={value}", f"/api/CaseFile/ByCaseKeyValue?{query}", file_view),
                  (f"case events {key}={value}", f"/api/GetCaseEventByCaseKeyValueQuery?{query}",
                   lambda r: len(r) if isinstance(r, list) else None)]

    for user in ROLES:
        if len(sessions.get(user, [])) != 2:
            findings.append(f"{user}: could not sign in on both, role checks skipped")
            continue
        control, upgraded = sessions[user]
        for label, path, view in paths:
            status_a, result_a, _ = control.call("GET", path)
            status_b, result_b, _ = upgraded.call("GET", path)
            name = f"{user} {label}"
            if allowed(status_a) and not allowed(status_b):
                check(name, False, f"allowed on control ({status_a}), refused on version 2 ({status_b})")
                continue
            if not allowed(status_a):
                check(f"{name} (control {status_a}, version 2 {status_b})", True)
                continue
            view_a, view_b = view(result_a), view(result_b)
            if label.startswith("case events"):
                check(name, view_b is not None and view_a is not None and view_b >= view_a,
                      f"control {view_a} events, version 2 {view_b}")
            else:
                check(name, view_a == view_b, f"control {json.dumps(view_a)[:300]} version 2 {json.dumps(view_b)[:300]}")

    print(f"passed ({len(passed)}):")
    for line in passed:
        print("  ", line)
    print(f"findings ({len(findings)}):")
    for line in findings:
        print("  ", line)
    sys.exit(1 if findings else 0)


if __name__ == "__main__":
    main()
