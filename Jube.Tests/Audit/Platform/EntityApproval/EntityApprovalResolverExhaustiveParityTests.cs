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

using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.Data.Query;
using Jube.Data.Query.Models;
using Jube.Data.Repository.Models;
using Jube.Test.Audit.Platform.Support;
using Xunit;

namespace Jube.Test.Audit.Platform.EntityApproval
{
    [Trait("Category", "Unit")]
    public sealed class EntityApprovalResolverExhaustiveParityTests
    {
        private static readonly string[] shapes = ["none", "one", "two", "rejected", "approved then rejected"];

        private static IEnumerable<EntityApprovalRow> Rows(int version, string shape, int required)
        {
            switch (shape)
            {
                case "one":
                    yield return Approve("a");
                    break;
                case "two":
                    yield return Approve("a");
                    yield return Approve("b");
                    break;
                case "rejected":
                    yield return Reject("b");
                    break;
                case "approved then rejected":
                    yield return Approve("a");
                    yield return Reject("b");
                    break;
            }

            yield break;

            EntityApprovalRow Approve(string by) =>
                new(1, version, EntityApprovalState.Approved, by, null, null, required);

            EntityApprovalRow Reject(string by) =>
                new(1, version, EntityApprovalState.Rejected, by, "no", null);
        }

        [Fact]
        public void EveryCombinationOfThreeVersionsResolvesAsTheMasterResolverDidForOneAndTwoApprovalsRequired()
        {
            var failures = new List<string>();
            var checkedCases = 0;

            // codeql[cs/misleading-indentation]
            foreach (var required in new[] { 1, 2 })
            foreach (var first in shapes)
            foreach (var second in shapes)
            foreach (var third in shapes)
            {
                var rows = Rows(1, first, required).Concat(Rows(2, second, required))
                    .Concat(Rows(3, third, required)).ToList();

                checkedCases++;

                var label = $"required {required}: {first} / {second} / {third}";

                failures.AddRange(from current in new[] { 1, 2, 3 }
                    where EntityApprovalResolver.EffectiveVersion(rows, current)
                          != MasterEntityApprovalResolver.EffectiveVersion(rows, current, required)
                    select $"{label}: effective version at {current}");

                foreach (var version in new[] { 1, 2, 3 })
                {
                    if (EntityApprovalResolver.IsPending(rows, version)
                        != MasterEntityApprovalResolver.IsPending(rows, version, required))
                    {
                        failures.Add($"{label}: pending at {version}");
                    }

                    if (EntityApprovalResolver.IsRejected(rows, version)
                        != rows.Any(r => r.EntityVersion == version && r.State == EntityApprovalState.Rejected))
                    {
                        failures.Add($"{label}: rejected at {version}");
                    }
                }

                var byEntity = EntityApprovalResolver.EffectiveVersionsByEntity(rows,
                    new Dictionary<int, int> { [1] = 3 });

                byEntity.Should().BeEquivalentTo(MasterEntityApprovalResolver.EffectiveVersionsByEntity(rows,
                    new Dictionary<int, int> { [1] = 3 }, required), label);
            }

            checkedCases.Should().Be(250);
            failures.Should().BeEmpty(string.Join("; ", failures));
        }
    }
}