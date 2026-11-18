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
    [Migration(2026111722000000)]
    public class CreateCaseDecisionRequest : Migration
    {
        public override void Up()
        {
            Create.Table("CaseDecisionRequest")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("CaseId").AsInt32().NotNullable()
                .WithColumn("KindId").AsInt16().NotNullable()
                .WithColumn("StateId").AsInt16().NotNullable()
                .WithColumn("PayloadJson").AsCustom("jsonb").NotNullable()
                .WithColumn("FingerprintJson").AsCustom("jsonb").Nullable()
                .WithColumn("Requester").AsString(200).NotNullable()
                .WithColumn("ProcessInstanceId").AsInt64().Nullable()
                .WithColumn("DecidedUser").AsString(200).Nullable()
                .WithColumn("DecidedDate").AsDateTime().Nullable()
                .WithColumn("DecisionReason").AsString(2000).Nullable()
                .WithColumn("ErrorCode").AsString(64).Nullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable();

            Create.Index("IX_CaseDecisionRequest_Case").OnTable("CaseDecisionRequest")
                .OnColumn("CaseId").Ascending().OnColumn("Id").Descending();

            Create.Index("IX_CaseDecisionRequest_Tenant_State").OnTable("CaseDecisionRequest")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("StateId").Ascending()
                .OnColumn("Id").Descending();

            Execute.Sql("CREATE UNIQUE INDEX \"UX_CaseDecisionRequest_PendingKind\" ON public.\"CaseDecisionRequest\" "
                        + "(\"CaseId\", \"KindId\") WHERE \"StateId\" = 1");

            Execute.Sql("CREATE INDEX \"IX_CaseDecisionRequest_PayloadJson\" ON public.\"CaseDecisionRequest\" "
                        + "USING gin (\"PayloadJson\" jsonb_path_ops)");

            Comment("CaseDecisionRequest",
                "A decision on a case that an analyst asked for and that a process is driving to a final state, "
                + "instead of taking effect at once: closing, moving status, reopening, releasing or refusing a held "
                + "payment, submitting a form or running a macro. The row holds exactly what the action would have "
                + "applied, who asked, and what became of it. At most one request of each kind is pending on a case.");

            Comment("CaseDecisionRequest", "KindId",
                "1 close, 2 status move, 3 reopen, 4 payment hold release, 5 payment hold refusal, 6 form, 7 macro.");
            Comment("CaseDecisionRequest", "StateId",
                "1 pending, 2 applied, 3 rejected, 4 expired, 5 failed, 6 withdrawn. Only a pending request can "
                + "move, and once it has moved it never changes again.");
            Comment("CaseDecisionRequest", "PayloadJson",
                "What the action would have applied, as the action's own arguments, kept as jsonb so it can be "
                + "searched.");
            Comment("CaseDecisionRequest", "FingerprintJson",
                "The case's state when the request was made (status, lock holder and the like). Applying the request "
                + "compares it with the case now, so a request is never applied over a case that moved on.");
            Comment("CaseDecisionRequest", "ErrorCode",
                "Why a failed request failed, as a short code, never error text.");
        }

        public override void Down()
        {
        }

        private void Comment(string table, string text)
        {
            Execute.Sql($"COMMENT ON TABLE public.\"{table}\" IS '{text.Replace("'", "''")}'");
        }

        private void Comment(string table, string column, string text)
        {
            Execute.Sql($"COMMENT ON COLUMN public.\"{table}\".\"{column}\" IS '{text.Replace("'", "''")}'");
        }
    }
}
