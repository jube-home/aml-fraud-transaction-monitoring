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
using System.Text;
using FluentAssertions;
using Jube.Test.Schema.Recording;
using Xunit;

namespace Jube.Test.Schema.PocoSchema.Mapping
{
    [Trait("Category", "Unit")]
    [Collection("SchemaRecording")]
    public sealed class PocoMappingSnapshotTests(SchemaRecordingFixture fx)
    {
        public const string CaptureVariable = "JubePocoMappingCapture";

        private static readonly string[] classesWithoutATableBeforeThePass =
        [
            "CacheAbstraction", "CachePayload", "CachePayloadLatest",
            "CacheReferenceDate", "CacheSanction", "CacheTtlCounter", "CacheTtlCounterEntry", "CaseExecutionLog"
        ];

        private static Dictionary<string, Dictionary<string, string>> Parse(string text,
            Dictionary<string, List<string>> order,
            Dictionary<string, List<string>> associations)
        {
            var types = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
            string? current = null;

            foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = line.Split(' ', 3);

                switch (parts[0])
                {
                    case "TYPE":
                        current = parts[1];
                        types[current] = new Dictionary<string, string>(StringComparer.Ordinal)
                            { ["#table"] = parts[2] };
                        order[current] = [];
                        associations[current] = [];

                        break;
                    case "COL":
                        types[current!][parts[1]] = parts[2];
                        order[current!].Add(parts[1]);

                        break;
                    default:
                        associations[current!].Add(line);

                        break;
                }
            }

            return types;
        }

        private static string Truncate(string name)
        {
            return name.Length > 63 ? name[..63] : name;
        }

        private static Dictionary<string, string> Fields(string columnFacts)
        {
            return columnFacts.Split(' ').Select(s => s.Split('=', 2))
                .ToDictionary(s => s[0], s => s[1], StringComparer.Ordinal);
        }

        [Fact]
        public void TheMappingLinq2dbBuildsFromTheClassesIsExactlyTheCheckedInSnapshot()
        {
            var current = PocoMappingSnapshot.Build();
            var capture = Environment.GetEnvironmentVariable(CaptureVariable);

            if (!string.IsNullOrEmpty(capture))
            {
                File.WriteAllText(capture, current, new UTF8Encoding(false));

                return;
            }

            var expected =
                File.ReadAllText(Path.Combine(PocoMappingSnapshot.SnapshotsDirectory(), "poco-mapping.snapshot.txt"));

            var changed = current.Split('\n').Except(expected.Split('\n')).Take(20).ToList();

            changed.Should()
                .BeEmpty(
                    $"the linq2db mapping of the classes must equal poco-mapping.snapshot.txt; a deliberate change is captured by setting {CaptureVariable} to that file's path while running this test");

            current.Should().Be(expected);
        }

        [Fact]
        public void
            TheMappingDiffersFromTheOneTakenBeforeTheCodeFirstPassOnlyByNullabilityStatedFromTheDatabaseAddedSkipOnWriteColumnsAndNewClasses()
        {
            var directory = PocoMappingSnapshot.SnapshotsDirectory();
            var beforeOrder = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            var beforeAssociations = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            var afterOrder = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            var afterAssociations = new Dictionary<string, List<string>>(StringComparer.Ordinal);

            var before = Parse(File.ReadAllText(Path.Combine(directory, "poco-mapping.before-s2.txt")), beforeOrder,
                beforeAssociations);
            var after = Parse(File.ReadAllText(Path.Combine(directory, "poco-mapping.snapshot.txt")), afterOrder,
                afterAssociations);

            var relations = fx.Description.Relations.ToDictionary(r => r.Name, StringComparer.Ordinal);
            var problems = new List<string>();

            before.Keys.Except(after.Keys).Where(k => !PocoChangesSinceTheMechanicalPass.RemovedClasses.Contains(k))
                .Select(k => $"{k} was removed").ToList().ForEach(problems.Add);

            after.Keys.Except(before.Keys)
                .Where(k => !classesWithoutATableBeforeThePass.Contains(k) &&
                            !PocoChangesSinceTheMechanicalPass.AddedClasses.ContainsKey(k)).Select(k =>
                    $"{k} is a new class that is not one of the eight tables that had none")
                .ToList().ForEach(problems.Add);

            foreach (var (type, columns) in before)
            {
                if (!after.TryGetValue(type, out var now))
                {
                    continue;
                }

                if (PocoChangesSinceTheMechanicalPass.Classes.ContainsKey(type))
                {
                    continue;
                }

                if (columns["#table"] != now["#table"])
                {
                    problems.Add($"{type}: table changed from {columns["#table"]} to {now["#table"]}");
                }

                beforeAssociations[type].Should()
                    .Equal(afterAssociations[type], $"{type} associations must not change");

                var shared = beforeOrder[type];

                afterOrder[type].Where(shared.Contains).Should()
                    .Equal(shared, $"{type} column order in the descriptor must not change");

                if (!relations.TryGetValue(Truncate(columns["#table"].Split(' ')[1]), out var relation))
                {
                    now.Should().BeEquivalentTo(columns, $"{type} maps no table, so it must not change");

                    continue;
                }


                // ReSharper disable once ForeachCanBeConvertedToQueryUsingAnotherGetEnumerator, LoopCanBeConvertedToQuery
                foreach (var member in shared)
                {
                    var was = Fields(columns[member]);
                    var nowFields = Fields(now[member]);

                    // ReSharper disable once ForeachCanBeConvertedToQueryUsingAnotherGetEnumerator, LoopCanBeConvertedToQuery
                    foreach (var key in was.Keys)
                    {
                        if (was[key] == nowFields[key])
                        {
                            continue;
                        }

                        var column = relation.Columns.FirstOrDefault(c => c.Name == was["column"]);

                        if (key == "null" && was[key] == "True" && nowFields[key] == "False" &&
                            column is { NotNull: true })
                        {
                            continue;
                        }

                        problems.Add($"{type}.{member}: {key} changed from {was[key]} to {nowFields[key]}");
                    }
                }

                foreach (var member in afterOrder[type].Except(shared))
                {
                    var added = Fields(now[member]);

                    if (added["skipInsert"] != "True" || added["skipUpdate"] != "True" || added["null"] != "True")
                    {
                        problems.Add(
                            $"{type}.{member}: an added column must be nullable and skip insert and update ({now[member]})");
                    }

                    if (!PocoSqlSample.WithAddedColumns.Contains(type))
                    {
                        problems.Add(
                            $"{type}.{member}: an added column on a class missing from PocoSqlSample.WithAddedColumns");
                    }
                }
            }

            problems.Should().BeEmpty();
        }
    }
}