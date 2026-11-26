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
            ["EntityAnalysisModel.EnableElasticsearchArchive"] = "placeholder for a planned archive feature the DTO documents as never persisted and always false on read; read-only in the form",
            ["AskJoobyAnalyticsInstance.UpdatedUser"] = "read-only audit field the table has no column for, so always null when read back",
            ["EntityAnalysisModelRequestXPath.EncryptOffDeploymentRegion"] = "legacy payload shape field the DTO documents as never persisted and always false on read; read-only in the form",
            ["EntityAnalysisModelRequestXPath.XPathExpression"] = "legacy payload shape field the DTO documents as never persisted and always false on read; read-only in the form",
            ["EntityAnalysisModelRequestXPath.HashEntityKeyComposite"] = "legacy payload shape field the DTO documents as never persisted and always false on read; read-only in the form",
            ["EntityAnalysisModelRequestXPath.HashEntryKeyComposite"] = "legacy payload shape field the DTO documents as never persisted and always false on read; read-only in the form",
            ["EntityAnalysisModelReprocessingRule.UpdatedUser"] = "read-only audit field the table has no column for, so always null when read back",
            ["EntityAnalysisModelReprocessingRule.UpdatedDate"] = "read-only audit field the table has no column for, so always null when read back",
            ["EntityAnalysisModelReprocessingRuleInstance.UpdatedUser"] = "read-only audit field the table has no column for, so always null when read back",
            ["EntityAnalysisModelTtlCounter.UpdatedUser"] = "read-only audit field the table has no column for, so always null when read back",
            ["EntityAnalysisModelTtlCounter.UpdatedDate"] = "read-only audit field the table has no column for, so always null when read back",
            ["ExhaustiveSearchInstance.UpdatedUser"] = "read-only audit field the table has no column for, so always null when read back",
            ["ExhaustiveSearchInstance.AnomalySummary"] = "read-only value derived at read time from the stored anomaly report, not a column",
            ["ProcessHook.ManagedByBinding"] = "derived at read time from whether BindingId is set, not a column",
            ["VisualisationRegistryDatasource.Mapping"] = "stored as rows of the datasource series table, not a column of the datasource"
        };

        private static bool IsPersisted(HashSet<string> columns, string property)
        {
            return columns.Contains(property) || columns.Contains(property + "Id") || columns.Contains(property + "Json");
        }

        [Fact]
        public void EveryFormFieldOfAnAreaWithAPocoIsAColumnOnThePocoOrNamedWithAReason()
        {
            var violations = new List<string>();

            foreach (var area in ConfigurableAreas.All().Where(w => w.Poco != null))
            {
                var columns = ConfigurableAreas.ColumnNames(area.Poco!);

                foreach (var property in area.Dto.GetProperties()
                             .Where(w => w.GetCustomAttribute<FormFieldAttribute>() != null))
                {
                    var key = $"{area.Name}.{property.Name}";

                    if (!IsPersisted(columns, property.Name) && !knownNotPersisted.ContainsKey(key))
                    {
                        violations.Add(key);
                    }
                }
            }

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
