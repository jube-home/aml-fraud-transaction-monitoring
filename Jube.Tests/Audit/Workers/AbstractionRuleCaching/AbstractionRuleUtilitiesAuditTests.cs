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
using System.Threading;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.AbstractionRuleCaching;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Test.Infrastructure;
using Xunit;
using Model = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Audit.Workers.AbstractionRuleCaching
{
    [Trait("Category", "Unit")]
    public sealed class AbstractionRuleUtilitiesAuditTests
    {
        private static DistinctSearchKey SearchKey(bool cache = true) => new()
        {
            SearchKey = "AccountId",
            SearchKeyCache = cache,
            SearchKeyCacheInterval = "h",
            SearchKeyCacheValue = 1
        };

        [Fact]
        public void ASearchKeyNeverCachedIsReady()
        {
            var model = new Model();

            AbstractionRuleUtilities.IsSearchKeyReady(model, SearchKey(), TestLog.NoOp).Should().BeTrue();
        }

        [Fact]
        public void ASearchKeyLastCachedBeyondItsIntervalIsReady()
        {
            var model = new Model();
            model.Dependencies.LastAbstractionRuleCache["AccountId"] = DateTime.UtcNow.AddHours(-2);

            AbstractionRuleUtilities.IsSearchKeyReady(model, SearchKey(), TestLog.NoOp).Should().BeTrue();
        }

        [Fact]
        public void ASearchKeyLastCachedWithinItsIntervalIsNotReady()
        {
            var model = new Model();
            model.Dependencies.LastAbstractionRuleCache["AccountId"] = DateTime.UtcNow.AddMinutes(-30);

            AbstractionRuleUtilities.IsSearchKeyReady(model, SearchKey(), TestLog.NoOp).Should().BeFalse();
        }

        [Fact]
        public void AGroupingKeyThatIsNotASearchKeyIsNeverReady()
        {
            var model = new Model();

            AbstractionRuleUtilities.IsSearchKeyReady(model, SearchKey(false), TestLog.NoOp).Should().BeFalse();
        }

        [Fact]
        public void ExpiredValuesAreAppendedOnceAndExistingValuesAreNotDuplicated()
        {
            var model = new Model { Services = { Log = TestLog.NoOp } };

            var result = AbstractionRuleUtilities.AddExpiredToGroupingValues(model, SearchKey(), ["b", "c", "c"],
                ["a", "b"]);

            result.Should().Equal("a", "b", "c");
        }

        [Fact]
        public void AddingExpiredValuesWithACancelledTokenThrows()
        {
            var model = new Model { Services = { Log = TestLog.NoOp } };
            using var stop = new CancellationTokenSource();
            stop.Cancel();

            var act = () => AbstractionRuleUtilities.AddExpiredToGroupingValues(model, SearchKey(), ["x"],
                // ReSharper disable once AccessToDisposedClosure
                [], stop.Token);

            act.Should().Throw<OperationCanceledException>();
        }
    }
}
