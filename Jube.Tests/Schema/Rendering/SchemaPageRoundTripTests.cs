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
using System.Linq;
using FluentAssertions;
using Jube.Schema.Constitution;
using Jube.Schema.Rendering;
using Xunit;

namespace Jube.Test.Schema.Rendering
{
    [Trait("Category", "Unit")]
    public sealed class SchemaPageRoundTripTests
    {
        [Fact]
        public void TheSqlOfEveryRenderedPageFoldsBackToExactlyTheDescriptionItWasRenderedFrom()
        {
            var joined = SchemaConstitution.Join(typeof(Jube.Data.Poco.TenantRegistry).Assembly);
            var pages = SchemaPageBuilder.Build(joined);

            var folded = SchemaRoundTrip.Fold(pages);

            folded.Unhandled.Select(u => $"{u.MigrationName} {u.Kind} {u.Detail}").Should().BeEmpty();

            var expected = SchemaRoundTrip.Expected(joined);
            var actual = SchemaRoundTrip.Actual(folded);

            if (expected == actual)
            {
                return;
            }

            var a = expected.Split('\n');
            var b = actual.Split('\n');
            var i = 0;

            while (i < a.Length && i < b.Length && a[i] == b[i])
            {
                i++;
            }

            throw new Exception(
                $"first difference at line {i}: expected [{(i < a.Length ? a[i] : "<end>")}] actual [{(i < b.Length ? b[i] : "<end>")}]");
        }
    }
}