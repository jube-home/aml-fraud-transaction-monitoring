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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;

namespace Jube.Test.Process
{
    public sealed class FakeExternalTaskSource : IExternalTaskSource
    {
        private int extensions;

        public Queue<ExternalTask> Pending { get; } = new();
        public List<ExternalTaskFetchRequest> Fetches { get; } = [];
        public List<(string Id, IReadOnlyDictionary<string, ProcessVariable>? Variables)> Completions { get; } = [];
        public List<(string Id, string Message, int Retries, TimeSpan Timeout)> Failures { get; } = [];

        public List<(string Id, string Code, string? Message, IReadOnlyDictionary<string, ProcessVariable>? Variables)>
            Errors
        { get; } = [];

        public int CompleteFailuresRemaining { get; set; }
        public int ExtendFailuresRemaining { get; set; }
        public ExternalTaskCompletion ExtendResult { get; set; } = ExternalTaskCompletion.Completed;
        public int Extensions => Volatile.Read(ref extensions);

        public Task<IReadOnlyList<ExternalTask>> FetchAndLockAsync(
            ExternalTaskFetchRequest request, CancellationToken token = default)
        {
            Fetches.Add(request);
            var batch = new List<ExternalTask>();

            while (batch.Count < request.MaxTasks && Pending.Count > 0)
            {
                batch.Add(Pending.Dequeue());
            }

            return Task.FromResult<IReadOnlyList<ExternalTask>>(batch);
        }

        public Task<ExternalTaskCompletion> CompleteAsync(string taskId, string workerId,
            IReadOnlyDictionary<string, ProcessVariable>? variables, CancellationToken token = default)
        {
            if (CompleteFailuresRemaining > 0)
            {
                CompleteFailuresRemaining--;

                throw new ProcessEngineUnavailableException("down");
            }

            lock (Completions)
            {
                Completions.Add((taskId, variables));
            }

            return Task.FromResult(ExternalTaskCompletion.Completed);
        }

        public Task<ExternalTaskCompletion> FailAsync(string taskId, string workerId, string message, string? details,
            int retries, TimeSpan retryTimeout, CancellationToken token = default)
        {
            lock (Failures)
            {
                Failures.Add((taskId, message, retries, retryTimeout));
            }

            return Task.FromResult(ExternalTaskCompletion.Completed);
        }

        public Task<ExternalTaskCompletion> RaiseErrorAsync(string taskId, string workerId, string errorCode,
            string? message, IReadOnlyDictionary<string, ProcessVariable>? variables, CancellationToken token = default)
        {
            lock (Errors)
            {
                Errors.Add((taskId, errorCode, message, variables));
            }

            return Task.FromResult(ExternalTaskCompletion.Completed);
        }

        public Task<ExternalTaskCompletion> ExtendLockAsync(string taskId, string workerId, TimeSpan newDuration,
            CancellationToken token = default)
        {
            Interlocked.Increment(ref extensions);

            if (ExtendFailuresRemaining > 0)
            {
                ExtendFailuresRemaining--;

                throw new ProcessEngineUnavailableException("down");
            }

            return Task.FromResult(ExtendResult);
        }

        public static ExternalTask NewTask(string id, string topic, string tenantId, string activityId = "Activity_review",
            IReadOnlyDictionary<string, ProcessVariable>? variables = null, int? retries = null)
        {
            return new ExternalTask(id, topic, "w", activityId, "ai", "ex", "pi-" + id, "review", "bk", tenantId,
                retries, null, variables ?? new Dictionary<string, ProcessVariable>());
        }

        public static IReadOnlyDictionary<string, ProcessVariable> Identities(string? initiator, string? runAs)
        {
            var variables = new Dictionary<string, ProcessVariable>();

            if (initiator is not null)
            {
                variables["jubeInitiator"] = ProcessVariable.Text(initiator);
            }

            if (runAs is not null)
            {
                variables["jubeRunAs"] = ProcessVariable.Text(runAs);
            }

            return variables;
        }
    }
}
