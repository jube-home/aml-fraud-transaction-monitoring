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
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using FluentAssertions.Execution;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.Observability;
using Jube.TaskCancellation.TaskHelper;
using Jube.TaskCancellation.TaskHelper.Models;
using Jube.Test.Infrastructure;
using Xunit;
using EngineModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Audit.Pipeline.ContextExtensions
{
    [Trait("Category", "Unit")]
    public sealed class WaitReadTasksAuditTests
    {
        private static Jube.Engine.EntityAnalysisModelInvoke.Context.Context NewContext(TestLog log)
        {
            return new Jube.Engine.EntityAnalysisModelInvoke.Context.Context
            {
                EntityAnalysisModel = new EngineModel(),
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload
                {
                    InvokeTaskPerformance = new InvokeTaskPerformance()
                },
                Stopwatch = Stopwatch.StartNew(),
                Log = log,
                LogSampled = true
            };
        }

        [Fact]
        public async Task
            AFaultedReadTaskDoesNotStopTheInvocationIsCountedAndTheCompletedTasksResultIsStillAppliedAsync()
        {
            var faults = new List<string>();

            using var listener = new MeterListener();
            listener.InstrumentPublished = (instrument, meterListener) =>
            {
                if (instrument.Meter.Name == EngineDiagnostics.Name &&
                    instrument.Name == "jube.engine.invoke.task.faulted.count")
                {
                    meterListener.EnableMeasurementEvents(instrument);
                }
            };

            listener.SetMeasurementEventCallback<long>((_, _, tags, _) =>
            {
                lock (faults)
                {
                    faults.AddRange(tags.ToArray().Where(t => t.Key == "task.type")
                        .Select(t => t.Value?.ToString() ?? ""));
                }
            });

            listener.Start();
            var log = new TestLog();
            var context = NewContext(log);
            context.PendingReadTasks.Add(Task.FromResult(new TimedTaskResult(TaskType.SanctionsAsync, 123, 456)));
            context.PendingReadTasks.Add(TaskHelper.MeasureTaskTimeAndMemoryAllocatedAsync(TaskType.GraphAsync,
                () => throw new InvalidOperationException("boom"), log));

            await context.WaitReadTasksAsync();

            var read = context.EntityAnalysisModelInstanceEntryPayload.InvokeTaskPerformance.TaskWrapperStats.Read;
            using var scope = new AssertionScope();
            read.SanctionsAsync.Should().NotBeNull();
            read.SanctionsAsync!.ComputeTimeMicroseconds.Should().Be(123);
            read.GraphAsync.Should().BeNull();
            lock (faults)
            {
                faults.Should().Contain("GraphAsync");
            }

            log.Entries.Should().Contain(e => e.Level == "ERROR" && e.Message.Contains("boom"));
        }
    }
}