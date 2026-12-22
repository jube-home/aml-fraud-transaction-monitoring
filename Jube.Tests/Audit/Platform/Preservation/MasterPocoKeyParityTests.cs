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
using Jube.Test.Audit.Platform.Support;
using MessagePack;
using Xunit;

namespace Jube.Test.Audit.Platform.Preservation
{
    [Trait("Category", "Unit")]
    public sealed class MasterPocoKeyParityTests
    {
        private static readonly HashSet<string> retiredClasses =
        [
            "EntityAnalysisModelSuppression", "EntityAnalysisModelSuppressionVersion",
            "EntityAnalysisModelActivationRuleSuppression", "EntityAnalysisModelActivationRuleSuppressionVersion",
            "VisualisationRegistryDatasourceRole", "VisualisationRegistryParameterRole"
        ];

        private static readonly HashSet<string> retiredKeys =
        [
            "CaseWorkflowMacro.14", "CaseWorkflowMacroVersion.15",
            "EntityAnalysisModel.29", "EntityAnalysisModel.54", "EntityAnalysisModel.55",
            "VisualisationRegistry.6", "VisualisationRegistryVersion.7",
            "VisualisationRegistryDatasource.14", "VisualisationRegistryDatasource.16",
            "VisualisationRegistryDatasource.19", "VisualisationRegistryDatasourceVersion.15",
            "VisualisationRegistryDatasourceVersion.17", "VisualisationRegistryDatasourceVersion.20",
            "VisualisationRegistryDatasource.25", "VisualisationRegistryParameter.25"
        ];

        private static readonly HashSet<string> retypedKeys =
            ["EntityAnalysisModelActivationRule.6", "EntityAnalysisModelActivationRuleVersion.7"];

        private static string Renamed(string text)
        {
            return text.Replace("AdvancedAnalytics", "AskJoobyAnalytics", StringComparison.Ordinal);
        }

        private static string TypeText(Type type)
        {
            var underlying = Nullable.GetUnderlyingType(type);

            if (underlying != null)
            {
                return TypeText(underlying) + "?";
            }

            if (type.IsArray)
            {
                return TypeText(type.GetElementType()!) + "[]";
            }

            if (type.IsGenericType)
            {
                var name = type.Name[..type.Name.IndexOf('`')];

                return $"{name}<{string.Join(", ", type.GetGenericArguments().Select(TypeText))}>";
            }

            if (type == typeof(char))
            {
                return "char";
            }

            return type.FullName switch
            {
                "System.Int32" => "int",
                "System.Int64" => "long",
                "System.Int16" => "short",
                "System.Double" => "double",
                "System.Single" => "float",
                "System.Decimal" => "decimal",
                "System.Boolean" => "bool",
                "System.Byte" => "byte",
                "System.String" => "string",
                _ => type.Name
            };
        }

        [Fact]
        public void EveryMasterMessagePackKeyOfAPackageTypeKeepsItsPropertyAndTypeExceptTheDeclaredChanges()
        {
            var assembly = typeof(Data.Poco.EntityAnalysisModel).Assembly;
            var differences = new List<string>();

            foreach (var (masterClass, keys) in MasterPocoKeys.All)
            {
                var branchType = assembly.GetType($"Jube.Data.Poco.{Renamed(masterClass)}")
                                 ?? assembly.GetType($"Jube.Data.Poco.{masterClass}");

                if (branchType == null)
                {
                    if (!retiredClasses.Contains(masterClass))
                    {
                        differences.Add($"{masterClass}: class is gone");
                    }

                    continue;
                }

                var branchKeys = branchType.GetProperties()
                    .Select(p => (Property: p, Key: p.GetCustomAttribute<KeyAttribute>()?.IntKey))
                    .Where(p => p.Key.HasValue)
                    .ToDictionary(p => p.Key!.Value, p => p.Property);

                foreach (var (key, name, type) in keys)
                {
                    var id = $"{masterClass}.{key}";

                    if (!branchKeys.TryGetValue(key, out var property))
                    {
                        if (!retiredKeys.Contains(id))
                        {
                            differences.Add($"{id} {name}: key is gone");
                        }

                        continue;
                    }

                    if (property.Name != name && property.Name != Renamed(name))
                    {
                        differences.Add($"{id}: property was {name}, now {property.Name}");
                    }

                    if (TypeText(property.PropertyType) != type && TypeText(property.PropertyType) != Renamed(type) &&
                        !retypedKeys.Contains(id))
                    {
                        differences.Add($"{id} {name}: type was {type}, now {TypeText(property.PropertyType)}");
                    }
                }
            }

            differences.Should().BeEmpty(string.Join(Environment.NewLine, differences));
        }

        [Fact]
        public void TheRetiredKeysAreNotReusedByAnyNewPropertyOfTheSameType()
        {
            var assembly = typeof(Data.Poco.EntityAnalysisModel).Assembly;

            foreach (var id in retiredKeys)
            {
                var parts = id.Split('.');
                var type = assembly.GetType($"Jube.Data.Poco.{parts[0]}")!;

                type.GetProperties().Select(p => p.GetCustomAttribute<KeyAttribute>()?.IntKey)
                    .Should().NotContain(int.Parse(parts[1]), id);
            }
        }

        [Fact]
        public void TheActivationRuleResponseElevationIsAnIntegerOnTheBranch()
        {
            typeof(Data.Poco.EntityAnalysisModelActivationRule).GetProperty("ResponseElevation")!.PropertyType
                .Should().Be<int?>();
        }
    }
}