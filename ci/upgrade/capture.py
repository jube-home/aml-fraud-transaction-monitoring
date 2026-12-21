import json
import subprocess
import sys

QUERIES = {
    "archive": """
        select coalesce(json_agg(x order by x.entry), '[]') from (
            select a."EntryKeyValue" as entry, a."ResponseElevation"::numeric as elevation,
                   (select coalesce(json_agg(k order by k), '[]') from jsonb_object_keys(a."Json"::jsonb -> 'activation') k) as activations,
                   a."Json"::jsonb -> 'ttlCounter' as ttl, a."Json"::jsonb -> 'abstraction' as abstraction
            from "Archive" a where a."Id" > 25) x""",
    "archive_keys": """
        select coalesce(json_agg(x order by x.entry, x.key), '[]') from (
            select a."EntryKeyValue" as entry, k."Key" as key,
                   coalesce(k."KeyValueString", k."KeyValueFloat"::text, k."KeyValueInteger"::text, k."KeyValueLong"::text,
                            k."KeyValueBoolean"::text, k."KeyValueDate"::text) as value
            from "ArchiveKey" k join "Archive" a on a."EntityAnalysisModelInstanceEntryGuid" = k."EntityAnalysisModelInstanceEntryGuid"
            where a."Id" > 25 and coalesce((to_jsonb(k) ->> 'Deleted')::int, 0) = 0) x""",
    "cases": """
        select coalesce(json_agg(x order by x.id), '[]') from (
            select c."Id" as id, c."CaseKey" as key, c."CaseKeyValue" as value, s."Name" as status, c."ClosedStatusId" as closed,
                   c."Locked" as locked, w."Name" as workflow
            from "Case" c left join "CaseWorkflowStatus" s on s."Guid" = c."CaseWorkflowStatusGuid"
            left join "CaseWorkflow" w on w."Guid" = c."CaseWorkflowGuid") x""",
    "case_events": """
        select coalesce(json_object_agg(t, n), '{}') from (
            select "CaseEventTypeId"::text as t, count(*) as n from "CaseEvent" group by 1) x""",
    "watcher": """
        select coalesce(json_agg(x order by x.rule, x.key), '[]') from (
            select w."ActivationRuleSummary" as rule, w."KeyValue" as key, w."ResponseElevation"::numeric as elevation, count(*) as n
            from "ActivationWatcher" w group by 1, 2, 3) x""",
}


def scalar(database, sql):
    out = subprocess.run(["docker", "exec", "-i", "postgres-upgrade", "psql", "-U", "postgres", "-qtAX", "-v", "ON_ERROR_STOP=1", "-d", database],
                         input=sql, capture_output=True, text=True, check=True).stdout
    return json.loads(out.strip() or "null")


def main():
    database, sinks, target = sys.argv[1], sys.argv[2], sys.argv[3]
    state = {name: scalar(database, sql) for name, sql in QUERIES.items()}
    try:
        state["sinks"] = [json.loads(line) for line in open(sinks)]
    except FileNotFoundError:
        state["sinks"] = []
    json.dump(state, open(target, "w"), indent=1, sort_keys=True)
    print({k: len(v or []) for k, v in state.items()})


if __name__ == "__main__":
    main()
