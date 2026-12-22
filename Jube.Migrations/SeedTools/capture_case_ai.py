import argparse
import json
import subprocess
import sys


def query(container, user, database, password, sql):
    result = subprocess.run(
        ["docker", "exec", "-e", f"PGPASSWORD={password}", container, "psql", "-U", user, "-d", database, "-tA", "-c", sql],
        capture_output=True,
        text=True,
        check=True,
    )

    return result.stdout.strip()


def capture(arguments):
    exclude = f' and n."CaseId" not in ({arguments.exclude_cases})' if arguments.exclude_cases else ""

    narratives = query(
        arguments.container, arguments.user, arguments.database, arguments.password,
        f"""select coalesce(json_agg(t order by t."CaseId"), '[]'::json) from (
             select n."CaseId", n."CaseKey", n."CaseKeyValue", n."Note", n."FactsHash",
                    to_char(n."CreatedDate", 'YYYY-MM-DD HH24:MI:SS') as "CreatedDate",
                    to_char(c."CreatedDate", 'YYYY-MM-DD HH24:MI:SS') as "CaseCreatedDate"
             from "CaseNote" n join "Case" c on c."Id" = n."CaseId"
             where n."KindId" = 2 and n."SourceId" = 3{exclude}) t""",
    )

    runs = query(
        arguments.container, arguments.user, arguments.database, arguments.password,
        f"""select coalesce(json_agg(t order by t."CaseId"), '[]'::json) from (
             select r."Guid", r."TenantRegistryId", r."CaseId", c."CaseKeyValue", r."RecommendedOutcomeId",
                    r."Rationale", r."Evidence", r."FactsHash", r."ModelName", r."AgentDefinitionHash", r."StateId",
                    to_char(r."CreatedDate", 'YYYY-MM-DD HH24:MI:SS.US') as "CreatedDate",
                    to_char(c."CreatedDate", 'YYYY-MM-DD HH24:MI:SS') as "CaseCreatedDate",
                    (select json_agg(json_build_object('after', e."After", 'created', to_char(e."CreatedDate", 'YYYY-MM-DD HH24:MI:SS.US'), 'user', e."CreatedUser"))
                       from "CaseEvent" e where e."CaseId" = r."CaseId" and e."CaseEventTypeId" = 29
                        and e."CreatedDate" >= r."CreatedDate" - interval '1 minute' and e."CreatedDate" <= r."CreatedDate" + interval '5 minutes') as "Events"
             from "CaseAgentRun" r join "Case" c on c."Id" = r."CaseId"
             where r."Id" > {arguments.after_run} and r."Id" <= {arguments.until_run}) t""",
    )

    payload = {
        "capturedOn": arguments.date,
        "mode": "live model through the application's own jobs on a copy of the demonstration database",
        "model": arguments.model,
        "promptNote": arguments.prompt_note,
        "narratives": json.loads(narratives),
        "triage": json.loads(runs),
    }

    with open(arguments.out, "w", encoding="utf-8") as handle:
        json.dump(payload, handle, ensure_ascii=False, indent=1)

    print(f"narratives={len(payload['narratives'])} triage={len(payload['triage'])}")


def literal(index, value):
    if value is None:
        return "NULL"

    tag = f"$c{index}$"

    return f"{tag}{value}{tag}"


def apply(arguments):
    with open(arguments.capture, encoding="utf-8") as handle:
        payload = json.load(handle)

    lines = ["BEGIN;"]
    counter = 0

    for note in payload["narratives"]:
        counter += 1
        key = literal(counter, note["CaseKeyValue"])
        counter += 1
        text = literal(counter, note["Note"])
        counter += 1
        field = literal(counter, note["CaseKey"])
        counter += 1
        facts = literal(counter, note["FactsHash"])
        lines.append(
            f"""INSERT INTO "CaseNote" ("Note", "CreatedDate", "CaseKey", "CreatedUser", "CaseKeyValue", "CaseId", "SourceId", "KindId", "IsFinding", "Version", "SupersedesNoteId", "FactsHash")
SELECT {text}, '{note["CreatedDate"]}', c."CaseKey", 'Administrator', c."CaseKeyValue", c."Id", 3, 2, false,
       coalesce((SELECT max(n."Version") FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2), 0) + 1,
       (SELECT n."Id" FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2 ORDER BY n."Version" DESC LIMIT 1),
       {facts}
FROM "Case" c
WHERE c."Id" = {note["CaseId"]} AND c."CaseKeyValue" = {key} AND c."CaseKey" = {field}
  AND NOT EXISTS (SELECT 1 FROM "CaseNote" n WHERE n."CaseId" = c."Id" AND n."KindId" = 2 AND n."FactsHash" = {facts});"""
        )

    for run in payload["triage"]:
        counter += 1
        key = literal(counter, run["CaseKeyValue"])
        counter += 1
        rationale = literal(counter, run["Rationale"])
        counter += 1
        evidence = literal(counter, run["Evidence"])
        counter += 1
        facts = literal(counter, run["FactsHash"])
        counter += 1
        model = literal(counter, run["ModelName"])
        counter += 1
        definition = literal(counter, run["AgentDefinitionHash"])
        lines.append(
            f"""INSERT INTO "CaseAgentRun" ("Guid", "TenantRegistryId", "CaseId", "RecommendedOutcomeId", "Rationale", "Evidence", "FactsHash", "ModelName", "AgentDefinitionHash", "StateId", "CreatedDate")
SELECT '{run["Guid"]}', {run["TenantRegistryId"]}, c."Id", {run["RecommendedOutcomeId"]}, {rationale}, {evidence}, {facts}, {model}, {definition}, {run["StateId"]}, '{run["CreatedDate"]}'
FROM "Case" c
WHERE c."Id" = {run["CaseId"]} AND c."CaseKeyValue" = {key}
  AND NOT EXISTS (SELECT 1 FROM "CaseAgentRun" r WHERE r."Guid" = '{run["Guid"]}');"""
        )

        for event in run["Events"] or []:
            after = "NULL" if event["after"] is None else "'" + event["after"].replace("'", "''") + "'"
            lines.append(
                f"""INSERT INTO "CaseEvent" ("CaseEventTypeId", "CreatedUser", "CreatedDate", "CaseKey", "After", "CaseKeyValue", "CaseId")
SELECT 29, '{event["user"]}', '{event["created"]}', c."CaseKey", {after}, c."CaseKeyValue", c."Id"
FROM "Case" c
WHERE c."Id" = {run["CaseId"]} AND c."CaseKeyValue" = {key}
  AND NOT EXISTS (SELECT 1 FROM "CaseEvent" e WHERE e."CaseId" = c."Id" AND e."CaseEventTypeId" = 29 AND e."CreatedDate" = '{event["created"]}');"""
            )

    lines.append("COMMIT;")

    with open(arguments.out, "w", encoding="utf-8") as handle:
        handle.write("\n".join(lines) + "\n")

    print(f"statements={len(lines) - 2}")


parser = argparse.ArgumentParser()
commands = parser.add_subparsers(dest="command", required=True)

capture_parser = commands.add_parser("capture")
capture_parser.add_argument("--container", required=True)
capture_parser.add_argument("--user", default="postgres")
capture_parser.add_argument("--database", default="postgres")
capture_parser.add_argument("--password", default="x")
capture_parser.add_argument("--after-run", type=int, default=0)
capture_parser.add_argument("--until-run", type=int, default=2147483647)
capture_parser.add_argument("--exclude-cases", default="")
capture_parser.add_argument("--date", required=True)
capture_parser.add_argument("--model", default="")
capture_parser.add_argument("--prompt-note", default="")
capture_parser.add_argument("--out", required=True)
capture_parser.set_defaults(handler=capture)

apply_parser = commands.add_parser("apply")
apply_parser.add_argument("--capture", required=True)
apply_parser.add_argument("--out", required=True)
apply_parser.set_defaults(handler=apply)

options = parser.parse_args()
options.handler(options)
sys.exit(0)
