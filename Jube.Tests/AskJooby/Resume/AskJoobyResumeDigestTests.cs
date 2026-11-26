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

using System.Collections.Generic;
using FluentAssertions;
using Jube.Data.Query.GetAskJoobyRunMonitorTurnFactsQuery;
using Jube.Data.Repository.Models;
using Jube.Service.AskJoobyConversation;
using Xunit;
using Jube.Data.Query.Models;

namespace Jube.Test.AskJooby.Resume
{
    [Trait("Category", "AskJooby")]
    public sealed class AskJoobyResumeDigestTests
    {
        private static AskJoobyRunMonitorTurnToolCallDto Call(int id, string tool, string args, string result,
            AskJoobyToolCallStatus status = AskJoobyToolCallStatus.Completed)
        {
            return new AskJoobyRunMonitorTurnToolCallDto
            {
                Id = id, RunId = 1, ToolName = tool, Arguments = args, Result = result, StatusId = (byte)status
            };
        }

        private static GetAskJoobyRunMonitorTurnFactsQueryDto Facts(params AskJoobyRunMonitorTurnToolCallDto[] calls)
        {
            var facts = new GetAskJoobyRunMonitorTurnFactsQueryDto();
            facts.ToolCalls.AddRange(calls);
            facts.Runs.Add(new GetAskJoobyRunMonitorTurnFactsQueryRunDto { Id = 1, RootRunId = 1 });

            return facts;
        }

        [Fact]
        public void ListsWhatToolsReturnedAndWhatFailedAndLeavesOutBookkeepingAndEmptyResults()
        {
            var facts = Facts(
                Call(1, "RunSqlQuery", "{\"sql\":\"SELECT 1\"}", "V\n4"),
                Call(2, "WritePlan", "{}", "Plan saved"),
                Call(3, "RunSqlQuery", "{}", "boom", AskJoobyToolCallStatus.Failed),
                Call(4, "SearchRag", "{}", "   "));

            var digest = AskJoobyResumeDigest.Build(facts, 1, 2400);

            digest.Should().Contain("RunSqlQuery(").And.Contain("returned: V 4");
            digest.Should().Contain("RunSqlQuery({}) failed: boom");
            digest.Should().NotContain("WritePlan").And.NotContain("SearchRag");
        }

        [Fact]
        public void ReportsFromSpecialistsAreIncludedAndTheWholeDigestIsCapped()
        {
            var facts = Facts(Call(1, "RunSqlQuery", "{}", new string('x', 500)));
            facts.Runs.Add(new GetAskJoobyRunMonitorTurnFactsQueryRunDto
            {
                Id = 2, ParentRunId = 1, RootRunId = 1, AgentType = "assistant-admin", Result = "Found two counters."
            });

            var digest = AskJoobyResumeDigest.Build(facts, 1, 2400);

            digest.Should().Contain("assistant-admin reported: Found two counters.");
            digest.Length.Should().BeLessThan(700);
            AskJoobyResumeDigest.Build(facts, 1, 120).Should().Contain("more evidence was gathered than fits here");
        }

        [Fact]
        public void NothingGatheredIsAnEmptyDigest()
        {
            AskJoobyResumeDigest.Build(Facts(), 1, 2400).Should().BeEmpty();
        }

        [Fact]
        public void AMoreThanTwelveItemTurnKeepsOnlyTheFirstTwelve()
        {
            var calls = new List<AskJoobyRunMonitorTurnToolCallDto>();

            for (var i = 1; i <= 20; i++)
            {
                calls.Add(Call(i, "RunSqlQuery", "{}", "row " + i));
            }

            var digest = AskJoobyResumeDigest.Build(Facts([.. calls]), 1, 10000);

            digest.Split('\n').Length.Should().Be(AskJoobyResumeDigest.MaximumItems);
        }
    }
}
