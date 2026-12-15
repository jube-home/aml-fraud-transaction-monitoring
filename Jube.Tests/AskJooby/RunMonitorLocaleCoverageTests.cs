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

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Jube.AskJooby.Health.Models;
using Jube.AskJooby.Observability.Models;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    public sealed class RunMonitorLocaleCoverageTests
    {
        public static IEnumerable<object[]> Locales()
        {
            return new[] { "en", "ar", "es", "fr", "hi", "id", "ka", "pl", "sv", "ur" }.Select(locale =>
                new object[] { locale });
        }

        [Theory]
        [MemberData(nameof(Locales))]
        public void EveryRoutingStageHasATranslatedLabelInTheLocale(string locale)
        {
            var stages = (JObject)Locale(locale)["askJoobyRuns"]!["stages"]!;

            Enum.GetNames<AgentRoutingStage>().Where(name => stages[name] is null).Should().BeEmpty();
        }

        [Theory]
        [MemberData(nameof(Locales))]
        public void EveryTurnHealthReasonCodeHasATranslatedSentenceInTheLocale(string locale)
        {
            var reasons = (JObject)Locale(locale)["turnHealth"]!["reasons"]!;

            Enum.GetNames<TurnHealthReasonCode>().Where(name => reasons[name] is null).Should().BeEmpty();
        }

        private static JObject Locale(string locale)
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Jube.sln")))
            {
                directory = directory.Parent;
            }

            directory.Should().NotBeNull();

            return JObject.Parse(File.ReadAllText(Path.Combine(directory!.FullName, "Jube.App", "Vue", "src",
                "locales", $"{locale}.json")));
        }
    }
}