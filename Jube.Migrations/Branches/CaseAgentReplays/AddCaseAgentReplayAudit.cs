/* Copyright (C) 2022-present Jube Holdings Limited.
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

namespace Jube.Migrations.Branches.CaseAgentReplays
{
    using FluentMigrator;

    [Migration(2026112310000000)]
    public class AddCaseAgentReplayAudit : Migration
    {
        public override void Up()
        {
            Alter.Table("CaseAgentReplayResult")
                .AddColumn("Rationale").AsString(4000).Nullable()
                .AddColumn("Evidence").AsString(4000).Nullable()
                .AddColumn("DispositionId").AsInt16().Nullable()
                .AddColumn("DispositionUser").AsString().Nullable()
                .AddColumn("DispositionDate").AsDateTime().Nullable();

            Create.Table("CaseAgentReplayResultNote")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("CaseAgentReplayResultId").AsInt64().NotNullable()
                .WithColumn("Note").AsString(2000).NotNullable()
                .WithColumn("CreatedUser").AsString().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable();

            Create.Index("IX_CaseAgentReplayResultNote_Result").OnTable("CaseAgentReplayResultNote")
                .OnColumn("CaseAgentReplayResultId").Ascending().OnColumn("Id").Ascending();

            Execute.Sql("""
                        COMMENT ON COLUMN public."CaseAgentReplayResult"."Rationale" IS 'What the model wrote to explain its recommendation, word for word; empty when the answer was unusable or the replay ran before reasons were kept.';
                        COMMENT ON COLUMN public."CaseAgentReplayResult"."Evidence" IS 'A JSON array of the short citations the model gave of the facts it relied on; empty when it gave none.';
                        COMMENT ON COLUMN public."CaseAgentReplayResult"."DispositionId" IS 'Enumeration (CaseAgentReplayDisposition), the finding of a person who audited this result: 1 The agent was right, 2 The analyst was right, 3 Unclear; empty until somebody has audited it.';
                        COMMENT ON COLUMN public."CaseAgentReplayResult"."DispositionUser" IS 'The user who last set the disposition.';
                        COMMENT ON COLUMN public."CaseAgentReplayResult"."DispositionDate" IS 'UTC. When the disposition was last set.';
                        COMMENT ON TABLE public."CaseAgentReplayResultNote" IS 'A note written by a person auditing one result of a replay. A result has any number of notes; a note is never changed or removed.';
                        COMMENT ON COLUMN public."CaseAgentReplayResultNote"."CaseAgentReplayResultId" IS 'The audited result. Joins CaseAgentReplayResult on Id.';
                        COMMENT ON COLUMN public."CaseAgentReplayResultNote"."Note" IS 'The note, as written.';
                        """);
        }

        public override void Down()
        {
        }
    }
}
