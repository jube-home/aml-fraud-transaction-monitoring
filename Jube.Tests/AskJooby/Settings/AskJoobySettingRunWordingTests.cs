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

using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.AskJooby.Settings;
using Xunit;

namespace Jube.Test.AskJooby.Settings
{
    [Trait("Category", "Unit")]
    public sealed class AskJoobySettingRunWordingTests
    {
        private static readonly Regex verbUses = new(@"\bturns? (it|them|on|off|out)\b|\bin turn\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex turnNoun = new(@"\bturns?\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        [Fact]
        public void NoLabelDescriptionOrUnitCallsARunATurn()
        {
            var offending = AskJoobySettingCatalogue.All
                .SelectMany(d => new[] { d.Label, d.Description, d.Unit }.Select(text => (d.Key, Text: text)))
                .Where(entry => turnNoun.IsMatch(verbUses.Replace(entry.Text, string.Empty)))
                .Select(entry => $"{entry.Key}: {entry.Text}")
                .ToList();

            offending.Should().BeEmpty();
        }
    }
}
