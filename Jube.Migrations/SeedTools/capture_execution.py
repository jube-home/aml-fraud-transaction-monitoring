import argparse
import json
import subprocess
import sys

HEADER = """/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */
"""

MODEL_GUID = "90c425fd-101a-420b-91d1-cb7a24a969cc"
WORKFLOW_GUID = "3514a7ed-a370-4a15-998c-84a13c96b577"
FORM_GUID = "389869db-f328-4248-a26e-f85b3a45a1b8"
EXAMPLE_WORKFLOW = "Detailed Account Financial Transactions Cases"
EXAMPLE_FORM = "ExampleForm"

TARGET_MODEL = "pg_temp.seed_model_guid()"
TARGET_MODEL_ID = "pg_temp.seed_model_id()"
TARGET_WORKFLOW_ID = "pg_temp.seed_workflow_id()"
TARGET_WORKFLOW_NAME = "pg_temp.seed_workflow_name()"
TARGET_FORM = (
    '(SELECT f."Guid" FROM "CaseWorkflowForm" f WHERE f."CaseWorkflowId" = pg_temp.seed_workflow_id() '
    f"AND f.\"Name\" = '{EXAMPLE_FORM}' AND coalesce(f.\"Deleted\", 0) = 0 ORDER BY f.\"Id\" LIMIT 1)"
)

CASE_LOCATOR = """json_build_object('workflow', w."Name", 'caseKey', c."CaseKey", 'caseKeyValue', c."CaseKeyValue", 'ordinal',
                           (select count(*) from "Case" o where o."CaseWorkflowGuid" = c."CaseWorkflowGuid" and o."CaseKey" = c."CaseKey" and o."CaseKeyValue" = c."CaseKeyValue" and o."Id" <= c."Id"))"""

SUPERSEDED_REPLAYS = ["745c3e03-7f11-4d5b-bab7-d87ee635abb6", "2702741d-e4df-4558-b629-b6d47b4c06d3"]

SEEDED_USERS = {"Administrator", "Reviewer", "Supervisor", "Analyst"}

FEATURES = [
    {
        "name": "AskJoobySettingHistory",
        "unlessAny": 'SELECT 1 FROM "AskJoobySetting" e WHERE e."TenantRegistryId" = v_tenant',
        "tables": [
            {
                "table": "AskJoobySetting",
                "where": 't."TenantRegistryId" = {tenant}',
                "order": 't."Id"',
                "skip": ["Id"],
                "tenant": "TenantRegistryId",
                "dates": ["CreatedDate", "UpdatedDate", "DeletedDate"],
                "key": ["TenantRegistryId", "Key"],
            },
            {
                "table": "AskJoobySettingVersion",
                "where": 't."TenantRegistryId" = {tenant}',
                "order": 't."Id"',
                "skip": ["Id"],
                "tenant": "TenantRegistryId",
                "dates": ["CreatedDate", "DeletedDate"],
                "key": ["TenantRegistryId", "Key", "Version"],
                "parents": {
                    "AskJoobySettingId": {
                        "table": "AskJoobySetting",
                        "match": {"TenantRegistryId": "TenantRegistryId", "Key": "Key"},
                    }
                },
            },
        ],
    },
    {
        "name": "AskJoobyPromptAdditions",
        "unlessAny": 'SELECT 1 FROM "AskJoobyPromptAddition" e WHERE e."TenantRegistryId" = v_tenant',
        "tables": [
            {
                "table": "AskJoobyPromptAddition",
                "where": 't."TenantRegistryId" = {tenant}',
                "order": 't."Id"',
                "skip": ["Id"],
                "tenant": "TenantRegistryId",
                "dates": ["CreatedDate", "UpdatedDate", "DeletedDate"],
                "key": ["Guid"],
            },
            {
                "table": "AskJoobyPromptAdditionVersion",
                "where": 't."TenantRegistryId" = {tenant}',
                "order": 't."Id"',
                "skip": ["Id"],
                "tenant": "TenantRegistryId",
                "dates": ["CreatedDate", "DeletedDate"],
                "key": ["Guid", "Version"],
                "parents": {
                    "AskJoobyPromptAdditionId": {
                        "table": "AskJoobyPromptAddition",
                        "match": {"Guid": "Guid"},
                    }
                },
            },
        ],
    },
    {
        "name": "ModelGovernance",
        "unlessAny": 'SELECT 1 FROM "ModelGovernanceRecord" e WHERE e."TenantRegistryId" = v_tenant',
        "tables": [
            {
                "table": "ModelGovernanceRecord",
                "where": 't."TenantRegistryId" = {tenant}',
                "order": 't."Id"',
                "skip": ["Id"],
                "tenant": "TenantRegistryId",
                "dates": ["NextReviewDate", "CreatedDate"],
                "key": ["TenantRegistryId", "KindId", "ModelGuid", "Version"],
            }
        ],
    },
    {
        "name": "EntityRiskRatings",
        "unlessAny": 'SELECT 1 FROM "EntityRiskRating" e WHERE e."TenantRegistryId" = v_tenant UNION ALL SELECT 1 FROM "EntityRiskRatingRequest" e WHERE e."TenantRegistryId" = v_tenant',
        "tables": [
            {
                "table": "EntityRiskRating",
                "where": 't."TenantRegistryId" = {tenant}',
                "order": 't."Id"',
                "skip": ["Id"],
                "tenant": "TenantRegistryId",
                "dates": ["ReviewByDate", "CreatedDate"],
                "key": ["TenantRegistryId", "KeyName", "KeyValue", "Version"],
            },
            {
                "table": "EntityRiskRatingRequest",
                "where": 't."TenantRegistryId" = {tenant}',
                "order": 't."Id"',
                "skip": ["Id"],
                "tenant": "TenantRegistryId",
                "dates": ["ReviewByDate", "RequestedDate", "DecidedDate"],
                "key": ["Guid"],
            },
        ],
    },
    {
        "name": "WorkingCalendarHolidays",
        "unlessAny": 'SELECT 1 FROM "WorkingCalendarHoliday" e JOIN "WorkingCalendar" w ON w."Id" = e."WorkingCalendarId" WHERE w."TenantRegistryId" = v_tenant',
        "tables": [
            {
                "table": "WorkingCalendarHoliday",
                "where": 't."WorkingCalendarId" in (select w."Id" from "WorkingCalendar" w where w."TenantRegistryId" = {tenant} and coalesce(w."Deleted", 0) = 0) and coalesce(t."Deleted", 0) = 0',
                "order": 't."HolidayDate"',
                "skip": ["Id", "ImportId"],
                "dates": [],
                "key": ["WorkingCalendarId", "HolidayDate"],
                "parents": {
                    "WorkingCalendarId": {
                        "table": "WorkingCalendar",
                        "tenantColumn": "TenantRegistryId",
                        "live": True,
                    }
                },
            }
        ],
    },
    {
        "name": "AgentReplays",
        "unlessAny": 'SELECT 1 FROM "CaseAgentReplay" e WHERE e."TenantRegistryId" = v_tenant AND e."Guid" NOT IN ('
        + ", ".join(f"'{guid}'" for guid in SUPERSEDED_REPLAYS)
        + ")",
        "tables": [
            {
                "table": "CaseAgentReplay",
                "where": 't."TenantRegistryId" = {tenant} and t."StatusId" = 3',
                "order": 't."Id"',
                "skip": ["Id"],
                "tenant": "TenantRegistryId",
                "dates": ["FromDate", "ToDate", "CreatedDate", "StartedDate", "CompletedDate"],
                "key": ["Guid"],
            }
        ],
        "replayResults": True,
    },
    {
        "name": "SavedJournalViews",
        "unlessAny": 'SELECT 1 FROM "CaseKeyJournalReplay" e JOIN "Case" c ON c."Id" = e."CaseId" JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" WHERE w."EntityAnalysisModelId" IN (SELECT m."Id" FROM "EntityAnalysisModel" m WHERE m."TenantRegistryId" = v_tenant)',
        "tables": [
            {
                "table": "CaseKeyJournalReplay",
                "where": 't."CaseId" in (select c."Id" from "Case" c join "CaseWorkflow" w on w."Guid" = c."CaseWorkflowGuid" where w."EntityAnalysisModelId" in (select m."Id" from "EntityAnalysisModel" m where m."TenantRegistryId" = {tenant})) and coalesce(t."Deleted", 0) = 0',
                "order": 't."Id"',
                "skip": ["Id"],
                "dates": ["CreatedDate", "DeletedDate"],
                "key": ["Guid"],
                "case": "CaseId",
            }
        ],
    },
    {
        "name": "SavedCaseSearches",
        "unlessAny": 'SELECT 1 FROM "CaseSearchFilter" e JOIN "CaseWorkflow" w ON w."Id" = e."CaseWorkflowId" WHERE w."EntityAnalysisModelId" IN (SELECT m."Id" FROM "EntityAnalysisModel" m WHERE m."TenantRegistryId" = v_tenant)',
        "tables": [
            {
                "table": "CaseSearchFilter",
                "where": 't."CaseWorkflowId" in (select w."Id" from "CaseWorkflow" w where w."Name" = \'Detailed Account Financial Transactions Cases\' and w."EntityAnalysisModelId" in (select m."Id" from "EntityAnalysisModel" m where m."TenantRegistryId" = {tenant})) and coalesce(t."Deleted", 0) = 0',
                "order": 't."Id"',
                "skip": ["Id"],
                "dates": ["CreatedDate", "UpdatedDate", "DeletedDate"],
                "key": ["Guid"],
                "parents": {
                    "CaseWorkflowId": {
                        "table": "CaseWorkflow",
                        "fixed": {"Guid": "3514a7ed-a370-4a15-998c-84a13c96b577"},
                        "live": True,
                    }
                },
            }
        ],
    },
    {
        "name": "FormValidators",
        "unlessAny": 'SELECT 1 FROM "CaseWorkflowFormValidator" e JOIN "CaseWorkflowForm" f ON f."Guid" = e."CaseWorkflowFormGuid" JOIN "CaseWorkflow" w ON w."Id" = f."CaseWorkflowId" WHERE w."EntityAnalysisModelId" IN (SELECT m."Id" FROM "EntityAnalysisModel" m WHERE m."TenantRegistryId" = v_tenant)',
        "tables": [
            {
                "table": "CaseWorkflowFormValidator",
                "where": 't."CaseWorkflowFormGuid" in (select f."Guid" from "CaseWorkflowForm" f join "CaseWorkflow" w on w."Id" = f."CaseWorkflowId" where w."Name" = \'Detailed Account Financial Transactions Cases\' and w."EntityAnalysisModelId" in (select m."Id" from "EntityAnalysisModel" m where m."TenantRegistryId" = {tenant})) and coalesce(t."Deleted", 0) = 0',
                "order": 't."Id"',
                "skip": ["Id", "ImportId"],
                "dates": ["CreatedDate", "UpdatedDate", "DeletedDate"],
                "key": ["Guid"],
            }
        ],
        "needsForm": True,
    },
    {
        "name": "ResponseElevationRanges",
        "unlessAny": 'SELECT 1 FROM "EntityAnalysisModelResponseElevationRange" e JOIN "EntityAnalysisModel" m ON m."Id" = e."EntityAnalysisModelId" WHERE m."TenantRegistryId" = v_tenant AND coalesce(e."Deleted", 0) = 0 AND (e."Hold" = 1 OR e."Decline" = 1)',
        "tables": [
            {
                "table": "EntityAnalysisModelResponseElevationRange",
                "where": 't."EntityAnalysisModelId" in (select m."Id" from "EntityAnalysisModel" m where m."Guid" = \'90c425fd-101a-420b-91d1-cb7a24a969cc\' and m."TenantRegistryId" = {tenant}) and coalesce(t."Deleted", 0) = 0 and (t."Hold" = 1 or t."Decline" = 1)',
                "order": 't."Id"',
                "skip": ["Id", "ImportId", "InheritedId"],
                "dates": ["CreatedDate", "UpdatedDate", "DeletedDate"],
                "key": ["Guid"],
                "approval": 19,
                "parents": {
                    "EntityAnalysisModelId": {
                        "table": "EntityAnalysisModel",
                        "fixed": {"Guid": "90c425fd-101a-420b-91d1-cb7a24a969cc"},
                        "live": True,
                    }
                },
            }
        ],
    },
    {
        "name": "WatcherMovement",
        "unlessAny": 'SELECT 1 FROM "ActivationWatcher" e WHERE e."TenantRegistryId" = v_tenant AND e."PreviousLatitude" IS NOT NULL',
        "tables": [
            {
                "table": "ActivationWatcher",
                "where": 't."TenantRegistryId" = {tenant} and t."CreatedDate" >= (select min(p."CreatedDate") - interval \'1 minute\' from "ActivationWatcher" p where p."TenantRegistryId" = {tenant} and p."PreviousLatitude" is not null)',
                "order": 't."Id"',
                "skip": ["Id"],
                "tenant": "TenantRegistryId",
                "dates": ["CreatedDate", "PreviousCreatedDate"],
                "key": ["TenantRegistryId", "KeyValue", "ActivationRuleSummary", "CreatedDate"],
            }
        ],
    },
    {
        "name": "Notifications",
        "unlessAny": 'SELECT 1 FROM "UserNotification" e WHERE e."TenantRegistryId" = v_tenant AND e."DedupeKey" IS DISTINCT FROM \'demonstration-case-digest\'',
        "tables": [],
        "notifications": True,
    },
    {
        "name": "CaseNarratives",
        "unlessAny": 'SELECT 1 FROM "CaseNote" e JOIN "Case" c ON c."Id" = e."CaseId" JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" WHERE w."EntityAnalysisModelId" IN (SELECT m."Id" FROM "EntityAnalysisModel" m WHERE m."TenantRegistryId" = v_tenant) AND e."KindId" = 2 AND e."SourceId" = 3',
        "tables": [],
        "narratives": True,
    },
    {
        "name": "CaseTriage",
        "unlessAny": 'SELECT 1 FROM "CaseAgentRun" e WHERE e."TenantRegistryId" = v_tenant AND e."ModelName" IS DISTINCT FROM \'smoke-seed\'',
        "tables": [],
        "triage": True,
    },
    {
        "name": "RuleBacktests",
        "unlessAny": 'SELECT 1 FROM "EntityAnalysisModelBacktestInstance" e WHERE e."TenantRegistryId" = v_tenant AND e."RuleType" = \'ActivationRule\'',
        "tables": [],
        "backtests": True,
    },
]


def psql(arguments, sql):
    result = subprocess.run(
        arguments.psql.split() + ["-tA", "-c", sql],
        capture_output=True,
        text=True,
        check=True,
    )

    return result.stdout.strip()


def rows(arguments, sql):
    return json.loads(psql(arguments, f"select coalesce(json_agg(q), '[]'::json) from ({sql}) q"))


def capture(arguments):
    tenant = int(psql(arguments, f"""select "TenantRegistryId" from "EntityAnalysisModel" where "Guid" = '{MODEL_GUID}' and coalesce("Deleted", 0) = 0"""))
    captured_at = psql(arguments, """select to_char(now() at time zone 'utc', 'YYYY-MM-DD"T"HH24:MI:SS')""")

    payload = {
        "format": "jube-execution-capture-1",
        "capturedAt": captured_at,
        "mode": arguments.mode,
        "model": arguments.model,
        "build": arguments.build,
        "note": arguments.note,
        "features": {},
    }

    wanted = [name for name in arguments.features.split(",") if name]
    unknown = [name for name in wanted if name not in [feature["name"] for feature in FEATURES]]

    if unknown:
        raise SystemExit("unknown feature: " + ", ".join(unknown))

    for feature in FEATURES:
        if wanted and feature["name"] not in wanted:
            continue

        tables = {}

        for spec in feature["tables"]:
            locator = ""

            if "case" in spec:
                locator = f""", (select json_build_object('workflow', w."Name", 'caseKey', c."CaseKey", 'caseKeyValue', c."CaseKeyValue", 'ordinal',
                                   (select count(*) from "Case" o where o."CaseWorkflowGuid" = c."CaseWorkflowGuid" and o."CaseKey" = c."CaseKey" and o."CaseKeyValue" = c."CaseKeyValue" and o."Id" <= c."Id"))
                               from "Case" c join "CaseWorkflow" w on w."Guid" = c."CaseWorkflowGuid" and coalesce(w."Deleted", 0) = 0
                               where c."Id" = t."{spec['case']}") as "_case" """

            tables[spec["table"]] = rows(
                arguments,
                f"""select t.*{locator} from "{spec['table']}" t where {spec['where'].format(tenant=tenant)} order by {spec['order']}""",
            )

        if feature.get("replayResults"):
            tables["CaseAgentReplayResult"] = rows(
                arguments,
                f"""select r."ReplayGuid", r."HumanOutcomeId", r."RecommendedOutcomeId", r."Rationale", r."Evidence", w."Name" as "WorkflowName", c."CaseKey", c."CaseKeyValue",
                           (select count(*) from "Case" o where o."CaseWorkflowGuid" = c."CaseWorkflowGuid" and o."CaseKey" = c."CaseKey" and o."CaseKeyValue" = c."CaseKeyValue" and o."Id" <= c."Id") as "Ordinal"
                    from "CaseAgentReplayResult" r
                    join "CaseAgentReplay" p on p."Guid" = r."ReplayGuid" and p."TenantRegistryId" = {tenant} and p."StatusId" = 3
                    join "Case" c on c."Id" = r."CaseId"
                    join "CaseWorkflow" w on w."Guid" = c."CaseWorkflowGuid" and coalesce(w."Deleted", 0) = 0
                    order by r."Id" """,
            )

        if feature.get("narratives"):
            tables["CaseNote"] = rows(
                arguments,
                f"""select t."Note", t."CreatedUser", t."CreatedDate", t."FactsHash", t."PromptAdditionsHash", t."FixedUser", t."FixedDate", {CASE_LOCATOR} as "_case"
                    from "CaseNote" t join "Case" c on c."Id" = t."CaseId"
                    join "CaseWorkflow" w on w."Guid" = c."CaseWorkflowGuid" and w."EntityAnalysisModelId" in (select m."Id" from "EntityAnalysisModel" m where m."TenantRegistryId" = {tenant})
                    where t."KindId" = 2 and t."SourceId" = 3
                    order by t."Id" """,
            )
            tables["CaseEvent"] = rows(
                arguments,
                f"""select e."CaseEventTypeId", e."Before", e."After", e."CreatedUser", e."CreatedDate", {CASE_LOCATOR} as "_case"
                    from "CaseEvent" e join "Case" c on c."Id" = e."CaseId" join "CaseWorkflow" w on w."Guid" = c."CaseWorkflowGuid"
                    where e."CaseEventTypeId" in (39, 40, 41)
                      and exists (select 1 from "CaseNote" n where n."CaseId" = e."CaseId" and n."KindId" = 2 and n."SourceId" = 3 and e."CreatedDate" >= n."CreatedDate")
                    order by e."Id" """,
            )

        if feature.get("notifications"):
            tables["UserNotification"] = rows(
                arguments,
                f"""select t."Guid", t."RecipientUser", t."KindId", t."PriorityId", t."ArgumentsJson", t."ActorUser", t."DedupeKey", t."CreatedDate", t."ReadDate", t."ResolvedDate", t."DismissedDate",
                           (select {CASE_LOCATOR} from "Case" c join "CaseWorkflow" w on w."Guid" = c."CaseWorkflowGuid" where c."Id" = t."CaseId") as "_case"
                    from "UserNotification" t
                    where t."TenantRegistryId" = {tenant} and t."DedupeKey" is distinct from 'demonstration-case-digest'
                      and t."RecipientUser" in ('Administrator', 'Reviewer', 'Supervisor', 'Analyst')
                    order by t."Id" """,
            )
            tables["CaseEvent"] = rows(
                arguments,
                f"""select e."CaseEventTypeId", e."Before", e."After", e."CreatedUser", e."CreatedDate", {CASE_LOCATOR} as "_case"
                    from "CaseEvent" e join "Case" c on c."Id" = e."CaseId" join "CaseWorkflow" w on w."Guid" = c."CaseWorkflowGuid"
                    where e."CaseEventTypeId" in (14, 38)
                      and exists (select 1 from "UserNotification" n where n."CaseId" = e."CaseId" and n."TenantRegistryId" = {tenant} and n."KindId" = 12
                                    and e."CreatedDate" between n."CreatedDate" - interval '10 minutes' and n."CreatedDate")
                    order by e."Id" """,
            )

        if feature.get("triage"):
            tables["CaseAgentRun"] = rows(
                arguments,
                f"""select t."Guid", t."RecommendedOutcomeId", t."Rationale", t."Evidence", t."FactsHash", t."ModelName", t."AgentDefinitionHash", t."StateId",
                           t."OverrideReason", t."DecidedUser", t."DecidedDate", t."CreatedDate", {CASE_LOCATOR} as "_case"
                    from "CaseAgentRun" t join "Case" c on c."Id" = t."CaseId" join "CaseWorkflow" w on w."Guid" = c."CaseWorkflowGuid"
                    where t."TenantRegistryId" = {tenant} and t."ModelName" is distinct from 'smoke-seed'
                    order by t."Id" """,
            )
            tables["CaseEvent"] = rows(
                arguments,
                f"""select e."CaseEventTypeId", e."Before", e."After", e."CreatedUser", e."CreatedDate", {CASE_LOCATOR} as "_case"
                    from "CaseEvent" e join "Case" c on c."Id" = e."CaseId" join "CaseWorkflow" w on w."Guid" = c."CaseWorkflowGuid"
                    where e."CaseEventTypeId" in (20, 29, 30, 31)
                      and exists (select 1 from "CaseAgentRun" r where r."CaseId" = e."CaseId" and r."TenantRegistryId" = {tenant} and r."ModelName" is distinct from 'smoke-seed'
                                    and e."CreatedDate" >= r."CreatedDate" - interval '1 minute')
                    order by e."Id" """,
            )

        if feature.get("backtests"):
            tables["EntityAnalysisModelBacktestInstance"] = rows(
                arguments,
                f"""select b."Guid", r."Name" as "RuleName", b."Request", b."Scanned", b."Evaluated", b."Progress", b."Result", b."CreatedUser",
                           b."CreatedDate", b."StartedDate", b."CompletedDate"
                    from "EntityAnalysisModelBacktestInstance" b
                    join "EntityAnalysisModelActivationRule" r on r."Id" = b."RuleId"
                    join "EntityAnalysisModel" m on m."Id" = b."EntityAnalysisModelId" and m."Guid" = '{MODEL_GUID}'
                    where b."TenantRegistryId" = {tenant} and b."RuleType" = 'ActivationRule' and b."Status" = 3 and coalesce(b."Deleted", 0) = 0
                      and (b."Result"->>'Fired')::int > 0 and (b."Result"->>'Positives')::int > 0
                    order by b."Id" """,
            )

        payload["features"][feature["name"]] = tables

    refuse(payload)

    with open(arguments.out, "w", encoding="utf-8") as handle:
        json.dump(payload, handle, ensure_ascii=False, indent=1)

    for name, tables in payload["features"].items():
        print(name, {table: len(captured) for table, captured in tables.items()})


def refuse(payload):
    problems = []

    for name, tables in payload["features"].items():
        for table, captured in tables.items():
            for row in captured:
                for column, value in row.items():
                    if column.endswith("User") and value is not None and value not in SEEDED_USERS:
                        problems.append(f"{name}.{table}.{column} names {value}, which is not a seeded user")

    if problems:
        raise SystemExit("\n".join(sorted(set(problems))))


def text(value):
    value = str(value)

    if "\n" in value or "\r" in value:
        return "E'" + value.replace("\\", "\\\\").replace("'", "''").replace("\r", "\\r").replace("\n", "\\n") + "'"

    return "'" + value.replace("'", "''") + "'"


def literal(spec, column, value, captured_at):
    if value is None:
        return "NULL"

    if column == spec.get("tenant"):
        return "v_tenant"

    if value == MODEL_GUID:
        return TARGET_MODEL

    if value == FORM_GUID:
        return TARGET_FORM

    if column in spec["dates"]:
        return f"v_now + (timestamp {text(value)} - timestamp {text(captured_at)})"

    if isinstance(value, bool):
        return "true" if value else "false"

    if isinstance(value, (dict, list)):
        return text(json.dumps(value, ensure_ascii=False)) + "::jsonb"

    if isinstance(value, (int, float)):
        return repr(value)

    return text(value)


def parent(spec, column, row, captured_at):
    reference = spec["parents"][column]

    if reference.get("fixed") == {"Guid": MODEL_GUID}:
        return TARGET_MODEL_ID

    if reference.get("fixed") == {"Guid": WORKFLOW_GUID}:
        return TARGET_WORKFLOW_ID

    if "tenantColumn" in reference:
        conditions = [f'p."{reference["tenantColumn"]}" = v_tenant']
    elif "fixed" in reference:
        conditions = [f'p."{theirs}" = {text(value)}' for theirs, value in reference["fixed"].items()]
    else:
        conditions = [
            f'p."{theirs}" = {literal(spec, ours, row[ours], captured_at)}' for theirs, ours in reference["match"].items()
        ]

    if reference.get("live"):
        conditions.append('coalesce(p."Deleted", 0) = 0')

    return f'(SELECT p."Id" FROM "{reference["table"]}" p WHERE {" AND ".join(conditions)} ORDER BY p."Id" LIMIT 1)'


def workflow_name(name):
    if name == EXAMPLE_WORKFLOW:
        return TARGET_WORKFLOW_NAME

    return text(name)


def located(case):
    return (
        '(SELECT c."Id" FROM (SELECT c."Id", row_number() OVER (ORDER BY c."Id") AS ordinal FROM "Case" c '
        f'JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND w."EntityAnalysisModelId" = {TARGET_MODEL_ID} AND coalesce(w."Deleted", 0) = 0 '
        f'WHERE w."Name" = {workflow_name(case["workflow"])} AND c."CaseKey" = {text(case["caseKey"])} AND c."CaseKeyValue" = {text(case["caseKeyValue"])}) c '
        f'WHERE c.ordinal = {case["ordinal"]})'
    )


def insert(spec, row, captured_at):
    parents = spec.get("parents", {})
    columns = [column for column in row if column not in spec["skip"] and not column.startswith("_")]
    values = {
        column: parent(spec, column, row, captured_at) if column in parents else literal(spec, column, row[column], captured_at)
        for column in columns
    }

    if "case" in spec:
        values[spec["case"]] = located(row["_case"])
        parents = dict(parents)
        parents[spec["case"]] = None
    guards = [f'e."{column}" = {values[column]}' for column in spec["key"]]
    required = [f"{values[column]} IS NOT NULL" for column in columns if column in parents]
    condition = f'NOT EXISTS (SELECT 1 FROM "{spec["table"]}" e WHERE {" AND ".join(guards)})'

    if required:
        condition = " AND ".join(required) + " AND " + condition

    names = ", ".join(f'"{column}"' for column in columns)

    statement = f'INSERT INTO "{spec["table"]}" ({names})\nSELECT {", ".join(values[column] for column in columns)}\nWHERE {condition};'

    if "approval" in spec:
        statement += (
            f'\nPERFORM pg_temp.seed_approval(v_tenant, {spec["approval"]}, r."Id") '
            f'FROM "{spec["table"]}" r WHERE r."Guid" = {text(row["Guid"])};'
        )

    return statement


def optional_text(value):
    return "NULL::text" if value is None else text(value) + "::text"


def replay_results(results):
    if not results:
        return []

    listed = ",\n    ".join(
        f"({text(row['ReplayGuid'])}::uuid, {workflow_name(row['WorkflowName'])}, {text(row['CaseKey'])}, {text(row['CaseKeyValue'])}, {row['Ordinal']}, {row['HumanOutcomeId']}, "
        + ("NULL::smallint" if row["RecommendedOutcomeId"] is None else str(row["RecommendedOutcomeId"]))
        + ", "
        + optional_text(row.get("Rationale"))
        + ", "
        + optional_text(row.get("Evidence"))
        + ")"
        for row in results
    )

    return [
        f"""INSERT INTO "CaseAgentReplayResult" ("ReplayGuid", "CaseId", "HumanOutcomeId", "RecommendedOutcomeId", "AsOfDate", "Rationale", "Evidence")
SELECT v.replay, c."Id", v.human, v.recommended, c."CreatedDate" + make_interval(mins => p."AsOfMinutes"), v.rationale, v.evidence
FROM (VALUES
    {listed}
) AS v(replay, workflow, case_key, case_key_value, ordinal, human, recommended, rationale, evidence)
JOIN "CaseAgentReplay" p ON p."Guid" = v.replay AND p."TenantRegistryId" = v_tenant
JOIN (
    SELECT c."Id", c."CreatedDate", c."ClosedStatusId", w."Name" AS workflow, c."CaseKey", c."CaseKeyValue",
           row_number() OVER (PARTITION BY c."CaseWorkflowGuid", c."CaseKey", c."CaseKeyValue" ORDER BY c."Id") AS ordinal
    FROM "Case" c
    JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" AND w."EntityAnalysisModelId" = pg_temp.seed_model_id() AND coalesce(w."Deleted", 0) = 0
) c ON c.workflow = v.workflow AND c."CaseKey" = v.case_key AND c."CaseKeyValue" = v.case_key_value AND c.ordinal = v.ordinal AND c."ClosedStatusId" = 3
WHERE NOT EXISTS (SELECT 1 FROM "CaseAgentReplayResult" e WHERE e."ReplayGuid" = v.replay AND e."CaseId" = c."Id");""",
        """UPDATE "CaseAgentReplay" p
SET "CasesSelected" = s.total, "CasesScored" = s.scored
FROM (SELECT r."ReplayGuid", count(*) AS total, count(r."RecommendedOutcomeId") AS scored FROM "CaseAgentReplayResult" r GROUP BY r."ReplayGuid") s
WHERE s."ReplayGuid" = p."Guid" AND p."TenantRegistryId" = v_tenant AND p."Guid" IN (SELECT DISTINCT v.replay FROM (VALUES
    """
        + ",\n    ".join(sorted({f"({text(row['ReplayGuid'])}::uuid)" for row in results}))
        + """
) AS v(replay)) AND (p."CasesSelected" IS DISTINCT FROM s.total OR p."CasesScored" IS DISTINCT FROM s.scored);""",
    ]


def rebased(value, captured_at):
    return f"v_now + (timestamp {text(value)} - timestamp {text(captured_at)})"


def backtests(captured, captured_at):
    statements = []

    for row in captured:
        request = dict(row["Request"])
        window = {key: request.pop(key) for key in ("From", "To")}
        request.pop("EntityAnalysisModelId", None)
        stamps = ", ".join(
            f"{text(key)}, to_char({rebased(value[:26].replace('T', ' '), captured_at.replace('T', ' '))}, 'YYYY-MM-DD\"T\"HH24:MI:SS.US\"Z\"')"
            for key, value in window.items()
            if value is not None
        )
        statements.append(
            f"""INSERT INTO "EntityAnalysisModelBacktestInstance" ("Guid", "TenantRegistryId", "EntityAnalysisModelId", "RuleType", "RuleId", "Request", "Status", "Scanned", "Evaluated", "Progress", "Result", "CreatedDate", "CreatedUser", "StartedDate", "CompletedDate", "HeartbeatDate", "Deleted")
SELECT {text(row['Guid'])}, v_tenant, m."Id", 'ActivationRule', r."Id",
       {text(json.dumps(request, ensure_ascii=False))}::jsonb || jsonb_build_object('EntityAnalysisModelId', m."Id"{', ' + stamps if stamps else ''}),
       3, {row['Scanned']}, {row['Evaluated']}, {row['Progress']},
       (SELECT jsonb_object_agg(f.key, CASE
                   WHEN f.key = 'LatestReferenceDate' THEN coalesce((SELECT to_jsonb(to_char(max(a."ReferenceDate"), 'YYYY-MM-DD"T"HH24:MI:SS')) FROM "Archive" a WHERE a."EntityAnalysisModelId" = m."Id"), f.value)
                   WHEN f.key LIKE '%Samples' AND f.key <> 'ErrorSamples' AND jsonb_typeof(f.value) = 'array' THEN
                       (SELECT coalesce(jsonb_agg(s.item || jsonb_build_object('EntityAnalysisModelInstanceEntryGuid', a."EntityAnalysisModelInstanceEntryGuid", 'ReferenceDate', to_char(a."ReferenceDate", 'YYYY-MM-DD"T"HH24:MI:SS')) ORDER BY s.position), '[]'::jsonb)
                        FROM jsonb_array_elements(f.value) WITH ORDINALITY AS s(item, position)
                        JOIN LATERAL (SELECT x."EntityAnalysisModelInstanceEntryGuid", x."ReferenceDate" FROM "Archive" x WHERE x."EntityAnalysisModelId" = m."Id" AND x."EntryKeyValue" = s.item->>'EntryKeyValue' ORDER BY x."Id" LIMIT 1) a ON true)
                   ELSE f.value END)
        FROM jsonb_each({text(json.dumps(row['Result'], ensure_ascii=False))}::jsonb) f),
       {rebased(row['CreatedDate'], captured_at)}, {text(row['CreatedUser'])}, {rebased(row['StartedDate'], captured_at)}, {rebased(row['CompletedDate'], captured_at)}, {rebased(row['CompletedDate'], captured_at)}, 0
FROM "EntityAnalysisModel" m
JOIN "EntityAnalysisModelActivationRule" r ON r."EntityAnalysisModelId" = m."Id" AND r."Name" = {text(row['RuleName'])} AND coalesce(r."Deleted", 0) = 0
WHERE m."Guid" = {TARGET_MODEL} AND coalesce(m."Deleted", 0) = 0
  AND NOT EXISTS (SELECT 1 FROM "EntityAnalysisModelBacktestInstance" e WHERE e."Guid" = {text(row['Guid'])});"""
        )

    return statements


def optional(value):
    return "NULL" if value is None else text(value)


def events(captured, captured_at):
    return [
        f"""INSERT INTO "CaseEvent" ("CaseEventTypeId", "Before", "CreatedUser", "CreatedDate", "CaseKey", "After", "CaseKeyValue", "CaseId")
SELECT {row['CaseEventTypeId']}, {optional(row['Before'])}, {text(row['CreatedUser'])}, {rebased(row['CreatedDate'], captured_at)}, c."CaseKey", {optional(row['After'])}, c."CaseKeyValue", c."Id"
FROM "Case" c
WHERE c."Id" = {located(row['_case'])}
  AND NOT EXISTS (SELECT 1 FROM "CaseEvent" e WHERE e."CaseId" = c."Id" AND e."CaseEventTypeId" = {row['CaseEventTypeId']} AND e."CreatedDate" = {rebased(row['CreatedDate'], captured_at)});"""
        for row in captured
    ]


def narratives(tables, captured_at):
    statements = [
        f"""INSERT INTO "CaseNote" ("Note", "CreatedDate", "CaseKey", "CreatedUser", "CaseKeyValue", "CaseId", "SourceId", "KindId", "IsFinding", "Version", "SupersedesNoteId", "FactsHash", "PromptAdditionsHash", "FixedUser", "FixedDate")
SELECT {text(row['Note'])}, {rebased(row['CreatedDate'], captured_at)}, c."CaseKey", {text(row['CreatedUser'])}, c."CaseKeyValue", c."Id", 3, 2, false,
       coalesce((SELECT max(n."Version") FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2), 0) + 1,
       (SELECT n."Id" FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2 ORDER BY n."Version" DESC LIMIT 1),
       {optional(row['FactsHash'])}, {optional(row['PromptAdditionsHash'])}, {optional(row['FixedUser'])}, {'NULL' if row['FixedDate'] is None else rebased(row['FixedDate'], captured_at)}
FROM "Case" c
WHERE c."Id" = {located(row['_case'])}
  AND NOT EXISTS (SELECT 1 FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2 AND n."SourceId" = 3 AND n."Note" = {text(row['Note'])});"""
        for row in tables.get("CaseNote", [])
    ]

    return statements + events(tables.get("CaseEvent", []), captured_at)


def triage(tables, captured_at):
    runs = tables.get("CaseAgentRun", [])
    statements = [
        f"""INSERT INTO "CaseAgentRun" ("Guid", "TenantRegistryId", "CaseId", "RecommendedOutcomeId", "Rationale", "Evidence", "FactsHash", "ModelName", "AgentDefinitionHash", "StateId", "OverrideReason", "DecidedUser", "DecidedDate", "CreatedDate")
SELECT {text(row['Guid'])}, v_tenant, c."Id", {row['RecommendedOutcomeId']}, {optional(row['Rationale'])}, {optional(row['Evidence'])}, {optional(row['FactsHash'])}, {optional(row['ModelName'])}, {optional(row['AgentDefinitionHash'])}, {row['StateId']},
       {optional(row['OverrideReason'])}, {optional(row['DecidedUser'])}, {'NULL' if row['DecidedDate'] is None else rebased(row['DecidedDate'], captured_at)}, {rebased(row['CreatedDate'], captured_at)}
FROM "Case" c
WHERE c."Id" = {located(row['_case'])}
  AND NOT EXISTS (SELECT 1 FROM "CaseAgentRun" e WHERE e."Guid" = {text(row['Guid'])});"""
        for row in runs
    ]

    if runs:
        statements.append(
            """UPDATE "CaseAgentRun" o SET "StateId" = 4
WHERE o."TenantRegistryId" = v_tenant AND o."StateId" = 1
  AND EXISTS (SELECT 1 FROM "CaseAgentRun" n WHERE n."CaseId" = o."CaseId" AND n."TenantRegistryId" = v_tenant AND n."CreatedDate" > o."CreatedDate" AND n."Guid" IN ("""
            + ", ".join(text(row["Guid"]) for row in runs)
            + "));"
        )

    statements += [
        f"""UPDATE "Case" c SET "QaSampleStatusId" = 2, "QaSampleDate" = {rebased(row['CreatedDate'], captured_at)}
WHERE c."Id" = {located(row['_case'])} AND c."QaSampleStatusId" IS DISTINCT FROM 2;"""
        for row in tables.get("CaseEvent", [])
        if row["CaseEventTypeId"] == 20
    ]

    return statements + events(tables.get("CaseEvent", []), captured_at)


def notifications(tables, captured_at):
    statements = events(tables.get("CaseEvent", []), captured_at)

    for row in tables.get("UserNotification", []):
        created = rebased(row["CreatedDate"], captured_at)
        arguments = text(json.dumps(row["ArgumentsJson"], ensure_ascii=False)) + "::jsonb"
        dedupe = optional(row["DedupeKey"])
        case = "NULL"
        guard = ""

        if row["KindId"] == 5:
            dedupe = f"'entity-risk-review:' || v_tenant || ':' || to_char({created}, 'YYYYMMDD')"

        if row["_case"] is not None:
            case = located(row["_case"])
            arguments = f"jsonb_set({arguments}, '{{caseId}}', to_jsonb({case}))"
            guard = f"{case} IS NOT NULL AND "

        if row["KindId"] == 12:
            dedupe = f"""'takeover:' || (SELECT max(e."Id") FROM "CaseEvent" e WHERE e."CaseId" = {case} AND e."CaseEventTypeId" = 38)"""
            statements.append(
                f"""UPDATE "Case" c SET "Locked" = 1, "LockedUser" = {text(row['ActorUser'])}, "LockedDate" = {created}
WHERE c."Id" = {case} AND coalesce(c."Locked", 0) = 0;"""
            )

        stamps = ", ".join("NULL" if row[column] is None else rebased(row[column], captured_at) for column in ("ReadDate", "ResolvedDate", "DismissedDate"))

        statements.append(
            f"""INSERT INTO "UserNotification" ("Guid", "TenantRegistryId", "RecipientUser", "KindId", "PriorityId", "CaseId", "ArgumentsJson", "ActorUser", "DedupeKey", "CreatedDate", "ReadDate", "ResolvedDate", "DismissedDate")
SELECT {text(row['Guid'])}, v_tenant, {text(row['RecipientUser'])}, {row['KindId']}, {row['PriorityId']}, {case}, {arguments}, {optional(row['ActorUser'])}, {dedupe}, {created}, {stamps}
WHERE {guard}NOT EXISTS (SELECT 1 FROM "UserNotification" e WHERE e."Guid" = {text(row['Guid'])});"""
        )

    return statements


def indent(statement, spaces):
    return "\n".join((" " * spaces + line) if line else line for line in statement.split("\n"))


def export(arguments):
    with open(arguments.capture, encoding="utf-8") as handle:
        payload = json.load(handle)

    if payload.get("format") != "jube-execution-capture-1":
        raise SystemExit("not an execution capture")

    refuse(payload)

    captured_at = payload["capturedAt"]
    seed_key = f"jube-seed:Seed:{arguments.class_name}"
    methods = []
    calls = []

    for feature in FEATURES:
        tables = payload["features"].get(feature["name"], {})
        statements = []

        for spec in feature["tables"]:
            statements += [insert(spec, row, captured_at) for row in tables.get(spec["table"], [])]

        if statements:
            statements = list(feature.get("before", [])) + statements

        if feature.get("replayResults"):
            statements += replay_results(tables.get("CaseAgentReplayResult", []))

        if feature.get("narratives"):
            statements += narratives(tables, captured_at)

        if feature.get("triage"):
            statements += triage(tables, captured_at)

        if feature.get("notifications"):
            statements += notifications(tables, captured_at)

        if feature.get("backtests"):
            statements += backtests(tables.get("EntityAnalysisModelBacktestInstance", []), captured_at)

        if not statements:
            continue

        body = "\n\n".join(indent(statement, 28) for statement in statements)

        if '"' * 6 in body:
            raise SystemExit("a captured value holds six double quotes in a row")

        needs = ""

        if TARGET_WORKFLOW_ID in body or TARGET_WORKFLOW_NAME in body:
            needs += f"""
                            IF {TARGET_WORKFLOW_ID} IS NULL THEN
                                PERFORM pg_temp.seed_not_applied('{seed_key}', 'The example case workflow of the target model could not be resolved.');
                                RETURN;
                            END IF;
"""

        if feature.get("needsForm"):
            needs += f"""
                            IF {TARGET_FORM} IS NULL THEN
                                PERFORM pg_temp.seed_not_applied('{seed_key}', 'The {EXAMPLE_FORM} of the example case workflow could not be resolved.');
                                RETURN;
                            END IF;
"""

        calls.append(f"            Seed{feature['name']}();")
        methods.append(
            f"""        private void Seed{feature['name']}()
        {{
            Execute.Sql(\"\"\"\"\"\"
                        DO $seed$
                        DECLARE
                            v_tenant integer := pg_temp.seed_tenant();
                            v_now timestamp := date_trunc('second', now() at time zone 'utc');
                        BEGIN
                            IF pg_temp.seed_skip('{seed_key}') THEN
                                RETURN;
                            END IF;

                            IF EXISTS ({feature['unlessAny']}) THEN
                                RETURN;
                            END IF;
{needs}
{body}
                        END
                        $seed$;
                        \"\"\"\"\"\");
        }}"""
        )

    source = (
        HEADER
        + f"""
namespace {arguments.namespace}
{{
    using FluentMigrator;
    using Jube.Data.Seeding;

    [Migration({arguments.version})]
    public class {arguments.class_name} : Migration
    {{
        public override void Up()
        {{
            Execute.Sql(SeedAnchors.Sql);
"""
        + "\n".join(calls)
        + f"""
            Execute.Sql(SeedAnchors.Done(nameof({arguments.class_name})));
        }}

        public override void Down()
        {{
        }}

"""
        + "\n\n".join(methods)
        + """
    }
}
"""
    )

    with open(arguments.out, "w", encoding="utf-8") as handle:
        handle.write(source)

    print(f"features={len(methods)}")


parser = argparse.ArgumentParser()
commands = parser.add_subparsers(dest="command", required=True)

capture_parser = commands.add_parser("capture")
capture_parser.add_argument("--psql", required=True)
capture_parser.add_argument("--mode", required=True)
capture_parser.add_argument("--model", default="")
capture_parser.add_argument("--build", default="")
capture_parser.add_argument("--note", default="")
capture_parser.add_argument("--features", default="")
capture_parser.add_argument("--out", required=True)
capture_parser.set_defaults(handler=capture)

export_parser = commands.add_parser("export")
export_parser.add_argument("--capture", required=True)
export_parser.add_argument("--version", required=True)
export_parser.add_argument("--class-name", required=True)
export_parser.add_argument("--namespace", default="Jube.Migrations.Branches.DemonstrationSeed")
export_parser.add_argument("--out", required=True)
export_parser.set_defaults(handler=export)

options = parser.parse_args()
options.handler(options)
sys.exit(0)
