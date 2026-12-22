import json
import os
import subprocess
import sys
import uuid

from jube_api import JubeApi

HERE = os.path.dirname(os.path.abspath(__file__))
MANIFEST = os.path.join(HERE, "..", "..", "Jube.Tests", "Migrations", "UpgradeStates", "client-manifest.json")


def sql(database, query):
    result = subprocess.run(["docker", "exec", "postgres-upgrade", "psql", "-U", "postgres", "-d", database, "-At", "-F", "|", "-c", query],
                            check=True, capture_output=True, text=True)
    return [line.split("|") for line in result.stdout.strip().splitlines() if line]


def multipart(fields, name, content):
    boundary = uuid.uuid4().hex
    parts = []
    for key, value in fields.items():
        parts.append(f"--{boundary}\r\nContent-Disposition: form-data; name=\"{key}\"\r\n\r\n{value}\r\n".encode())
    parts.append(f"--{boundary}\r\nContent-Disposition: form-data; name=\"files\"; filename=\"{name}\"\r\n"
                 f"Content-Type: text/plain\r\n\r\n".encode() + content + b"\r\n")
    parts.append(f"--{boundary}--\r\n".encode())
    return b"".join(parts), f"multipart/form-data; boundary={boundary}"


def main():
    base, database = sys.argv[1], sys.argv[2]
    manifest = json.load(open(MANIFEST))
    client = manifest["models"]["ZzClient Card Payments"]
    workflow = client["workflow"]
    statuses = client["statuses"]
    analyst = JubeApi(base)
    analyst.sign_in("zzclient.analyst", manifest["users"]["zzclient.analyst"]["password"])
    log = {}
    lead = JubeApi(base)
    lead.sign_in("zzclient.admin", manifest["users"]["zzclient.admin"]["password"])
    for table, key in [("CaseWorkflowForm", "caseWorkflowFormGuid"), ("CaseWorkflowMacro", "caseWorkflowMacroGuid"),
                       ("CaseWorkflowAction", "caseWorkflowActionGuid"), ("CaseWorkflowDisplay", "caseWorkflowDisplayGuid"),
                       ("CaseWorkflowXPath", "caseWorkflowXPathGuid"), ("CaseWorkflowFilter", "caseWorkflowFilterGuid")]:
        granted = {r[0] for r in sql(database, f"""select g."RoleRegistryGuid"::text || '/' || g."{table}Guid"::text from "{table}Role" g""")}
        for child in sql(database, f"""select "Guid" from "{table}" where "CaseWorkflowId" = {workflow["id"]}"""):
            for role_name in ["Fraud Operations Lead", "Fraud Analyst"]:
                role_guid = manifest["ids"]["roles"][role_name]["guid"]
                if f"{role_guid}/{child[0]}" in granted:
                    continue
                status, result, _ = lead.call("POST", f"/api/{table}Role", {key: child[0], "roleRegistryGuid": role_guid})
                log[f"grant {table} {child[0][:8]} {role_name}"] = status if status == 200 else f"{status} {json.dumps(result)[:200]}"
    resume = len(sys.argv) > 3
    for key, value in [] if resume else [("AccountId", "ACC-HIGH"), ("AccountId", "ACC-BLOCK"), ("DeviceId", "DEV-ACC-GMAIL")]:
        status, result, _ = analyst.call("POST", "/api/Case/CreateFromCaseKeyValue",
                                         {"caseWorkflowGuid": workflow["guid"], "caseWorkflowStatusGuid": statuses["Open"]["guid"],
                                          "caseKey": key, "caseKeyValue": value})
        log[f"create {key}={value}"] = status
    cases = sql(database, f"""select c."Id", c."CaseKey", c."CaseKeyValue" from "Case" c
                             where c."CaseWorkflowGuid" = '{workflow["guid"]}' order by c."Id" """)
    log["cases"] = cases
    ids = [int(c[0]) for c in cases]

    def update(case_id, **patch):
        current = analyst.ok("GET", f"/api/GetCaseByIdQuery/{case_id}")
        body = {k: current.get(k) for k in ["id", "diaryDate", "caseWorkflowStatusGuid", "locked", "closedStatusId", "diary", "rating",
                                             "caseKey", "caseKeyValue"]}
        body["payload"] = current.get("json")
        body["rating"] = 3
        body.update(patch)
        if body.get("locked"):
            body["lockedUser"] = "zzclient.analyst"
        status, result, _ = analyst.call("PUT", "/api/Case", body)
        return status if status == 200 else f"{status} {json.dumps(result)[:300]}"

    log["review 0"] = update(ids[0], caseWorkflowStatusGuid=statuses["Review"]["guid"])
    log["review 1"] = update(ids[1], caseWorkflowStatusGuid=statuses["Review"]["guid"])
    log["closed-fraud by analyst refused"] = update(ids[1], caseWorkflowStatusGuid=statuses["Closed Fraud"]["guid"])
    log["close 1 genuine"] = update(ids[1], caseWorkflowStatusGuid=statuses["Closed Genuine"]["guid"], closedStatusId=3)
    log["lock 0"] = update(ids[0], locked=True)
    log["diary 2"] = update(ids[2], diary=True, diaryDate="2026-12-31T00:00:00+00:00")
    action = int(sql(database, f"""select "Id" from "CaseWorkflowAction" where "CaseWorkflowId" = {workflow["id"]} order by 1 limit 1""")[0][0])
    for case_id, (key, value) in zip(ids, [(c[1], c[2]) for c in cases]):
        payload = analyst.ok("GET", f"/api/GetCaseByIdQuery/{case_id}").get("json")
        status, result, _ = analyst.call("POST", "/api/CaseNote", {"note": f"Analyst note on {value}", "actionId": action, "priorityId": 1,
                                                                   "caseKey": key, "caseKeyValue": value, "caseId": case_id,
                                                                   "payload": payload})
        log[f"note {case_id}"] = status if status == 200 else f"{status} {json.dumps(result)[:300]}"
    for case_id, (key, value) in [] if resume else list(zip(ids, [(c[1], c[2]) for c in cases]))[:2]:
        body, content_type = multipart({"caseKey": key, "caseKeyValue": value, "caseId": case_id}, f"evidence-{case_id}.txt",
                                       f"Evidence for case {case_id}\n".encode() * 20)
        status, result, _ = analyst.call("POST", "/api/CaseFile/Upload", raw=body, content_type=content_type)
        log[f"file {case_id}"] = status
    form = sql(database, f"""select "Id" from "CaseWorkflowForm" where "CaseWorkflowId" = {workflow["id"]} order by 1 limit 1""")[0][0]
    status, result, _ = analyst.call("POST", "/api/CaseWorkflowFormEntry",
                                {"caseId": ids[2], "caseWorkflowFormId": int(form), "caseKey": cases[2][1], "caseKeyValue": cases[2][2],
                                 "payload": {"SpokeToCustomer": "Yes", "Outcome": "Genuine", "CallNotes": "Customer confirmed"}})
    log["form entry"] = status if status == 200 else f"{status} {json.dumps(result)[:300]}"
    for macro_id in [int(r[0]) for r in sql(database, f"""select "Id" from "CaseWorkflowMacro" where "CaseWorkflowId" = {workflow["id"]} order by 1""")]:
        status, result, _ = analyst.call("POST", "/api/CaseWorkflowMacroExecution", {"caseId": ids[2], "caseWorkflowMacroId": macro_id})
        log[f"macro {macro_id}"] = status if status == 200 else f"{status} {json.dumps(result)[:300]}"
    service = JubeApi(base)
    service.api_key = manifest["users"]["zzclient.service"]["apiKey"]
    entries = sql(database, f"""select a."EntityAnalysisModelInstanceEntryGuid" from "Archive" a
                               where a."EntityAnalysisModelId" = {client["model"]["id"]} order by a."Id" limit 2""")
    for entry in [] if resume else entries:
        status, _, _ = service.call("PUT", "/api/Invoke/Archive/Tag", {"entityAnalysisModelInstanceEntryGuid": entry[0], "tag": ["Chargeback"]})
        log[f"tag {entry[0]}"] = status
    manifest["cases"] = {"ids": ids, "log": log}
    with open(MANIFEST, "w") as handle:
        json.dump(manifest, handle, indent=2)
        handle.write("\n")
    print(json.dumps(log, indent=1))


if __name__ == "__main__":
    main()
