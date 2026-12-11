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
using System.Reflection;
using FluentAssertions;
using Jube.Service.Agent.AdvancedAnalyticsTools;
using Jube.Service.Agent.FunctionTools;
using Jube.Service.Agent.Models;
using Jube.Service.Agent.RuleExtensionTools;
using Jube.Service.Agent.ServiceToolCatalogue;
using Xunit;

namespace Jube.Test.Service.Agent.FunctionTools
{
    [Trait("Category", "Unit")]
    public sealed class FunctionToolCatalogueTests
    {
        private static readonly Assembly assembly = typeof(FunctionToolCatalogue).Assembly;

        [Fact]
        public void EveryDecoratedMethodIsDiscoveredOnceWithItsGroupAndADescription()
        {
            var decorated = assembly.GetTypes()
                .Where(type => type.GetCustomAttribute<FunctionToolGroupAttribute>(false) is not null)
                .SelectMany(type => type.GetMethods())
                .Where(method => method.GetCustomAttribute<FunctionToolAttribute>(false) is not null)
                .ToList();

            FunctionToolCatalogue.All.Select(d => d.Method).Should().BeEquivalentTo(decorated);
            FunctionToolCatalogue.All.Select(d => d.ToolName).Should().OnlyHaveUniqueItems();

            FunctionToolCatalogue.All.Should().OnlyContain(d =>
                !string.IsNullOrWhiteSpace(d.GroupName) && !string.IsNullOrWhiteSpace(d.Description));
        }

        [Fact]
        public void EveryToolIsHeldByExactlyOneAgentOrExcludedWithAReason()
        {
            var held = FunctionToolAgentToolNames.All.SelectMany(p => p.Value).ToList();

            held.Should().OnlyHaveUniqueItems();
            held.Concat(FunctionToolBindingExclusions.Reasons.Keys)
                .Should().BeEquivalentTo(FunctionToolCatalogue.All.Select(d => d.ToolName));
            FunctionToolBindingExclusions.Reasons.Values.Should().OnlyContain(r => !string.IsNullOrWhiteSpace(r));
            FunctionToolBindingExclusions.Reasons.Keys.Should().Contain("HmacText");
        }

        [Fact]
        public void EveryGroupIsMappedToExactlyOneAgent()
        {
            FunctionToolAgentToolNames.Groups.Values.Should().OnlyHaveUniqueItems();
            FunctionToolAgentToolNames.Groups.Values.Should()
                .BeEquivalentTo(FunctionToolCatalogue.All.Select(d => d.GroupName).Distinct());
        }

        [Fact]
        public void NoFunctionToolNameCollidesWithAnotherToolFamily()
        {
            var others = ServiceToolCatalogue.All.Select(t => t.Name)
                .Concat(AdvancedAnalyticsAgentToolBinder.Descriptors.Select(d => d.ToolName ?? string.Empty))
                .Concat(RuleExtensionAgentToolNames.Tools)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            FunctionToolCatalogue.All.Select(d => d.ToolName).Where(others.Contains).Should().BeEmpty();
        }
    }
}
