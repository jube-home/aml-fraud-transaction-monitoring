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
using System.Linq;
using FluentAssertions;
using Jube.Data.Context;
using LinqToDB;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    public sealed class AskJoobyChatAuditCoverageTests
    {
        private static readonly HashSet<string> renderedInTheAudit = new(StringComparer.Ordinal)
        {
            "AskJoobyAgentGuardRejection",
            "AskJoobyCompaction",
            "AskJoobyConversation",
            "AskJoobyDataCache",
            "AskJoobyFile",
            "AskJoobyMemory",
            "AskJoobyMessage",
            "AskJoobyModelCall",
            "AskJoobyOpenCorporatesCall",
            "AskJoobyRouting",
            "AskJoobyRun",
            "AskJoobyToolCall",
            "AskJoobyWebSearchCall",
            "AskJoobyWorkflowStep"
        };

        private static readonly Dictionary<string, string> deliberatelyExcluded = new(StringComparer.Ordinal)
        {
            ["AskJoobyModelProfile"] =
                "a landlord's record of a candidate model and the endpoint it is served from, for the compatibility " +
                "check and benchmark -- configuration, not something said in a conversation",
            ["AskJoobyBenchmarkInstance"] =
                "a landlord's queued or finished compatibility check or benchmark of a model profile -- an operational " +
                "run, not a turn of any conversation",
            ["AskJoobyBenchmarkProbeResult"] =
                "one probe of a compatibility check of a model profile -- a measurement of a model, not something " +
                "said in a conversation",
            ["AskJoobyBenchmarkLoadResult"] =
                "one concurrency level of a load sweep of a model profile -- a measurement of an endpoint, not " +
                "part of any conversation",
            ["AskJoobyBenchmarkAskResult"] =
                "one golden ask scored in a benchmark of a model profile -- a measurement of a model, not a turn of " +
                "any conversation",
            ["AskJoobyRagChunk"] =
                "the Pasture corpus is tenant-wide reference material, not a record of this conversation -- " +
                "which chunks a turn actually read is already in its SearchRag tool calls",
            ["AskJoobyAgentGuardRule"] =
                "guard rules are backend-maintained configuration deciding which guard checks run and with what " +
                "guidance, not something a conversation said or did -- the guard OUTCOMES a turn produced are " +
                "already on the turn's own records",
            ["AskJoobyErrata"] =
                "errata are backend-written standing guidance rendered into each agent's prompt header, not " +
                "something said in a conversation -- nobody typed them and no turn created them, so they are " +
                "configuration rather than audit record",
            ["AskJoobySetting"] =
                "an administrator's override of an Ask Jooby limit or setting -- operational tuning of the " +
                "platform, not something said in a conversation; the settings stamp on each turn's root run " +
                "already says which settings a turn ran under",
            ["AskJoobyPromptAddition"] =
                "an administrator's standing guidance appended to what the agents are told -- tenant " +
                "configuration written in the settings screen, not something said in a conversation; the hash " +
                "of the additions in force is recorded on each turn's root run",
            ["AskJoobyPromptAdditionVersion"] =
                "the history of changes made to those additions by administrators -- configuration history, " +
                "not something said in any conversation",
            ["AskJoobySettingVersion"] =
                "the history of changes made to those settings by administrators -- platform configuration " +
                "history, not something said in any conversation",
            ["AskJoobySeedProvenance"] =
                "provenance of seeded demonstration conversations -- how a seed was produced and against which " +
                "corpus build, metadata about training material rather than something said in a conversation",
            ["AskJoobyTurnEvent"] =
                "the timeline of stops, steers and wrap ups raised against a running turn -- operational " +
                "control telemetry for the Ask Jooby conversations page; the wording of any steer is already in the " +
                "conversation transcript as a message and the stop reason is on the turn's root run",
            ["AskJoobyTurnCommand"] =
                "the durable instruction queue that carries a stop or a steer to the node running a turn -- " +
                "transport rather than record; what a steer said is already a transcript message and how a " +
                "stop ended is the root run's stop reason",
            ["AskJoobyEmbeddingCall"] =
                "per-call embedding usage feeding the EnableAskJoobyCostBanner total -- a billing record, not " +
                "something said in the conversation",
            ["AskJoobyRerankCall"] =
                "per-call reranker usage feeding the EnableAskJoobyCostBanner total -- a billing record, not " +
                "something said in the conversation",
            ["AskJoobyTurnCost"] =
                "the persisted per-turn cost summary EnableAskJoobyCostBanner writes once a turn completes -- " +
                "a derived billing figure, not something said in the conversation",
            ["AskJoobyEndpointFee"] =
                "a model/endpoint token-rate table for EnableAskJoobyCostBanner's cost calculation -- " +
                "platform-wide pricing configuration, not scoped to any one conversation at all",
            ["AskJoobyAnalyticsInstance"] =
                "named analytics configuration allocated to a model and run by the engine -- platform state that " +
                "Ask Jooby manages through tools, not a record of any conversation",
            ["AskJoobyAnalyticsTrainedModel"] =
                "a trained model attached to an analytics instance -- platform state, not a record of any conversation",
            ["AskJoobyAnalyticsTrainedModelVersion"] =
                "one fitted version of a trained model -- platform state, not a record of any conversation",
            ["AskJoobyRerankFee"] =
                "a model/endpoint per-document rerank-rate table for EnableAskJoobyCostBanner's cost " +
                "calculation -- platform-wide pricing configuration, not scoped to any one conversation at all"
        };

        private static IReadOnlyList<string> ContextTables()
        {
            return
            [
                .. typeof(DbContext).GetProperties()
                    .Where(property => property.Name.StartsWith("AskJooby", StringComparison.Ordinal))
                    .Where(property => property.PropertyType.IsGenericType
                                       && property.PropertyType.GetGenericTypeDefinition() == typeof(ITable<>))
                    .Select(property => property.Name)
                    .OrderBy(name => name, StringComparer.Ordinal)
            ];
        }

        [Fact]
        public void EveryAskJoobyRelationIsEitherRenderedOrDeliberatelyExcluded()
        {
            var unaccountedFor = ContextTables()
                .Where(table => !renderedInTheAudit.Contains(table))
                .Where(table => !deliberatelyExcluded.ContainsKey(table))
                .ToList();

            unaccountedFor.Should().BeEmpty(
                "a conversation table that is neither in the transcript nor explicitly ruled out is a " +
                "hole in the audit nobody decided to leave");
        }

        [Fact]
        public void NothingIsClaimedAsRenderedThatTheContextDoesNotHave()
        {
            var contextTables = ContextTables().ToHashSet(StringComparer.Ordinal);

            renderedInTheAudit.Concat(deliberatelyExcluded.Keys)
                .Should().OnlyContain(table => contextTables.Contains(table),
                    "a stale name here would quietly weaken the check that guards the rest");
        }

        [Fact]
        public void EveryExclusionCarriesAReason()
        {
            deliberatelyExcluded.Values.Should()
                .OnlyContain(reason => !string.IsNullOrWhiteSpace(reason),
                    "an exclusion without a reason is indistinguishable from an oversight");
        }
    }
}