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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code;
using Jube.Service.Query.CaseNarrative.Models;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.App.Code
{
    [Trait("Category", "Unit")]
    public sealed class CaseNarrativeRefreshJobsTests
    {
        [Fact]
        public async Task ACaseVisibleOnlyToALaterConfiguredUserIsStillRefreshedAsync()
        {
            var asked = new List<string>();

            var outcome = await CaseNarrativeRefreshJobs.RefreshAsUsersAsync(["first", "second", "third"], 42,
                RefreshAsync, TestLog.NoOp, CancellationToken.None);

            outcome.Should().Be(CaseNarrativeRefreshOutcome.Written);
            asked.Should().Equal("first", "second");

            return;

            Task<CaseNarrativeRefreshOutcome> RefreshAsync(string user, int caseId, CancellationToken token)
            {
                asked.Add(user);

                return Task.FromResult(user == "second"
                    ? CaseNarrativeRefreshOutcome.Written
                    : CaseNarrativeRefreshOutcome.NotEligible);
            }
        }

        [Fact]
        public async Task ACaseNoConfiguredUserCanSeeLogsAWarningNamingTheCaseAsync()
        {
            var log = new TestLog();

            var outcome = await CaseNarrativeRefreshJobs.RefreshAsUsersAsync(["first", "second"], 4812,
                (_, _, _) => Task.FromResult(CaseNarrativeRefreshOutcome.NotEligible), log, CancellationToken.None);

            outcome.Should().Be(CaseNarrativeRefreshOutcome.NotEligible);
            log.Entries.Should().ContainSingle(e => e.Level == "WARN" && e.Message.Contains("4812"));
        }

        [Fact]
        public async Task AnyOutcomeOtherThanNotEligibleStopsTheSearchAsync()
        {
            var asked = 0;

            var outcome = await CaseNarrativeRefreshJobs.RefreshAsUsersAsync(["first", "second"], 1,
                (_, _, _) =>
                {
                    asked++;

                    return Task.FromResult(CaseNarrativeRefreshOutcome.Fixed);
                }, TestLog.NoOp, CancellationToken.None);

            outcome.Should().Be(CaseNarrativeRefreshOutcome.Fixed);
            asked.Should().Be(1);
        }
    }
}