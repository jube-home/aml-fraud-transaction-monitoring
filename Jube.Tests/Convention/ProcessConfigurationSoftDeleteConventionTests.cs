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
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Convention")]
    public sealed class ProcessConfigurationSoftDeleteConventionTests
    {
        private const int SqlWindow = 900;
        private const int StatementLimit = 1500;

        private static readonly string[] Roots =
        [
            "Jube.Data", "Jube.Service", "Jube.App", "Jube.Engine", "Jube.Preservation", "Jube.Process",
            "Jube.Process.Abstractions", "Jube.Process.Fluxnova", "Jube.Process.Guard"
        ];

        private static readonly string[] Tables =
        [
            "ProcessDefinitionVersion", "ProcessDefinition", "ProcessOffer", "ProcessBinding", "ProcessHook",
            "WorkingCalendarDay", "WorkingCalendarHoliday", "WorkingCalendar", "ProcessTaskClaim",
            "ProcessTaskCompletion"
        ];

        private static readonly Dictionary<string, string> ByDesign = new()
        {
            ["Jube.Data/Reporting/PostgresSqlValidator.cs"] =
                "the list names tables a user's SQL may not touch, it does not read them",
            ["Jube.Data/Repository/ProcessInstanceRepository.cs"] =
                "a running instance keeps the policy of the hook that started it, so the join follows the instance rather than the configuration"
        };

        private static readonly string TableNames = string.Join("|", Tables);

        private static readonly Regex LinqRead = new("dbContext\\.(?:" + TableNames + ")\\b", RegexOptions.Compiled);

        private static readonly Regex RawTable = new("(?:FROM|JOIN|UPDATE)\\s+\"(?:" + TableNames + ")\"", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex RawDelete = new("DELETE\\s+FROM\\s+\"(?:" + TableNames + ")\"",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static string SolutionRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Jube.App", "Jube.App.csproj")))
            {
                directory = directory.Parent;
            }

            return directory.Required().FullName;
        }

        private static IEnumerable<string> Sources()
        {
            var separator = Path.DirectorySeparatorChar;

            return Roots.Select(root => Path.Combine(SolutionRoot(), root)).Where(Directory.Exists)
                .SelectMany(root => Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
                .Where(p => !p.Contains($"{separator}obj{separator}") && !p.Contains($"{separator}bin{separator}")
                                                                      && !p.Contains($"{separator}Poco{separator}"));
        }

        private static string Normalise(string text) => text.Replace("\\\"", "\"");

        private static int LineOf(string text, int index) => text.Take(index).Count(c => c == '\n') + 1;

        private static string Statement(string text, int index)
        {
            var end = text.IndexOf(';', index);
            var length = end < 0 ? text.Length - index : end - index;

            return text.Substring(index, Math.Min(length, StatementLimit));
        }

        private static bool FiltersDeleted(string window) => Regex.IsMatch(window, "\\.\\s*\"?Deleted\\b");

        private static List<string> Offenders()
        {
            var offenders = new List<string>();

            foreach (var path in Sources())
            {
                var text = Normalise(File.ReadAllText(path));
                var name = Path.GetRelativePath(SolutionRoot(), path).Replace('\\', '/');

                if (ByDesign.ContainsKey(name))
                {
                    continue;
                }

                foreach (Match match in LinqRead.Matches(text))
                {
                    var statement = Statement(text, match.Index);

                    if (statement.Contains("DeleteAsync(", StringComparison.Ordinal)
                        || statement.Contains(".Delete(", StringComparison.Ordinal))
                    {
                        offenders.Add($"{name}:{LineOf(text, match.Index)} {match.Value} is deleted physically");
                    }
                    else if (!statement.Contains("UpdateAsync(", StringComparison.Ordinal) && !FiltersDeleted(statement))
                    {
                        offenders.Add($"{name}:{LineOf(text, match.Index)} {match.Value} is read with no Deleted filter");
                    }
                }

                foreach (Match match in RawDelete.Matches(text))
                {
                    offenders.Add($"{name}:{LineOf(text, match.Index)} {match.Value.Trim()} is a physical delete");
                }

                foreach (Match match in RawTable.Matches(text))
                {
                    var window = text.Substring(match.Index, Math.Min(SqlWindow, text.Length - match.Index));

                    if (!FiltersDeleted(window))
                    {
                        offenders.Add($"{name}:{LineOf(text, match.Index)} raw SQL on {match.Value} with no Deleted filter");
                    }
                }
            }

            return [.. offenders.Distinct().OrderBy(o => o, StringComparer.Ordinal)];
        }

        [Fact]
        public void EveryByDesignExemptionPointsAtARealFileAndStatesItsReason()
        {
            foreach (var (name, reason) in ByDesign)
            {
                File.Exists(Path.Combine(SolutionRoot(), name)).Should().BeTrue("{0} must still exist", name);
                reason.Should().NotBeNullOrWhiteSpace();
            }
        }

        [Fact]
        public void EveryTableTheConventionNamesCarriesTheSoftDeleteColumns()
        {
            foreach (var table in Tables)
            {
                var text = File.ReadAllText(Path.Combine(SolutionRoot(), "Jube.Data", "Poco", table + ".cs"));

                text.Should().MatchRegex("public\\s+byte\\s+Deleted\\s*\\{", "{0} must carry Deleted", table);
                text.Should().Contain("DeletedDate", "{0} must carry DeletedDate", table);
                text.Should().Contain("DeletedUser", "{0} must carry DeletedUser", table);
            }
        }

        [Fact]
        public void ProcessConfigurationAndRuntimeTablesAreNeverDeletedPhysicallyAndAlwaysReadWithTheDeletedFilter()
        {
            Offenders().Should().BeEmpty(
                "the application database role has no DELETE grant and a logically deleted row must not be read as live");
        }
    }
}
