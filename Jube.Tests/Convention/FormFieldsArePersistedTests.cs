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
using System.Reflection;
using FluentAssertions;
using Jube.Dto.Forms;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Unit")]
    public sealed class FormFieldsArePersistedTests
    {
        private static readonly Dictionary<string, string> knownNotPersisted = new(StringComparer.Ordinal)
        {
            ["AskJoobyModelProfile.ApiKeySet"] =
                "derived at read time from whether a protected key is stored, not a column; the key is written by its own operation",
            ["AskJoobyAnalyticsInstance.UpdatedUser"] =
                "read-only audit field the table has no column for, so always null when read back",
            ["EntityAnalysisModelReprocessingRule.UpdatedUser"] =
                "read-only audit field the table has no column for, so always null when read back",
            ["EntityAnalysisModelReprocessingRule.UpdatedDate"] =
                "read-only audit field the table has no column for, so always null when read back",
            ["EntityAnalysisModelReprocessingRuleInstance.UpdatedUser"] =
                "read-only audit field the table has no column for, so always null when read back",
            ["EntityAnalysisModelReprocessingRuleInstance.FailureReason"] =
                "sentence resolved from FailureCategoryId, not stored",
            ["ExhaustiveSearchInstance.UpdatedUser"] =
                "read-only audit field the table has no column for, so always null when read back",
            ["ExhaustiveSearchInstance.AnomalySummary"] =
                "read-only value derived at read time from the stored anomaly report, not a column",
            ["GraphRegistryEdge.ToSameAsFrom"] =
                "derived at read time from the node key columns and written back into them, not a column",
            ["GraphRegistryEdge.JoinNodes"] =
                "derived at read time from the node key columns and written back into them, not a column",
            ["ProcessHook.ManagedByBinding"] = "derived at read time from whether BindingId is set, not a column",
            ["VisualisationRegistryDatasource.Mapping"] =
                "stored as rows of the datasource series table, not a column of the datasource",
            ["VisualisationRegistryDatasource.GridHidden"] =
                "stored as GridHidden on the rows of the datasource series table, not a column of the datasource"
        };

        private static bool IsPersisted(HashSet<string> columns, string property)
        {
            return columns.Contains(property) || columns.Contains(property + "Id") ||
                   columns.Contains(property + "Json");
        }

        [Fact]
        public void EveryFormFieldOfAnAreaWithAPocoIsAColumnOnThePocoOrNamedWithAReason()
        {
            var violations = (from area in ConfigurableAreas.All().Where(w => w.Poco != null)
                let columns = ConfigurableAreas.ColumnNames(area.Poco!)
                from property in area.Dto.GetProperties()
                    .Where(w => w.GetCustomAttribute<FormFieldAttribute>() != null)
                let key = $"{area.Name}.{property.Name}"
                where !IsPersisted(columns, property.Name) && !knownNotPersisted.ContainsKey(key)
                select key).ToList();

            violations.Should().BeEmpty("a form field with no column on the Poco is silently discarded on save");
        }

        [Fact]
        public void EveryKnownNotPersistedEntryNamesAFormFieldThatIsStillMissingAndStatesWhy()
        {
            var stale = new List<string>();

            foreach (var (key, reason) in knownNotPersisted)
            {
                var parts = key.Split('.');
                var area = ConfigurableAreas.All().SingleOrDefault(w => w.Name == parts[0]);
                var property = area?.Dto.GetProperty(parts[1]);

                if (string.IsNullOrWhiteSpace(reason)
                    || area?.Poco == null
                    || property?.GetCustomAttribute<FormFieldAttribute>() == null
                    || IsPersisted(ConfigurableAreas.ColumnNames(area.Poco), parts[1]))
                {
                    stale.Add(key);
                }
            }

            stale.Should().BeEmpty();
        }
    }
}