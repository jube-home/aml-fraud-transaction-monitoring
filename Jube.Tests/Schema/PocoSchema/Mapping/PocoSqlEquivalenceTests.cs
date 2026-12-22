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
using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit;

namespace Jube.Test.Schema.PocoSchema.Mapping
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class PocoSqlEquivalenceTests
    {
        public const string CaptureVariable = "JubePocoSqlCapture";

        private static readonly Regex columnLine = new("""^\s*\w+\."(?<name>[^"]+)"\s*,?\s*$""", RegexOptions.Compiled,
            TimeSpan.FromSeconds(1));

        private static Dictionary<string, Dictionary<string, string>> Capture()
        {
            var all = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);

            foreach (var type in PocoMappingSnapshot.MappedTypes())
            {
                all[type.Name] = PocoSqlCapture.Capture(type);
            }

            return all;
        }

        private static string Digests(Dictionary<string, Dictionary<string, string>> all)
        {
            var text = new StringBuilder();

            foreach (var (type, operations) in all.OrderBy(a => a.Key, StringComparer.Ordinal))
            {
                foreach (var operation in operations.Keys.Order(StringComparer.Ordinal))
                {
                    text.Append($"{type}|{operation}|{PocoSqlCapture.Digest(operations[operation])}\n");
                }
            }

            return text.ToString();
        }

        private static string Full(Dictionary<string, Dictionary<string, string>> all)
        {
            var text = new StringBuilder();

            foreach (var (type, operations) in all.Where(a => PocoSqlSample.Full.Contains(a.Key))
                         .OrderBy(a => a.Key, StringComparer.Ordinal))
            {
                foreach (var operation in operations.Keys.Order(StringComparer.Ordinal))
                {
                    text.Append($"=== {type} {operation}\n{operations[operation]}\n");
                }
            }

            return text.ToString();
        }

        private static Dictionary<string, string> ParseFull(string text)
        {
            var found = new Dictionary<string, string>(StringComparer.Ordinal);
            string? key = null;
            var body = new StringBuilder();

            foreach (var line in text.Split('\n'))
            {
                if (line.StartsWith("=== ", StringComparison.Ordinal))
                {
                    if (key != null)
                    {
                        found[key] = body.ToString().TrimEnd('\n');
                    }

                    key = line[4..];
                    body.Clear();
                }
                else
                {
                    body.Append(line).Append('\n');
                }
            }

            if (key != null)
            {
                found[key] = body.ToString().TrimEnd('\n');
            }

            return found;
        }

        private static string Without(string statement, HashSet<string> columns)
        {
            return string.Join("\n", statement.Split('\n')
                .Where(l => !(columnLine.Match(l) is { Success: true } m && columns.Contains(m.Groups["name"].Value)))
                .Select(l => l.TrimEnd().TrimEnd(',')));
        }

        [Fact]
        public void TheStatementsLinq2dbWritesForEveryClassAreExactlyTheCheckedInSnapshot()
        {
            var all = Capture();
            var capture = Environment.GetEnvironmentVariable(CaptureVariable);

            if (!string.IsNullOrEmpty(capture))
            {
                File.WriteAllText(capture + ".digests.txt", Digests(all), new UTF8Encoding(false));
                File.WriteAllText(capture + ".full.txt", Full(all), new UTF8Encoding(false));

                return;
            }

            var expected = File.ReadAllLines(Path.Combine(PocoMappingSnapshot.SnapshotsDirectory(),
                "poco-sql.snapshot.digests.txt"));

            Digests(all).Split('\n', StringSplitOptions.RemoveEmptyEntries).Except(expected).Take(20).Should().BeEmpty(
                $"the statements must equal poco-sql.snapshot; a deliberate change is captured by setting {CaptureVariable} to a path prefix while running this test");
        }

        [Fact]
        public void
            EveryStatementIsIdenticalToTheOneTakenBeforeTheCodeFirstPassExceptForTheColumnsListedInTheSelectsOfClassesThatGainedColumns()
        {
            var directory = PocoMappingSnapshot.SnapshotsDirectory();
            var all = Capture();

            var beforeDigests = File.ReadAllLines(Path.Combine(directory, "poco-sql.before-s2.digests.txt"))
                .ToDictionary(l => string.Join("|", l.Split('|').Take(2)), l => l.Split('|')[2],
                    StringComparer.Ordinal);

            var beforeFull = ParseFull(File.ReadAllText(Path.Combine(directory, "poco-sql.before-s2.full.txt")));
            var afterFull = ParseFull(Full(all));

            var mappingBefore = File.ReadAllText(Path.Combine(directory, "poco-mapping.before-s2.txt"));
            var problems = new List<string>();

            foreach (var type in PocoMappingSnapshot.MappedTypes()
                         .Where(w => !PocoChangesSinceTheMechanicalPass.Classes.ContainsKey(w.Name)))
            {
                var added = AddedColumns(type.Name, mappingBefore);

                foreach (var operation in all[type.Name].Keys)
                {
                    var key = $"{type.Name}|{operation}";

                    if (!beforeDigests.TryGetValue(key, out var was))
                    {
                        continue;
                    }

                    var statement = all[type.Name][operation];

                    if (PocoSqlCapture.Digest(statement) == was)
                    {
                        continue;
                    }

                    if (added.Count > 0 && operation is "SelectAll" or "SelectByKey"
                                        && beforeFull.TryGetValue($"{type.Name} {operation}", out var beforeStatement))
                    {
                        Without(statement, added).Should().Be(Without(beforeStatement, added),
                            $"{type.Name} {operation} must differ only by the added columns");

                        continue;
                    }

                    problems.Add(
                        $"{type.Name} {operation} changed:\nBEFORE {beforeFull.GetValueOrDefault($"{type.Name} {operation}", "(not kept)")}\nAFTER {statement}");
                }
            }

            afterFull.Keys.Should().Contain(beforeFull.Keys.Where(k =>
                !PocoChangesSinceTheMechanicalPass.RemovedClasses.Contains(k.Split(' ')[0])));

            problems.Should().BeEmpty();
        }

        private static HashSet<string> AddedColumns(string type, string mappingBefore)
        {
            var current = PocoMappingSnapshot.Build().Split('\n');
            var now = ColumnsOf(current, type);
            var was = ColumnsOf(mappingBefore.Split('\n'), type);

            return [.. now.Except(was)];
        }

        private static List<string> ColumnsOf(string[] lines, string type)
        {
            var found = new List<string>();
            var inside = false;

            foreach (var line in lines)
            {
                if (line.StartsWith("TYPE ", StringComparison.Ordinal))
                {
                    inside = line.Split(' ')[1] == type;
                }
                else if (inside && line.StartsWith("COL ", StringComparison.Ordinal))
                {
                    found.Add(line.Split(' ')[2]["column=".Length..]);
                }
            }

            return found;
        }
    }
}