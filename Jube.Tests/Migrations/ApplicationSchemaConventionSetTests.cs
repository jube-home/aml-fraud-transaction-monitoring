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

using System.Linq;
using FluentAssertions;
using FluentMigrator;
using FluentMigrator.Infrastructure;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Conventions;
using FluentMigrator.Runner.VersionTableInfo;
using FluentMigrator.Validation;
using Jube.Schema.Recording;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Unit")]
    public sealed class ApplicationSchemaConventionSetTests
    {
        [Theory]
        [InlineData("jube")]
        [InlineData("public")]
        public void TheConventionSetCarriesTheSchemaIntoEveryExpressionAndTheVersionTable(string schema)
        {
            using var provider = new ServiceCollection()
                .AddFluentMigratorCore()
                .AddSingleton<IConventionSet>(new DefaultConventionSet(schema, null))
                .ConfigureRunner(rb => rb.AddPostgres11_0()
                    .WithGlobalConnectionString("Host=localhost")
                    .ScanIn(typeof(SampleMigration).Assembly).For.Migrations())
                .BuildServiceProvider(false);

            using var scope = provider.CreateScope();

            var processor = new RecordingProcessor(scope.ServiceProvider.GetRequiredService<IMigrationGenerator>());
            var context = new MigrationContext(processor, scope.ServiceProvider, null, null);
            var migration = new SampleMigration();

            migration.GetUpExpressions(context);

            new MigrationValidator(NullLogger<MigrationValidator>.Instance,
                    scope.ServiceProvider.GetRequiredService<IConventionSet>(),
                    scope.ServiceProvider.GetRequiredService<IMigrationExpressionValidator>())
                .ApplyConventionsToAndValidateExpressions(migration, context.Expressions);

            foreach (var expression in context.Expressions)
            {
                processor.Record(expression);
            }

            processor.Statements.Select(s => s.Text).Should().ContainSingle()
                .Which.Should().Contain($"\"{schema}\".\"Sample\"");

            scope.ServiceProvider.GetRequiredService<IVersionTableMetaData>().SchemaName.Should().Be(schema);
        }

        private sealed class SampleMigration : ForwardOnlyMigration
        {
            public override void Up()
            {
                Create.Table("Sample").WithColumn("Id").AsInt32();
            }
        }
    }
}
