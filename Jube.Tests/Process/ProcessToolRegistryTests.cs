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
using FluentAssertions;
using Jube.Service.Agent.Models;
using Jube.Service.Agent.PageAgentToolBinder;
using Jube.Service.Process.Tools;
using Jube.Service.Process.Tools.Models;
using Xunit;
using Catalogue = Jube.Service.Agent.ServiceToolCatalogue.ServiceToolCatalogue;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessToolRegistryTests
    {
        private static ProcessToolRegistry Registry => ProcessToolRegistry.Default;

        [Fact]
        public void EveryCataloguedToolIsClassifiedReadWriteAllowedOrRefusedWithAReason()
        {
            var classified = Registry.Classifications.Select(c => c.Name).ToList();

            classified.Should().Contain(Catalogue.All.Select(d => d.Name));
            classified.Should().OnlyHaveUniqueItems();

            Registry.Classifications.Where(c => c.Classification == ProcessToolClassification.Refused)
                .Should().OnlyContain(c => !string.IsNullOrWhiteSpace(c.Reason));

            Registry.Classifications.Where(c => c.Classification != ProcessToolClassification.Refused)
                .Should().OnlyContain(c => c.Reason == null);
        }

        [Fact]
        public void EveryToolTheAgentBinderCanBindHasAClassificationSoANewAgentToolCannotBeForgotten()
        {
            var classified = Registry.Classifications.Select(c => c.Name).ToHashSet();
            var bindable = ServiceOperationIndex.All.Keys.ToList();

            bindable.Should().NotBeEmpty();
            bindable.Where(name => !classified.Contains(name)).Should().BeEmpty(
                "a tool the binder offers to agents must be classified for processes as well");
        }

        [Fact]
        public void TheCountsOfEachClassificationAreReviewedWheneverACatalogueChangeMovesThem()
        {
            var counts = Registry.Classifications.GroupBy(c => c.Classification)
                .ToDictionary(g => g.Key, g => g.Count());

            counts[ProcessToolClassification.WriteAllowed].Should().Be(ProcessToolAllowList.Writes.Count);

            (counts[ProcessToolClassification.Read] + counts[ProcessToolClassification.WriteAllowed]
                                                    + counts[ProcessToolClassification.Refused])
                .Should().Be(Registry.Classifications.Count);

            counts[ProcessToolClassification.Read].Should().Be(ReviewedReads,
                "a new read tool is offered to every process the moment it exists; review it, then update this count");
        }

        private static int ReviewedReads => ExpectedReads;

        private const int ExpectedReads = 714;

        [Fact]
        public void ReadsAreAllowedExceptWhatAgentsCannotBindOrOnlyTheOperatorMayUse()
        {
            foreach (var descriptor in Catalogue.All.Where(d => d.Kind == OperationKind.Read))
            {
                var entry = Registry.Classifications.Single(c => c.Name == descriptor.Name);

                if (ProcessToolAllowList.Unbindable.Contains(descriptor.Name))
                {
                    entry.Classification.Should().Be(ProcessToolClassification.Refused);
                }
                else if (descriptor.RequiresLandlord)
                {
                    entry.Classification.Should().Be(ProcessToolClassification.Refused);
                    entry.Reason.Should().Be(ProcessToolAllowList.LandlordReason);
                }
                else
                {
                    entry.Classification.Should().Be(ProcessToolClassification.Read, descriptor.Name);
                }
            }
        }

        [Fact]
        public void OnlyTheDeliberatelyListedWritesAreAllowedAndEveryListedWriteIsARealWrite()
        {
            var writes = Catalogue.All.Where(d => d.Kind == OperationKind.Write).Select(d => d.Name).ToHashSet();

            ProcessToolAllowList.Writes.Should().BeSubsetOf(writes,
                "an allow-list entry that names nothing is a typo that would silently allow nothing");

            foreach (var name in writes.Where(w => !ProcessToolAllowList.Writes.Contains(w)))
            {
                Registry.Classifications.Single(c => c.Name == name).Classification
                    .Should().Be(ProcessToolClassification.Refused, name);
            }
        }

        [Fact]
        public void TheCaseOperationsNotificationsAndProcessStartsAreTheWritesOnOffer()
        {
            ProcessToolAllowList.Writes.Should().BeEquivalentTo(
                "CaseUpdate", "CaseNoteInsert", "CaseWorkflowMacroExecutionExecute", "CaseChecklistCheck",
                "CaseChecklistUncheck", "CaseHoldRelease", "CaseHoldRefuse", "ProcessInstanceStart",
                "EntityRiskRatingProposeForCase");

            Registry.Entries.Where(e => e is { IsWrite: true, NativeTopic: not null }).Select(e => e.Name)
                .Should().Contain(["NotifyEmail", "NotifySms", "NotifyHttp", "DecisionApply", "DecisionReject"]);

            Registry.Entry(ProcessNativeTools.MessageCorrelateName).Should().NotBeNull();
        }

        [Fact]
        public void NoDeleteAndNothingAdministrativeIsEverOffered()
        {
            foreach (var descriptor in Catalogue.All.Where(d => d.Kind == OperationKind.Delete))
            {
                Registry.Find(descriptor.Name).Should().BeNull(descriptor.Name);
            }

            foreach (var name in new[] { "UserRegistryCreate", "RoleRegistryUpdate", "TenantRegistryCreate" })
            {
                Registry.Find(name).Should().BeNull(name);
            }
        }

        [Fact]
        public void EveryOfferedToolHasAGroupATitleADescriptionAndNoAgentGroupExists()
        {
            Registry.Entries.Should().NotBeEmpty();

            foreach (var entry in Registry.Entries)
            {
                ProcessToolGroups.Order.Should().Contain(entry.Group, entry.Name);
                entry.Title.Should().NotBeNullOrWhiteSpace();
                entry.Description.Should().NotBeNullOrWhiteSpace(entry.Name);
                entry.Output.Should().NotBeNullOrWhiteSpace();
                entry.Parameters.Select(p => p.Name).Should().OnlyHaveUniqueItems();
            }

            ProcessToolGroups.Order.Should()
                .NotContain(g => g.Contains("Agent", System.StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public void AToolCarriesItsParametersWithTypesRequirementsAndDescriptions()
        {
            var note = Registry.Entry("CaseNoteInsert")!;

            note.IsWrite.Should().BeTrue();
            note.Group.Should().Be(ProcessToolGroups.Notes);
            note.Parameters.Should().ContainSingle(p => p.Name == "model" && p.JsonType == "object");

            var check = Registry.Entry("CaseChecklistCheck")!;

            check.Parameters.Should().Contain(p => p.Name == "caseId" && p.JsonType == "integer" && p.Required
                                                   && p.Description.Length > 0);

            Registry.Find("CaseChecklistCheck")!.Parameters.Should().Contain(p => p.Name == "caseId" && p.Required);
            Registry.Find("NoSuchTool").Should().BeNull();
        }
    }
}