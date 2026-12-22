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
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Dto.Query.Graph;
using Jube.Service.Charts;
using Xunit;

namespace Jube.Test.Charting.Diagrams
{
    [Trait("Category", "Unit")]
    public sealed partial class GraphChartRendererTests
    {
        [GeneratedRegex("viewBox=\"0 0 ([0-9.]+) ([0-9.]+)\"")]
        private static partial Regex ViewBox();

        private static GraphNodeDto Node(long id, int depth = 0, bool seed = false)
        {
            return new GraphNodeDto { Id = id, Key = "AccountId", Value = "A" + id, Depth = depth, Seed = seed };
        }

        private static GraphEdgeDto Edge(long id, long from, long to, Guid definition)
        {
            return new GraphEdgeDto
            {
                Id = id,
                FromNodeId = from,
                ToNodeId = to,
                DefinitionGuid = definition,
                DefinitionName = "Pays",
                KindId = 2,
                Count = 1,
                Weight = 1
            };
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        public void AWideCanvasSpreadsTheLayoutAcrossItsWidth(int layoutId)
        {
            var seed = Node(1, seed: true);
            var graph = new GraphNeighbourhoodDto
            {
                Seed = seed,
                Nodes = [seed, .. Enumerable.Range(2, 60).Select(id => Node(id, 1))],
                Edges = [.. Enumerable.Range(2, 60).Select(id => Edge(id, 1, id, Guid.NewGuid()))]
            };

            var square = Shape(GraphChartRenderer.Render(graph, new GraphRenderRequestDto(), layoutId).Svg);
            var wide = Shape(GraphChartRenderer
                .Render(graph, new GraphRenderRequestDto { AspectRatio = 2 }, layoutId).Svg);

            wide.Should().BeGreaterThan(square * 1.4);
        }

        private static double Shape(string svg)
        {
            var box = ViewBox().Match(svg);

            return double.Parse(box.Groups[1].Value, CultureInfo.InvariantCulture) /
                   double.Parse(box.Groups[2].Value, CultureInfo.InvariantCulture);
        }

        [Fact]
        public void ACollapsedClusterHungOnANodeTheCapDroppedIsLeftOutInsteadOfBreakingTheRender()
        {
            var seed = Node(1, seed: true);

            var graph = new GraphNeighbourhoodDto
            {
                Seed = seed,
                Nodes = [seed, Node(2, 1)],
                Edges = [Edge(1, 1, 2, Guid.NewGuid())],
                Combos = [new GraphComboDto { Id = "x", ViaNodeId = 99, Key = "AccountId", Count = 3 }]
            };

            var act = () => GraphChartRenderer.Render(graph, new GraphRenderRequestDto(), 1);

            act.Should().NotThrow();
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(4)]
        public void TwoDefinitionsLinkingTheSamePairOfNodesAreDrawnOnceInALayoutThatNeedsUniquePairs(int layoutId)
        {
            var seed = Node(1, seed: true);

            var graph = new GraphNeighbourhoodDto
            {
                Seed = seed,
                Nodes = [seed, Node(2, 1)],
                Edges = [Edge(1, 1, 2, Guid.NewGuid()), Edge(2, 1, 2, Guid.NewGuid())]
            };

            var act = () => GraphChartRenderer.Render(graph, new GraphRenderRequestDto(), layoutId);

            act.Should().NotThrow();
        }
    }
}