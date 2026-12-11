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
using Jube.Data.Poco;
using Jube.Engine.GraphRecall;
using Jube.Engine.GraphRecall.Models;
using Xunit;

namespace Jube.Test.Engine.GraphRecall
{
    [Trait("Category", "Unit")]
    public sealed class GraphRecallNodeKeyResolverTests
    {
        private static readonly Guid model = Guid.NewGuid();
        private static readonly Guid otherModel = Guid.NewGuid();
        private static readonly Guid registry = Guid.NewGuid();
        private static readonly Guid otherRegistry = Guid.NewGuid();

        private static GraphRecallEdgeKeys Edge(Guid? edgeModel, string from, string to, string? fromNode = null,
            string? toNode = null, Guid? edgeRegistry = null)
        {
            return new GraphRecallEdgeKeys(edgeRegistry ?? registry, edgeModel, from, to, fromNode ?? from,
                toNode ?? to);
        }

        private static string Resolve(string field, Guid? registryGuid, params GraphRecallEdgeKeys[] edges)
        {
            return GraphRecallNodeKeyResolver.Resolve(field, model, registryGuid, edges);
        }

        [Fact]
        public void TheToFieldOfASameNodeEdgeResolvesToTheFromNode()
        {
            Resolve("ToAccountId", null, Edge(model, "AccountId", "ToAccountId", toNode: "AccountId"))
                .Should().Be("AccountId");
        }

        [Fact]
        public void AFromFieldResolvesToTheNodeItIsFiledUnder()
        {
            Resolve("AccountId", null, Edge(model, "AccountId", "FingerprintHash")).Should().Be("AccountId");
            Resolve("PayerId", null, Edge(model, "PayerId", "Email", fromNode: "AccountId")).Should().Be("AccountId");
        }

        [Fact]
        public void AnEdgeOfAnotherModelIsIgnored()
        {
            Resolve("ToAccountId", null, Edge(otherModel, "AccountId", "ToAccountId", toNode: "AccountId"))
                .Should().Be("ToAccountId");
        }

        [Fact]
        public void AnEdgeWithNoModelApplies()
        {
            Resolve("ToAccountId", null, Edge(null, "AccountId", "ToAccountId", toNode: "AccountId"))
                .Should().Be("AccountId");
        }

        [Fact]
        public void TheRegistryChosenScopesTheEdges()
        {
            var elsewhere = Edge(model, "AccountId", "ToAccountId", toNode: "AccountId", edgeRegistry: otherRegistry);

            Resolve("ToAccountId", registry, elsewhere).Should().Be("ToAccountId");
            Resolve("ToAccountId", otherRegistry, elsewhere).Should().Be("AccountId");
        }

        [Fact]
        public void TwoDifferentAnswersFallBackToTheField()
        {
            Resolve("ToAccountId", null, Edge(model, "AccountId", "ToAccountId", toNode: "AccountId"),
                    Edge(model, "ToAccountId", "Email", fromNode: "Payee"))
                .Should().Be("ToAccountId");
        }

        [Fact]
        public void NoEdgeNamingTheFieldFallsBackToTheField()
        {
            Resolve("IP", null, Edge(model, "AccountId", "Email")).Should().Be("IP");
        }

        [Fact]
        public void ThePlanUsesTheInferredNodeOnlyWhereTheRowNamesNone()
        {
            var plan = GraphRecallPlan.Build(
            [
                new EntityAnalysisModelGraphRecall
                    { Id = 1, Name = "Payee", RequestXPathName = "ToAccountId", Active = 1, Deleted = 0 },
                new EntityAnalysisModelGraphRecall
                {
                    Id = 2, Name = "Named", RequestXPathName = "ToAccountId", NodeKey = "Stated", Active = 1,
                    Deleted = 0
                }
            ], 4, new List<GraphRecallEdgeKeys>
                { Edge(model, "AccountId", "ToAccountId", toNode: "AccountId") }, model);

            plan.Entities[0].NodeKey.Should().Be("AccountId");
            plan.Entities[1].NodeKey.Should().Be("Stated");
        }
    }
}
