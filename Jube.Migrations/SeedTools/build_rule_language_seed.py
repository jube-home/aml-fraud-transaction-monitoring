#!/usr/bin/env python3
import json
import os

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
FIXTURE = os.path.join(ROOT, "Jube.Tests", "RuleParser", "Fixtures", "rule-language-examples.json")
SEEDS = os.path.join(ROOT, "Jube.Migrations", "Branches", "VueVapor", "Seeds")
EMPTY_JSON = '{"rules": [], "condition": "AND"}'


def literal(value):
    if value is None:
        return "NULL"
    if isinstance(value, bool):
        return "1" if value else "0"
    if isinstance(value, (int, float)):
        return str(value)
    text = str(value).replace("\\", "\\\\").replace("'", "\\'").replace("\n", "\\n")
    return "E'" + text + "'"


def compact(value):
    return json.dumps(value, ensure_ascii=False, separators=(",", ":"))


def scripts(entry):
    if entry["form"] == "builder":
        return entry["text"], "Return False", 1, compact(entry["builderJson"])
    return "Return False", entry["text"], 2, EMPTY_JSON


def values(rows, columns):
    lines = []
    for index, row in enumerate(rows):
        separator = "," if index < len(rows) - 1 else ""
        lines.append("            (" + ", ".join(literal(v) for v in row) + ")" + separator)
    return "        SELECT * FROM (VALUES\n" + "\n".join(lines) + "\n        ) AS r(" + ", ".join(columns) + ")"


def unit(name, table, kind, rows, columns, insert, select):
    return f"""DO $seed$
DECLARE
    v_tenant integer;
    v_model integer;
    v_added integer := 0;
    v_rule record;
    v_id integer;
BEGIN
    IF pg_temp.seed_skip('jube-seed:Seed:{name}') THEN
        RETURN;
    END IF;

    v_tenant := pg_temp.seed_tenant();
    v_model := pg_temp.seed_model_id();

    FOR v_rule IN
{values(rows, columns)}
    LOOP
        INSERT INTO "{table}" ({insert})
        SELECT {select}
        WHERE NOT EXISTS (SELECT 1 FROM "{table}" o
                          WHERE (o."EntityAnalysisModelId" = v_model AND lower(o."Name") = lower(v_rule.name))
                             OR o."Guid" = pg_temp.seed_model_key('{table}', v_rule.name))
        RETURNING "Id" INTO v_id;

        IF v_id IS NOT NULL THEN
            PERFORM pg_temp.seed_approval(v_tenant, {kind}, v_id);
            v_added := v_added + 1;
            v_id := NULL;
        END IF;
    END LOOP;

    IF v_added > 0 THEN
        INSERT INTO "EntityAnalysisModelSynchronisationSchedule" ("CreatedDate", "ScheduleDate", "TenantRegistryId", "CreatedUser", "EntityAnalysisModelId")
        VALUES (now() at time zone 'utc', now() at time zone 'utc', v_tenant, 'Administrator', v_model);
    END IF;
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:{name}');
"""


def activation(entries):
    rows = [(e["name"],) + scripts(e) + (e["description"],) for e in entries]
    return unit("SeedDemonstrationRuleLanguageActivationRules", "EntityAnalysisModelActivationRule", 16, rows,
                ["name", "builder_script", "coder_script", "script_type", "json", "description"],
                """"EntityAnalysisModelId", "Name", "BuilderRuleScript", "CoderRuleScript", "RuleScriptTypeId", "Json",
            "ResponseElevation", "EnableCaseWorkflow", "CaseKey", "Active", "Locked", "Version", "Guid", "CreatedUser", "CreatedDate",
            "EnableTtlCounter", "ResponsePayload", "ReportTable", "EnableNotification", "EnableResponseElevation", "EnableBypass", "Visible", "EnableReprocessing",
            "ActivationSample", "Deleted", "Shadow", "EnableProcess", "Description\"""",
                """v_model, v_rule.name, v_rule.builder_script, v_rule.coder_script, v_rule.script_type, v_rule.json::jsonb,
            0, 0, '', 0, 0, 1, pg_temp.seed_model_key('EntityAnalysisModelActivationRule', v_rule.name), 'Administrator', now() at time zone 'utc',
            0, 0, 0, 0, 0, 0, 1, 0, 1, 0, 0, 0, v_rule.description""")


def gateway(entries):
    rows = [(e["name"],) + scripts(e) + (e["description"],) for e in entries]
    return unit("SeedDemonstrationRuleLanguageGatewayRules", "EntityAnalysisModelGatewayRule", 9, rows,
                ["name", "builder_script", "coder_script", "script_type", "json", "description"],
                """"EntityAnalysisModelId", "Name", "BuilderRuleScript", "CoderRuleScript", "RuleScriptTypeId", "Json",
            "Priority", "MaxResponseElevation", "GatewaySample", "Active", "Locked", "Version", "Guid", "CreatedUser", "CreatedDate", "Deleted", "Description\"""",
                """v_model, v_rule.name, v_rule.builder_script, v_rule.coder_script, v_rule.script_type, v_rule.json::jsonb,
            1, 0, 1, 0, 0, 1, pg_temp.seed_model_key('EntityAnalysisModelGatewayRule', v_rule.name), 'Administrator', now() at time zone 'utc', 0, v_rule.description""")


def abstraction(entries):
    rows = []
    for e in entries:
        a = e["abstraction"]
        parameters = None if a.get("parameters") is None else compact(a["parameters"])
        rows.append((e["name"],) + scripts(e) + (a["function"], a.get("key"), parameters, a["order"], a["searchValue"],
                                                 a["searchInterval"], e["description"]))
    return unit("SeedDemonstrationRuleLanguageAbstractionRules", "EntityAnalysisModelAbstractionRule", 11, rows,
                ["name", "builder_script", "coder_script", "script_type", "json", "function_id", "function_key",
                 "parameters", "order_id", "search_value", "search_interval", "description"],
                """"EntityAnalysisModelId", "Name", "BuilderRuleScript", "CoderRuleScript", "RuleScriptTypeId", "Json",
            "SearchKey", "SearchFunctionTypeId", "SearchFunctionKey", "SearchFunctionParameters", "IterationOrderId", "SearchValue", "SearchInterval", "Search",
            "Offset", "OffsetTypeId", "OffsetValue", "ResponsePayload", "ReportTable", "Active", "Locked", "InheritedId", "Version", "Guid", "CreatedUser",
            "CreatedDate", "Deleted", "Description\"""",
                """v_model, v_rule.name, v_rule.builder_script, v_rule.coder_script, v_rule.script_type, v_rule.json::jsonb,
            'AccountId', v_rule.function_id, v_rule.function_key, v_rule.parameters::jsonb, v_rule.order_id, v_rule.search_value, v_rule.search_interval, 1,
            0, 1, 0, 0, 0, 0, 0, 0, 1, pg_temp.seed_model_key('EntityAnalysisModelAbstractionRule', v_rule.name), 'Administrator',
            now() at time zone 'utc', 0, v_rule.description""")


def calculation(entries):
    rows = [(e["name"], e["text"], e["description"]) for e in entries]
    return unit("SeedDemonstrationRuleLanguageAbstractionCalculations", "EntityAnalysisModelAbstractionCalculation", 12,
                rows, ["name", "script", "description"],
                """"EntityAnalysisModelId", "Name", "FunctionScript", "Active", "Locked", "Version", "InheritedId", "ResponsePayload", "ReportTable",
            "Guid", "CreatedUser", "CreatedDate", "Deleted", "Description\"""",
                """v_model, v_rule.name, v_rule.script, 0, 0, 1, 0, 0, 0,
            pg_temp.seed_model_key('EntityAnalysisModelAbstractionCalculation', v_rule.name), 'Administrator', now() at time zone 'utc', 0, v_rule.description""")


def inline(entries):
    rows = [(e["name"], e["text"], e["returnDataTypeId"], e["description"]) for e in entries]
    return unit("SeedDemonstrationRuleLanguageInlineFunctions", "EntityAnalysisModelInlineFunction", 8, rows,
                ["name", "script", "return_type", "description"],
                """"EntityAnalysisModelId", "Name", "FunctionScript", "ReturnDataTypeId", "Active", "Locked", "Version", "InheritedId", "ResponsePayload",
            "ReportTable", "Guid", "CreatedUser", "CreatedDate", "Deleted", "Description\"""",
                """v_model, v_rule.name, v_rule.script, v_rule.return_type, 0, 0, 1, 0, 0,
            0, pg_temp.seed_model_key('EntityAnalysisModelInlineFunction', v_rule.name), 'Administrator', now() at time zone 'utc', 0, v_rule.description""")


def main():
    with open(FIXTURE, encoding="utf-8") as handle:
        entries = [e for e in json.load(handle)["entries"] if e.get("seed")]
    units = [
        ("SeedDemonstrationRuleLanguageActivationRules", activation, "activation"),
        ("SeedDemonstrationRuleLanguageGatewayRules", gateway, "gateway"),
        ("SeedDemonstrationRuleLanguageAbstractionRules", abstraction, "abstraction"),
        ("SeedDemonstrationRuleLanguageAbstractionCalculations", calculation, "calculation"),
        ("SeedDemonstrationRuleLanguageInlineFunctions", inline, "inline"),
    ]
    for name, build, kind in units:
        chosen = [e for e in entries if e["kind"] == kind]
        if any(e["text"] is None for e in chosen):
            raise SystemExit(f"{name}: an entry has no text; capture the builder text first")
        with open(os.path.join(SEEDS, name + ".sql"), "w", encoding="utf-8", newline="\n") as handle:
            handle.write(build(chosen))
        print(f"{name}: {len(chosen)}")


if __name__ == "__main__":
    main()
