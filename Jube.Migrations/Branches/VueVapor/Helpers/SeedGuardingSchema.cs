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

namespace Jube.Migrations.Branches.VueVapor.Helpers
{
    using FluentMigrator;

    public static class SeedGuardingSchema
    {
        public static void CreateTables(Migration migration)
        {
            CreateSeedProvenance(migration);
        }

        private static void CreateSeedProvenance(Migration migration)
        {
            migration.Create.Table("SeedProvenance")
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
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Create.Index("IX_SeedProvenance_SeedKey").OnTable("SeedProvenance").OnColumn("SeedKey")
                .Ascending();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "UX_SeedProvenance_TableName_RowGuid" ON "SeedProvenance" ("TableName", "RowGuid") WHERE "Deleted" = 0""");

            SchemaComment.OnTable(migration, "SeedProvenance",
                "The record of what each seed did on this database, written by the seed itself in the same transaction. A seed is a migration or a boot-time seeder that places demonstration content on the example model, or on the demonstration copy of it when a person has changed the example model. One row per row a seed inserted or owns, holding the content it left so a later seed can tell whether a person has changed it since; and one row per seed (table name SeedUnit) saying where that seed went. A superseded row is logically deleted, never removed. This is bookkeeping about configuration and holds no data about a data subject.");
            SchemaComment.OnColumn(migration, "SeedProvenance", "TenantRegistryId",
                "The tenant the seed resolved: the tenant of the live example model, else the landlord tenant, else the lowest live tenant. Null when no tenant was live.");
            SchemaComment.OnColumn(migration, "SeedProvenance", "SeedKey",
                "Which seed wrote the row: jube-seed:Seed:<migration or seeder name>, or one of jube-seed:Baseline (rows of the example model as first shipped), jube-seed:DemonstrationCopy (rows of the demonstration copy) and jube-seed:Target (the one decision for this database).");
            SchemaComment.OnColumn(migration, "SeedProvenance", "TableName",
                "The table of the row this record describes, or SeedUnit for the one row per seed.");
            SchemaComment.OnColumn(migration, "SeedProvenance", "RowGuid",
                "The Guid of the row this record describes. For a SeedUnit row, the md5 of the seed key as a Guid.");
            SchemaComment.OnColumn(migration, "SeedProvenance", "ContentHash",
                "md5 of the Content text. Equal to the hash of the row's meaningful columns when the row is still as the seed left it.");
            SchemaComment.OnColumn(migration, "SeedProvenance", "Content",
                "The row's meaningful columns as the seed left them: everything except ids, Guids, tenant, version, deleted and audit columns, and the engine counters. A row is still as seeded when every column recorded here and still present holds the recorded value.");
            SchemaComment.OnColumn(migration, "SeedProvenance", "TargetId",
                "Where the seed went: 1 the example model (or, for a seed that hangs off the tenant, the resolved tenant), 2 the demonstration copy, which is used when a person has changed the example model, 3 not applied, in which case Reason says why.");
            SchemaComment.OnColumn(migration, "SeedProvenance", "Reason",
                "Why the target is 2 or 3, in words. Empty when the seed went to the example model.");
            SchemaComment.OnColumn(migration, "SeedProvenance", "CreatedDate", "When the seed recorded the row.");
            SchemaComment.OnColumn(migration, "SeedProvenance", "CreatedUser",
                "Always Administrator: seeds run as the platform.");
            SchemaComment.OnColumn(migration, "SeedProvenance", "UpdatedDate",
                "When a seed last refreshed the recorded content.");
            SchemaComment.OnColumn(migration, "SeedProvenance", "UpdatedUser",
                "Always Administrator: seeds run as the platform.");
            SchemaComment.OnColumn(migration, "SeedProvenance", "Deleted",
                "1 when the record has been superseded. Rows are never removed because the application role has no DELETE.");
            SchemaComment.OnColumn(migration, "SeedProvenance", "DeletedDate", "When the record was superseded.");
            SchemaComment.OnColumn(migration, "SeedProvenance", "DeletedUser", "Who superseded the record.");
        }
    }
}