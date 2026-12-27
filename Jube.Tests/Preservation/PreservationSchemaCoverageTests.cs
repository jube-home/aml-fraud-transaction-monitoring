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
using System.Reflection;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Preservation;
using Jube.Preservation.Models;
using LinqToDB.Mapping;
using MessagePack;
using Xunit;

namespace Jube.Test.Preservation
{
    [Trait("Category", "Convention")]
    public sealed class PreservationSchemaCoverageTests
    {
        private static readonly string[] treePrefixes =
        [
            "EntityAnalysisModel", "CaseWorkflow", "VisualisationRegistry", "RoleRegistry", "ExhaustiveSearchInstance",
            "ExhaustiveInstance", "AdvancedAnalytics", "AskJoobyAnalytics", "Process", "WorkingCalendar",
            "CaseDecisionRequest", "EntityApproval"
        ];

        private static List<Type> AllTables()
        {
            return
            [
                .. typeof(AskJoobyAnalyticsInstance).Assembly.GetTypes()
                    .Where(w => w.Namespace == "Jube.Data.Poco" && w.GetCustomAttribute<TableAttribute>() != null)
                    .OrderBy(o => o.Name, StringComparer.Ordinal)
            ];
        }

        private static HashSet<Type> Carried()
        {
            var sources = string.Join("\n",
                Directory.GetFiles(Path.Join(Security.PenTest.PenTestPaths.RepositoryRoot, "Jube.Preservation"),
                        "*.cs", SearchOption.AllDirectories)
                    .Select(File.ReadAllText));

            var carried = new HashSet<Type>();
            var queue = new Queue<Type>();
            queue.Enqueue(typeof(Payload));

            while (queue.Count > 0)
            {
                var type = queue.Dequeue();

                foreach (var element in type.GetProperties().Where(w => w.GetCustomAttribute<KeyAttribute>() != null)
                             .Select(property => property.PropertyType.IsGenericType
                                 ? property.PropertyType.GetGenericArguments()[0]
                                 : property.PropertyType))
                {
                    if (element.Namespace is not ("Jube.Data.Poco" or "Jube.Preservation.Models"))
                    {
                        continue;
                    }

                    if (element.Namespace == "Jube.Data.Poco"
                        && !sources.Contains(element.Name + "Repository")
                        && !sources.Contains("<" + element.Name + ">"))
                    {
                        continue;
                    }

                    if (carried.Add(element))
                    {
                        queue.Enqueue(element);
                    }
                }
            }

            return carried;
        }

        private static bool Classified(Type type, HashSet<Type> carried)
        {
            return carried.Contains(type)
                   || PreservationCoverage.Excluded.ContainsKey(type)
                   || PreservationSchemaClassification.OpenGaps.ContainsKey(type.Name)
                   || PreservationSchemaClassification.Families.Any(a => a.Pattern.IsMatch(type.Name))
                   || treePrefixes.Any(a => type.Name.StartsWith(a, StringComparison.Ordinal));
        }

        [Fact]
        public void EveryTableInTheSchemaIsCarriedExcludedOrClassifiedSoANewTableCannotBeAddedUnreviewed()
        {
            var carried = Carried();

            var unreviewed = AllTables().Where(w => !Classified(w, carried)).Select(s => s.Name).ToList();

            unreviewed.Should().BeEmpty(
                "these tables are not carried by the tenant export and nobody has said why not. A tenant configuration " +
                "table must be carried (add it to a payload and to the import, as the Process tables are, and " +
                "extend the coverage tests); anything else is classified in PreservationSchemaClassification with " +
                "its reason, and a Process, WorkingCalendar or CaseDecisionRequest table in " +
                "PreservationCoverage.Excluded");
        }

        [Fact]
        public void EveryOpenGapNamesARealTableThatIsStillNotCarried()
        {
            var carried = Carried().Select(s => s.Name).ToHashSet();
            var tables = AllTables().Select(s => s.Name).ToHashSet();

            foreach (var (name, reason) in PreservationSchemaClassification.OpenGaps)
            {
                tables.Should().Contain(name, "an open gap must name a real table");
                carried.Should().NotContain(name, $"{name} is carried now, so remove it from the open gaps");
                reason.Length.Should().BeGreaterThan(30);
            }
        }
    }
}