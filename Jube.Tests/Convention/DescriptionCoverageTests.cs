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
using System.IO;
using System.Linq;
using FluentAssertions;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Unit")]
    public sealed class DescriptionCoverageTests
    {
        // ReSharper disable once CollectionNeverUpdated.Local
        private static readonly HashSet<string> notYetCovered = new(StringComparer.Ordinal);

        private static readonly Dictionary<string, string> notConfigurableEntries = new(StringComparer.Ordinal)
        {
            ["EntityAnalysisModelListValue"] =
                "a value row of a list, loaded in bulk from a file: data, not a configured entry",
            ["EntityAnalysisModelDictionaryKvp"] =
                "a key and value row of a dictionary, loaded in bulk from a file: data, not a configured entry",
            ["RoleRegistryPermission"] = "a link between a role and a permission with no name or meaning of its own",
            ["ExhaustiveSearchInstancePromotedTrialInstance"] =
                "a training trial promoted by the Exhaustive search, produced by training and not authored",
            ["EntityAnalysisModelSynchronisationSchedule"] =
                "a request to synchronise one model at a time, an operator action and not a named configured entry",
            ["EntityAnalysisModelActivationRuleOverride"] =
                "an override row raised against an activation rule, a decision record with its own justification",
            ["EntityAnalysisModelOverride"] =
                "an override row raised against a model, a decision record with its own justification",
            ["EntityAnalysisModelReprocessingRuleInstance"] =
                "one run of a reprocessing rule, an execution record and not a configured entry",
            ["PermissionSpecification"] = "seeded reference data describing a permission, never authored by a user",
            ["UserRegistry"] = "the account of a person identified by user name, not a configured rule or setting",
            ["ModelApprovalProcess"] =
                "the model approval form over a process binding, with no row, name or meaning of its own",
            ["ProcessBinding"] =
                "a link that binds a case status to a process definition, with no name or meaning of its own"
        };

        private static string DataRepositoryDirectory()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !File.Exists(Path.Join(directory.FullName, "Jube.Data", "Jube.Data.csproj")))
            {
                directory = directory.Parent;
            }

            return Path.Join(directory!.FullName, "Jube.Data", "Repository");
        }

        private static bool IsCovered(ConfigurableArea area)
        {
            return ConfigurableAreas.DtoHasDescriptionFormField(area.Dto)
                   && area.Poco != null
                   && ConfigurableAreas.ColumnNames(area.Poco).Contains("Description")
                   && (area.VersionPoco == null ||
                       ConfigurableAreas.ColumnNames(area.VersionPoco).Contains("Description"));
        }

        [Fact]
        public void EveryConfigurableAreaCarriesAPersistedDescriptionOnItsLiveAndVersionPocosOrIsListed()
        {
            var uncovered = ConfigurableAreas.All()
                .Where(w => !IsCovered(w) && !notYetCovered.Contains(w.Name) &&
                            !notConfigurableEntries.ContainsKey(w.Name))
                .Select(s => s.Name)
                .ToList();

            uncovered.Should().BeEmpty("every user configurable entry carries an optional persisted Description");
        }

        [Fact]
        public void NoAreaIsOnBothTheNotYetCoveredListAndTheNotConfigurableList()
        {
            notYetCovered.Where(w => notConfigurableEntries.ContainsKey(w)).Should().BeEmpty();
        }

        [Fact]
        public void EveryNotYetCoveredAreaIsARealAreaThatStillLacksAPersistedDescription()
        {
            var areas = ConfigurableAreas.All().ToDictionary(k => k.Name, v => v, StringComparer.Ordinal);

            var stale = notYetCovered
                .Where(w => !areas.TryGetValue(w, out var area) || IsCovered(area))
                .ToList();

            stale.Should().BeEmpty("a covered area must come off the not yet covered list");
        }

        [Fact]
        public void EveryNotConfigurableEntryIsARealAreaThatStatesWhyAndCarriesNoDescription()
        {
            var areas = ConfigurableAreas.All().ToDictionary(k => k.Name, v => v, StringComparer.Ordinal);

            var stale = notConfigurableEntries
                .Where(w => !areas.TryGetValue(w.Key, out var area) || string.IsNullOrWhiteSpace(w.Value) || IsCovered(area))
                .Select(s => s.Key)
                .ToList();

            stale.Should().BeEmpty();
        }

        [Fact]
        public void EveryAreaWithADescriptionFormFieldHasADescriptionColumnOnItsPoco()
        {
            var discarded = ConfigurableAreas.All()
                .Where(w => w.Poco != null && ConfigurableAreas.DtoHasDescriptionFormField(w.Dto)
                                           && !ConfigurableAreas.ColumnNames(w.Poco).Contains("Description"))
                .Select(s => s.Name)
                .ToList();

            discarded.Should().BeEmpty("a Description form field with no column is silently discarded on save");
        }

        [Fact]
        public void EveryRepositoryThatListsItsUpdatedColumnsExplicitlyAlsoSetsTheDescription()
        {
            var covered = ConfigurableAreas.All().Where(IsCovered).Select(s => s.Poco!.Name).ToHashSet();

            var missing = Directory.EnumerateFiles(DataRepositoryDirectory(), "*Repository.cs")
                .Where(w => covered.Contains(Path.GetFileNameWithoutExtension(w)[..^10]))
                .Select(s => (Path: s, Text: File.ReadAllText(s)))
                .Where(w => w.Text.Contains(".Set(s => s.Name,", StringComparison.Ordinal)
                            && !w.Text.Contains(".Set(s => s.Description,", StringComparison.Ordinal))
                .Select(s => Path.GetFileName(s.Path))
                .ToList();

            missing.Should().BeEmpty("an update that names its columns one by one would silently drop the Description");
        }

        [Fact]
        public void EveryRepositoryThatBuildsItsVersionRowByHandCopiesTheDescription()
        {
            var covered = ConfigurableAreas.All().Where(IsCovered).Select(s => s.Poco!.Name).ToHashSet();

            var missing = Directory.EnumerateFiles(DataRepositoryDirectory(), "*Repository.cs")
                .Where(w => covered.Contains(Path.GetFileNameWithoutExtension(w)[..^10]))
                .Select(s => (Path: s, Text: File.ReadAllText(s)))
                .Where(w => w.Text.Contains("Name = existing.Name,", StringComparison.Ordinal)
                            && !w.Text.Contains("Description = existing.Description,", StringComparison.Ordinal))
                .Select(s => Path.GetFileName(s.Path))
                .ToList();

            missing.Should()
                .BeEmpty("a version row built field by field would silently drop the Description from history");
        }
    }
}