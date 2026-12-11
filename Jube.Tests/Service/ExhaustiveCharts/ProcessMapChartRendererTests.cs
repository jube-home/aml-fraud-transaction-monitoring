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
using System.Text.RegularExpressions;
using System.Xml;
using FluentAssertions;
using Jube.Dto.Options;
using Jube.Dto.Repository.ProcessMap;
using Jube.Service.Charts;
using Xunit;

namespace Jube.Test.Service.ExhaustiveCharts
{
    [Trait("Category", "Unit")]
    public sealed class ProcessMapChartRendererTests
    {
        private static ProcessMapNodeDto Node(ProcessMapKind kind, string name, bool enabled = true)
        {
            return new ProcessMapNodeDto($"{kind}:{name}", (int)kind, name, null, enabled, 0, 0);
        }

        private static string Drawn(ProcessMapDto map)
        {
            var svg = ProcessMapChartRenderer.Render(map, false);

            svg.Should().StartWith("<svg").And.Contain("viewBox");
            new XmlDocument { XmlResolver = null }.Invoking(d => d.LoadXml(svg)).Should().NotThrow();

            return svg;
        }

        private static ProcessMapDto OneOfEachKind(string statusName = "Open")
        {
            var model = Node(ProcessMapKind.Model, "Payments");
            var workflow = Node(ProcessMapKind.Workflow, "Alerts");
            var process = Node(ProcessMapKind.Process, "Review");
            var items = new[]
            {
                Node(ProcessMapKind.Status, statusName), Node(ProcessMapKind.Form, "Referral"),
                Node(ProcessMapKind.Macro, "Close all"), Node(ProcessMapKind.Action, "Note"),
                Node(ProcessMapKind.Hook, "Created", false)
            };

            return new ProcessMapDto(
                [model, workflow, process, .. items, Node(ProcessMapKind.Status, "Parked")],
                [
                    new ProcessMapEdgeDto(model.Id, workflow.Id, null),
                    .. items.Select(i => new ProcessMapEdgeDto(workflow.Id, i.Id, null)),
                    .. items.Select(i => new ProcessMapEdgeDto(i.Id, process.Id,
                        i.KindId == (int)ProcessMapKind.Hook ? "Starts (off)" : "Starts"))
                ], []);
        }

        [Fact]
        public void AnEmptyMapSaysThatNothingIsAttached()
        {
            Drawn(new ProcessMapDto([], [], [])).Should().Contain("No process is attached");
        }

        [Fact]
        public void EveryKindThatLeadsToAProcessIsDrawnAndAnUnattachedItemIsNot()
        {
            var svg = Drawn(OneOfEachKind());

            Regex.Matches(svg, "data-node=\"").Count.Should().Be(8);
            svg.Should().NotContain("Status:Parked");
        }

        [Fact]
        public void ASwitchedOffEventAndItsLineAreDashed()
        {
            var svg = Drawn(OneOfEachKind());

            Regex.Matches(svg, "class=\"nb dash\"").Count.Should().Be(1);
            Regex.Matches(svg, "class=\"[^\"]* ed[ \"]").Count.Should().Be(1);
        }

        [Fact]
        public void SeveralAttachmentsOfOneItemToOneProcessAreDrawnAsOneLine()
        {
            var workflow = Node(ProcessMapKind.Workflow, "Alerts");
            var process = Node(ProcessMapKind.Process, "Review");

            var svg = Drawn(new ProcessMapDto([workflow, process],
            [
                new ProcessMapEdgeDto(workflow.Id, process.Id, "Closing"),
                new ProcessMapEdgeDto(workflow.Id, process.Id, "Reopening (off)"),
                new ProcessMapEdgeDto(workflow.Id, process.Id, "Closing")
            ], []));

            svg.Should().Contain("Closing, Reopening (off)");
            Regex.Matches(svg, "class=\"nb dash\"").Count.Should().Be(0);
        }

        [Fact]
        public void HostileNamesAreEscaped()
        {
            Drawn(OneOfEachKind("<script>alert(1)</script>")).Should().NotContain("<script");
        }
    }
}
