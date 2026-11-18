/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using FluentMigrator;

namespace Jube.Migrations.Branches.Process
{
    [Migration(2026111719000000)]
    public class CreateProcessEmission : Migration
    {
        public override void Up()
        {
            Create.Table("ProcessEmission")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().Nullable()
                .WithColumn("EventKindId").AsInt16().NotNullable()
                .WithColumn("BusinessKey").AsString(100).Nullable()
                .WithColumn("StatusId").AsInt16().NotNullable()
                .WithColumn("OutboxId").AsInt64().Nullable()
                .WithColumn("ReasonCode").AsString(64).Nullable()
                .WithColumn("EventJson").AsCustom("jsonb").NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable();

            Create.Index().OnTable("ProcessEmission")
                .OnColumn("TenantRegistryId").Ascending()
                .OnColumn("StatusId").Ascending()
                .OnColumn("Id").Descending();

            Create.Index().OnTable("ProcessEmission")
                .OnColumn("TenantRegistryId").Ascending()
                .OnColumn("BusinessKey").Ascending();

            Execute.Sql("CREATE INDEX \"IX_ProcessEmission_EventJson\" ON public.\"ProcessEmission\" "
                        + "USING gin (\"EventJson\" jsonb_path_ops)");

            Comment("ProcessEmission",
                "A record of every attempt to hand a platform event to the process machinery, kept so that nothing "
                + "that was meant to start or advance a process can go missing without a trace. One row is written "
                + "for each event that reaches the outbox, and one for each event that could not be recorded or "
                + "that was dropped before reaching it, with a reason code. The full event is kept as jsonb so it "
                + "can be searched by any field.");

            Comment("ProcessEmission", "StatusId",
                "1 recorded in the process outbox, 2 failed to be recorded, 3 skipped because the case could not "
                + "be tied to a tenant or was not found.");

            Comment("ProcessEmission", "OutboxId",
                "The process outbox row the event became, when it was recorded.");

            Comment("ProcessEmission", "ReasonCode",
                "Why an emission failed or was skipped, as a short code such as the failure's type name; never "
                + "error text.");

            Comment("ProcessEmission", "EventJson",
                "The event: kind, case id, business key, actor, originating process instance and the declared "
                + "variables, or what was known when it could not be completed.");
        }

        public override void Down()
        {
        }

        private void Comment(string table, string text)
        {
            var quoted = text.Replace("'", "''");

            Execute.Sql($"COMMENT ON TABLE public.\"{table}\" IS '{quoted}'");
        }

        private void Comment(string table, string column, string text)
        {
            var quoted = text.Replace("'", "''");

            Execute.Sql($"""
                         DO $$
                         BEGIN
                           IF EXISTS (SELECT 1 FROM information_schema.columns
                                      WHERE table_schema = 'public' AND table_name = '{table}'
                                        AND column_name = '{column}') THEN
                             EXECUTE format('COMMENT ON COLUMN public."{table}"."{column}" IS %L', '{quoted}');
                           END IF;
                         END $$;
                         """);
        }
    }
}
