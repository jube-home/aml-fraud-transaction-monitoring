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
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Data.Repository.Models;
using Jube.Data.Seeding;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Unit")]
    public sealed class SeedAnchorsApprovalKindTests
    {
        [Fact]
        public void EveryApprovalKindCanBeApprovedByASeed()
        {
            var array = Regex.Match(SeedAnchors.Sql, @"SELECT \(ARRAY\[(?<names>[^\]]+)\]\)\[p_kind\]").Groups["names"]
                .Value;
            var names = Regex.Matches(array, "'(?<name>[A-Za-z]+)'").Select(m => m.Groups["name"].Value).ToList();
            var kinds = Enum.GetValues<EntityApprovalKind>().OrderBy(k => (int)k).ToList();

            names.Select(n => n.ToLowerInvariant()).Should().Equal(kinds.Select(k => k.ToString().ToLowerInvariant()));
            SeedAnchors.Sql.Should().Contain($"generate_series(1, {(int)kinds[^1]}) k");
        }
    }
}