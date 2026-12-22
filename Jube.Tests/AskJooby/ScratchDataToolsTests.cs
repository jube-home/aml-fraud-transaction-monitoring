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
using System.Linq;
using FluentAssertions;
using Jube.Service.Agent.PageAgentToolBinder;
using Jube.Service.Agent.ServiceToolCatalogue;
using Jube.Service.Agent.Models;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    public sealed class ScratchDataToolsTests
    {
        [Fact]
        public void OnlyTheTrainingDataWritesSkipApproval()
        {
            ScratchDataTools.Names.Should().BeEquivalentTo(ServiceToolCatalogue.All
                .Where(tool => tool.Name.StartsWith("AdvancedAnalyticsTrainingData", StringComparison.Ordinal)
                               && tool.Kind == OperationKind.Write)
                .Select(tool => tool.Name));
        }
    }
}