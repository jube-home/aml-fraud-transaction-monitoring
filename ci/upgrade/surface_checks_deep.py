import json
import os
import sys
import time

from case_work import sql
from jube_api import JubeApi

HERE = os.path.dirname(os.path.abspath(__file__))
MANIFEST = os.path.join(HERE, "..", "..", "Jube.Tests", "Migrations", "UpgradeStates", "client-manifest.json")


def lower(result):
    if isinstance(result, dict):
        return {k.lower(): lower(v) for k, v in result.items()}
    if isinstance(result, list):
        return [lower(v) for v in result]
    return result


def sink_count(path):
    if not os.path.exists(path):
        return 0
    return sum(1 for line in open(path) if '"kind": "http"' in line)


def main():
    control_base, upgraded_base, database, sinks = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4]
    manifest = json.load(open(MANIFEST))
    client = manifest["models"]["ZzClient Card Payments"]
    workflow, model_id = client["workflow"], client["model"]["id"]
    results = []

    def sign(user, base):
        api = JubeApi(base)
        api.sign_in(user, manifest["users"][user]["password"])
        return api

    def record(name, ok, detail=""):
        results.append((name, ok, detail))

    roles = {u: (sign(u, control_base), sign(u, upgraded_base)) for u in ["zzclient.admin", "zzclient.analyst", "zzclient.author"]}
    analyst_c, analyst_u = roles["zzclient.analyst"]
    lead_c, lead_u = roles["zzclient.admin"]
    author_c, author_u = roles["zzclient.author"]
    filters = sql(database, f"""select "Guid", "Name", "FilterJson", "SelectJson" from "CaseWorkflowFilter"
                               where "CaseWorkflowId" = {workflow["id"]} and coalesce("Deleted", 0) = 0 order by "Id" """)
    for guid, name, filter_json, select_json in filters:
        status, compiled, _ = analyst_c.call("POST", "/api/SessionCaseSearchCompiledSql",
                                             {"caseWorkflowGuid": workflow["guid"], "caseWorkflowFilterGuid": guid,
                                              "filterJson": filter_json, "selectJson": select_json})
        control_ids = None
        if status == 200:
            status, executed, _ = analyst_c.call("GET", f"/api/SessionCaseSearchCompiledSql/ByGuid/{compiled['guid']}")
            if status == 200:
                control_ids = [r["Id"] for r in executed["rows"]]
        status_u, ran, _ = analyst_u.call("POST", "/api/CaseSearch/Run", {"caseWorkflowGuid": workflow["guid"], "caseWorkflowFilterGuid": guid,
                                                                          "sort": 7, "take": 200})
        upgraded_ids = [r["caseId"] for r in ran["rows"]] if status_u == 200 else None
        record(f"case search filter '{name}': same case ids in the same order (control {control_ids}, version 2 {upgraded_ids})",
               control_ids is not None and control_ids == upgraded_ids, f"control {control_ids} version 2 {upgraded_ids}")

    displays = [r[0] for r in sql(database, f"""select "Id" from "CaseWorkflowDisplay" where "CaseWorkflowId" = {workflow["id"]} order by 1""")]
    forms = [r[0] for r in sql(database, f"""select "Id" from "CaseWorkflowForm" where "CaseWorkflowId" = {workflow["id"]} order by 1""")]
    macros = [r for r in sql(database, f"""select "Id", "Name" from "CaseWorkflowMacro" where "CaseWorkflowId" = {workflow["id"]} order by 1""")]
    case_id = int(sql(database, f"""select "Id" from "Case" where "CaseWorkflowGuid" = '{workflow["guid"]}' order by 1 limit 1 offset 2""")[0][0])
    case_key, case_value = sql(database, f"""select "CaseKey", "CaseKeyValue" from "Case" where "Id" = {case_id}""")[0]

    for display in displays:
        a = analyst_c.call("POST", "/api/CaseWorkflowDisplayExecution", {"caseId": case_id, "caseWorkflowDisplayId": int(display)})
        b = analyst_u.call("POST", "/api/CaseWorkflowDisplayExecution", {"caseId": case_id, "caseWorkflowDisplayId": int(display)})
        record(f"display {display} executes ({a[0]} control, {b[0]} version 2)", a[0] == 200 and b[0] == 200, f"{a[0]} {str(a[1])[:200]} / {b[0]} {str(b[1])[:200]}")
        if a[0] == 200 and b[0] == 200:
            record(f"display {display} renders the same content", lower(a[1]) == lower(b[1]), f"{str(a[1])[:300]} / {str(b[1])[:300]}")
    for form in forms:
        a = lead_c.call("GET", f"/api/CaseWorkflowForm/{form}")
        b = lead_u.call("GET", f"/api/CaseWorkflowForm/{form}")
        record(f"form {form} readable ({a[0]} control, {b[0]} version 2)", a[0] == 200 and b[0] == 200)
        if a[0] == 200 and b[0] == 200:
            ha, hb = lower(a[1]), lower(b[1])
            same = {k: ha.get(k) == hb.get(k) for k in ("html", "name", "description", "active") if k in ha}
            record(f"form {form} html and name unchanged", all(same.values()), str(same))
        body = {"caseId": case_id, "caseWorkflowFormId": int(form), "caseKey": case_key, "caseKeyValue": case_value,
                "payload": {"SpokeToCustomer": "No", "Outcome": "Fraud", "CallNotes": "deep check"}}
        sa, sb = analyst_c.call("POST", "/api/CaseWorkflowFormEntry", body), analyst_u.call("POST", "/api/CaseWorkflowFormEntry", body)
        record(f"form {form} submit ({sa[0]} control, {sb[0]} version 2)", sa[0] == 200 and sb[0] == 200, f"{str(sa[1])[:200]} / {str(sb[1])[:200]}")

    for macro_id, name in macros:
        before_c = sink_count(sinks)
        a = analyst_c.call("POST", "/api/CaseWorkflowMacroExecution", {"caseId": case_id, "caseWorkflowMacroId": int(macro_id)})
        time.sleep(3)
        mid = sink_count(sinks)
        b = analyst_u.call("POST", "/api/CaseWorkflowMacroExecution", {"caseId": case_id, "caseWorkflowMacroId": int(macro_id)})
        time.sleep(3)
        after = sink_count(sinks)
        record(f"macro '{name}' executes ({a[0]} control, {b[0]} version 2); http sink hits control {mid - before_c}, version 2 {after - mid}",
               a[0] == b[0] == 200 and (mid - before_c) == (after - mid), f"{str(a[1])[:150]} / {str(b[1])[:150]}")

    children = [("activation rule", "EntityAnalysisModelActivationRule", f"/ByEntityAnalysisModelId/{model_id}"),
                ("abstraction rule", "EntityAnalysisModelAbstractionRule", f"/ByEntityAnalysisModelId/{model_id}"),
                ("gateway rule", "EntityAnalysisModelGatewayRule", f"/ByEntityAnalysisModelId/{model_id}"),
                ("ttl counter", "EntityAnalysisModelTtlCounter", f"/ByEntityAnalysisModelId/{model_id}")]
    for label, route, list_path in children:
        status, rows, _ = author_u.call("GET", f"/api/{route}{list_path}")
        if status != 200 or not rows:
            record(f"save {label} unchanged: list ({status})", False)
            continue
        row = rows[0]
        status, current, _ = author_u.call("GET", f"/api/{route}/{row['id']}")
        saved, result, _ = author_u.call("PUT", f"/api/{route}", current)
        record(f"save {label} unchanged returns success on version 2 ({saved})", saved == 200, str(result)[:300])
    list_id = int(sql(database, f"""select "Id" from "EntityAnalysisModelList" where "EntityAnalysisModelGuid" = '{client["model"]["guid"]}' order by 1 limit 1""")[0][0])
    for label, api in (("control", author_c), ("version 2", author_u)):
        status, rows, _ = api.call("GET", f"/api/EntityAnalysisModelListValue/ByEntityAnalysisModelListId?entityAnalysisModelListId={list_id}")
        if status == 200 and rows:
            status, current, _ = api.call("GET", f"/api/EntityAnalysisModelListValue/{rows[0]['id']}")
            saved, result, _ = api.call("PUT", "/api/EntityAnalysisModelListValue", current)
            record(f"save list value unchanged on {label} ({saved})", saved == 200, str(result)[:300])
        else:
            record(f"list value read on {label} ({status})", False)
    for label, route, ids, api in (("form", "CaseWorkflowForm", forms, lead_u), ("display", "CaseWorkflowDisplay", displays, lead_u)):
        for child in ids:
            status, current, _ = api.call("GET", f"/api/{route}/{child}")
            saved, result, _ = api.call("PUT", f"/api/{route}", current)
            record(f"save {label} {child} unchanged on version 2 ({saved})", saved == 200, str(result)[:300])

    service_c, service_u = JubeApi(control_base), JubeApi(upgraded_base)
    service_c.api_key = service_u.api_key = manifest["users"]["zzclient.service"]["apiKey"]
    a, b = service_c.call("GET", "/api/Invoke/Sanction?name=Robert%20Mugabe&distance=2"), service_u.call("GET", "/api/Invoke/Sanction?name=Robert%20Mugabe&distance=2")
    record(f"sanction endpoint ({a[0]} control, {b[0]} version 2)", a[0] == b[0], f"{str(a[1])[:200]} / {str(b[1])[:200]}")
    entry = sql(database, f"""select "EntityAnalysisModelInstanceEntryGuid" from "Archive" where "EntityAnalysisModelId" = {model_id} order by "Id" desc limit 1""")[0][0]
    a = service_c.call("PUT", "/api/Invoke/Archive/Tag", {"entityAnalysisModelInstanceEntryGuid": entry, "tag": ["Chargeback"]})
    b = service_u.call("PUT", "/api/Invoke/Archive/Tag", {"entityAnalysisModelInstanceEntryGuid": entry, "tag": ["Chargeback"]})
    record(f"tag endpoint ({a[0]} control, {b[0]} version 2)", a[0] == b[0], f"{str(a[1])[:200]} / {str(b[1])[:200]}")

    for name, ok, detail in results:
        print(("PASS " if ok else "FAIL ") + name + ("" if ok or not detail else f": {detail[:400]}"))
    print(f"{sum(1 for r in results if r[1])} pass, {sum(1 for r in results if not r[1])} fail")
    sys.exit(0 if all(r[1] for r in results) else 1)


if __name__ == "__main__":
    main()
