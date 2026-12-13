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

using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.DefaultTemplates.Provision.Support;
using Jube.Test.Infrastructure.ApplicationRole;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using Npgsql;
using Xunit;

namespace Jube.Test.DefaultTemplates.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class DefaultProcessTemplateSchemaTests(DatabaseFixture fx)
    {
        private static readonly string[] expectedColumns =
        [
            "Id", "Guid", "Key", "KindId", "ProcessTypeId", "Name", "Description", "Content", "ContentHash",
            "GuardVersion", "HistoryTimeToLiveDays", "TopicsJson", "CalledKeysJson", "DecisionKeysJson", "RunAsUser",
            "SortOrder", "CreatedDate", "CreatedUser", "Deleted", "DeletedDate", "DeletedUser"
        ];

        [Fact]
        public async Task TheTemplateTableHoldsExactlyTheColumnsOfThePlanAndNoTenantAsync()
        {
            var columns = await DefaultTemplateCatalogue.ColumnsAsync(fx.ConnectionString, "DefaultProcessDefinition");

            columns.Should().BeEquivalentTo(expectedColumns);
            columns.Should().NotContain("TenantRegistryId");
        }

        [Fact]
        public async Task TheKindAndKeyAreUniqueTogetherAndTheTableAndEveryColumnHaveACommentAsync()
        {
            var indexes = await DefaultTemplateCatalogue.ListAsync<string>(fx.ConnectionString,
                "SELECT indexdef FROM pg_indexes WHERE schemaname = current_schema() AND tablename = 'DefaultProcessDefinition' AND indexdef LIKE '%(\"KindId\", \"Key\")%'");

            indexes.Should().ContainSingle().Which.Should().Contain("UNIQUE");

            var tableComment = await DefaultTemplateCatalogue.ListAsync<string>(fx.ConnectionString,
                "SELECT obj_description('\"DefaultProcessDefinition\"'::regclass, 'pg_class')");

            tableComment.Should().ContainSingle().Which.Should().NotBeNullOrWhiteSpace();

            var uncommented = await DefaultTemplateCatalogue.ListAsync<string>(fx.ConnectionString,
                """
                SELECT a.attname FROM pg_attribute a
                WHERE a.attrelid = '"DefaultProcessDefinition"'::regclass AND a.attnum > 0 AND NOT a.attisdropped
                  AND a.attname <> 'Id' AND coalesce(col_description(a.attrelid, a.attnum), '') = ''
                """);

            uncommented.Should().BeEmpty();
        }

        [Fact]
        public async Task TheProcessDefinitionCarriesANullableMarkerWithACommentAsync()
        {
            (await DefaultTemplateCatalogue.ColumnsAsync(fx.ConnectionString, "ProcessDefinition")).Should()
                .Contain("DefaultTemplateGuid");
            (await DefaultTemplateCatalogue.IsNullableAsync(fx.ConnectionString, "ProcessDefinition",
                "DefaultTemplateGuid")).Should().BeTrue();

            var comment = await DefaultTemplateCatalogue.ListAsync<string>(fx.ConnectionString,
                "SELECT col_description('\"ProcessDefinition\"'::regclass, a.attnum) FROM pg_attribute a WHERE a.attrelid = '\"ProcessDefinition\"'::regclass AND a.attname = 'DefaultTemplateGuid'");

            comment.Should().ContainSingle().Which.Should().NotBeNullOrWhiteSpace();
        }

        [FactIfRestrictedApplicationRole]
        public async Task TheApplicationConnectionRefusesAWriteToTheProcessTemplatesAsync()
        {
            await using var dbContext = fx.GetApplicationDbContext();

            // ReSharper disable once AccessToDisposedClosure
            var update = () => dbContext.DefaultProcessDefinition.Where(w => w.Id == -1).Set(s => s.Name, "changed")
                .UpdateAsync();

            var failure = await update.Should().ThrowAsync<System.Exception>();

            for (var current = failure.Which; current != null; current = current.InnerException)
            {
                if (current is not PostgresException postgres)
                {
                    continue;
                }

                postgres.SqlState.Should().Be("42501");

                return;
            }

            throw new System.InvalidOperationException("The failure was not a Postgres error.");
        }
    }
}
