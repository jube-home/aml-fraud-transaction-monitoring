import copy
import json
import os
import sys
import time

from jube_api import JubeApi

HERE = os.path.dirname(os.path.abspath(__file__))
MANIFEST = os.path.join(HERE, "..", "..", "Jube.Tests", "Migrations", "UpgradeStates", "client-manifest.json")
EXAMPLE_GUID = "90c425fd-101a-420b-91d1-cb7a24a969cc"
AUDIT = ["id", "guid", "createdUser", "createdDate", "updatedUser", "updatedDate", "version", "deletedUser", "deletedDate",
         "inheritedId", "activationCounter", "activationCounterDate", "evaluationCounter"]
KIND = {"Model": 1, "List": 2, "ListValue": 3, "Dictionary": 4, "DictionaryKvp": 5, "RequestXPath": 6, "InlineScript": 7,
        "InlineFunction": 8, "GatewayRule": 9, "Sanction": 10, "AbstractionRule": 11, "AbstractionCalculation": 12,
        "TtlCounter": 13, "Adaptation": 14, "ActivationRule": 16, "Tag": 17}
VERSION_ONE_PERMISSIONS = list(range(1, 27)) + list(range(28, 41)) + [42, 43, 44, 45, 46, 47, 48, 60, 61, 62, 63, 64, 65, 66]
MODEL_PERMISSIONS = [3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 17, 37, 44, 45]


TEMPLATES = {}


def template(admin, path):
    if path not in TEMPLATES:
        rows = admin.ok("GET", path)
        TEMPLATES[path] = rows[0]
    row = copy.deepcopy(TEMPLATES[path])
    for key in AUDIT:
        row.pop(key, None)
    for key, value in list(row.items()):
        if value == "\u0000":
            row[key] = "h"
    return row


class Builder:
    def __init__(self, base, admin_password):
        self.base = base
        self.admin = JubeApi(base)
        self.admin.sign_in("Administrator", admin_password)
        self.manifest = json.load(open(MANIFEST))
        self.manifest.setdefault("users", {})
        self.manifest["users"]["Administrator"] = {"password": admin_password, "tenant": 1}
        self.ids = self.manifest.setdefault("ids", {})
        for path in ["/api/EntityAnalysisModel", "/api/VisualisationRegistry"] + [
                f"/api/EntityAnalysisModel{c}/ByEntityAnalysisModelId/1" for c in
                ["RequestXPath", "InlineFunction", "GatewayRule", "AbstractionRule", "AbstractionCalculation", "TtlCounter", "List",
                 "Dictionary", "Sanction", "Tag", "Adaptation", "ActivationRule"]] + [
                f"/api/CaseWorkflow{c}/ByCasesWorkflowId/1" for c in ["XPath", "Form", "Display", "Macro", "Action", "Filter"]] + [
                "/api/CaseWorkflowStatus/ByCaseWorkflowId/1", "/api/VisualisationRegistryDatasource/ByVisualisationRegistryId/1",
                "/api/VisualisationRegistryParameter/ByVisualisationRegistryId/1"]:
            template(self.admin, path)

    def save(self):
        with open(MANIFEST, "w") as handle:
            json.dump(self.manifest, handle, indent=2)
            handle.write("\n")

    def switch(self, api, user, tenant):
        api.ok("PUT", "/api/UserInTenant", {"user": user, "tenantRegistryId": tenant})

    def approve(self, kind, row):
        status, result, _ = self.admin.call("POST", "/api/EntityApproval/Approve",
                                            {"kind": KIND[kind], "entityId": row["id"], "version": row.get("version") or 1,
                                             "note": "Upgrade client state"})
        if status != 200 and "already" not in json.dumps(result):
            raise RuntimeError(f"approve {kind} {row['id']}: {status} {result}")

    def user(self, api, name, role_guid, active=True):
        created = api.ok("POST", "/api/UserRegistry", {"name": name, "roleRegistryGuid": role_guid, "email": "sink@jube.io",
                                                       "active": active, "passwordLocked": False})
        password = api.ok("POST", "/api/UserRegistry/SetPassword", {"id": created["id"], "wirePasswordHash": False})
        initial = password.get("password") if isinstance(password, dict) else password
        return created, initial

    def security(self):
        tenant = self.admin.ok("POST", "/api/TenantRegistry", {"name": "ZzClient Bank", "description": "Upgrade client tenant",
                                                               "active": True, "locked": False})
        self.ids["tenant"] = tenant["id"]
        self.switch(self.admin, "Administrator", tenant["id"])
        roles = {}
        for name, permissions in [("Fraud Operations Lead", VERSION_ONE_PERMISSIONS), ("Fraud Analyst", [1, 28]),
                                  ("Model Author", MODEL_PERMISSIONS)]:
            role = self.admin.ok("POST", "/api/RoleRegistry", {"name": name, "active": True, "locked": False})
            for permission in permissions:
                self.admin.ok("POST", "/api/RoleRegistryPermission",
                              {"roleRegistryId": role["id"], "permissionSpecificationId": permission, "active": True,
                               "locked": False})
            roles[name] = role
        self.ids["roles"] = {k: {"id": v["id"], "guid": v["guid"]} for k, v in roles.items()}
        users = {}
        for name, role, active in [("zzclient.admin", "Fraud Operations Lead", True), ("zzclient.analyst", "Fraud Analyst", True),
                                   ("zzclient.author", "Model Author", True), ("zzclient.service", "Fraud Operations Lead", True),
                                   ("zzclient.inactive", "Fraud Analyst", False), ("zzclient.deleted", "Fraud Analyst", True)]:
            created, initial = self.user(self.admin, name, roles[role]["guid"], active)
            users[name] = {"id": created["id"], "initial": initial, "role": role, "tenant": tenant["id"]}
        for name in ["zzclient.admin", "zzclient.analyst", "zzclient.author", "zzclient.service"]:
            password = "ZzUpgrade!" + name.split(".")[1].capitalize() + "1"
            api = JubeApi(self.base)
            api.sign_in(name, users[name]["initial"], password)
            users[name]["password"] = password
        self.admin.ok("DELETE", f"/api/UserRegistry/{users['zzclient.deleted']['id']}")
        key = self.admin.ok("POST", "/api/UserRegistryApiKey", {"userRegistryId": users["zzclient.service"]["id"],
                                                                "name": "ZzClient Service Key", "description": "Invoke"})
        users["zzclient.service"]["apiKey"] = key["apiKeyDisplay"]
        self.manifest["users"].update(users)
        self.save()

    def child(self, api, kind, path, body, approve=True):
        row = api.ok("POST", path, body)
        if approve and kind:
            self.approve(kind, row)
        return row

    def model(self, api, name, tenant_ids, active=True):
        body = template(self.admin, "/api/EntityAnalysisModel")
        body.update({"name": name, "active": active, "entryName": "TxnId", "entryXPath": "$.TxnId",
                     "referenceDateName": "TxnDateTime", "referenceDateXPath": "$.TxnDateTime"})
        model = self.child(api, "Model", "/api/EntityAnalysisModel", body)
        tenant_ids["model"] = {"id": model["id"], "guid": model["guid"]}
        return model

    def card_payments(self, api):
        ids = {}
        model = self.model(api, "ZzClient Card Payments", ids)
        mid = model["id"]
        xpath = template(self.admin, "/api/EntityAnalysisModelRequestXPath/ByEntityAnalysisModelId/1")
        fields = [("AccountId", 1, "$.AccountId", False, True, "ACC-0"), ("TxnId", 1, "$.TxnId", False, False, "T0"),
                  ("TxnDateTime", 4, "$.TxnDateTime", False, False, "0"),
                  ("Amount", 3, "$.Amount", False, False, "0"), ("CardBin", 1, "$.card.bin", True, False, "000000"),
                  ("Email", 1, "$.Email", False, False, "none@example.com"),
                  ("MerchantId", 1, "$.MerchantId", True, False, "M0"), ("Country", 1, "$.Country", False, False, "GB"),
                  ("Latitude", 7, "$.Latitude", False, False, "0"), ("Longitude", 6, "$.Longitude", False, False, "0"),
                  ("IP", 1, "$.IP", True, False, "0.0.0.0"), ("DeviceId", 1, "$.DeviceId", False, True, "D0"),
                  ("FirstName", 1, "$.FirstName", False, False, ""), ("LastName", 1, "$.LastName", False, False, "")]
        for name, data_type, path, report_table, search_key, default in fields:
            body = dict(xpath, entityAnalysisModelId=mid, name=name, dataTypeId=data_type, xPath=path, reportTable=report_table,
                        searchKey=search_key, defaultValue=default, enableOverride=name == "AccountId")
            self.child(api, "RequestXPath", "/api/EntityAnalysisModelRequestXPath", body)
        function = template(self.admin, "/api/EntityAnalysisModelInlineFunction/ByEntityAnalysisModelId/1")
        self.child(api, "InlineFunction", "/api/EntityAnalysisModelInlineFunction",
                   dict(function, entityAnalysisModelId=mid, name="FullName",
                        functionScript='Return Payload.FirstName & " " & Payload.LastName'))
        gateway = template(self.admin, "/api/EntityAnalysisModelGatewayRule/ByEntityAnalysisModelId/1")
        self.child(api, "GatewayRule", "/api/EntityAnalysisModelGatewayRule",
                   dict(gateway, entityAnalysisModelId=mid, name="AmountPositive", ruleScriptTypeId=2,
                        coderRuleScript="If Payload.Amount > 0 Then\n  Return True\nEnd If"))
        abstraction = template(self.admin, "/api/EntityAnalysisModelAbstractionRule/ByEntityAnalysisModelId/1")
        self.child(api, "AbstractionRule", "/api/EntityAnalysisModelAbstractionRule",
                   dict(abstraction, entityAnalysisModelId=mid, name="AccountCount", ruleScriptTypeId=2, coderRuleScript="Return True",
                        searchKey="AccountId", searchFunctionTypeId=1, searchFunctionKey="Amount", json=None))
        self.child(api, "AbstractionRule", "/api/EntityAnalysisModelAbstractionRule",
                   dict(abstraction, entityAnalysisModelId=mid, name="AccountSum", ruleScriptTypeId=2, coderRuleScript="Return True",
                        searchKey="AccountId", searchFunctionTypeId=3, searchFunctionKey="Amount", json=None))
        calculation = template(self.admin, "/api/EntityAnalysisModelAbstractionCalculation/ByEntityAnalysisModelId/1")
        self.child(api, "AbstractionCalculation", "/api/EntityAnalysisModelAbstractionCalculation",
                   dict(calculation, entityAnalysisModelId=mid, name="AverageAmount",
                        functionScript="If Abstraction.AccountCount > 0 Then\n  Return Abstraction.AccountSum / Abstraction.AccountCount\nEnd If\nReturn 0"))
        ttl = template(self.admin, "/api/EntityAnalysisModelTtlCounter/ByEntityAnalysisModelId/1")
        counter = self.child(api, "TtlCounter", "/api/EntityAnalysisModelTtlCounter",
                             dict(ttl, entityAnalysisModelId=mid, name="AccountVelocity", ttlCounterDataName="AccountId"))
        lists = template(self.admin, "/api/EntityAnalysisModelList/ByEntityAnalysisModelId/1")
        deny = self.child(api, "List", "/api/EntityAnalysisModelList",
                          dict(lists, entityAnalysisModelGuid=model["guid"], name="BlockedMerchants"))
        for value in ["M-BLOCK-1", "M-BLOCK-2"]:
            self.child(api, "ListValue", "/api/EntityAnalysisModelListValue",
                       {"entityAnalysisModelListId": deny["id"], "listValue": value})
        dictionary = template(self.admin, "/api/EntityAnalysisModelDictionary/ByEntityAnalysisModelId/1")
        limits = self.child(api, "Dictionary", "/api/EntityAnalysisModelDictionary",
                            dict(dictionary, entityAnalysisModelGuid=model["guid"], name="CountryLimit", dataName="Country"))
        for key, value in [("GB", 1000), ("NG", 50)]:
            self.child(api, "DictionaryKvp", "/api/EntityAnalysisModelDictionaryKvp",
                       {"entityAnalysisModelDictionaryId": limits["id"], "kvpKey": key, "kvpValue": value})
        sanction = template(self.admin, "/api/EntityAnalysisModelSanction/ByEntityAnalysisModelId/1")
        self.child(api, "Sanction", "/api/EntityAnalysisModelSanction",
                   dict(sanction, entityAnalysisModelId=mid, name="FullNameDistance1", multipartStringDataName="FullName",
                        distance=1))
        tag = template(self.admin, "/api/EntityAnalysisModelTag/ByEntityAnalysisModelId/1")
        self.child(api, "Tag", "/api/EntityAnalysisModelTag", dict(tag, entityAnalysisModelId=mid, name="Chargeback"))
        adaptation = template(self.admin, "/api/EntityAnalysisModelAdaptation/ByEntityAnalysisModelId/1")
        self.child(api, "Adaptation", "/api/EntityAnalysisModelAdaptation",
                   dict(adaptation, entityAnalysisModelId=mid, name="ClientFraudScore", active=True))
        ids["ttlCounterGuid"] = counter["guid"]
        self.manifest.setdefault("models", {})["ZzClient Card Payments"] = ids
        self.save()
        return model, counter

    def rules(self, api, model, counter, workflow, statuses):
        rule = template(self.admin, "/api/EntityAnalysisModelActivationRule/ByEntityAnalysisModelId/1")
        mid = model["id"]
        base = dict(rule, entityAnalysisModelId=mid, enableTtlCounter=False, enableCaseWorkflow=False, enableResponseElevation=False,
                    responseElevation=0, enableNotification=False, enableOverride=False, caseKey="", json=None,
                    builderRuleScript="Return False", caseWorkflowGuid=workflow["guid"],
                    caseWorkflowStatusGuid=statuses["Open"]["guid"], entityAnalysisModelGuidTtlCounter=model["guid"],
                    entityAnalysisModelTtlCounterGuid=counter["guid"])
        notify = {"enableNotification": True, "notificationTypeId": 1, "notificationDestination": "sink@jube.io",
                  "notificationSubject": "Jube rule [@AccountId@]", "notificationBody": "Rule fired for [@AccountId@]"}
        definitions = [
            ("IncrementAccountVelocity", {"ruleScriptTypeId": 2, "coderRuleScript": "Return True", "enableTtlCounter": True}),
            ("BuilderHighAmount", {"ruleScriptTypeId": 1, "builderRuleScript": "If (Payload.Amount > 5000) Then \n  Return True\nEnd If",
                                   "json": json.dumps({"not": False, "rules": [{"id": "Payload.Amount", "type": "double", "field": "Payload.Amount",
                                                                                "input": "number", "value": 5000, "operator": "greater"}],
                                                       "valid": True, "condition": "AND"}),
                                   "enableResponseElevation": True, "responseElevation": 3}),
            ("CoderVelocityFractional", {"ruleScriptTypeId": 2,
                                         "coderRuleScript": "If TTLCounter.AccountVelocity > 4 Then\n  Return True\nEnd If",
                                         "enableResponseElevation": True, "responseElevation": 2.5}),
            ("NotifyBlockedMerchant", dict(notify, ruleScriptTypeId=2,
                                           coderRuleScript="If List.BlockedMerchants.contains(Payload.MerchantId) Then\n  Return True\nEnd If",
                                           enableResponseElevation=True, responseElevation=4)),
            ("NotifyCountryLimit", dict(notify, ruleScriptTypeId=2,
                                        coderRuleScript="If Payload.Amount > Dictionary.CountryLimit Then\n  Return True\nEnd If",
                                        enableResponseElevation=True, responseElevation=4)),
            ("NotifyWithoutElevation", dict(notify, ruleScriptTypeId=2,
                                            coderRuleScript="If Abstraction.AccountSum > 10000 Then\n  Return True\nEnd If")),
            ("OpenCaseOnDevice", {"ruleScriptTypeId": 2, "coderRuleScript": "If Payload.Country = \"NG\" Then\n  Return True\nEnd If",
                                  "enableCaseWorkflow": True, "caseKey": "DeviceId", "enableResponseElevation": True,
                                  "responseElevation": 5, "enableOverride": True}),
            ("GmailListDictionary", {"ruleScriptTypeId": 2,
                                     "coderRuleScript": "If Payload.Email.EndsWith(\"gmail.com\") And Not List.BlockedMerchants.contains(Payload.MerchantId) And Payload.Amount > Dictionary.CountryLimit / 2 Then\n  Return True\nEnd If",
                                     "enableResponseElevation": True, "responseElevation": 1}),
        ]
        created = {}
        for name, patch in definitions:
            created[name] = self.child(api, "ActivationRule", "/api/EntityAnalysisModelActivationRule", dict(base, name=name, **patch))
        return created

    def workflow(self, api, model, name):
        workflow = api.ok("POST", "/api/CaseWorkflow", {"entityAnalysisModelId": model["id"], "name": name, "active": True,
                                                        "locked": False, "enableVisualisation": False})
        statuses = {}
        status = template(self.admin, "/api/CaseWorkflowStatus/ByCaseWorkflowId/1")
        for status_name, priority in [("Open", 1), ("Review", 2), ("Closed Fraud", 3), ("Closed Genuine", 4)]:
            statuses[status_name] = api.ok("POST", "/api/CaseWorkflowStatus",
                                           dict(status, caseWorkflowId=workflow["id"], name=status_name, priority=priority))
        return workflow, statuses

    def workflow_children(self, api, workflow, statuses, roles):
        wid = workflow["id"]
        xpath = template(self.admin, "/api/CaseWorkflowXPath/ByCasesWorkflowId/1")
        for name, path, drill, bold in [("AccountId", "payload.AccountId", False, False), ("CardBin", "payload.CardBin", True, False),
                                        ("Amount", "payload.Amount", False, True), ("MerchantId", "payload.MerchantId", True, False),
                                        ("DeviceId", "payload.DeviceId", False, False), ("Country", "payload.Country", False, False)]:
            api.ok("POST", "/api/CaseWorkflowXPath", dict(xpath, caseWorkflowId=wid, name=name, xPath=path, drill=drill, boldLineMatched=bold))
        form = template(self.admin, "/api/CaseWorkflowForm/ByCasesWorkflowId/1")
        api.ok("POST", "/api/CaseWorkflowForm", dict(form, caseWorkflowId=wid, name="Customer Contact", html=(
            "<p style='color:#336699'>Record the outcome of the customer call.</p>\n"
            "Spoke to customer: <input id='SpokeToCustomer'/>\n<br/>\n"
            "Outcome: <select id='Outcome'><option value='Genuine'>Genuine</option><option value='Fraud'>Fraud</option></select>\n"
            "<br/>\nNotes: <textarea id='CallNotes'></textarea>")))
        display = template(self.admin, "/api/CaseWorkflowDisplay/ByCasesWorkflowId/1")
        api.ok("POST", "/api/CaseWorkflowDisplay", dict(display, caseWorkflowId=wid, name="Card Summary", html=(
            "<div style='font-size:20px;color:#990000'>Card BIN [@Payload.CardBin@]</div>\n<img src='/images/card.png' alt='card'/>\n"
            "<br/>Merchant [@Payload.MerchantId@] amount [@Payload.Amount@]")))
        macro = template(self.admin, "/api/CaseWorkflowMacro/ByCasesWorkflowId/1")
        api.ok("POST", "/api/CaseWorkflowMacro", dict(macro, caseWorkflowId=wid, name="Notify Fraud Desk", enableHttpEndpoint=True,
                                                      httpEndpoint="http://127.0.0.1:5699/macro", httpEndpointTypeId=1))
        api.ok("POST", "/api/CaseWorkflowMacro", dict(macro, caseWorkflowId=wid, name="Email Fraud Desk", enableNotification=True,
                                                      notificationTypeId=1, notificationDestination="sink@jube.io",
                                                      notificationSubject="Case macro", notificationBody="Case macro ran"))
        action = template(self.admin, "/api/CaseWorkflowAction/ByCasesWorkflowId/1")
        for name in ["Call Customer", "Block Card"]:
            api.ok("POST", "/api/CaseWorkflowAction", dict(action, caseWorkflowId=wid, name=name))
        flt = template(self.admin, "/api/CaseWorkflowFilter/ByCasesWorkflowId/1")
        amount_field = "(\"Json\"-> 'payload' -> 'Amount')::double precision"
        greater = {"rules": [{"id": "Payload.Amount", "type": "double", "field": amount_field, "input": "number", "value": 5000,
                              "operator": "greater"}], "valid": True, "condition": "AND"}
        open_only = {"rules": [{"id": "ClosedStatusId", "type": "integer", "field": "\"Case\".\"ClosedStatusId\"", "input": "select",
                                "value": 0, "operator": "equal"}], "valid": True, "condition": "AND"}
        by_amount = {"rules": [{"id": "Payload.Amount", "type": "string", "field": amount_field, "input": "radio", "value": "DESC",
                                "operator": "order"}], "valid": True, "condition": "AND"}
        custom = {"rules": [{"id": "Payload.MerchantId", "type": "string", "field": "(\"Json\"-> 'payload' -> 'MerchantId')",
                             "input": "radio", "value": "ASC", "operator": "order"},
                            {"id": "CaseKeyValue", "type": "string", "field": "\"CaseKeyValue\"", "input": "radio", "value": "ASC",
                             "operator": "order"}], "valid": True, "condition": "AND"}
        for name, select, where, tokens in [("Amount Greater Than 5000", by_amount, greater, "[5000]"),
                                            ("Open By Amount", by_amount, open_only, "[0]"),
                                            ("Open Merchant Columns", custom, open_only, "[0]")]:
            api.ok("POST", "/api/CaseWorkflowFilter", dict(flt, caseWorkflowId=wid, name=name, selectJson=json.dumps(select),
                                                           filterJson=json.dumps(where), filterTokens=tokens))
        for role in roles:
            for path, key in [("/api/CaseWorkflowRole", "caseWorkflowGuid")]:
                api.ok("POST", path, {key: workflow["guid"], "roleRegistryGuid": role["guid"]})
            for status_name, status in statuses.items():
                if status_name == "Closed Fraud" and role is not roles[0]:
                    continue
                api.ok("POST", "/api/CaseWorkflowStatusRole", {"caseWorkflowStatusGuid": status["guid"], "roleRegistryGuid": role["guid"]})

    def visualisation(self, api, roles):
        registry = template(self.admin, "/api/VisualisationRegistry")
        dashboard = api.ok("POST", "/api/VisualisationRegistry", dict(registry, name="ZzClient Fraud Overview", showInDirectory=True))
        embedded = api.ok("POST", "/api/VisualisationRegistry", dict(registry, name="ZzClient Case Panel", showInDirectory=False))
        datasource = template(self.admin, "/api/VisualisationRegistryDatasource/ByVisualisationRegistryId/1")
        parameter = template(self.admin, "/api/VisualisationRegistryParameter/ByVisualisationRegistryId/1")
        api.ok("POST", "/api/VisualisationRegistryParameter", dict(parameter, visualisationRegistryId=dashboard["id"], name="MinimumCount",
                                                                    defaultValue="0", dataTypeId=2, required=True))
        api.ok("POST", "/api/VisualisationRegistryDatasource", dict(
            datasource, visualisationRegistryId=dashboard["id"], name="Cases By Status", includeGrid=False, includeDisplay=True,
            command="select \"ClosedStatusId\", count(*) as \"Frequency\" from \"Case\" group by 1 having count(*) > @MinimumCount order by 1"))
        api.ok("POST", "/api/VisualisationRegistryDatasource", dict(
            datasource, visualisationRegistryId=dashboard["id"], name="Archive Volume", includeGrid=False, includeDisplay=False,
            command="select count(*) as \"Frequency\" from \"Archive\""))
        api.ok("POST", "/api/VisualisationRegistryDatasource", dict(
            datasource, visualisationRegistryId=embedded["id"], name="Case Count", includeGrid=True, includeDisplay=False,
            command="select count(*) as \"Cases\" from \"Case\""))
        for role in roles:
            api.ok("POST", "/api/VisualisationRegistryRole", {"visualisationRegistryGuid": dashboard["guid"], "roleRegistryGuid": role["guid"]})
            api.ok("POST", "/api/VisualisationRegistryRole", {"visualisationRegistryGuid": embedded["guid"], "roleRegistryGuid": role["guid"]})
        return dashboard, embedded

    def run(self):
        self.security()
        lead = JubeApi(self.base)
        lead.sign_in("zzclient.admin", self.manifest["users"]["zzclient.admin"]["password"])
        roles = [self.ids["roles"][name] for name in ["Fraud Operations Lead", "Fraud Analyst", "Model Author"]]
        model, counter = self.card_payments(lead)
        workflow, statuses = self.workflow(lead, model, "ZzClient Fraud Cases")
        rules = self.rules(lead, model, counter, workflow, statuses)
        self.workflow_children(lead, workflow, statuses, roles)
        dashboard, embedded = self.visualisation(lead, roles)
        lead.ok("PUT", "/api/CaseWorkflow", {"id": workflow["id"], "entityAnalysisModelId": model["id"], "name": workflow["name"],
                                              "active": True, "locked": False, "enableVisualisation": True,
                                              "visualisationRegistryGuid": embedded["guid"]})
        self.manifest["models"]["ZzClient Card Payments"].update(
            {"workflow": {"id": workflow["id"], "guid": workflow["guid"]},
             "statuses": {k: {"id": v["id"], "guid": v["guid"]} for k, v in statuses.items()},
             "rules": {k: {"id": v["id"], "guid": v["guid"]} for k, v in rules.items()},
             "dashboard": {"id": dashboard["id"], "guid": dashboard["guid"]}, "embedded": {"id": embedded["id"], "guid": embedded["guid"]}})
        self.save()
        self.overrides(lead, model, rules)
        self.side_models(lead)
        self.landlord()
        self.save()
        self.engine_access()

    def engine_access(self):
        lead = JubeApi(self.base)
        lead.sign_in("zzclient.admin", self.manifest["users"]["zzclient.admin"]["password"])
        lead_role = self.manifest["ids"]["roles"]["Fraud Operations Lead"]["guid"]
        for name in ["ZzClient Card Payments", "ZzClient Wires"]:
            lead.ok("POST", "/api/EntityAnalysisModelRole", {"entityAnalysisModelGuid": self.manifest["models"][name]["model"]["guid"],
                                                             "roleRegistryGuid": lead_role})
        lead.ok("POST", "/api/EntityAnalysisModelSynchronisationSchedule", {"scheduleDate": None})
        self.switch(self.admin, "Administrator", 1)
        administrator = [r for r in self.admin.ok("GET", "/api/RoleRegistry") if r["name"] == "Administrator"][0]
        for guid in [EXAMPLE_GUID, self.manifest["models"]["ZzLandlord Model"]["model"]["guid"]]:
            self.admin.ok("POST", "/api/EntityAnalysisModelRole", {"entityAnalysisModelGuid": guid, "roleRegistryGuid": administrator["guid"]})
        key = self.admin.ok("POST", "/api/UserRegistryApiKey", {"userRegistryId": 1, "name": "Administrator Invoke", "description": "Invoke"})
        self.manifest["users"]["Administrator"]["apiKey"] = key["apiKeyDisplay"]
        self.admin.ok("POST", "/api/EntityAnalysisModelSynchronisationSchedule", {"scheduleDate": None})
        self.save()

    def overrides(self, api, model, rules):
        api.ok("POST", "/api/EntityAnalysisModelOverride", {"entityAnalysisModelGuid": model["guid"], "overrideKey": "AccountId",
                                                             "overrideKeyValue": "ACC-SUPPRESSED"})
        api.ok("POST", "/api/EntityAnalysisModelActivationRuleOverride",
               {"entityAnalysisModelGuid": model["guid"], "overrideKey": "AccountId", "overrideKeyValue": "ACC-RULE-SUPPRESSED",
                "entityAnalysisModelActivationRuleName": "OpenCaseOnDevice"})

    def side_models(self, api):
        ids = {}
        wires = self.model(api, "ZzClient Wires", ids, active=False)
        self.manifest["models"]["ZzClient Wires"] = ids
        gone = {}
        retired = self.model(api, "ZzClient Retired", gone)
        tag = template(self.admin, "/api/EntityAnalysisModelTag/ByEntityAnalysisModelId/1")
        retired_tag = self.child(api, "Tag", "/api/EntityAnalysisModelTag", dict(tag, entityAnalysisModelId=retired["id"], name="Retired"))
        workflow, _ = self.workflow(api, retired, "ZzClient Retired Cases")
        api.ok("DELETE", f"/api/EntityAnalysisModelTag/{retired_tag['id']}")
        api.ok("DELETE", f"/api/CaseWorkflow/{workflow['id']}")
        api.ok("DELETE", f"/api/EntityAnalysisModel/{retired['id']}")
        self.manifest["models"]["ZzClient Retired"] = gone

    def landlord(self):
        self.switch(self.admin, "Administrator", 1)
        ids = {}
        model = self.model(self.admin, "ZzLandlord Model", ids)
        xpath = template(self.admin, "/api/EntityAnalysisModelRequestXPath/ByEntityAnalysisModelId/1")
        for name, data_type in [("AccountId", 1), ("Amount", 3)]:
            self.child(self.admin, "RequestXPath", "/api/EntityAnalysisModelRequestXPath",
                       dict(xpath, entityAnalysisModelId=model["id"], name=name, dataTypeId=data_type, xPath="$." + name,
                            searchKey=name == "AccountId", reportTable=False, defaultValue="0"))
        workflow, statuses = self.workflow(self.admin, model, "ZzLandlord Cases")
        rule = template(self.admin, "/api/EntityAnalysisModelActivationRule/ByEntityAnalysisModelId/1")
        self.child(self.admin, "ActivationRule", "/api/EntityAnalysisModelActivationRule",
                   dict(rule, entityAnalysisModelId=model["id"], name="LandlordLargeAmount", ruleScriptTypeId=2,
                        coderRuleScript="If Payload.Amount > 100 Then\n  Return True\nEnd If", enableTtlCounter=False,
                        enableCaseWorkflow=True, caseKey="AccountId", caseWorkflowGuid=workflow["guid"],
                        caseWorkflowStatusGuid=statuses["Open"]["guid"], enableResponseElevation=True, responseElevation=1.5,
                        enableNotification=False, json=None))
        ids["workflow"] = {"id": workflow["id"], "guid": workflow["guid"]}
        self.manifest["models"]["ZzLandlord Model"] = ids


if __name__ == "__main__":
    builder = Builder(sys.argv[1], sys.argv[2])
    if len(sys.argv) > 3 and sys.argv[3] == "engine-access":
        builder.engine_access()
    else:
        builder.run()
    print("built")
