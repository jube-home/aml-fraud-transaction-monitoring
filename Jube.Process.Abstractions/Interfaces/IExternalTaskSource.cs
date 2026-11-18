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

using Jube.Process.Abstractions.Models;

namespace Jube.Process.Abstractions.Interfaces
{
    public interface IExternalTaskSource
    {
        Task<IReadOnlyList<ExternalTask>> FetchAndLockAsync(
            ExternalTaskFetchRequest request, CancellationToken token = default);

        Task<ExternalTaskCompletion> CompleteAsync(
            string taskId, string workerId, IReadOnlyDictionary<string, ProcessVariable>? variables,
            CancellationToken token = default);

        Task<ExternalTaskCompletion> FailAsync(
            string taskId, string workerId, string message, string? details, int retries, TimeSpan retryTimeout,
            CancellationToken token = default);

        Task<ExternalTaskCompletion> RaiseErrorAsync(
            string taskId, string workerId, string errorCode, string? message,
            IReadOnlyDictionary<string, ProcessVariable>? variables, CancellationToken token = default);

        Task<ExternalTaskCompletion> ExtendLockAsync(
            string taskId, string workerId, TimeSpan newDuration, CancellationToken token = default);
    }
}
