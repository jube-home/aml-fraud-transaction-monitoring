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

namespace Jube.Migrations.Branches.SeedGuarding
{
    [Migration(20263107765000)]
    public class CreateSeedProvenanceTable : Migration
    {
        public override void Up()
        {
            Create.Table("SeedProvenance")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().Nullable()
                .WithColumn("SeedKey").AsString(200).NotNullable()
                .WithColumn("TableName").AsString(100).NotNullable()
                .WithColumn("RowGuid").AsGuid().Nullable()
                .WithColumn("ContentHash").AsString(32).Nullable()
                .WithColumn("Content").AsCustom("jsonb").Nullable()
                .WithColumn("TargetId").AsInt16().NotNullable()
                .WithColumn("Reason").AsString(1000).Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString(255).Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString(255).Nullable()
                .WithColumn("Deleted").AsByte().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            Execute.Sql(
                "CREATE UNIQUE INDEX \"UX_SeedProvenance_TableName_RowGuid\" ON public.\"SeedProvenance\" (\"TableName\", \"RowGuid\") WHERE \"Deleted\" = 0");

            Create.Index("IX_SeedProvenance_SeedKey").OnTable("SeedProvenance")
                .OnColumn("SeedKey").Ascending();

            Comment("SeedProvenance",
                "The record of what each seed did on this database, written by the seed itself in the same transaction. "
                + "A seed is a migration or a boot-time seeder that places demonstration content on the example model, "
                + "or on the demonstration copy of it when a person has changed the example model. One row per row a seed "
                + "inserted or owns, holding the content it left so a later seed can tell whether a person has changed it "
                + "since; and one row per seed (table name SeedUnit) saying where that seed went. A superseded row is "
                + "logically deleted, never removed. This is bookkeeping about configuration and holds no data about a "
                + "data subject.");

            Comment("SeedProvenance", "TenantRegistryId",
                "The tenant the seed resolved: the tenant of the live example model, else the landlord tenant, else the "
                + "lowest live tenant. Null when no tenant was live.");

            Comment("SeedProvenance", "SeedKey",
                "Which seed wrote the row: jube-seed:Seed:<migration or seeder name>, or one of jube-seed:Baseline "
                + "(rows of the example model as first shipped), jube-seed:DemonstrationCopy (rows of the demonstration "
                + "copy) and jube-seed:Target (the one decision for this database).");

            Comment("SeedProvenance", "TableName",
                "The table of the row this record describes, or SeedUnit for the one row per seed.");

            Comment("SeedProvenance", "RowGuid",
                "The Guid of the row this record describes. For a SeedUnit row, the md5 of the seed key as a Guid.");

            Comment("SeedProvenance", "ContentHash",
                "md5 of the Content text. Equal to the hash of the row's meaningful columns when the row is still as "
                + "the seed left it.");

            Comment("SeedProvenance", "Content",
                "The row's meaningful columns as the seed left them: everything except ids, Guids, tenant, version, "
                + "deleted and audit columns, and the engine counters. A row is still as seeded when every column "
                + "recorded here and still present holds the recorded value.");

            Comment("SeedProvenance", "TargetId",
                "Where the seed went: 1 the example model (or, for a seed that hangs off the tenant, the resolved "
                + "tenant), 2 the demonstration copy, which is used when a person has changed the example model, 3 not "
                + "applied, in which case Reason says why.");

            Comment("SeedProvenance", "Reason",
                "Why the target is 2 or 3, in words. Empty when the seed went to the example model.");

            Comment("SeedProvenance", "CreatedDate", "When the seed recorded the row.");

            Comment("SeedProvenance", "CreatedUser", "Always Administrator: seeds run as the platform.");

            Comment("SeedProvenance", "UpdatedDate", "When a seed last refreshed the recorded content.");

            Comment("SeedProvenance", "UpdatedUser", "Always Administrator: seeds run as the platform.");

            Comment("SeedProvenance", "Deleted",
                "1 when the record has been superseded. Rows are never removed because the application role has no "
                + "DELETE.");

            Comment("SeedProvenance", "DeletedDate", "When the record was superseded.");

            Comment("SeedProvenance", "DeletedUser", "Who superseded the record.");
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
