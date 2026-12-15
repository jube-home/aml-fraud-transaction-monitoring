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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.DataCache.Interfaces;
using Jube.AskJooby.DataCache.Models;
using Jube.AskJooby.SqlQuery.Models;
using Jube.AskJooby.Tools.SqlQuery;
using Jube.AskJooby.Tools.SqlQuery.Interfaces;
using Jube.Schema.Lookup;
using Jube.Service.DynamicSql;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "Unit")]
    public sealed class SchemaLookupToolTests
    {
        private static AskJoobySqlQueryClient Client(Func<int[], bool> hasPermission)
        {
            return new AskJoobySqlQueryClient(string.Empty, null!, TestLog.NoOp, "someone", hasPermission);
        }

        [Fact]
        public void TheThreeToolsHandTheirArgumentsToTheClientAndReturnItsTextUnchanged()
        {
            var client = new RecordingClient();
            var tool = new RunSqlQueryTool(client, new NoCache());

            tool.SchemaTable("T").Should().Be("table:T");
            tool.SchemaRelations("R").Should().Be("relations:R");
            tool.SchemaJoinPath("F", "G").Should().Be("path:F>G");
        }

        [Fact]
        public void TheClientAnswersFromTheSharedLookupAndMarksATableTheCallerMayQuery()
        {
            var text = Client(_ => true).DescribeSchemaTable("Case");

            text.Should().StartWith("TABLE \"Case\"").And.Contain("dynamic SQL: you may query it with RunSqlQuery");
        }

        [Fact]
        public void ATableRegisteredForDynamicSqlButNotPermittedToTheCallerSaysWhichPermissionsItNeeds()
        {
            var text = Client(_ => false).DescribeSchemaTable("Case");

            text.Should()
                .Contain("dynamic SQL: registered for dynamic SQL, but you do not hold the permission it needs (")
                .And.Contain("you cannot query it");
        }

        [Fact]
        public void ATableWithNoAccessRuleIsSaidNotToBeOfferedToDynamicSql()
        {
            var note = AskJoobySqlQueryClient.AccessNote(new Dictionary<string, string>(), new HashSet<string>(),
                _ => []);

            note("Anything").Should()
                .Be("not offered to dynamic SQL: no access rule is registered for it, so RunSqlQuery cannot read it");
        }

        [Fact]
        public void EveryTableThatIsNotOnTheProtectedListHasAnAccessRuleSoThePagesClaimThatDynamicSqlMayReadItHolds()
        {
            var registered = DynamicSqlTableAccess.RegisteredTables.ToHashSet(StringComparer.OrdinalIgnoreCase);

            SchemaLookup.Shared.TableNames
                .Where(t => !SchemaLookup.Shared.Denied.Contains(t) && !registered.Contains(t))
                .Should().BeEmpty(
                    "a table with neither a rule nor a place on the protected list is described by the pages as readable by dynamic SQL, and it is not");
        }

        [Fact]
        public void ADeniedTableIsDeniedWhateverTheCallerHolds()
        {
            Client(_ => true).DescribeSchemaTable("TenantRegistry").Should().Contain("DENIED to dynamic SQL")
                .And.NotContain("you may query it");

            Client(_ => true).DescribeSchemaRelations("TenantRegistry").Should().Contain("DENIED to dynamic SQL");
        }

        [Fact]
        public void TheJoinPathAnswersFromTheSharedLookupToo()
        {
            Client(_ => true).DescribeSchemaJoinPath("Case", "EntityAnalysisModel").Should()
                .Contain("chain: \"Case\" -> \"CaseWorkflow\" -> \"EntityAnalysisModel\"");
        }

        [Fact]
        public void AnUnknownTableIsAnsweredWithTheNearestNamesNotAnException()
        {
            Client(_ => true).DescribeSchemaTable("EntityAnalysisModle").Should().Contain("Did you mean");
        }

        private sealed class RecordingClient : ISqlQueryClient
        {
            public string DescribeSchemaTable(string name)
            {
                return "table:" + name;
            }

            public string DescribeSchemaRelations(string name)
            {
                return "relations:" + name;
            }

            public string DescribeSchemaJoinPath(string from, string to)
            {
                return $"path:{from}>{to}";
            }

            public Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> ExecuteAsync(string sql,
                CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task<SqlValidation> ValidateAsync(string sql, CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task<SqlPlanSummary> ExplainAsync(string sql, CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task<IReadOnlyList<SqlTableStatistic>> TableStatisticsAsync(string sql,
                CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task<SqlQueryHistory> QueryHistoryAsync(string sql, CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public IReadOnlyList<string> ListQueryableTables()
            {
                throw new NotSupportedException();
            }

            public Task<IReadOnlyDictionary<string, string>> TableCommentsAsync(IReadOnlyList<string> tables,
                CancellationToken token = default)
            {
                throw new NotSupportedException();
            }
        }

        private sealed class NoCache : IToolResultCache
        {
            public Task<string> StoreAsync(CachedTable table, string? label = null, TimeSpan? ttl = null,
                CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task<CachedTable?> GetAsync(string pointerKey, CancellationToken token = default)
            {
                throw new NotSupportedException();
            }
        }
    }
}