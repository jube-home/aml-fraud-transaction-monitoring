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
using FluentAssertions;
using Jube.Dto.Forms;
using Jube.Dto.Query.FormModel;
using Jube.Service.Query.FormModel;
using Jube.Test.Infrastructure.EndpointCatalogue;
using Jube.Validations.EntityAnalysisModelTag;
using Xunit;

namespace Jube.Test.Service.Query.FormModel
{
    [Trait("Category", "Unit")]
    public sealed class FormModelChildTests
    {
        private static readonly FormModelRegistry registry =
            FormModelRegistry.Build(typeof(FormEndpointAttribute).Assembly,
                typeof(EntityAnalysisModelTagDtoValidator).Assembly);

        private static FormModelDto Model(string area)
        {
            registry.TryGet(area, out var model).Should().BeTrue();

            return model!;
        }

        public static IEnumerable<object[]> ParentAreas()
        {
            return registry.Areas.Order()
                .Where(area => Model(area).Children.Count > 0)
                .Select(area => new object[] { area });
        }

        [Fact]
        public void TheModelOffersItsChildrenInTheGroupsTheMenuUses()
        {
            var children = Model("EntityAnalysisModel").Children;

            Within("References").Should().Equal("Request XPath", "Inline Functions", "Inline Scripts",
                "Lists", "Dictionary", "Gateway Rules", "Sanctions", "Response Elevation Ranges", "Release Hooks",
                "Tags");
            Within("Abstraction").Should().Equal("TTL Counters", "Abstraction Rules", "Abstraction Calculation");
            Within("Machine Learning").Should().Equal("Exhaustive Adaptation", "HTTP Adaptation");
            Within("Network").Should().Equal("Svirfd", "Graph Recall");
            Within("Reprocessing").Should().Equal("Reprocessing");
            Within("").Should().Equal("Activation Rules", "Cases Workflows", "Approval processes");

            return;

            string[] Within(string hub)
            {
                return [.. children.Where(child => child.Hub == hub).Select(child => child.Label)];
            }
        }

        [Fact]
        public void TheModelDrawsItsCardsInTheOrderTheEngineRunsThem()
        {
            Model("EntityAnalysisModel").Children.Select(child => child.Label).Should().Equal("Request XPath", "Svirfd",
                "Inline Functions", "Inline Scripts", "Lists", "Dictionary", "Gateway Rules", "Sanctions",
                "TTL Counters",
                "Graph Recall", "Abstraction Rules", "Abstraction Calculation", "Exhaustive Adaptation",
                "HTTP Adaptation",
                "Activation Rules", "Response Elevation Ranges", "Release Hooks", "Tags", "Cases Workflows",
                "Reprocessing",
                "Approval processes");
        }

        [Theory]
        [MemberData(nameof(ParentAreas))]
        public void EveryParentNumbersItsCardsInTensWithNoDuplicateAndKeepsProcessesInItsPlace(string area)
        {
            var orders = Model(area).Children.Select(child => child.Order).ToArray();

            orders.Should().OnlyHaveUniqueItems();
            orders.Should().OnlyContain(order => order % 10 == 0);
            orders.Should().BeInAscendingOrder();

            foreach (var process in Model(area).Children.Where(child => child.Area == "ProcessBinding"))
            {
                process.Order.Should().Be(area == "CaseWorkflow" ? 110 : 900);
            }
        }

        [Fact]
        public void AReprocessingRuleHasNoChildHubAndItsInstancesListReadCreateAndDeleteButNeverUpdate()
        {
            Model("EntityAnalysisModelReprocessingRule").Children.Should().BeEmpty();

            Model("EntityAnalysisModelReprocessingRuleInstance").Operations.Should()
                .BeEquivalentTo("list", "read", "create", "delete");
        }

        [Fact]
        public void ReleaseHooksAreACardOnTheModelAndAreApproved()
        {
            var hooks = Model("EntityAnalysisModel").Children
                .Single(child => child.Area == "EntityAnalysisModelReleaseHook");

            hooks.Label.Should().Be("Release Hooks");
            hooks.Order.Should().Be(170);
            hooks.ListRoute.Should().EndWith("/EntityAnalysisModelReleaseHook/ByEntityAnalysisModelId");
            Model("EntityAnalysisModelReleaseHook").Approval.Should().NotBeNull();
        }

        [Fact]
        public void ACaseWorkflowOffersTheKindsThatSitUnderIt()
        {
            Model("CaseWorkflow").Children.Select(child => child.Area).Should().Equal("CaseWorkflowStatus",
                "CaseWorkflowXPath", "CaseWorkflowForm", "CaseWorkflowAction", "CaseWorkflowDisplay",
                "CaseWorkflowMacro", "CaseWorkflowFilter",
                "ProcessHook", "ProcessBinding");
        }

        [Fact]
        public void ACaseEventIsACardOnTheCaseWorkflow()
        {
            var children = Model("CaseWorkflow").Children;
            var events = children.Single(child => child.Area == "ProcessHook");

            events.Label.Should().Be("Case events");
            events.Order.Should().Be(100);
            events.ListRoute.Should().EndWith("/ProcessHook/ByScopeId");
            children.Single(child => child.Area == "ProcessBinding").Label.Should().Be("Process decisions");

            var fields = Model("ProcessHook").Fields;

            fields.Select(field => field.Name).Should().NotContain("scopeId");
            fields.Single(field => field.Name == "definitionKey").Widget.Should().Be("select");
            fields.Single(field => field.Name == "eventKind").Options.Select(option => (long)option.Value)
                .Should().Equal(Enumerable.Range(1, 16).Select(value => (long)value));
        }

        [Fact]
        public void TheModelCarriesApprovalProcesses()
        {
            var child = Model("EntityAnalysisModel").Children
                .Single(candidate => candidate.Area == "ModelApprovalProcess");

            child.Label.Should().Be("Approval processes");
            child.Order.Should().Be(900);
            child.ParentKey.Should().Be("entityGuid");
            child.ParentField.Should().Be("guid");
            child.ListRoute.Should().EndWith("/ModelApprovalProcess/ByEntityGuid");

            var fields = Model("ModelApprovalProcess").Fields.Select(field => field.Name).ToList();

            fields.Should().BeEquivalentTo("definitionKey", "enabled", "requiredApprovers", "allowOutside");
            fields.Should().NotContain("decisionKindId");
        }

        [Fact]
        public void AFormCarriesItsValidators()
        {
            var children = Model("CaseWorkflowForm").Children;

            children.Select(child => child.Area).Should()
                .ContainInOrder("CaseWorkflowFormValidator", "ProcessBinding");

            var validator = children.Single(child => child.Area == "CaseWorkflowFormValidator");

            validator.ParentKey.Should().Be("caseWorkflowFormGuid");
            validator.ParentField.Should().Be("guid");
            validator.ListRoute.Should().EndWith("/CaseWorkflowFormValidator/ByCaseWorkflowFormGuid");
        }

        [Fact]
        public void AValidatorDoesNotAskWhichFormItBelongsTo()
        {
            Model("CaseWorkflowFormValidator").Fields.Select(field => field.Name).Should()
                .NotContain("caseWorkflowFormGuid");
        }

        [Theory]
        [InlineData("CaseWorkflow")]
        [InlineData("CaseWorkflowStatus")]
        [InlineData("CaseWorkflowForm")]
        [InlineData("CaseWorkflowMacro")]
        [InlineData("CaseWorkflowAction")]
        [InlineData("EntityAnalysisModelReleaseHook")]
        public void EveryRecordThatCanHaveAProcessOffersProcessBindingsKeyedToItsGuid(string area)
        {
            var child = Model(area).Children.Single(candidate => candidate.Area == "ProcessBinding");

            child.ParentKey.Should().Be("entityGuid");
            child.ParentField.Should().Be("guid");
            child.ListRoute.Should().EndWith("/ProcessBinding/ByEntityGuid");
        }

        [Theory]
        [MemberData(nameof(ParentAreas))]
        public void EveryChildIsAKnownAreaKeyedToItsParentAndListedByARouteThatExists(string area)
        {
            var unreachable = new List<string>();

            foreach (var child in Model(area).Children)
            {
                registry.TryGet(child.Area, out var childModel).Should().BeTrue($"{area} names {child.Area}");

                childModel!.Keys.Parent.Should().Be(child.ParentKey);
                childModel.Operations.Should().Contain("list");

                if (!EndpointCatalogue.Instance.Routes.Any(route => route.Method == "GET" &&
                                                                    route.Pattern.Trim('/').StartsWith(
                                                                        child.ListRoute.Trim('/') + "/{",
                                                                        StringComparison.OrdinalIgnoreCase)))
                {
                    unreachable.Add($"{child.Area} by {child.ListRoute}/{{id}}");
                }
            }

            unreachable.Should().BeEmpty($"{area} names a list route that does not exist: set FormChild Route");
        }

        [Fact]
        public void TheHierarchyHasNoCycleAndNoAreaHasTwoParents()
        {
            var parentOf = new Dictionary<string, string>(StringComparer.Ordinal);

            foreach (var area in registry.Areas)
            {
                foreach (var child in Model(area).Children.Where(child => child.Area != "ProcessBinding"))
                {
                    parentOf.ContainsKey(child.Area).Should().BeFalse($"{child.Area} has more than one parent");

                    parentOf[child.Area] = area;
                }
            }

            foreach (var start in parentOf.Keys)
            {
                var seen = new HashSet<string> { start };
                var at = start;

                while (parentOf.TryGetValue(at, out var parent))
                {
                    seen.Add(parent).Should().BeTrue($"{start} sits under itself");

                    at = parent;
                }
            }
        }

        [Fact]
        public void TheModelIsTheRootOfTheDeepestChainAndNoChainIsDeeperThanFiveLevels()
        {
            var depth = new Dictionary<string, int>(StringComparer.Ordinal);

            DepthOf("EntityAnalysisModel").Should().Be(5);
            registry.Areas.Max(DepthOf).Should().Be(5);

            return;

            int DepthOf(string area)
            {
                if (depth.TryGetValue(area, out var known))
                {
                    return known;
                }

                var below = Model(area).Children.Select(child => DepthOf(child.Area)).DefaultIfEmpty(0).Max();

                return depth[area] = below + 1;
            }
        }

        [Fact]
        public void TheChildLabelsAndHubsAreTranslatedWhenARuleSaysSoAndKeepTheEnglishOtherwise()
        {
            var strings = new DictionaryLocalizer(new Dictionary<string, string>
            {
                [FormModelKeys.Child("EntityAnalysisModel", "EntityAnalysisModelTag")] = "Znaczniki",
                [FormModelKeys.Hub("EntityAnalysisModel", "References")] = "Odniesienia"
            });

            var localised = FormModelLocaliser.Localise(Model("EntityAnalysisModel"), strings);

            var tag = localised.Children.Single(child => child.Area == "EntityAnalysisModelTag");

            tag.Label.Should().Be("Znaczniki");
            tag.Hub.Should().Be("Odniesienia");
            localised.Children.Single(child => child.Area == "EntityAnalysisModelInlineScript").Label
                .Should().Be("Inline Scripts");
            localised.Children.Single(child => child.Area == "EntityAnalysisModelActivationRule").Hub.Should()
                .BeEmpty();
        }
    }
}