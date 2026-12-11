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

using System;
using System.Collections.Generic;
using FluentAssertions;
using Jube.Data.Reporting;
using Jube.Data.Schema;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "Unit")]
    [Collection("ApplicationSchema")]
    public sealed class PostgresSqlValidatorApplicationSchemaTests : IDisposable
    {
        private static readonly IReadOnlyDictionary<string, string> allowed =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Archive"] =
                    "SELECT t0.* FROM \"Archive\" t0 WHERE EXISTS (SELECT 1 FROM \"UserInTenant\" uit WHERE uit.\"User\" = 'u')",
                ["Reference"] = null!
            };

        private readonly string previous = ApplicationSchema.Name;

        public PostgresSqlValidatorApplicationSchemaTests()
        {
            ApplicationSchema.Name = "jube";
        }

        public void Dispose()
        {
            ApplicationSchema.Name = previous;
        }

        [Theory]
        [InlineData("SELECT * FROM \"Archive\"")]
        [InlineData("SELECT * FROM public.\"Archive\"")]
        [InlineData("SELECT * FROM jube.\"Archive\"")]
        public void TemplateRelationsAreQualifiedWithTheApplicationSchema(string sql)
        {
            var rewritten = PostgresSqlValidator.RewriteTableReferences(sql, allowed);

            rewritten.Should().Contain("jube.\"Archive\"").And.Contain("jube.\"UserInTenant\"")
                .And.NotContain("public.");
        }

        [Theory]
        [InlineData("SELECT * FROM public.\"Reference\"")]
        [InlineData("SELECT * FROM PUBLIC.\"Reference\"")]
        [InlineData("SELECT * FROM jube.\"Reference\"")]
        public void AnAcceptedQualifierOnAnUnfilteredRelationBecomesTheApplicationSchema(string sql)
        {
            PostgresSqlValidator.RewriteTableReferences(sql, allowed)
                .Should().Contain("jube.\"Reference\"").And.NotContain("public.");
        }

        [Theory]
        [InlineData("SELECT * FROM fluxnova.\"Reference\"")]
        [InlineData("SELECT * FROM fluxnova.\"Archive\"")]
        [InlineData("SELECT * FROM \"JUBE\".\"Reference\"")]
        [InlineData("SELECT * FROM other.\"Archive\"")]
        [InlineData("SELECT * FROM somedb.jube.\"Archive\"")]
        [InlineData("SELECT * FROM somedb.public.\"Reference\"")]
        [InlineData("SELECT * FROM fluxnova.act_ru_task")]
        [InlineData("SELECT * FROM pg_catalog.\"Archive\"")]
        [InlineData("SELECT * FROM information_schema.\"Reference\"")]
        [InlineData("SELECT * FROM pg_toast.\"Archive\"")]
        [InlineData("SELECT * FROM jube.\"Secret\"")]
        [InlineData("SELECT * FROM public.\"Secret\"")]
        [InlineData("SELECT * FROM \"Reference\" r, fluxnova.\"Reference\" f")]
        [InlineData("SELECT (SELECT 1 FROM fluxnova.\"Archive\" LIMIT 1)")]
        [InlineData("WITH c AS (SELECT * FROM fluxnova.\"Reference\") SELECT * FROM c")]
        [InlineData("SELECT * FROM \"Archive\" UNION ALL SELECT * FROM fluxnova.\"Archive\"")]
        public void AnyOtherSchemaIsRefused(string sql)
        {
            var act = () => PostgresSqlValidator.RewriteTableReferences(sql, allowed);

            act.Should().Throw<InvalidOperationException>(sql);
        }

        [Theory]
        [InlineData("SELECT * FROM jube.\"UserRegistry\"")]
        [InlineData("SELECT * FROM json_populate_record(null::jube.\"UserRegistry\", '{}')")]
        public void ProtectedRelationsStayProtectedWhenQualifiedWithTheApplicationSchema(string sql)
        {
            var act = () => PostgresSqlValidator.AssertSelectOnly(sql, true);

            act.Should().Throw<InvalidOperationException>(sql);
        }

        [Theory]
        [MemberData(nameof(PostgresSqlValidatorCorpusTests.StatementCases),
            MemberType = typeof(PostgresSqlValidatorCorpusTests))]
        [MemberData(nameof(PostgresSqlValidatorCorpusTests.FunctionCases),
            MemberType = typeof(PostgresSqlValidatorCorpusTests))]
        [MemberData(nameof(PostgresSqlValidatorCorpusTests.CatalogueCases),
            MemberType = typeof(PostgresSqlValidatorCorpusTests))]
        [MemberData(nameof(PostgresSqlValidatorCorpusTests.ProtectedTableCases),
            MemberType = typeof(PostgresSqlValidatorCorpusTests))]
        [MemberData(nameof(PostgresSqlValidatorCorpusTests.RowTypeCases),
            MemberType = typeof(PostgresSqlValidatorCorpusTests))]
        [MemberData(nameof(PostgresSqlValidatorCorpusTests.RegistryTypeCases),
            MemberType = typeof(PostgresSqlValidatorCorpusTests))]
        [MemberData(nameof(PostgresSqlValidatorCorpusTests.RejectedByRewriteCases),
            MemberType = typeof(PostgresSqlValidatorCorpusTests))]
        public void TheWholeAttackCorpusIsStillRefused(string sql)
        {
            foreach (var statement in new[] { sql, sql.Replace("public.", "jube.", StringComparison.Ordinal) })
            {
                var act = () => PostgresSqlValidator.RewriteTableReferences(statement,
                    PostgresSqlValidatorCorpusTests.allowed);

                act.Should().Throw<InvalidOperationException>(statement);
            }
        }

        [Theory]
        [MemberData(nameof(PostgresSqlValidatorCorpusTests.StillRewrittenCases),
            MemberType = typeof(PostgresSqlValidatorCorpusTests))]
        public void LegitimateStatementsStillRewrite(string sql)
        {
            var rewritten = PostgresSqlValidator.RewriteTableReferences(sql, PostgresSqlValidatorCorpusTests.allowed);

            rewritten.Should().NotContain("public.\"Archive\"").And.NotContain("public.\"UserInTenant\"");
        }

        [Fact]
        public void OnAPublicInstanceTheJubeSchemaIsNotAccepted()
        {
            ApplicationSchema.Name = ApplicationSchema.Default;

            var act = () => PostgresSqlValidator.RewriteTableReferences("SELECT * FROM jube.\"Archive\"", allowed);

            act.Should().Throw<InvalidOperationException>();
        }
    }
}
