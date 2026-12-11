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
using Jube.Process.Guard;
using Jube.Service.Process.Library;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class PeriodicRefreshRatingProposalTests
    {
        [Fact]
        public void TheRefreshProposesEveryTierThroughTheServiceAndSurfacesARefusal()
        {
            var library = ProcessScenarioLibrary.Definitions
                .Single(d => d.Key == ProcessScenarioLibrary.PeriodicKycKey);
            var guard = new ProcessDefinitionGuard(tools: Jube.Service.Process.Tools.ProcessToolRegistry.Default);

            var result = guard.Inspect(ProcessDocuments.Bpmn(library.Xml, library.Name));

            result.IsAccepted.Should().BeTrue(string.Join(", ", result.Findings.Select(f => f.Code)));
            library.Xml.Should().Contain("EntityRiskRatingProposeForCase")
                .And.Contain("proposeLow").And.Contain("proposeMedium").And.Contain("proposeHigh")
                .And.Contain("proposalFailed");
        }
    }
}
