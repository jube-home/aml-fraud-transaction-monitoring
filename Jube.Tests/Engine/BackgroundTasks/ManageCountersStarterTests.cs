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
using FluentAssertions;
using Jube.Engine.BackgroundTasks.Context;
using Jube.Engine.BackgroundTasks.TaskStarters;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Test.Infrastructure;
using Xunit;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Engine.BackgroundTasks
{
    [Trait("Category", "Unit")]
    public sealed class ManageCountersStarterTests
    {
        private static ManageCountersStarter NewStarter()
        {
            return new ManageCountersStarter(new Context { Services = { Log = TestLog.NoOp } });
        }

        private static EntityAnalysisModel NewModel(char interval, int value, params DateTime[] journal)
        {
            var model = new EntityAnalysisModel
            {
                Counters =
                {
                    MaxResponseElevationInterval = interval,
                    MaxResponseElevationValue = value,
                    ResponseElevationCount = journal.Length
                }
            };

            foreach (var date in journal)
            {
                model.ConcurrentQueues.BillingResponseElevationJournal.Enqueue(date);
            }

            return model;
        }

        [Fact]
        public void ClearFrequencyCountersDrainsTheJournalWhenThereIsNoWindow()
        {
            var model = NewModel('n', 0, DateTime.UtcNow.AddSeconds(-2), DateTime.UtcNow.AddSeconds(-1));

            NewStarter().ClearFrequencyCounters(model);

            model.ConcurrentQueues.BillingResponseElevationJournal.Should().BeEmpty();
            model.Counters.ResponseElevationCount.Should().Be(0);
        }

        [Fact]
        public void ClearFrequencyCountersRemovesOnlyTheEntriesOlderThanTheWindow()
        {
            var inside = DateTime.UtcNow.AddMinutes(-1);
            var model = NewModel('h', 1, DateTime.UtcNow.AddHours(-3), DateTime.UtcNow.AddHours(-2), inside);

            NewStarter().ClearFrequencyCounters(model);

            model.ConcurrentQueues.BillingResponseElevationJournal.Should().Equal(inside);
            model.Counters.ResponseElevationCount.Should().Be(1);
        }

        [Fact]
        public void ClearFrequencyCountersLeavesTheResponseElevationLimitQueueAlone()
        {
            var model = NewModel('n', 0, DateTime.UtcNow.AddSeconds(-1));
            model.ConcurrentQueues.ResponseElevationEntries.Enqueue(new ResponseElevation
                { CreatedDate = DateTime.UtcNow.AddHours(-1) });

            NewStarter().ClearFrequencyCounters(model);

            model.ConcurrentQueues.ResponseElevationEntries.Should().ContainSingle();
        }
    }
}
