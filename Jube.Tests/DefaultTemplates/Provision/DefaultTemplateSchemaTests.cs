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

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.DefaultTemplates.Provision.Support;
using Jube.Test.Infrastructure.ApplicationRole;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using Npgsql;
using Xunit;

namespace Jube.Test.DefaultTemplates.Provision
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class DefaultTemplateSchemaTests(DatabaseFixture fx)
    {
        private const string PermissionDenied = "42501";

        private static readonly Dictionary<string, string[]> expectedColumns = new()
        {
            ["DefaultProvision"] =
            [
                "Id", "Guid", "TenantRegistryId", "DefaultAreaId", "ProvisionedDate", "ProvisionedUser", "ResetDate",
                "ResetUser", "Generation", "Version", "CreatedDate", "CreatedUser", "Deleted", "DeletedDate",
                "DeletedUser"
            ],
            ["DefaultVisualisationRegistry"] =
            [
                "Id", "Guid", "Key", "Name", "Description", "ContextKindId", "Columns", "ColumnWidth", "RowHeight",
                "SortOrder", "CreatedDate", "CreatedUser", "Deleted", "DeletedDate", "DeletedUser"
            ],
            ["DefaultVisualisationRegistryParameter"] =
            [
                "Id", "Guid", "DefaultVisualisationRegistryId", "Key", "Name", "Description", "DataTypeId",
                "DefaultValue", "Required", "CreatedDate", "CreatedUser", "Deleted", "DeletedDate", "DeletedUser"
            ],
            ["DefaultVisualisationRegistryDatasource"] =
            [
                "Id", "Guid", "DefaultVisualisationRegistryId", "Key", "Name", "Description", "Command", "Priority",
                "IncludeGrid", "ColumnSpan", "RowSpan", "ColumnStart", "RowStart", "DisplayKindId", "TemplateText",
                "CreatedDate", "CreatedUser", "Deleted", "DeletedDate", "DeletedUser"
            ],
            ["DefaultVisualisationRegistryDatasourceSeries"] =
            [
                "Id", "DefaultVisualisationRegistryDatasourceId", "Name", "DataTypeId", "Ordinal", "RoleId",
                "RoleOrder", "CreatedDate", "CreatedUser", "Deleted", "DeletedDate", "DeletedUser", "GridHidden"
            ]
        };

        [Fact]
        public async Task TheFiveTablesExistWithTheColumnsOfThePlanAsync()
        {
            foreach (var (table, columns) in expectedColumns)
            {
                var actual = await DefaultTemplateCatalogue.ColumnsAsync(fx.ConnectionString, table);

                actual.Should().BeEquivalentTo(columns, $"{table} must carry exactly the columns of the plan");
            }
        }

        [Fact]
        public async Task EveryTableAndEveryColumnHasANonEmptyCommentAsync()
        {
            var uncommentedTables = await DefaultTemplateCatalogue.ListAsync<string>(fx.ConnectionString,
                """
                SELECT c.relname FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
                WHERE n.nspname = current_schema() AND c.relname = ANY(@tables)
                  AND coalesce(obj_description(c.oid, 'pg_class'), '') = ''
                """, ("tables", DefaultTemplateCatalogue.AllTables));

            var uncommentedColumns = await DefaultTemplateCatalogue.ListAsync<string>(fx.ConnectionString,
                """
                SELECT c.relname || '.' || a.attname FROM pg_class c
                JOIN pg_namespace n ON n.oid = c.relnamespace
                JOIN pg_attribute a ON a.attrelid = c.oid AND a.attnum > 0 AND NOT a.attisdropped
                WHERE n.nspname = current_schema() AND c.relname = ANY(@tables)
                  AND coalesce(col_description(c.oid, a.attnum), '') = '' AND a.attname <> 'Id'
                """, ("tables", DefaultTemplateCatalogue.AllTables));

            uncommentedTables.Should().BeEmpty();
            uncommentedColumns.Should().BeEmpty();
        }

        [Fact]
        public async Task TheLatchIndexIsUniqueAndPartialOnLiveRowsAsync()
        {
            var definition = await DefaultTemplateCatalogue.ListAsync<string>(fx.ConnectionString,
                "SELECT indexdef FROM pg_indexes WHERE schemaname = current_schema() AND indexname = 'UX_DefaultProvision_Tenant_Area'");

            definition.Should().ContainSingle();
            definition[0].Should().Contain("UNIQUE").And.Contain("\"TenantRegistryId\", \"DefaultAreaId\"")
                .And.Contain("\"Deleted\" = 0");
        }

        [Theory]
        [InlineData("DefaultVisualisationRegistry")]
        [InlineData("DefaultVisualisationRegistryParameter")]
        [InlineData("DefaultVisualisationRegistryDatasource")]
        public async Task TheKeyIsUniqueOnEveryKeyedTemplateTableAsync(string table)
        {
            var definition = await DefaultTemplateCatalogue.ListAsync<string>(fx.ConnectionString,
                "SELECT indexdef FROM pg_indexes WHERE schemaname = current_schema() AND tablename = @t AND indexdef LIKE '%(\"Key\")%'",
                ("t", table));

            definition.Should().ContainSingle();
            definition[0].Should().Contain("UNIQUE");
        }

        [Theory]
        [InlineData("DefaultVisualisationRegistryParameter", "DefaultVisualisationRegistryId")]
        [InlineData("DefaultVisualisationRegistryDatasource", "DefaultVisualisationRegistryId")]
        [InlineData("DefaultVisualisationRegistryDatasourceSeries", "DefaultVisualisationRegistryDatasourceId")]
        public async Task EveryChildTemplateTableHasAnIndexOnItsParentIdAsync(string table, string column)
        {
            var definitions = await DefaultTemplateCatalogue.ListAsync<string>(fx.ConnectionString,
                "SELECT indexdef FROM pg_indexes WHERE schemaname = current_schema() AND tablename = @t", ("t", table));

            definitions.Should().Contain(d => d.Contains($"(\"{column}\")", StringComparison.Ordinal));
        }

        [Fact]
        public async Task NoTemplateTableHasATenantColumnAndTheLatchHasANonNullOneAsync()
        {
            foreach (var table in DefaultTemplateCatalogue.TemplateTables)
            {
                (await DefaultTemplateCatalogue.ColumnsAsync(fx.ConnectionString, table)).Should()
                    .NotContain("TenantRegistryId", $"{table} is global");
            }

            (await DefaultTemplateCatalogue.ColumnsAsync(fx.ConnectionString, "DefaultProvision")).Should()
                .Contain("TenantRegistryId");
            (await DefaultTemplateCatalogue.IsNullableAsync(fx.ConnectionString, "DefaultProvision",
                "TenantRegistryId")).Should().BeFalse();
        }

        [Fact]
        public async Task TheMarkerIsOnTheRegistryAndItsVersionOnlyAndIsNullableWithACommentAsync()
        {
            var owners = await DefaultTemplateCatalogue.ListAsync<string>(fx.ConnectionString,
                """
                SELECT table_name FROM information_schema.columns
                WHERE table_schema = current_schema() AND column_name = 'DefaultTemplateGuid' ORDER BY table_name
                """);

            owners.Should().Equal("ProcessDefinition", "RoleRegistry", "RoleRegistryVersion", "VisualisationRegistry",
                "VisualisationRegistryVersion", "WorkingCalendar");

            foreach (var table in owners)
            {
                (await DefaultTemplateCatalogue.IsNullableAsync(fx.ConnectionString, table, "DefaultTemplateGuid"))
                    .Should().BeTrue();

                var comment = await DefaultTemplateCatalogue.ListAsync<string>(fx.ConnectionString,
                    "SELECT col_description((@t)::regclass, a.attnum) FROM pg_attribute a WHERE a.attrelid = (@t)::regclass AND a.attname = 'DefaultTemplateGuid'",
                    ("t", $"\"{table}\""));

                comment.Should().ContainSingle().Which.Should().NotBeNullOrWhiteSpace();
            }
        }

        [Theory]
        [InlineData("Jube.Cluster", "database.sh")]
        [InlineData("Jube.Tests/Infrastructure/DatabaseFixture", "RestrictedApplicationRole.sql")]
        public void TheApplicationRoleScriptsWithholdWriteOfTheTemplatesAfterGrantingTheTables(string folder,
            string file)
        {
            var text = File.ReadAllText(Path.Combine(DefaultTemplateCatalogue.SolutionRoot(), folder, file));

            var grant = text.IndexOf("GRANT SELECT, INSERT, UPDATE ON ALL TABLES", StringComparison.Ordinal);
            var revoke = text.IndexOf("REVOKE INSERT, UPDATE ON \"DefaultVisualisationRegistry\"",
                StringComparison.Ordinal);

            grant.Should().BeGreaterThan(-1);
            revoke.Should().BeGreaterThan(grant, "the revoke must follow the blanket grant it narrows");

            var line = text[revoke..text.IndexOf('\n', revoke)];

            foreach (var table in DefaultTemplateCatalogue.TemplateTables)
            {
                line.Should().Contain($"\"{table}\"");
            }

            line.Should().EndWith("FROM jube_app;");
        }

        [Fact]
        public void TheMigrationWithholdsWriteOfTheTemplatesFromTheApplicationRoleWhenItExists()
        {
            var text = File.ReadAllText(Path.Combine(DefaultTemplateCatalogue.SolutionRoot(), "Jube.Migrations",
                "Branches",
                "VueVapor", "Helpers", "DefaultTemplateSchema.cs"));

            text.Should().Contain("rolname = 'jube_app'");

            var revoke = text.IndexOf("REVOKE INSERT, UPDATE ON", StringComparison.Ordinal);

            revoke.Should().BeGreaterThan(-1);

            var line = text[revoke..text.IndexOf('\n', revoke)];

            foreach (var table in DefaultTemplateCatalogue.TemplateTables)
            {
                line.Should().Contain($"\"{table}\"");
            }

            line.Should().EndWith("FROM jube_app;");
        }

        [FactIfRestrictedApplicationRole]
        public async Task TheApplicationConnectionRefusesAWriteToATemplateAndAPhysicalDeleteOfTheLatchAsync()
        {
            await using var dbContext = fx.GetApplicationDbContext();

            // ReSharper disable once AccessToDisposedClosure
            var insert = () => dbContext.DefaultVisualisationRegistry.Where(w => w.Id == -1)
                .Set(s => s.Name, "changed").UpdateAsync();
            // ReSharper disable once AccessToDisposedClosure
            var delete = () => dbContext.DefaultProvision.Where(w => w.Id == -1).DeleteAsync();

            Unwrap(await insert.Should().ThrowAsync<Exception>()
                    .ContinueWith(t => t.Result.Which, TaskScheduler.Default)).SqlState
                .Should().Be(PermissionDenied);
            Unwrap(await delete.Should().ThrowAsync<Exception>()
                    .ContinueWith(t => t.Result.Which, TaskScheduler.Default)).SqlState
                .Should().Be(PermissionDenied);
        }

        private static PostgresException Unwrap(Exception exception)
        {
            for (var current = exception; current != null; current = current.InnerException)
            {
                if (current is PostgresException postgres)
                {
                    return postgres;
                }
            }

            throw new InvalidOperationException("The failure was not a Postgres error.");
        }
    }
}