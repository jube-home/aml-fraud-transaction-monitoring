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
using Jube.Engine.BackgroundTasks.TaskStarters;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.DynamicEnvironment
{
    [Collection("EvalExpressionRegistry")]
    [Trait("Category", "Unit")]
    public class RetentionDocumentationTests
    {
        private static readonly Regex row = new(
            @"^\|\s*`(?<key>[A-Za-z]+RetentionDays)`\s*\|.*\|\s*(?<default>\d+)\s*\|\s*$",
            RegexOptions.Compiled);

        private static Dictionary<string, string> Documented()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "docs")))
            {
                directory = directory.Parent;
            }

            var path = Path.Combine(directory.Required().FullName, "docs", "Concepts", "Retention", "index.md");

            return File.ReadAllLines(path).Select(line => row.Match(line)).Where(match => match.Success)
                .ToDictionary(match => match.Groups["key"].Value, match => match.Groups["default"].Value,
                    StringComparer.Ordinal);
        }

        [Fact]
        public void EveryRetentionSettingThePurgeReadsIsOnTheRetentionPageAndNothingElseIs()
        {
            Documented().Keys.Should().BeEquivalentTo(InfrastructureHealthMetricsPurgeStarter.RetentionSettings);
        }

        [Fact]
        public void TheDefaultOfEveryRetentionPeriodOnTheRetentionPageIsTheDefaultInCode()
        {
            var environment = TestDynamicEnvironment.Create();

            var differences = Documented()
                .Where(pair => environment.AppSettings(pair.Key) != pair.Value)
                .Select(pair => $"{pair.Key}: documented {pair.Value}, code {environment.AppSettings(pair.Key)}")
                .ToList();

            differences.Should().BeEmpty(
                "the purge is on by default, so the periods an operator reads on the page are the ones that delete");
        }

        [Fact]
        public void ThePurgeIsOnByDefaultAndEvidenceIsKeptForSixYearsWhileOperationalLogsAreKeptForThirtyDays()
        {
            var environment = TestDynamicEnvironment.Create();

            environment.AppSettings("EnableInfrastructureHealthMetricsPurge").Should().Be("True");
            environment.AppSettings("CaseHistoryRetentionDays").Should().Be("2190");
            environment.AppSettings("SecurityEventRetentionDays").Should().Be("2190");
            environment.AppSettings("OperationalLogRetentionDays").Should().Be("30");
        }
    }
}