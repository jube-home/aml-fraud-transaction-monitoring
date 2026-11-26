#!/usr/bin/env python3
import argparse
import datetime
import json
import os
import re
import subprocess
import sys
import uuid

FORMAT = "askjooby-capture/1"
NAMESPACE = uuid.UUID("3f1c1e0a-6a35-4b86-9d7c-5a6e0b6d1f11")
ALLOWED_USERS = {"Administrator", "Reviewer", "Supervisor", "Analyst"}
MODES = {"live": 1, "stub": 2, "scripted": 3}
SECRET_PATTERNS = [
    (re.compile(r"[A-Za-z0-9._%+-]+@(?!example\.(?:invalid|com|org)\b)[A-Za-z0-9.-]+\.[A-Za-z]{2,}"), "email address"),
    (re.compile(r"\bBearer\s+[A-Za-z0-9._~+/=-]{16,}"), "bearer token"),
    (re.compile(r"\bsk-[A-Za-z0-9]{16,}"), "api key"),
    (re.compile(r"\beyJ[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}"), "json web token"),
    (re.compile(r"(?i)\b(?:password|passwd|secret|apikey|api_key|connectionstring)\s*[:=]\s*\S{4,}"), "credential"),
    (re.compile(r"-----BEGIN [A-Z ]*PRIVATE KEY-----"), "private key"),
]
TABLES = [
    ("routings", "AskJoobyRouting", "routing"),
    ("runs", "AskJoobyRun", "run"),
    ("messages", "AskJoobyMessage", "message"),
    ("toolCalls", "AskJoobyToolCall", "toolcall"),
    ("modelCalls", "AskJoobyModelCall", "modelcall"),
    ("turnCosts", "AskJoobyTurnCost", "turncost"),
    ("turnEvents", "AskJoobyTurnEvent", "turnevent"),
]
SKIPPED_COLUMNS = {"Id", "Embedding", "TenantRegistryId", "AskJoobyConversationId", "TurnClaimToken", "TurnClaimDate"}
ISO = re.compile(r"^\d{4}-\d{2}-\d{2}[T ]\d{2}:\d{2}:\d{2}(?:\.\d+)?Z?$")


def parse_date(text):
    return datetime.datetime.fromisoformat(text.rstrip("Z").replace(" ", "T"))


def literal(value):
    if value is None:
        return "NULL"
    if isinstance(value, bool):
        return "true" if value else "false"
    if isinstance(value, (int, float)):
        return repr(value)
    if isinstance(value, (dict, list)):
        value = json.dumps(value, ensure_ascii=False, separators=(",", ":"))
    text = str(value).replace("\\", "\\\\").replace("'", "''").replace("\n", "\\n").replace("\r", "\\r").replace("\t", "\\t")
    return "E'" + text + "'"


def check_capture(capture, demo_tenant_id, demo_tenant_name):
    problems = []
    if capture.get("format") != FORMAT:
        problems.append("format is not " + FORMAT)
    if capture.get("tenantId") != demo_tenant_id:
        problems.append("tenantId %r is not the demonstration tenant %r: refused, only demo data may become a seed" % (capture.get("tenantId"), demo_tenant_id))
    if demo_tenant_name and capture.get("tenantName") != demo_tenant_name:
        problems.append("tenantName %r is not %r" % (capture.get("tenantName"), demo_tenant_name))
    if capture.get("userName") not in ALLOWED_USERS:
        problems.append("userName %r is not a seeded user (%s)" % (capture.get("userName"), ", ".join(sorted(ALLOWED_USERS))))
    if capture.get("mode") not in MODES:
        problems.append("mode must be one of live, stub, scripted")
    if not capture.get("ragBuild"):
        problems.append("ragBuild is required")
    if not re.fullmatch(r"[a-z0-9][a-z0-9.\-]{2,150}", capture.get("seedKey", "")):
        problems.append("seedKey must be lower case words, digits, dots and hyphens")
    for key in ("conversation", "messages", "runs"):
        if key not in capture:
            problems.append("missing " + key)
    for row_user in [capture.get("conversation", {}).get("CreatedUser")] + [r.get("CreatedUser") for r in capture.get("runs", [])]:
        if row_user is not None and row_user not in ALLOWED_USERS:
            problems.append("a row is owned by %r, which is not a seeded user" % row_user)
            break
    text = json.dumps(capture, ensure_ascii=False)
    for pattern, name in SECRET_PATTERNS:
        match = pattern.search(text)
        if match:
            problems.append("scrub check: %s found near %r" % (name, text[max(0, match.start() - 20):match.end() + 20]))
    return problems


def collect_dates(capture):
    dates = []
    sources = [capture["conversation"]] + [row for key, _, _ in TABLES for row in capture.get(key, [])] + capture["messages"]
    for row in sources:
        for column, value in row.items():
            if column.endswith("Date") and isinstance(value, str) and ISO.match(value):
                dates.append(parse_date(value))
    return dates


class Writer:
    def __init__(self, capture, seed_key):
        self.capture = capture
        self.seed_key = seed_key
        dates = collect_dates(capture)
        self.origin = min(dates) if dates else datetime.datetime(2026, 1, 1)
        self.span = (max(dates) - self.origin).total_seconds() if dates else 0
        self.variables = []
        self.lines = []

    def value(self, column, value):
        if column == "Object" and isinstance(value, str):
            return "decode('%s', 'base64')" % value
        if column.endswith("Date") and isinstance(value, str) and ISO.match(value):
            seconds = (parse_date(value) - self.origin).total_seconds()
            return "v_base + interval '%s seconds'" % ("%.3f" % seconds)
        return literal(value)

    def declare(self, name):
        if name not in self.variables:
            self.variables.append(name)
        return name

    def insert(self, table, row, overrides, returning=None):
        columns = []
        values = []
        for column, value in row.items():
            if column in SKIPPED_COLUMNS or column.startswith("_") or column in overrides or isinstance(value, (dict, list)) or (column + "Id") in row:
                continue
            columns.append('"%s"' % column)
            values.append(self.value(column, value))
        for column, sql in overrides.items():
            columns.append('"%s"' % column)
            values.append(sql)
        statement = 'INSERT INTO "%s" (%s) VALUES (%s)' % (table, ", ".join(columns), ", ".join(values))
        if returning:
            statement += ' RETURNING "Id" INTO %s' % self.declare(returning)
        self.lines.append(statement + ";")

    def render(self):
        capture = self.capture
        guid = str(uuid.uuid5(NAMESPACE, capture["seedKey"]))
        user = capture["userName"]
        conversation = capture["conversation"]
        self.lines = []
        self.insert("AskJoobyConversation", conversation, {
            "TenantRegistryId": "v_tenant", "Guid": "'%s'" % guid, "CreatedUser": literal(user),
            "CreatedDate": "v_base", "UpdatedDate": "v_base + interval '%d seconds'" % int(self.span),
            "UpdatedUser": literal(user), "Deleted": "0", "Version": "1"}, "v_conversation")

        for source in capture.get("routings", []):
            self.insert("AskJoobyRouting", source, {"AskJoobyConversationId": "v_conversation", "TenantRegistryId": "v_tenant", "CreatedUser": literal(user)}, "v_routing_%s" % source["Id"])

        for source in sorted(capture["runs"], key=lambda r: r["Id"]):
            overrides = {"AskJoobyConversationId": "v_conversation", "TenantRegistryId": "v_tenant", "CreatedUser": literal(user)}
            if source.get("ParentAskJoobyRunId") is not None:
                overrides["ParentAskJoobyRunId"] = "v_run_%s" % source["ParentAskJoobyRunId"]
            if source.get("AskJoobyRoutingId") is not None:
                overrides["AskJoobyRoutingId"] = "v_routing_%s" % source["AskJoobyRoutingId"]
            overrides["ResumeFromRunId"] = "NULL"
            overrides["ProcessInstanceId"] = "NULL"
            self.insert("AskJoobyRun", source, overrides, "v_run_%s" % source["Id"])

        for source in sorted(capture["messages"], key=lambda r: r["Id"]):
            overrides = {"AskJoobyConversationId": "v_conversation", "CompactedToAskJoobyMessageId": "NULL"}
            if source.get("AskJoobyRunId") is not None:
                overrides["AskJoobyRunId"] = "v_run_%s" % source["AskJoobyRunId"]
            self.insert("AskJoobyMessage", source, overrides, "v_message_%s" % source["Id"])

        for source in capture.get("files", []):
            overrides = {"AskJoobyConversationId": "v_conversation", "CreatedUser": literal(user)}
            if source.get("AskJoobyMessageId") is not None:
                overrides["AskJoobyMessageId"] = "v_message_%s" % source["AskJoobyMessageId"]
            self.insert("AskJoobyFile", source, overrides)

        for key, table, _ in TABLES[3:]:
            for source in capture.get(key, []):
                overrides = {"AskJoobyRunId": "v_run_%s" % source["AskJoobyRunId"]}
                if key == "turnEvents":
                    overrides["TenantRegistryId"] = "v_tenant"
                    overrides["CreatedUser"] = literal(user)
                if key == "toolCalls" and source.get("AskJoobyRunId") is None:
                    continue
                self.insert(table, source, overrides)

        self.lines.append(
            'INSERT INTO "AskJoobySeedProvenance" ("TenantRegistryId", "SeedKey", "AskJoobyConversationId", "Area", "ModeId", "RagBuild", "GoldenAskId", "Note", "CreatedDate", "CreatedUser", "Deleted") VALUES (%s, %s, v_conversation, %s, %d, %s, %s, %s, v_now, %s, 0);'
            % ("v_tenant", literal(capture["seedKey"]), literal(capture["area"]), MODES[capture["mode"]], literal(capture["ragBuild"]),
               literal(capture.get("goldenAskId")), literal(capture.get("note")), literal("Administrator")))

        header = [
            "DO $seed$",
            "DECLARE",
            "    v_tenant integer := pg_temp.seed_tenant();",
            "    v_now timestamp := date_trunc('second', now() at time zone 'utc');",
            "    v_base timestamp := date_trunc('second', now() at time zone 'utc') - interval '%d seconds';" % (int(self.span) + 120),
        ] + ["    %s integer;" % v for v in self.variables] + [
            "BEGIN",
            "    IF pg_temp.seed_skip('%s') THEN" % self.seed_key,
            "        RETURN;",
            "    END IF;",
            "",
            '    IF EXISTS (SELECT 1 FROM "AskJoobySeedProvenance" WHERE "TenantRegistryId" = v_tenant AND "SeedKey" = %s) THEN' % literal(capture["seedKey"]),
            "        RETURN;",
            "    END IF;",
            "",
            '    IF EXISTS (SELECT 1 FROM "AskJoobyConversation" WHERE "Guid" = \'%s\') THEN' % guid,
            "        RETURN;",
            "    END IF;",
            "",
        ]
        footer = ["END", "$seed$;"]
        return "\n".join(header + ["    " + l for l in self.lines] + footer)


def supersede_sql(keys):
    out = []
    for key in keys:
        k = literal(key)
        out.append("""DO $supersede$
BEGIN
    UPDATE "AskJoobyConversation" c SET "Deleted" = 1, "DeletedDate" = now() at time zone 'utc', "DeletedUser" = 'Administrator'
    FROM "AskJoobySeedProvenance" p WHERE p."AskJoobyConversationId" = c."Id" AND p."SeedKey" = %s AND p."Deleted" = 0;

    UPDATE "AskJoobySeedProvenance" SET "Deleted" = 1, "DeletedDate" = now() at time zone 'utc', "DeletedUser" = 'Administrator'
    WHERE "SeedKey" = %s AND "Deleted" = 0;
END
$supersede$;""" % (k, k))
    return out


def render_migration(version, class_name, namespace, blocks, comment):
    body = "\n\n".join(blocks)
    quotes = '""""""'
    indented = "\n".join(("                    " + l) if l else "" for l in body.split("\n"))
    return """/* Copyright (C) 2022-present Jube Holdings Limited.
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

using FluentMigrator;
using Jube.Data.Seeding;

namespace %s
{
    [Migration(%s)]
    public class %s : Migration
    {
        public override void Up()
        {
            Execute.Sql(SeedAnchors.Sql);
            Execute.Sql(%s
%s
                    %s);
            Execute.Sql(SeedAnchors.Done(nameof(%s)));
        }

        public override void Down()
        {
        }
    }
}
""" % (namespace, version, class_name, quotes, indented, quotes, class_name)


def load_from_database(args):
    psql = args.psql.split()

    def query(sql):
        result = subprocess.run(psql + ["-At", "-c", sql], capture_output=True, text=True)
        if result.returncode != 0:
            raise SystemExit("the database refused the capture query (exit %d)" % result.returncode)
        return result.stdout.strip()

    def rows(table, where):
        expression = "to_jsonb(t) - 'Embedding'"
        if table == "AskJoobyFile":
            expression += " || jsonb_build_object('Object', encode(t.\"Object\", 'base64'))"
        text = query('SELECT coalesce(jsonb_agg(%s ORDER BY t."Id"), \'[]\'::jsonb) FROM "%s" t WHERE %s' % (expression, table, where))
        return json.loads(text)

    conv = json.loads(query('SELECT to_jsonb(c) FROM "AskJoobyConversation" c WHERE c."Guid" = \'%s\'' % args.conversation_guid))
    cid = conv["Id"]
    tenant = json.loads(query('SELECT to_jsonb(t) FROM "TenantRegistry" t WHERE t."Id" = %d' % conv["TenantRegistryId"]))
    run_ids = [r["Id"] for r in rows("AskJoobyRun", '"AskJoobyConversationId" = %d' % cid)]
    ids = ",".join(str(i) for i in run_ids) or "0"
    capture = {
        "format": FORMAT, "seedKey": args.seed_key, "area": args.area, "mode": args.mode, "ragBuild": args.rag_build,
        "goldenAskId": args.golden_ask, "note": args.note, "tenantId": conv["TenantRegistryId"], "tenantName": tenant["Name"],
        "userName": conv["CreatedUser"], "conversation": conv,
        "runs": rows("AskJoobyRun", '"AskJoobyConversationId" = %d' % cid),
        "messages": rows("AskJoobyMessage", '"AskJoobyConversationId" = %d' % cid),
        "files": rows("AskJoobyFile", '"AskJoobyConversationId" = %d' % cid),
        "routings": rows("AskJoobyRouting", '"AskJoobyConversationId" = %d' % cid),
        "toolCalls": rows("AskJoobyToolCall", '"AskJoobyRunId" IN (%s)' % ids),
        "modelCalls": rows("AskJoobyModelCall", '"AskJoobyRunId" IN (%s)' % ids),
        "turnCosts": rows("AskJoobyTurnCost", '"AskJoobyRunId" IN (%s)' % ids),
        "turnEvents": rows("AskJoobyTurnEvent", '"AskJoobyRunId" IN (%s)' % ids),
    }
    return capture


def main():
    parser = argparse.ArgumentParser(description="Turn captured Ask Jooby conversations into a seed migration.")
    sub = parser.add_subparsers(dest="command", required=True)

    capture_cmd = sub.add_parser("capture", help="read one stored conversation from a database into a capture file")
    capture_cmd.add_argument("--psql", required=True, help='command that runs psql against the source database, for example "docker exec -i pf2-postgres psql -U postgres -d jube_pl"')
    capture_cmd.add_argument("--conversation-guid", required=True)
    capture_cmd.add_argument("--seed-key", required=True)
    capture_cmd.add_argument("--area", required=True)
    capture_cmd.add_argument("--mode", required=True, choices=sorted(MODES))
    capture_cmd.add_argument("--rag-build", required=True)
    capture_cmd.add_argument("--golden-ask")
    capture_cmd.add_argument("--note")
    capture_cmd.add_argument("--out", required=True)

    export_cmd = sub.add_parser("export", help="turn capture files into a migration")
    export_cmd.add_argument("captures", nargs="+", help="capture files or directories of them")
    export_cmd.add_argument("--version", required=True, type=int, help="migration version, larger than every shipped migration")
    export_cmd.add_argument("--class-name", required=True)
    export_cmd.add_argument("--namespace", default="Jube.Migrations.Branches.DemonstrationSeed")
    export_cmd.add_argument("--demo-tenant-id", type=int, default=1)
    export_cmd.add_argument("--demo-tenant-name", default=None)
    export_cmd.add_argument("--supersedes", default="", help="comma separated seed keys this migration replaces, logically deleted, never removed")
    export_cmd.add_argument("--out", required=True)
    export_cmd.add_argument("--check-only", action="store_true")

    args = parser.parse_args()

    if args.command == "capture":
        capture = load_from_database(args)
        with open(args.out, "w", encoding="utf-8") as f:
            json.dump(capture, f, ensure_ascii=False, indent=1, default=str)
        print("wrote " + args.out)
        return 0

    paths = []
    for item in args.captures:
        if os.path.isdir(item):
            paths += sorted(os.path.join(item, n) for n in os.listdir(item) if n.endswith(".json"))
        else:
            paths.append(item)

    blocks = supersede_sql([k for k in args.supersedes.split(",") if k])
    failed = False
    for path in paths:
        with open(path, encoding="utf-8") as f:
            capture = json.load(f)
        problems = check_capture(capture, args.demo_tenant_id, args.demo_tenant_name)
        if problems:
            failed = True
            for p in problems:
                print("REFUSED %s: %s" % (path, p), file=sys.stderr)
            continue
        blocks.append(Writer(capture, "jube-seed:Seed:" + args.class_name).render())

    if failed:
        return 2
    if args.check_only:
        print("ok: %d captures pass the demonstration tenant and scrub checks" % len(paths))
        return 0

    with open(args.out, "w", encoding="utf-8") as f:
        f.write(render_migration(args.version, args.class_name, args.namespace, blocks, ""))
    print("wrote %s from %d captures" % (args.out, len(paths)))
    return 0


if __name__ == "__main__":
    sys.exit(main())
